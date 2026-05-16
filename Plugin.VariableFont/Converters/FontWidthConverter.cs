using System.ComponentModel;
using System.Globalization;
using Plugin.VariableFont.Helpers;

namespace Plugin.VariableFont.Converters;

public class FontWidthConverter : TypeConverter
{
   private const float MinValue = 25f;
   private const float MaxValue = 200f;
   
   public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType)
      => sourceType == typeof(string) || sourceType == typeof(float) || sourceType == typeof(FontWidth);

   public override object ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value)
   {
      if (value is FontWidth fw)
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

      if (value is string str)
      {
         str = InvalidChars.Remove(str);
         
         if (float.TryParse(str.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed))
         {
            Validate(parsed);
            return parsed;
         }

         if (Enum.TryParse<FontWidth>(str.Trim(), ignoreCase: true, out var enumVal))
            return ToFloat(enumVal);

         throw new InvalidOperationException($"'{str}' is not a valid FontWidth. Use an alias (e.g. 'Condensed') or a numeric value ({MinValue}–{MaxValue}).");
      }

      throw new InvalidOperationException($"Cannot convert '{value}' to FontWidth.");
   }

   private void Validate(float value)
   {
      if (value is < MinValue or > MaxValue)
         throw new InvalidOperationException($"FontWidth must be between {MinValue} and {MaxValue}, got {value}.");
   }

   public static float ToFloat(FontWidth fw) => fw switch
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
}