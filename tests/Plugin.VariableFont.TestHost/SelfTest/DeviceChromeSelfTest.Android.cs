#if VF_SELFTEST && ANDROID
using Android.Views;
using Android.Widget;
using AView = Android.Views.View;

namespace Plugin.VariableFont.TestHost.SelfTest;

internal sealed partial class DeviceChromeSelfTest
{
   private static ViewGroup Decor => (ViewGroup)Microsoft.Maui.ApplicationModel.Platform.CurrentActivity!.Window!.DecorView;

   private static IEnumerable<AView> All(AView root)
   {
      if (root is not ViewGroup g) yield break;
      for (var i = 0; i < g.ChildCount; i++)
      {
         var c = g.GetChildAt(i)!;
         yield return c;
         foreach (var n in All(c)) yield return n;
      }
   }

   private partial void DumpTree(string stage)
   {
      var sb = new System.Text.StringBuilder();
      void Dump(string line) => sb.AppendLine(line);
      void Walk(AView v, int depth)
      {
         if (v.Visibility != ViewStates.Visible) return;
         var line = new string(' ', depth) + v.GetType().Name;
         if (v is TextView tv) line += $" text='{tv.Text}' hint='{tv.Hint}' w={tv.Typeface?.Weight}";
         if (v is ImageView iv) line += $" drawable={iv.Drawable?.GetType().Name}";
         if (v is AndroidX.AppCompat.Widget.Toolbar tb) line += $" title='{tb.Title}' nav={tb.NavigationIcon?.GetType().Name} menu={tb.Menu?.Size()}";
         line += $" [{v.Width}x{v.Height}]";
         Dump($"{stage}|{line}");
         if (v is ViewGroup g) for (var i = 0; i < g.ChildCount; i++) Walk(g.GetChildAt(i)!, depth + 1);
      }
      Walk(Decor, 0);
      var dir = Android.App.Application.Context.GetExternalFilesDir(null)!.AbsolutePath;
      File.WriteAllText(Path.Combine(dir, $"dump-{stage}.txt"), sb.ToString());
      Console.WriteLine($"VFCHECK|INFO|dump-{stage}|{sb.Length} chars");
   }

   private static int Weight(TextView? view) => view?.Typeface?.Weight ?? -1;

   private static double Ink(Android.Graphics.Drawables.Drawable? drawable)
   {
      if (drawable is null) return 0;
      var w = Math.Max(1, drawable.IntrinsicWidth);
      var h = Math.Max(1, drawable.IntrinsicHeight);
      using var bitmap = Android.Graphics.Bitmap.CreateBitmap(w, h, Android.Graphics.Bitmap.Config.Argb8888!);
      using var canvas = new Android.Graphics.Canvas(bitmap);
      var bounds = drawable.Bounds;
      drawable.SetBounds(0, 0, w, h);
      drawable.Draw(canvas);
      drawable.SetBounds(bounds.Left, bounds.Top, bounds.Right, bounds.Bottom);
      var pixels = new int[w * h];
      bitmap.GetPixels(pixels, 0, w, 0, 0, w, h);
      return pixels.Sum(p => ((p >> 24) & 0xff) / 255.0);
   }

   private static AndroidX.AppCompat.Widget.Toolbar? VisibleToolbar() =>
      All(Decor).OfType<AndroidX.AppCompat.Widget.Toolbar>().FirstOrDefault(t => t.IsShown);

   private partial async Task NavigationChecks(ContentPage root)
   {
      var toolbar = VisibleToolbar();
      var title = toolbar is null ? null : All(toolbar).OfType<TextView>().FirstOrDefault(t => t.Text == toolbar.Title);
      _check("Navigation.Title.FontWeight", Weight(title) == 900, $"'{title?.Text}' weight {Weight(title)}");
      var expectedPx = 26 * (Decor.Context!.Resources!.DisplayMetrics!.ScaledDensity);
      _check("Navigation.Title.FontSize", title is not null && Math.Abs(title.TextSize - expectedPx) < 1, $"{title?.TextSize}px (26sp = {expectedPx}px)");

      TextView? Item(string text) => toolbar is null ? null : All(toolbar).OfType<TextView>().FirstOrDefault(t => t.GetType().Name == "ActionMenuItemView" && t.Text == text);
      var save = Item("Save");
      var plain = Item("Plain");
      _check("Toolbar.Text.FontWeight", Weight(save) == 700, $"weight {Weight(save)}");
      _check("Toolbar.Text.PlainUntouched", plain is not null && Weight(plain) != 700 && !ReferenceEquals(plain.Typeface, save?.Typeface), $"weight {Weight(plain)}");

      Android.Views.IMenuItem? MenuItem(string text)
      {
         var menu = toolbar?.Menu;
         for (var i = 0; menu is not null && i < menu.Size(); i++)
            if (menu.GetItem(i)?.TitleFormatted?.ToString() == text) return menu.GetItem(i);
         return null;
      }
      var varInk = Ink(MenuItem("VarIcon")?.Icon);
      var plainInk = Ink(MenuItem("PlainIcon")?.Icon);
      _check("Toolbar.Icon.Rendered", varInk > plainInk * 1.5, $"variable (fill, 700) ink {varInk:0} vs plain {plainInk:0}");

      await root.Navigation.PushAsync(new ContentPage { Title = "Pushed", Content = new Label { Text = "Pushed" } });
      await Task.Delay(1500);
      toolbar = VisibleToolbar();
      title = toolbar is null ? null : All(toolbar).OfType<TextView>().FirstOrDefault(t => t.Text == "Pushed");
      _check("Navigation.Title.AfterPush", Weight(title) == 900, $"'{title?.Text}' weight {Weight(title)}");
   }

   private partial Task TabChecks()
   {
      var layout = All(Decor).OfType<Google.Android.Material.Tabs.TabLayout>().FirstOrDefault();
      TextView? Tab(string text) => layout is null ? null : All(layout).OfType<TextView>().FirstOrDefault(t => t.Text == text);
      var first = Tab("First");
      var second = Tab("Second");
      var third = Tab("Third");
      _check("Tabs.FromTabbedPage.FontWeight", Weight(first) == 800 && Weight(third) == 800, $"{Weight(first)} / {Weight(third)}");
      _check("Tabs.PageOverride", Weight(second) == 400 && !ReferenceEquals(second?.Typeface, first?.Typeface), $"weight {Weight(second)}");
      var firstInk = Ink(layout?.GetTabAt(0)?.Icon);
      var thirdInk = Ink(layout?.GetTabAt(2)?.Icon);
      _check("Tabs.Icon.Rendered", firstInk > thirdInk * 1.5, $"variable ink {firstInk:0} vs plain {thirdInk:0}");
      return Task.CompletedTask;
   }

   private partial async Task ShellChecks(SearchHandler search)
   {
      var input = All(Decor).OfType<AutoCompleteTextView>().FirstOrDefault(t => t.Hint == search.Placeholder);
      _check("SearchHandler.FontWeight", Weight(input) == 900, $"weight {Weight(input)}");

      var toolbar = VisibleToolbar();
      var filled = Ink(toolbar?.NavigationIcon);
      var flyoutIcon = (FontImageSource)((Shell)_window.Page!).FlyoutIcon;
      VariableFont.SetFill(flyoutIcon, false);
      VariableFont.SetWeight(flyoutIcon, 100);
      await Task.Delay(800);
      var thin = Ink(VisibleToolbar()?.NavigationIcon);
      _check("Shell.FlyoutIcon.Variable", filled > thin * 2, $"fill+700 ink {filled:0} -> fill 0 + 100 ink {thin:0} ({toolbar?.NavigationIcon?.GetType().Name})");

      // The replaced icon keeps the button working: tapping it still opens the flyout.
      var shell = (Shell)_window.Page!;
      var navButton = VisibleToolbar() is { } tb ? All(tb).OfType<Android.Widget.ImageButton>().FirstOrDefault(b => ReferenceEquals(b.Drawable, tb.NavigationIcon)) : null;
      navButton?.PerformClick();
      await Task.Delay(1200);
      _check("Shell.FlyoutIcon.OpensFlyout", shell.FlyoutIsPresented, $"button {(navButton is null ? "not found" : "tapped")}, FlyoutIsPresented {shell.FlyoutIsPresented}");
      shell.FlyoutIsPresented = false;
      await Task.Delay(600);

      // MAUI also shows the FlyoutIcon on a pushed page (in place of the back arrow): it keeps its axes there.
      await shell.Navigation.PushAsync(new ContentPage { Title = "Plain push", Content = new Label { Text = "Plain push" } });
      await Task.Delay(1500);
      VariableFont.SetFill(flyoutIcon, true);
      VariableFont.SetWeight(flyoutIcon, 700);
      await Task.Delay(1000);
      var pushed = Ink(VisibleToolbar()?.NavigationIcon);
      _check("Shell.FlyoutIcon.PushedPage", pushed > thin * 2, $"pushed page fill+700 ink {pushed:0} (fill 0 + 100 was {thin:0})");
      await shell.Navigation.PopAsync();
      await Task.Delay(600);
   }

   private partial async Task BackButtonChecks(Shell shell)
   {
      // TextOverride in Fraunces 900.
      await shell.Navigation.PushAsync(ChromeFixtures.BackTextPage(out var textBehavior));
      await Task.Delay(1500);
      DumpTree("back-text");
      static Android.Graphics.Typeface? TypefaceOf(Android.Graphics.Drawables.Drawable? drawable) =>
         drawable?.GetType().GetProperty("Typeface")?.GetValue(drawable) as Android.Graphics.Typeface;
      var toolbar = VisibleToolbar();
      var text = toolbar?.NavigationIcon;
      _check("BackButton.Text.Font", text?.GetType().Name == "VariableTextDrawable" && TypefaceOf(text)?.Weight == 900,
         $"navigation icon {text?.GetType().Name}, weight {TypefaceOf(text)?.Weight}");

      VariableFont.SetWeight(textBehavior, 300);
      await Task.Delay(1000);
      toolbar = VisibleToolbar();
      _check("BackButton.Text.RuntimeChange", TypefaceOf(toolbar?.NavigationIcon)?.Weight == 300,
         $"weight {TypefaceOf(toolbar?.NavigationIcon)?.Weight}");

      var button = toolbar is null ? null : All(toolbar).OfType<Android.Widget.ImageButton>().FirstOrDefault(b => ReferenceEquals(b.Drawable, toolbar.NavigationIcon));
      button?.PerformClick();
      await Task.Delay(1200);
      _check("BackButton.Text.GoesBack", shell.Navigation.NavigationStack.Count == 1,
         $"button {(button is null ? "not found" : "tapped")}, stack {shell.Navigation.NavigationStack.Count}");
      if (shell.Navigation.NavigationStack.Count > 1) await shell.Navigation.PopToRootAsync();

      // IconOverride: a variable glyph, re-rendered when its axes change.
      await shell.Navigation.PushAsync(ChromeFixtures.BackIconPage(out var behavior));
      await Task.Delay(1500);
      var filled = Ink(VisibleToolbar()?.NavigationIcon);
      var icon = (FontImageSource)behavior.IconOverride;
      VariableFont.SetFill(icon, false);
      VariableFont.SetWeight(icon, 100);
      await Task.Delay(1000);
      var thin = Ink(VisibleToolbar()?.NavigationIcon);
      _check("BackButton.Icon.Variable", filled > thin * 2, $"fill+700 ink {filled:0} -> fill 0 + 100 ink {thin:0}");
      await shell.Navigation.PopToRootAsync();
      await Task.Delay(600);
   }

   private partial Task SwipeChecks(SwipeItem styled, SwipeItem plain)
   {
      var styledView = styled.Handler?.PlatformView as TextView;
      var plainView = plain.Handler?.PlatformView as TextView;
      _check("Swipe.Text.FontWeight", Weight(styledView) == 900, $"'{styledView?.Text}' weight {Weight(styledView)}");
      _check("Swipe.Text.PlainUntouched", plainView is not null && Weight(plainView) != 900, $"weight {Weight(plainView)}");

      static Android.Graphics.Drawables.Drawable? Top(TextView? view) =>
         view?.GetCompoundDrawables() is { Length: > 1 } drawables ? drawables[1] : null;
      var styledInk = Ink(Top(styledView));
      var plainInk = Ink(Top(plainView));
      _check("Swipe.Icon.Rendered", styledInk > plainInk * 1.5, $"variable (fill, 700) ink {styledInk:0} vs plain {plainInk:0}");
      return Task.CompletedTask;
   }

   private partial async Task LabelChecks()
   {
      _window.Page = ChromeFixtures.Labels(out var auto, out var opsz72, out var opsz9, out var animated, out var html);
      await Task.Delay(2000);

      float Width(Label label)
      {
         var view = (TextView)label.Handler!.PlatformView!;
         return view.Paint!.MeasureText(view.Text);
      }
      var autoWidth = Width(auto);
      var w72 = Width(opsz72);
      var w9 = Width(opsz9);
      _check("AutoOpticalSize.MatchesFontSize", Math.Abs(autoWidth - w72) < 0.5f && Math.Abs(w72 - w9) > 2f,
         $"auto {autoWidth:0.0}px, opsz 72 {w72:0.0}px, opsz 9 {w9:0.0}px");

      var view = (TextView)animated.Handler!.PlatformView!;
      var task = animated.AnimateVariableFontAsync(VariableFont.WeightProperty, 100, 900, 800);
      await Task.Delay(400);
      var middle = Weight(view);
      var cancelled = await task;
      await Task.Delay(100);
      _check("Animation.Weight", !cancelled && middle > 100 && middle < 900 && Weight(view) == 900,
         $"mid-animation {middle}, end {Weight(view)}, cancelled {cancelled}");

      var htmlView = (TextView)html.Handler!.PlatformView!;
      _check("Html.Label.FontWeight", Weight(htmlView) == 300, $"weight {Weight(htmlView)}, text '{htmlView.Text}'");
   }

}
#endif
