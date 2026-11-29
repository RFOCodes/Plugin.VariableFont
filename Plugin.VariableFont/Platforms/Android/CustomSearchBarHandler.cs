#if ANDROID
using Microsoft.Maui.Handlers;

namespace Plugin.VariableFont;

[System.Runtime.Versioning.SupportedOSPlatform("android26.0")]
public static partial class CustomSearchBarHandler
{
   public static void Settings()
   {
      static void Mapped(ISearchBarHandler handler, ISearchBar view)
      {
         if (Android.OS.Build.VERSION.SdkInt < Android.OS.BuildVersionCodes.O) return;
         if (view is not SearchBar searchBar) return;
         Apply(handler, searchBar);
      }

      // "Font" re-applies after MAUI resets the typeface on a runtime font change.
      Microsoft.Maui.Handlers.SearchBarHandler.Mapper.AppendToMapping("VariableSearchBarSettings", Mapped);
      Microsoft.Maui.Handlers.SearchBarHandler.Mapper.AppendToMapping("Font", Mapped);
   }

   public static void Apply(ISearchBarHandler handler, SearchBar view)
   {
      if (!VariableFont.HasAnyProperty(view)) return;

      var searchView = handler.PlatformView;
      if (searchView?.Context is null) return;

      var editText = FindEditText(searchView);
      if (editText is null) return;

      var typeface = AndroidFontBuilder<SearchBar>.Build(view, searchView.Context);
      if (typeface is null) return;

      editText.Typeface = typeface;

      if (VariableFont.GetFontSize(view) is double size && size > 0)
         editText.SetTextSize(Android.Util.ComplexUnitType.Sp, (float)size);
   }

   // MAUI uses AndroidX.AppCompat.Widget.SearchView, whose text field id belongs to the AppCompat
   // package (not "android:id/search_src_text"), so look for the EditText in the view tree instead.
   private static Android.Widget.EditText? FindEditText(Android.Views.View view)
   {
      if (view is Android.Widget.EditText editText) return editText;
      if (view is not Android.Views.ViewGroup group) return null;

      for (int i = 0; i < group.ChildCount; i++)
         if (group.GetChildAt(i) is { } child && FindEditText(child) is { } found)
            return found;

      return null;
   }
}
#endif
