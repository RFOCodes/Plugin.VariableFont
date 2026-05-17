#if IOS || MACCATALYST
using System.Diagnostics;
using System.Text.RegularExpressions;

namespace Plugin.VariableFont;

public static class CTFont
{
   public static UIKit.UIFont? GetUIFont(string fontFamily, nfloat size)
   {
      if (string.IsNullOrEmpty(fontFamily)) return null;

      var uiFont = UIKit.UIFont.FromName(fontFamily, size);
      if (uiFont != null) return uiFont;

      var withSpaces = Regex.Replace(fontFamily, "([a-z])([A-Z])", "$1 $2");
      uiFont = UIKit.UIFont.FromName(withSpaces, size);
      if (uiFont != null) return uiFont;

      uiFont = UIKit.UIFont.FromName($"{fontFamily}-Regular", size);
      if (uiFont != null) return uiFont;

      var normalized = Regex.Replace(fontFamily, @"[-\s]", "").ToLowerInvariant();

      foreach (var family in UIKit.UIFont.FamilyNames)
      {
         var familyNormalized = Regex.Replace(family, @"[-\s]", "").ToLowerInvariant();

         if (familyNormalized.Contains(normalized) || normalized.Contains(familyNormalized))
         {
            var faces = UIKit.UIFont.FontNamesForFamilyName(family);

            // Extract style suffix from alias (e.g. "FrauncesItalic" - "fraunces" = "italic")
            var styleSuffix = normalized.Replace(familyNormalized, "").Trim();

            string? postScriptName = null;
            if (!string.IsNullOrEmpty(styleSuffix))
               postScriptName = faces.FirstOrDefault(n =>
                  Regex.Replace(n, @"[-\s]", "").Contains(styleSuffix, StringComparison.OrdinalIgnoreCase));

            postScriptName ??= faces.FirstOrDefault(n => n.EndsWith("-Regular", StringComparison.OrdinalIgnoreCase))
                            ?? faces.FirstOrDefault();

            if (postScriptName != null)
            {
               uiFont = UIKit.UIFont.FromName(postScriptName, size);
               if (uiFont != null) return uiFont;
            }
         }
      }

      Debug.WriteLine($"[VariableFont] Could not load UIFont for '{fontFamily}'");
      return null;
   }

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