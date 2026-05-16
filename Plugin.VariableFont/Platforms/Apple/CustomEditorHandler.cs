#if IOS || MACCATALYST
using Microsoft.Maui.Handlers;

namespace Plugin.VariableFont;

public static partial class CustomEditorHandler
{
   private static readonly Action<IEditorHandler, Editor> _apply =
      HandlerMapper.Register<IEditor, IEditorHandler, Editor>(
         Microsoft.Maui.Handlers.EditorHandler.Mapper,
         "VariableEditorSettings",
         h => h.PlatformView.Font,
         (h, f) => h.PlatformView.Font = f);
   
   public static void Settings() { }

   public static void Apply(IEditorHandler handler, Editor view) => _apply(handler, view);
   
   /*
   public static void Settings()
   {
      Microsoft.Maui.Handlers.EditorHandler.Mapper.AppendToMapping("VariableEditorSettings", (handler, view) =>
      {
         if (view is not Editor editor)
            return;

         if (!Helpers.FontFamilyValidator.Validate(editor.FontFamily))
            return;

         Apply(handler, editor);
      });
   }

   public static void Apply(IEditorHandler handler, Editor editor)
   {
      var fontName = handler.PlatformView.Font?.Name ?? "-apple-system";
      handler.PlatformView.Font = CustomUIFontBuilder<Editor>.Build(editor, fontName);
   }
   */
}
#endif