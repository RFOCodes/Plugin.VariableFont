#if IOS || MACCATALYST
namespace Plugin.VariableFont.Helpers;

public static class FontFamilyValidator
{
   public static bool Validate(string? fontFamily)
   {
      if (string.IsNullOrEmpty(fontFamily) || string.IsNullOrWhiteSpace(fontFamily))
      {
         System.Diagnostics.Debug.WriteLine($"[VariableFont] WARNING: FontFamily property invalid!");
         return false;
      }
      
      var ctFont = CTFont.GetCTFont(fontFamily, 16);
      if (ctFont == null)
      {
         System.Diagnostics.Debug.WriteLine($"[VariableFont] WARNING: '{fontFamily}' could not be loaded.");
         return false;
      }
         
      var axes = ctFont.GetVariationAxes();
      if (axes?.Length == 0)
      {
         System.Diagnostics.Debug.WriteLine($"[VariableFont] WARNING: '{fontFamily}' is not a variable font. VariableFont properties will be ignored.");
         return false;
      }

      return true;
   }
}
#endif