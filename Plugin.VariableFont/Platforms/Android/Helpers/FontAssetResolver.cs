#if ANDROID
namespace Plugin.VariableFont.Helpers;

internal static class FontAssetResolver
{
   internal static string? GetAssetName(string? fontFamily)
   {
      if (string.IsNullOrEmpty(fontFamily)) return null;
      var registrar = IPlatformApplication.Current?.Services.GetService<IFontRegistrar>();
      return registrar?.GetFont(fontFamily);
   }
}
#endif