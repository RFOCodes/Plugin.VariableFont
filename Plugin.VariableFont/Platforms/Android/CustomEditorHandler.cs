#if ANDROID
using Microsoft.Maui.Handlers;

namespace Plugin.VariableFont;

[System.Runtime.Versioning.SupportedOSPlatform("android26.0")]
public static partial class CustomEditorHandler
{
   private static readonly Action<IEditorHandler, Editor> _apply =
      HandlerMapper.Register<IEditor, IEditorHandler, Editor>(
         Microsoft.Maui.Handlers.EditorHandler.Mapper,
         "VariableEditorSettings",
         h => h.PlatformView as Android.Widget.TextView);

   public static void Settings() { }
   public static void Apply(IEditorHandler handler, Editor view) => _apply(handler, view);
}
#endif