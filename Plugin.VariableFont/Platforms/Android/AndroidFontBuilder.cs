#if ANDROID
using System.Collections.Concurrent;
using Plugin.VariableFont.Helpers;

namespace Plugin.VariableFont;

[System.Runtime.Versioning.SupportedOSPlatform("android26.0")]
public static class TypefaceCache
{
   // Typeface.Builder(AssetManager, String) allocates a non-movable 4MB byte array on the Java heap
   // via VMRuntime.newNonMovableArray — this causes OOM when many unique variation strings are
   // built concurrently (e.g. animating a font axis at 60 fps).
   //
   // Fix: extract each font asset to the app cache directory once, then use Typeface.Builder(File)
   // which reads via memory-mapped I/O and keeps the data off the Java heap entirely.

   private static readonly ConcurrentDictionary<string, Lazy<string?>> _filePaths = new();
   private static readonly ConcurrentDictionary<string, Lazy<Android.Graphics.Typeface?>> _typefaces = new();

   private static string? ExtractToCache(Android.Content.Res.AssetManager assets, string assetName)
   {
      var lazy = _filePaths.GetOrAdd(assetName, _ => new Lazy<string?>(() =>
      {
         try
         {
            var context = Android.App.Application.Context;
            var fileName = $"vf_{System.IO.Path.GetFileName(assetName)}";
            var path = System.IO.Path.Combine(context.CacheDir!.AbsolutePath, fileName);
            if (!System.IO.File.Exists(path))
            {
               using var input = assets.Open(assetName);
               using var output = System.IO.File.OpenWrite(path);
               input.CopyTo(output);
            }
            return path;
         }
         catch { return null; }
      }));
      return lazy.Value;
   }

   public static Android.Graphics.Typeface? Get(Android.Content.Res.AssetManager assets, string assetName, string? variation)
   {
      var cacheKey = string.IsNullOrEmpty(variation) ? assetName : $"{assetName}|{variation}";

      var lazy = _typefaces.GetOrAdd(cacheKey, _ => new Lazy<Android.Graphics.Typeface?>(() =>
         BuildFromFile(assets, assetName, variation)));

      return lazy.Value;
   }

   // For animated axes: skip the per-value Typeface cache to avoid unbounded growth,
   // but still use the cached file so no Java heap allocation occurs.
   public static Android.Graphics.Typeface? BuildUncached(Android.Content.Res.AssetManager assets, string assetName, string? variation)
      => BuildFromFile(assets, assetName, variation);

   private static Android.Graphics.Typeface? BuildFromFile(Android.Content.Res.AssetManager assets, string assetName, string? variation)
   {
      var path = ExtractToCache(assets, assetName);
      if (path is null) return null;

      FontAxisValidator.ValidateAndWarn(path, assetName, variation);

      var builder = new Android.Graphics.Typeface.Builder(new Java.IO.File(path));
      if (!string.IsNullOrEmpty(variation))
         builder.SetFontVariationSettings(variation);
      return builder.Build();
   }
}

[System.Runtime.Versioning.SupportedOSPlatform("android26.0")]
public static class AndroidFontBuilder<T> where T : BindableObject
{
   public static Android.Graphics.Typeface? Build(T view, Android.Content.Context context, string? fallbackFontFamily = null)
   {
      var fontFamily = FontHelper.FontFamily(view) ?? fallbackFontFamily;
      if (string.IsNullOrEmpty(fontFamily)) return null;

      var assetName = FontAssetResolver.GetAssetName(fontFamily);
      if (assetName is null) return null;

      if (context.Assets is null) return null;

      var variation = BuildVariationStringHelper<T>.Build(view, fontFamily);

      return TypefaceCache.Get(context.Assets, assetName, variation);
   }
}
#endif