#if WINDOWS
using Microsoft.Maui.Handlers;
using Microsoft.UI.Xaml;

namespace Plugin.VariableFont;

public static partial class CustomEditorHandler
{
   public static void Settings()
   {
      Microsoft.Maui.Handlers.EditorHandler.Mapper.AppendToMapping("Font", (handler, view) =>
      {
         if (view is not Editor editor) return;
         Apply(handler, editor);
      });
   }

   public static void Apply(IEditorHandler handler, Editor view)
   {
      if (!VariableFont.HasAnyProperty(view)) return;
      if (handler.PlatformView is FrameworkElement fe)
         WindowsFontApplier<Editor>.Apply(view, fe, handler.MauiContext);
   }
}
#endif
