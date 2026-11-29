#if IOS || MACCATALYST
using System.Collections.Concurrent;

namespace Plugin.VariableFont.Helpers;

public static class FontFamilyValidator
{
   // Result per family: validation needs a CoreText lookup and runs on every font/text mapping,
   // so it is computed (and its warning written) only once per family.
   private static readonly ConcurrentDictionary<string, bool> _results = new();

   public static bool Validate(string? fontFamily)
   {
      if (string.IsNullOrWhiteSpace(fontFamily))
      {
         System.Diagnostics.Debug.WriteLine($"[VariableFont] WARNING: FontFamily property invalid!");
         return false;
      }

      return _results.GetOrAdd(fontFamily, static family =>
      {
         var ctFont = CTFont.GetCTFont(family, 16);
         if (ctFont == null)
         {
            System.Diagnostics.Debug.WriteLine($"[VariableFont] WARNING: '{family}' could not be loaded.");
            return false;
         }

         // CoreText returns null (not an empty array) for fonts without an fvar table.
         var axes = ctFont.GetVariationAxes();
         if (axes is null || axes.Length == 0)
         {
            System.Diagnostics.Debug.WriteLine($"[VariableFont] WARNING: '{family}' is not a variable font. VariableFont properties will be ignored.");
            return false;
         }

         return true;
      });
   }
}
#endif
