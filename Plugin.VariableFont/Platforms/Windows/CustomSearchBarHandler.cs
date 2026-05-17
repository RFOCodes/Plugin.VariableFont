#if WINDOWS
using Microsoft.Maui.Handlers;
using Microsoft.UI.Xaml;

namespace Plugin.VariableFont;

public static partial class CustomSearchBarHandler
{
   public static void Settings()
   {
      Microsoft.Maui.Handlers.SearchBarHandler.Mapper.AppendToMapping("Font", (handler, view) =>
      {
         if (view is not SearchBar searchBar) return;
         Apply(handler, searchBar);
      });
   }

   public static void Apply(ISearchBarHandler handler, SearchBar view)
   {
      if (!VariableFont.HasAnyProperty(view)) return;

      // MAUI's platform view is an AutoSuggestBox (a Control); its templated
      // inner TextBox inherits the font properties set on the control.
      if (handler.PlatformView is FrameworkElement fe)
         WindowsFontApplier<SearchBar>.Apply(view, fe, handler.MauiContext);
   }
}
#endif
