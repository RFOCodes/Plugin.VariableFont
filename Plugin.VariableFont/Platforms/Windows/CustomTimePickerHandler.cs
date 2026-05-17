#if WINDOWS
using Microsoft.Maui.Handlers;
using Microsoft.UI.Xaml;

namespace Plugin.VariableFont;

public static partial class CustomTimePickerHandler
{
   public static void Settings()
   {
      Microsoft.Maui.Handlers.TimePickerHandler.Mapper.AppendToMapping("Font", (handler, view) =>
      {
         if (view is not TimePicker tp) return;
         Apply(handler, tp);
      });
   }

   public static void Apply(ITimePickerHandler handler, TimePicker view)
   {
      if (!VariableFont.HasAnyProperty(view)) return;
      if (handler.PlatformView is FrameworkElement fe)
         WindowsFontApplier<TimePicker>.Apply(view, fe, handler.MauiContext);
   }
}
#endif
