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

   // Explicit static constructor: without it the class is beforefieldinit and the runtime may defer the
   // field initializer until the field is read (CoreCLR on .NET 11 Android does), so Settings() would
   // return without registering the mapping.
   static CustomEntryHandler() { }

   public static void Settings() { }
   public static void Apply(IEntryHandler handler, Entry view) => _apply(handler, view);
}
#endif