#if WINDOWS
using Microsoft.Maui.Handlers;
using Microsoft.UI.Xaml;

namespace Plugin.VariableFont;

public static partial class CustomRadioButtonHandler
{
   public static void Settings()
   {
      Microsoft.Maui.Handlers.RadioButtonHandler.Mapper.AppendToMapping("Font", (handler, view) =>
      {
         if (view is not RadioButton rb) return;
         Apply(handler, rb);
      });
   }

   public static void Apply(IRadioButtonHandler handler, RadioButton view)
   {
      if (!VariableFont.HasAnyProperty(view)) return;
      if (handler.PlatformView is FrameworkElement fe)
         WindowsFontApplier<RadioButton>.Apply(view, fe, handler.MauiContext);
   }
}
#endif
