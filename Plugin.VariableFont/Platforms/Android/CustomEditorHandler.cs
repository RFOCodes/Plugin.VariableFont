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

   // Explicit static constructor: without it the class is beforefieldinit and the runtime may defer the
   // field initializer until the field is read (CoreCLR on .NET 11 Android does), so Settings() would
   // return without registering the mapping.
   static CustomEditorHandler() { }

   public static void Settings() { }
   public static void Apply(IEditorHandler handler, Editor view) => _apply(handler, view);
}
#endif