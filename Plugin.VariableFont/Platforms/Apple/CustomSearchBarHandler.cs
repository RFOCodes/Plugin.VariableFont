#if IOS || MACCATALYST
using Microsoft.Maui.Handlers;

namespace Plugin.VariableFont;

public static partial class CustomSearchBarHandler
{
   private static readonly Action<ISearchBarHandler, SearchBar> _apply =
      HandlerMapper.Register<ISearchBar, ISearchBarHandler, SearchBar>(
         Microsoft.Maui.Handlers.SearchBarHandler.Mapper,
         "VariableSearchBarSettings",
         h => h.PlatformView?.SearchTextField?.Font,
         (h, f) => { if (h.PlatformView?.SearchTextField is { } tf) tf.Font = f; });
   
   public static void Settings() { }

   public static void Apply(ISearchBarHandler handler, SearchBar view) => _apply(handler, view);
}
#endif