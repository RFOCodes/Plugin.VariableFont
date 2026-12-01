#if VF_SELFTEST && (ANDROID || IOS || MACCATALYST)
using System.Reflection;

namespace Plugin.VariableFont.TestHost.SelfTest;

/// <summary>
/// On-device checks for Android, iOS and macCatalyst (build with <c>-p:VFSelfTest=true</c>).
/// </summary>
/// <remarks>
/// Each check reads the native views MAUI created and writes one line to the console:
/// <c>VFCHECK|PASS|name|detail</c> or <c>VFCHECK|FAIL|name|detail</c>, then <c>VFCHECK|END|passed/total</c>.
/// tests/README.md shows how to run it on a device and collect the lines (logcat / devicectl).
/// </remarks>
public sealed class DeviceSelfTestPage : ContentPage
{
   private readonly Picker _picker = new() { Title = "Pick", FontSize = 22, ItemsSource = new[] { "Alpha", "Beta", "Gamma" } };
   private readonly Picker _plainPicker = new() { Title = "Plain", FontSize = 22, ItemsSource = new[] { "One", "Two" } };
   private readonly Entry _entry = new() { Placeholder = "Entry placeholder", FontSize = 22, PlaceholderColor = Colors.Orange };
   private readonly Editor _editor = new() { Placeholder = "Editor placeholder", FontSize = 22, HeightRequest = 80 };
   private readonly SearchBar _search = new() { Placeholder = "Search placeholder", FontSize = 22, PlaceholderColor = Colors.Orange };
   private int _passed, _total;

   public DeviceSelfTestPage()
   {
      Title = "Self-test";
      foreach (var view in new BindableObject[] { _picker, _entry, _editor, _search })
      {
         VariableFont.SetFontFamily(view, "Fraunces");
         VariableFont.SetWeight(view, 900);
      }

      Content = new VerticalStackLayout { Padding = 20, Spacing = 8, Children = { _picker, _plainPicker, _entry, _editor, _search } };
   }

   protected override async void OnAppearing()
   {
      base.OnAppearing();
      await Task.Delay(2500);
      try
      {
         await RunAsync();
         await new DeviceChromeSelfTest(Window, Check).RunAsync();
      }
      catch (Exception ex)
      {
         Check("SelfTest.Completed", false, ex.ToString().Replace('\n', ' '));
      }
      Console.WriteLine($"VFCHECK|END|{_passed}/{_total}");
   }

   private void Check(string name, bool passed, string detail)
   {
      _total++;
      if (passed) _passed++;
      Console.WriteLine($"VFCHECK|{(passed ? "PASS" : "FAIL")}|{name}|{detail}");
   }

#if IOS || MACCATALYST
   private static string Describe(UIKit.UIFont? font) => font is null ? "null" : $"{font.Name} {font.PointSize:0.#}pt";

   private static bool IsVariable900(UIKit.UIFont? font) =>
      font is not null
      && font.FontDescriptor.FontAttributes.Dictionary.TryGetValue(new Foundation.NSString("NSCTFontVariationAttribute"), out var v)
      && v is Foundation.NSDictionary axes
      && axes.TryGetValue(Foundation.NSNumber.FromInt32(0x77676874), out var wght) // 'wght'
      && ((Foundation.NSNumber)wght).FloatValue == 900f;

   private static IEnumerable<UIKit.UIView> All(UIKit.UIView root)
   {
      foreach (var s in root.Subviews)
      {
         yield return s;
         foreach (var n in All(s)) yield return n;
      }
   }

   // UIKit draws a placeholder in the field's font unless the attributed placeholder names another one.
   private static UIKit.UIFont? PlaceholderFont(UIKit.UITextField field) =>
      field.AttributedPlaceholder is { Length: > 0 } ap && ap.GetAttribute(UIKit.UIStringAttributeKey.Font, 0, out _) is UIKit.UIFont f
         ? f
         : field.Font;

   private async Task RunAsync()
   {
      var entry = (UIKit.UITextField)_entry.Handler!.PlatformView!;
      Check("Entry.Font", IsVariable900(entry.Font), Describe(entry.Font));
      Check("Entry.Placeholder", IsVariable900(PlaceholderFont(entry)), Describe(PlaceholderFont(entry)));

      var editor = (UIKit.UITextView)_editor.Handler!.PlatformView!;
      var editorPlaceholder = All(editor).OfType<UIKit.UILabel>().FirstOrDefault(l => l.Text == _editor.Placeholder);
      Check("Editor.Placeholder", IsVariable900(editorPlaceholder?.Font), Describe(editorPlaceholder?.Font));

      var search = ((UIKit.UISearchBar)_search.Handler!.PlatformView!).SearchTextField;
      Check("SearchBar.Placeholder", IsVariable900(PlaceholderFont(search)), Describe(PlaceholderFont(search)));

      var field = (UIKit.UITextField)_picker.Handler!.PlatformView!;
      Check("Picker.Field", IsVariable900(field.Font), Describe(field.Font));
#if IOS
      await CheckWheel("Picker.Wheel", _picker, expectVariable: true);
      await CheckWheel("Picker.Wheel.PlainUntouched", _plainPicker, expectVariable: false);

      // Changing the variable font at runtime reaches the rows too.
      VariableFont.SetWeight(_picker, 300);
      await Task.Delay(300);
      var wheel = (UIKit.UIPickerView)field.InputView!;
      _picker.Focus();
      await Task.Delay(1200);
      var row = All(wheel).OfType<UIKit.UILabel>().FirstOrDefault(l => l.Text == "Alpha");
      var weight = row?.Font.FontDescriptor.FontAttributes.Dictionary.TryGetValue(new Foundation.NSString("NSCTFontVariationAttribute"), out var v) == true
         && v is Foundation.NSDictionary axes && axes.TryGetValue(Foundation.NSNumber.FromInt32(0x77676874), out var w) ? ((Foundation.NSNumber)w).FloatValue : -1;
      Check("Picker.Wheel.RuntimeChange", weight == 300f, $"row weight {weight}");

      // Picking a row still selects the item (MAUI reads the selection back from its PickerSource).
      wheel.Select(2, 0, false);
      wheel.Model.Selected(wheel, 2, 0);
      _picker.Unfocus();
      await Task.Delay(800);
      Check("Picker.Wheel.Selection", _picker.SelectedIndex == 2, $"SelectedIndex {_picker.SelectedIndex}, field '{field.Text}'");
#else
      await Task.CompletedTask;
#endif
   }

#if IOS
   private async Task CheckWheel(string name, Picker picker, bool expectVariable)
   {
      var field = (UIKit.UITextField)picker.Handler!.PlatformView!;
      var wheel = field.InputView as UIKit.UIPickerView;
      picker.Focus();
      await Task.Delay(1500);
      var rows = wheel is null ? new List<UIKit.UILabel>() : All(wheel).OfType<UIKit.UILabel>().Where(l => !string.IsNullOrEmpty(l.Text)).ToList();
      var ok = rows.Count > 0 && rows.All(r => IsVariable900(r.Font) == expectVariable);
      Check(name, ok, rows.Count == 0 ? "no rows" : string.Join(", ", rows.Take(3).Select(r => $"'{r.Text}' {Describe(r.Font)}")));
      picker.Unfocus();
      await Task.Delay(600);
   }
#endif
#elif ANDROID
   private static bool IsVariable900(Android.Graphics.Typeface? typeface) => typeface?.Weight == 900;

   private static IEnumerable<Android.Views.View> All(Android.Views.View root)
   {
      if (root is not Android.Views.ViewGroup group) yield break;
      for (var i = 0; i < group.ChildCount; i++)
      {
         var child = group.GetChildAt(i)!;
         yield return child;
         foreach (var n in All(child)) yield return n;
      }
   }

   private static Android.App.Dialog? OpenDialog(View view)
   {
      ((Android.Views.View)view.Handler!.PlatformView!).PerformClick();
      return view.Handler!.GetType().GetField("_dialog", BindingFlags.Instance | BindingFlags.NonPublic)?.GetValue(view.Handler) as Android.App.Dialog;
   }

   private async Task RunAsync()
   {
      var field = (Android.Widget.TextView)_picker.Handler!.PlatformView!;
      Check("Picker.Field", IsVariable900(field.Typeface), $"weight {field.Typeface?.Weight}");

      await CheckDialog("Picker.Dialog", _picker, expectVariable: true);
      await CheckDialog("Picker.Dialog.PlainUntouched", _plainPicker, expectVariable: false);

      // Tapping a row still selects the item.
      var dialog = OpenDialog(_picker) as AndroidX.AppCompat.App.AlertDialog;
      await Task.Delay(1500);
      var list = dialog?.ListView;
      var row = list?.GetChildAt(1);
      if (list is not null && row is not null) list.PerformItemClick(row, 1, list.GetItemIdAtPosition(1));
      await Task.Delay(800);
      Check("Picker.Dialog.Selection", _picker.SelectedIndex == 1, $"SelectedIndex {_picker.SelectedIndex}, field '{field.Text}'");
      if (dialog?.IsShowing == true) dialog.Dismiss();

      var entry = (Android.Widget.EditText)_entry.Handler!.PlatformView!;
      Check("Entry.Hint", IsVariable900(entry.Typeface) && entry.Hint == _entry.Placeholder, $"hint drawn with the text typeface, weight {entry.Typeface?.Weight}");
   }

   private async Task CheckDialog(string name, Picker picker, bool expectVariable)
   {
      var dialog = OpenDialog(picker);
      await Task.Delay(1500);
      if (dialog?.Window?.DecorView is not { } decor)
      {
         Check(name, false, "dialog not found");
         return;
      }

      var texts = All(decor).OfType<Android.Widget.TextView>()
         .Where(t => t.Text == picker.Title || (picker.ItemsSource as string[])!.Contains(t.Text))
         .ToList();
      var ok = texts.Count == 1 + ((string[])picker.ItemsSource).Length && texts.All(t => IsVariable900(t.Typeface) == expectVariable);
      Check(name, ok, string.Join(", ", texts.Select(t => $"'{t.Text}' weight {t.Typeface?.Weight}")));
      dialog.Dismiss();
      await Task.Delay(600);
   }
#endif
}
#endif
