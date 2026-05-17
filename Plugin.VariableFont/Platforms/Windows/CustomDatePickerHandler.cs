#if WINDOWS
using Microsoft.Maui.Handlers;
using Microsoft.UI.Xaml;

namespace Plugin.VariableFont;

public static partial class CustomDatePickerHandler
{
   public static void Settings()
   {
      Microsoft.Maui.Handlers.DatePickerHandler.Mapper.AppendToMapping("Font", (handler, view) =>
      {
         if (view is not DatePicker dp) return;
         Apply(handler, dp);
      });
   }

   public static void Apply(IDatePickerHandler handler, DatePicker view)
   {
      if (!VariableFont.HasAnyProperty(view)) return;
      if (handler.PlatformView is FrameworkElement fe)
         WindowsFontApplier<DatePicker>.Apply(view, fe, handler.MauiContext);
   }
}
#endif
