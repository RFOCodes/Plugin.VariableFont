#if IOS || MACCATALYST
using Microsoft.Maui.Handlers;
using Microsoft.Maui.Platform;
using UIKit;

namespace Plugin.VariableFont;

public static partial class CustomPickerHandler
{
   private static readonly Action<IPickerHandler, Picker> _apply =
      HandlerMapper.Register<IPicker, IPickerHandler, Picker>(
         Microsoft.Maui.Handlers.PickerHandler.Mapper,
         "VariablePickerSettings",
         h => h.PlatformView.Font,
         (h, f) =>
         {
            h.PlatformView.Font = f;
            UseVariableWheel(h);
         });

   // Explicit static constructor: without it the class is beforefieldinit and the runtime may defer the
   // field initializer until the field is read (CoreCLR on .NET 11 Android does), so Settings() would
   // return without registering the mapping.
   static CustomPickerHandler() { }

   public static void Settings() { }

   public static void Apply(IPickerHandler handler, Picker view) => _apply(handler, view);

   // iOS shows the items in a UIPickerView (the field's InputView) whose rows MAUI's PickerSource draws
   // as plain titles in the system font. A PickerSource subclass that draws each row as a label in the
   // field's variable font keeps MAUI's selection logic (MAUI casts the model back to PickerSource).
   // macCatalyst builds a new picker inside an alert on every open and is left as it is.
   private static void UseVariableWheel(IPickerHandler handler)
   {
#if IOS
      if (handler is not PickerHandler pickerHandler) return;
      if (handler.PlatformView.InputView is not UIPickerView wheel) return;

      if (wheel.Model is VariablePickerSource) wheel.ReloadAllComponents();
      else
      {
         var selected = (wheel.Model as PickerSource)?.SelectedIndex ?? 0;
         wheel.Model = new VariablePickerSource(pickerHandler);
         if (selected > 0) wheel.Select(selected, 0, false);
      }
#endif
   }

   internal sealed class VariablePickerSource : PickerSource
   {
      public VariablePickerSource(PickerHandler handler) : base(handler) { }

      private UIFont? Font => Handler?.PlatformView?.Font;

      public override UIView GetView(UIPickerView pickerView, nint row, nint component, UIView? view)
      {
         var label = view as UILabel ?? new UILabel
         {
            TextAlignment = UITextAlignment.Center,
            AdjustsFontSizeToFitWidth = true,
            MinimumScaleFactor = 0.5f,
         };
         label.Text = GetTitle(pickerView, row, component);
         if (Font is { } font) label.Font = font;
         return label;
      }

      // Large variable fonts would be clipped by the default 32pt row.
      public override nfloat GetRowHeight(UIPickerView pickerView, nint component) =>
         (nfloat)Math.Max(32, (Font?.LineHeight ?? 0) + 8);
   }
}
#endif
