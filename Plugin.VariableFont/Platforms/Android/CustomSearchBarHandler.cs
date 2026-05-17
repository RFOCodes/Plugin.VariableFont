#if ANDROID
using Microsoft.Maui.Handlers;

namespace Plugin.VariableFont;

[System.Runtime.Versioning.SupportedOSPlatform("android26.0")]
public static partial class CustomSearchBarHandler
{
   public static void Settings()
   {
      Microsoft.Maui.Handlers.SearchBarHandler.Mapper.AppendToMapping("VariableSearchBarSettings", (handler, view) =>
      {
         if (Android.OS.Build.VERSION.SdkInt < Android.OS.BuildVersionCodes.O) return;
         if (view is not SearchBar searchBar) return;
         Apply(handler, searchBar);
      });
   }

   public static void Apply(ISearchBarHandler handler, SearchBar view)
   {
      if (!VariableFont.HasAnyProperty(view)) return;

      var searchView = handler.PlatformView;
      if (searchView?.Context is null) return;

      var editText = GetInnerEditText(searchView);
      if (editText is null) return;

      var typeface = AndroidFontBuilder<SearchBar>.Build(view, searchView.Context);
      if (typeface is null) return;

      editText.Typeface = typeface;

      if (VariableFont.GetFontSize(view) is double size && size > 0)
         editText.SetTextSize(Android.Util.ComplexUnitType.Sp, (float)size);
   }

   private static Android.Widget.TextView? GetInnerEditText(AndroidX.AppCompat.Widget.SearchView searchView)
   {
      var id = searchView.Resources?.GetIdentifier("android:id/search_src_text", null, null) ?? -1;
      return id > 0 ? searchView.FindViewById<Android.Widget.TextView>(id) : null;
   }
}
#endif