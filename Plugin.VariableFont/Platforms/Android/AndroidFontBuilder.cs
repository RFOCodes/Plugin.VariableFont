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
   private static readonly ConcurrentDictionary<string, string> _filePaths = new();
   private static readonly object _extractLock = new();
   private static string? _extractDir;

   // Typeface cache with a hard budget per font + axis set.
   //
   // Measured on API 36: building a Typeface and dropping it is cheap (~32 KB, fully reclaimed by GC),
   // but once a Typeface instance has been *rendered*, the native memory tied to it stays pinned —
   // GC and trim-memory do not release it. The only lever we have is the number of distinct instances
   // ever handed to a view, so this cache never evicts (an evicted entry would be rebuilt as a new,
   // separately pinned instance). Instead, once a font + axis set ("group") holds MaxVariationsPerFont
   // instances, further variations are served by the nearest existing instance (distance normalized by
   // each axis range). Animations keep moving — the error is a few axis units, imperceptible in motion —
   // and memory per group has a fixed ceiling.
   private static readonly object _lock = new();
   private static readonly Dictionary<string, Android.Graphics.Typeface> _exact = new();
   private static readonly Dictionary<string, Group> _groups = new();
   private static int _maxVariationsPerFont = VariableFontOptions.DefaultMaxVariationsPerFont;

   private sealed class Group
   {
      public readonly string[] Tags;
      public readonly float[] Ranges;
      public readonly List<(float[] Values, Android.Graphics.Typeface Typeface)> Entries = new();
      public bool Warned;

      public Group(string[] tags)
      {
         Tags = tags;
         Ranges = Array.ConvertAll(tags, t => Math.Max(AxisInfo.Get(t).Range, 1e-3f));
      }

      public Android.Graphics.Typeface? Nearest(float[] values)
      {
         Android.Graphics.Typeface? best = null;
         var bestDist = float.MaxValue;
         foreach (var (v, tf) in Entries)
         {
            float d = 0;
            for (int i = 0; i < v.Length; i++)
            {
               var n = (v[i] - values[i]) / Ranges[i];
               d += n * n;
            }
            if (d < bestDist) { bestDist = d; best = tf; }
         }
         return best;
      }
   }

   /// <summary>
   /// Maximum number of distinct Typefaces built per font and axis set. Set from
   /// <see cref="VariableFontOptions.MaxVariationsPerFont"/> in <c>UseVariableFont()</c>.
   /// Lowering it does not release existing entries.
   /// </summary>
   internal static int MaxVariationsPerFont
   {
      get { lock (_lock) return _maxVariationsPerFont; }
      set
      {
         if (value < 1) throw new ArgumentOutOfRangeException(nameof(value));
         lock (_lock) _maxVariationsPerFont = value;
      }
   }

   /// <summary>Number of distinct Typefaces built and cached so far.</summary>
   public static int Count
   {
      get { lock (_lock) return _exact.Count; }
   }

   // "'wght' 400, 'FILL' 1" → (["wght","FILL"], [400, 1]); null if the string is not in that format.
   private static (string[] Tags, float[] Values)? ParseVariation(string variation)
   {
      var parts = variation.Split(',');
      var tags = new string[parts.Length];
      var values = new float[parts.Length];
      for (int i = 0; i < parts.Length; i++)
      {
         var p = parts[i].Trim();
         if (p.Length < 7 || p[0] != '\'' || p[5] != '\'') return null;
         tags[i] = p.Substring(1, 4);
         if (!float.TryParse(p.AsSpan(6), System.Globalization.NumberStyles.Float,
                System.Globalization.CultureInfo.InvariantCulture, out values[i]))
            return null;
      }
      return (tags, values);
   }

   private static Android.Graphics.Typeface? TryNearestLocked(Group group, float[] values, string assetName)
   {
      if (group.Entries.Count < _maxVariationsPerFont) return null;
      if (!group.Warned)
      {
         group.Warned = true;
         System.Diagnostics.Debug.WriteLine(
            $"[VariableFont] '{assetName}' reached {_maxVariationsPerFont} variations for axes " +
            $"[{string.Join(", ", group.Tags)}]; further values reuse the nearest existing one. " +
            "Raise VariableFontOptions.MaxVariationsPerFont in UseVariableFont() if you need finer steps.");
      }
      return group.Nearest(values);
   }

   // The extracted copy lives in a folder keyed by the app's install/update time, so a new app version
   // that ships a changed font file never reuses a stale copy from a previous version. Older folders are
   // deleted on first use.
   private static string GetExtractDir(Android.Content.Context context)
   {
      if (_extractDir is not null) return _extractDir;
      lock (_extractLock)
      {
         if (_extractDir is not null) return _extractDir;

         long stamp = 0;
         try
         {
#pragma warning disable CA1422, CS0618 // GetPackageInfo(string, int) is deprecated on API 33+ but still works.
            stamp = context.PackageManager?.GetPackageInfo(context.PackageName!, 0)?.LastUpdateTime ?? 0;
#pragma warning restore CA1422, CS0618
         }
         catch { /* fall back to an unversioned folder */ }

         var root = System.IO.Path.Combine(context.CacheDir!.AbsolutePath, "variablefont");
         var dir = System.IO.Path.Combine(root, stamp.ToString(System.Globalization.CultureInfo.InvariantCulture));
         System.IO.Directory.CreateDirectory(dir);

         try
         {
            foreach (var old in System.IO.Directory.GetDirectories(root))
               if (!string.Equals(old, dir, StringComparison.Ordinal))
                  System.IO.Directory.Delete(old, recursive: true);
         }
         catch { /* best effort */ }

         return _extractDir = dir;
      }
   }

   private static string? ExtractToCache(Android.Content.Res.AssetManager assets, string assetName)
   {
      if (_filePaths.TryGetValue(assetName, out var cached)) return cached;

      lock (_extractLock)
      {
         if (_filePaths.TryGetValue(assetName, out cached)) return cached;
         try
         {
            var dir = GetExtractDir(Android.App.Application.Context);
            var path = System.IO.Path.Combine(dir, System.IO.Path.GetFileName(assetName));
            if (!System.IO.File.Exists(path))
            {
               // Write to a temp file and move it into place, so an interrupted copy never leaves a
               // truncated font behind.
               var temp = path + ".tmp";
               using (var input = assets.Open(assetName))
               using (var output = System.IO.File.Create(temp))
                  input.CopyTo(output);
               System.IO.File.Move(temp, path, overwrite: true);
            }
            _filePaths[assetName] = path;
            return path;
         }
         catch
         {
            return null; // not cached: a later call retries
         }
      }
   }

   public static Android.Graphics.Typeface? Get(Android.Content.Res.AssetManager assets, string? assetName, string? variation)
   {
      if (string.IsNullOrEmpty(assetName)) return null;

      var cacheKey = string.IsNullOrEmpty(variation) ? assetName : $"{assetName}|{variation}";

      lock (_lock)
      {
         if (_exact.TryGetValue(cacheKey, out var hit)) return hit;
      }

      // Variation strings come from BuildVariationStringHelper; an unparsable one is cached exactly
      // (it cannot be compared to others), which is fine because it is not produced by animations.
      var parsed = string.IsNullOrEmpty(variation) ? null : ParseVariation(variation);
      var groupKey = parsed is { } g ? $"{assetName}|{string.Join(",", g.Tags)}" : null;

      if (parsed is { } pv && groupKey is not null)
      {
         lock (_lock)
         {
            if (_groups.TryGetValue(groupKey, out var group) && TryNearestLocked(group, pv.Values, assetName) is { } near)
               return near;
         }
      }

      // Build outside the lock so a slow build does not block other lookups.
      var typeface = BuildFromFile(assets, assetName, variation);
      if (typeface is null) return null; // don't cache failures — allow retry

      lock (_lock)
      {
         if (_exact.TryGetValue(cacheKey, out var existing)) return existing;

         if (parsed is { } p && groupKey is not null)
         {
            if (!_groups.TryGetValue(groupKey, out var group))
               _groups[groupKey] = group = new Group(p.Tags);

            // Another thread may have filled the group meanwhile; the instance we just built was never
            // rendered, so dropping it is free.
            if (TryNearestLocked(group, p.Values, assetName) is { } near)
               return near;

            group.Entries.Add((p.Values, typeface));
         }

         _exact[cacheKey] = typeface;
      }

      return typeface;
   }

   // Builds without touching the Typeface cache (the extracted font file is still reused).
   [Obsolete("Get() has a bounded per-font budget and is safe for animated axes. Use TypefaceCache.Get instead.")]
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
