#if WINDOWS
using Microsoft.Maui.Handlers;

namespace Plugin.VariableFont;

public static partial class CustomEditorHandler
{
   private static readonly Action<IEditorHandler, Editor> _apply =
      HandlerMapper.Register<IEditor, IEditorHandler, Editor>(
         Microsoft.Maui.Handlers.EditorHandler.Mapper,
         "Font");

   public static void Settings() { }
   public static void Apply(IEditorHandler handler, Editor view) => _apply(handler, view);
}
#endif
