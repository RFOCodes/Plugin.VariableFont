#if IOS || MACCATALYST
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Text.RegularExpressions;

namespace Plugin.VariableFont;

public static class CTFont
{
   // alias → PostScript name. Resolution can walk every installed family, and it runs on every
   // font application (including animation frames), so successful lookups are remembered.
   private static readonly ConcurrentDictionary<string, string> _postScriptNames = new();

   public static UIKit.UIFont? GetUIFont(string fontFamily, nfloat size)
   {
      if (string.IsNullOrEmpty(fontFamily)) return null;

      if (_postScriptNames.TryGetValue(fontFamily, out var known) && UIKit.UIFont.FromName(known, size) is { } cached)
         return cached;

      var uiFont = Resolve(fontFamily, size);
      if (uiFont is null)
      {
         Debug.WriteLine($"[VariableFont] Could not load UIFont for '{fontFamily}'");
         return null;
      }

      _postScriptNames[fontFamily] = uiFont.Name;
      return uiFont;
   }

   private static UIKit.UIFont? Resolve(string fontFamily, nfloat size)
   {
      var uiFont = UIKit.UIFont.FromName(fontFamily, size);
      if (uiFont != null) return uiFont;

      // Aliases registered with ConfigureFonts (e.g. "GoogleSansFlex" for GoogleSansFlex.ttf):
      // MAUI's own font manager knows the file behind each alias.
      uiFont = FromMauiFontManager(fontFamily, size);
      if (uiFont != null) return uiFont;

      var withSpaces = Regex.Replace(fontFamily, "([a-z])([A-Z])", "$1 $2");
      uiFont = UIKit.UIFont.FromName(withSpaces, size);
      if (uiFont != null) return uiFont;

      uiFont = UIKit.UIFont.FromName($"{fontFamily}-Regular", size);
      if (uiFont != null) return uiFont;

      return FromInstalledFamilies(fontFamily, size);
   }

   private static UIKit.UIFont? FromMauiFontManager(string fontFamily, nfloat size)
   {
      try
      {
         var fontManager = IPlatformApplication.Current?.Services?.GetService<IFontManager>();
         if (fontManager is null) return null;

         var font = fontManager.GetFont(Microsoft.Maui.Font.OfSize(fontFamily, size));
         // Unknown names fall back to the default (system) font: that is not a match.
         return font.Name == fontManager.DefaultFont.Name ? null : font;
      }
      catch
      {
         return null;
      }
   }

   // Fuzzy match against installed families, best candidate first: an exact family match, then an
   // alias made of family + style (e.g. "FrauncesItalic" → "Fraunces"), then a family that extends the
   // alias (e.g. "MaterialSymbols" → "Material Symbols Rounded"). Among equals the closest name wins,
   // so a short alias does not land on an unrelated family that merely contains it.
   private static UIKit.UIFont? FromInstalledFamilies(string fontFamily, nfloat size)
   {
      var normalized = Normalize(fontFamily);

      var best = UIKit.UIFont.FamilyNames
         .Select(family => (Family: family, Normalized: Normalize(family)))
         .Select(f => (f.Family, f.Normalized, Rank:
            f.Normalized == normalized ? 0
            : normalized.StartsWith(f.Normalized, StringComparison.Ordinal) ? 1
            : f.Normalized.StartsWith(normalized, StringComparison.Ordinal) ? 2
            : -1))
         .Where(f => f.Rank >= 0)
         .OrderBy(f => f.Rank)
         .ThenBy(f => Math.Abs(f.Normalized.Length - normalized.Length));

      foreach (var (family, familyNormalized, rank) in best)
      {
         var faces = UIKit.UIFont.FontNamesForFamilyName(family);
         var styleSuffix = rank == 1 ? normalized[familyNormalized.Length..] : string.Empty;

         string? postScriptName = null;
         if (!string.IsNullOrEmpty(styleSuffix))
            postScriptName = faces.FirstOrDefault(n => Normalize(n).Contains(styleSuffix, StringComparison.Ordinal));

         postScriptName ??= faces.FirstOrDefault(n => n.EndsWith("-Regular", StringComparison.OrdinalIgnoreCase))
                         ?? faces.FirstOrDefault();

         if (postScriptName != null && UIKit.UIFont.FromName(postScriptName, size) is { } uiFont)
            return uiFont;
      }

      return null;
   }

   private static string Normalize(string name) => Regex.Replace(name, @"[-_\s]", "").ToLowerInvariant();

   public static CoreText.CTFont? GetCTFont(string fontFamily, nfloat size)
   {
      var uiFont = GetUIFont(fontFamily, size);
      if (uiFont is null)
      {
         Debug.WriteLine($"[VariableFont] Could not load CTFont for '{fontFamily}'");
         return null;
      }
      return new CoreText.CTFont(uiFont.Name, size);
   }
}
#endif
