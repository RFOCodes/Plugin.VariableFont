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

   // Weight/Width are object-typed attached properties: from C# or bindings they can arrive as any
   // numeric type (an Animation callback yields double) or as a string alias ("Bold", "Semi-Condensed").
   public static float? ResolveWeight(object? raw) => raw switch
   {
      null => null,
      FontWeight weight => FontWeightConverter.ToFloat(weight),
      string text => ConvertString(new FontWeightConverter(), text),
      _ => ToNullableSingle(raw)
   };

   public static float? ResolveWidth(object? raw) => raw switch
   {
      null => null,
      FontWidth width => FontWidthConverter.ToFloat(width),
      string text => ConvertString(new FontWidthConverter(), text),
      _ => ToNullableSingle(raw)
   };

   public static float? ToNullableSingle(object? value)
   {
      float? result = value switch
      {
         float number => number,
         int integer => integer,
         double real => (float)real,
         long integer => integer,
         short integer => integer,
         byte integer => integer,
         decimal real => (float)real,
         _ => null
      };

      return result is { } f && float.IsFinite(f) ? f : null;
   }

   private static float? ConvertString(System.ComponentModel.TypeConverter converter, string text)
   {
      try
      {
         return converter.ConvertFrom(null, CultureInfo.InvariantCulture, text) is float f && float.IsFinite(f) ? f : null;
      }
      catch (InvalidOperationException)
      {
         return null;
      }
   }
}
