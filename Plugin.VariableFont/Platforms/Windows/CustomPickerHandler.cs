#if WINDOWS
using Microsoft.Maui.Handlers;
using Microsoft.UI.Xaml;

namespace Plugin.VariableFont;

public static partial class CustomPickerHandler
{
   public static void Settings()
   {
      Microsoft.Maui.Handlers.PickerHandler.Mapper.AppendToMapping("Font", (handler, view) =>
      {
         if (view is not Picker picker) return;
         Apply(handler, picker);
      });
   }

   public static void Apply(IPickerHandler handler, Picker view)
   {
      if (!VariableFont.HasAnyProperty(view)) return;
      if (handler.PlatformView is FrameworkElement fe)
         WindowsFontApplier<Picker>.Apply(view, fe, handler.MauiContext);
   }
}
#endif
