using System.Globalization;
using Plugin.VariableFont.Converters;

namespace Plugin.VariableFont.Helpers;

public static class VariationAxisStringBuilder
{
   public static string Build(IEnumerable<KeyValuePair<string, object?>> axes)
   {
      var parts = new List<string>();

      foreach (var (tag, value) in axes)
      {
         if (string.IsNullOrWhiteSpace(tag))
            continue;

         switch (value)
         {
            case null:
               continue;
            case bool boolean:
               parts.Add($"'{tag}' {(boolean ? 1 : 0)}");
               break;
            case float number:
               parts.Add($"'{tag}' {number.ToString("G", CultureInfo.InvariantCulture)}");
               break;
            case int integer:
               parts.Add($"'{tag}' {integer.ToString(CultureInfo.InvariantCulture)}");
               break;
            case double real:
               parts.Add($"'{tag}' {real.ToString("G", CultureInfo.InvariantCulture)}");
               break;
         }
      }

      return string.Join(", ", parts);
   }

   public static float? ResolveWeight(object? raw) => raw switch
   {
      FontWeight weight => FontWeightConverter.ToFloat(weight),
      float number => number,
      int integer => integer,
      string text when float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed) => parsed,
      _ => null
   };

   public static float? ResolveWidth(object? raw) => raw switch
   {
      FontWidth width => FontWidthConverter.ToFloat(width),
      float number => number,
      int integer => integer,
      string text when float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed) => parsed,
      _ => null
   };

   public static float? ToNullableSingle(object? value) => value switch
   {
      float number => number,
      int integer => integer,
      double real => (float)real,
      _ => null
   };
}
