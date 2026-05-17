#if WINDOWS
using Microsoft.Maui.Handlers;
using Microsoft.UI.Xaml;

namespace Plugin.VariableFont;

public static partial class CustomButtonHandler
{
   public static void Settings()
   {
      Microsoft.Maui.Handlers.ButtonHandler.Mapper.AppendToMapping("Font", (handler, view) =>
      {
         if (view is not Button button) return;
         Apply(handler, button);
      });
   }

   public static void Apply(IButtonHandler handler, Button view)
   {
      if (!VariableFont.HasAnyProperty(view)) return;
      if (handler.PlatformView is FrameworkElement fe)
         WindowsFontApplier<Button>.Apply(view, fe, handler.MauiContext);
   }
}
#endif
