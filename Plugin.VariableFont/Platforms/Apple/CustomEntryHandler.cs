#if IOS || MACCATALYST
using Microsoft.Maui.Handlers;

namespace Plugin.VariableFont;

public static partial class CustomEntryHandler
{
   private static readonly Action<IEntryHandler, Entry> _apply =
      HandlerMapper.Register<IEntry, IEntryHandler, Entry>(
         Microsoft.Maui.Handlers.EntryHandler.Mapper,
         "VariableEntrySettings",
         h => h.PlatformView.Font,
         (h, f) => h.PlatformView.Font = f);
   
   public static void Settings() { }

   public static void Apply(IEntryHandler handler, Entry view) => _apply(handler, view);
}
#endif