#if ANDROID
using Microsoft.Maui.Handlers;

namespace Plugin.VariableFont;

[System.Runtime.Versioning.SupportedOSPlatform("android26.0")]
public static partial class CustomEntryHandler
{
   private static readonly Action<IEntryHandler, Entry> _apply =
      HandlerMapper.Register<IEntry, IEntryHandler, Entry>(
         Microsoft.Maui.Handlers.EntryHandler.Mapper,
         "VariableEntrySettings",
         h => h.PlatformView as Android.Widget.TextView);

   public static void Settings() { }
   public static void Apply(IEntryHandler handler, Entry view) => _apply(handler, view);
}
#endif