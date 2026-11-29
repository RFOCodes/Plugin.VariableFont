using System.ComponentModel;
using System.Globalization;
using Plugin.VariableFont.Helpers;

namespace Plugin.VariableFont.Converters;

public class FontWeightConverter : TypeConverter
{
   
   private const float MinValue = 1f;
   private const float MaxValue = 1000f;
   
   public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType)
      => sourceType == typeof(string) || sourceType == typeof(float) || sourceType == typeof(double) || sourceType == typeof(int) || sourceType == typeof(FontWeight);

   public override object ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value)
   {
      if (value is FontWeight fw)
         return ToFloat(fw);

      if (value is int i)
      {
         Validate(i);
         return (float)i;
      }
      
      if (value is float f)
      {
         Validate(f);
         return f;
      }

      if (value is double d)
      {
         Validate((float)d);
         return (float)d;
      }

      if (value is string str)
      {
         var trimmed = str.Trim();

         if (float.TryParse(trimmed, NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed))
         {
            Validate(parsed);
            return parsed;
         }

         str = InvalidChars.Remove(trimmed);

         if (float.TryParse(str, NumberStyles.Float, CultureInfo.InvariantCulture, out parsed))
         {
            Validate(parsed);
            return parsed;
         }

         if (Enum.TryParse<FontWeight>(str, ignoreCase: true, out var enumVal))
            return ToFloat(enumVal);

         throw new InvalidOperationException($"'{str}' is not a valid FontWeight. Use an alias (e.g. 'Bold') or a numeric value ({MinValue}–{MaxValue}).");
      }

      throw new InvalidOperationException($"Cannot convert '{value}' to FontWeight.");
   }

   private void Validate(float value)
   {
      if (float.IsNaN(value) || value is < MinValue or > MaxValue)
         throw new InvalidOperationException($"FontWeight must be between {MinValue} and {MaxValue}, got {value}.");
   }

   public static float ToFloat(FontWeight fw) => fw switch
   {
      FontWeight.Thin => 100,
      FontWeight.Ultralight => 200,
      FontWeight.Light => 300,
      FontWeight.Regular => 400,
      FontWeight.Medium => 500,
      FontWeight.Semibold => 600,
      FontWeight.Bold => 700,
      FontWeight.Heavy => 800,
      FontWeight.Black => 900,
      _ => 400
   };
}
