#if ANDROID
using Plugin.VariableFont.Helpers;

namespace Plugin.VariableFont;

public static class FontVariationSettingsBuilder
{
   public static string CreateFontVariationSettings(object? weight, object? width, bool? fill, float? size, int? grade)
   {
      var options = new List<string>();
      
      if (weight is not null)
         options.Add($"'wght' {(int)weight}");

      if (width is not null)
      {
         var value = width switch
         {
            FontWidth.UltraCondensed => 50,
            FontWidth.ExtraCondensed => 62.5f,
            FontWidth.Condensed => 75,
            FontWidth.SemiCondensed => 87.5f,
            FontWidth.Normal => 100,
            FontWidth.SemiExpanded => 112.5f,
            FontWidth.Expanded => 125,
            FontWidth.ExtraExpanded => 150,
            FontWidth.UltraExpanded => 200,
            _ => 100
         };
         options.Add($"'wdth' {value}");
      }
         
      if (fill is not null)
         options.Add($"'FILL' {(fill == true ? 1 : 0)}");
         
      if (size is not null)
         options.Add($"'opsz' {size}");
         
      if (grade is not null)
         options.Add($"'GRAD' {grade}");

      return options.Count > 0 ? string.Join(", ", options) : string.Empty;
   }
}
#endif