#if ANDROID
using System.Globalization;
using Plugin.VariableFont.Converters;

namespace Plugin.VariableFont.Helpers;

public static class BuildVariationStringHelper<T> where T : BindableObject
{
   public static string Build(T source, string? fallbackFontFamily = null)
   {
      var parts = new System.Collections.Generic.List<string>();

      AddFloat(parts, "wght", ResolveWeight(source));
      AddFloat(parts, "wdth", ResolveWidth(source));
      AddBool(parts,  "FILL", VariableFont.GetFill(source));
      AddFloat(parts, "opsz", ToFloat(VariableFont.GetOpticalSize(source)));
      AddFloat(parts, "GRAD", ToFloat(VariableFont.GetGrade(source)));
      AddFloat(parts, "slnt", ToFloat(VariableFont.GetSlant(source)));
      AddFloat(parts, "CRSV", ToFloat(VariableFont.GetCursive(source)));
      AddFloat(parts, "ELSH", ToFloat(VariableFont.GetElementShape(source)));
      AddFloat(parts, "ELXP", ToFloat(VariableFont.GetElementExpansion(source)));
      AddFloat(parts, "ROND", ToFloat(VariableFont.GetRoundness(source)));
      AddBool(parts,  "ital", VariableFont.GetItalic(source));
      AddBool(parts,  "WONK", VariableFont.GetWonky(source));
      AddFloat(parts, "ARRR", ToFloat(VariableFont.GetARRetinalResolution(source)));
      AddFloat(parts, "YTAS", ToFloat(VariableFont.GetAscenderHeight(source)));
      AddFloat(parts, "BLED", ToFloat(VariableFont.GetBleed(source)));
      AddFloat(parts, "BNCE", ToFloat(VariableFont.GetBounce(source)));
      AddFloat(parts, "CASL", ToFloat(VariableFont.GetCasual(source)));
      AddFloat(parts, "CTRS", ToFloat(VariableFont.GetContrast(source)));
      AddFloat(parts, "XTRA", ToFloat(VariableFont.GetCounterWidth(source)));
      AddFloat(parts, "YTDE", ToFloat(VariableFont.GetDescenderDepth(source)));
      AddFloat(parts, "EHLT", ToFloat(VariableFont.GetEdgeHighlight(source)));
      AddFloat(parts, "ELGR", ToFloat(VariableFont.GetElementGrid(source)));
      AddFloat(parts, "EDPT", ToFloat(VariableFont.GetExtrusionDepth(source)));
      AddFloat(parts, "YTFI", ToFloat(VariableFont.GetFigureHeight(source)));
      AddFloat(parts, "FLAR", ToFloat(VariableFont.GetFlare(source)));
      AddFloat(parts, "XELA", ToFloat(VariableFont.GetHorizontalElementAlignment(source)));
      AddFloat(parts, "XPN1", ToFloat(VariableFont.GetHorizontalPositionOfPaint1(source)));
      AddFloat(parts, "XPN2", ToFloat(VariableFont.GetHorizontalPositionOfPaint2(source)));
      AddFloat(parts, "HEXP", ToFloat(VariableFont.GetHyperExpansion(source)));
      AddFloat(parts, "INFM", ToFloat(VariableFont.GetInformality(source)));
      AddFloat(parts, "YTLC", ToFloat(VariableFont.GetLowercaseHeight(source)));
      AddFloat(parts, "MONO", ToFloat(VariableFont.GetMonospace(source)));
      AddFloat(parts, "MORF", ToFloat(VariableFont.GetMorph(source)));
      AddFloat(parts, "XROT", ToFloat(VariableFont.GetRotationInX(source)));
      AddFloat(parts, "YROT", ToFloat(VariableFont.GetRotationInY(source)));
      AddFloat(parts, "ZROT", ToFloat(VariableFont.GetRotationInZ(source)));
      AddFloat(parts, "SCAN", ToFloat(VariableFont.GetScanlines(source)));
      AddFloat(parts, "SHLN", ToFloat(VariableFont.GetShadowLength(source)));
      AddFloat(parts, "SHRP", ToFloat(VariableFont.GetSharpness(source)));
      AddFloat(parts, "SZP1", ToFloat(VariableFont.GetSizeOfPaint1(source)));
      AddFloat(parts, "SZP2", ToFloat(VariableFont.GetSizeOfPaint2(source)));
      AddFloat(parts, "SOFT", ToFloat(VariableFont.GetSoftness(source)));
      AddFloat(parts, "SPAC", ToFloat(VariableFont.GetSpacing(source)));
      AddFloat(parts, "XOPQ", ToFloat(VariableFont.GetThickStroke(source)));
      AddFloat(parts, "YOPQ", ToFloat(VariableFont.GetThinStroke(source)));
      AddFloat(parts, "YTUC", ToFloat(VariableFont.GetUppercaseHeight(source)));
      AddFloat(parts, "YELA", ToFloat(VariableFont.GetVerticalElementAlignment(source)));
      AddFloat(parts, "YEXT", ToFloat(VariableFont.GetVerticalExtension(source)));
      AddFloat(parts, "YPN1", ToFloat(VariableFont.GetVerticalPositionOfPaint1(source)));
      AddFloat(parts, "YPN2", ToFloat(VariableFont.GetVerticalPositionOfPaint2(source)));
      AddFloat(parts, "VOLM", ToFloat(VariableFont.GetVolume(source)));
      AddFloat(parts, "YEAR", ToFloat(VariableFont.GetYear(source)));

      return string.Join(", ", parts);
   }

   private static void AddFloat(System.Collections.Generic.List<string> parts, string tag, float? value)
   {
      if (value.HasValue)
         parts.Add($"'{tag}' {value.Value.ToString("G", CultureInfo.InvariantCulture)}");
   }

   private static void AddBool(System.Collections.Generic.List<string> parts, string tag, bool? value)
   {
      if (value.HasValue)
         parts.Add($"'{tag}' {(value.Value ? 1 : 0)}");
   }

   private static float? ResolveWeight(T source)
   {
      var raw = VariableFont.GetWeight(source);
      return raw switch
      {
         FontWeight fw => FontWeightConverter.ToFloat(fw),
         float f => f,
         int i => (float)i,
         string s => float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var p) ? p : null,
         null => null,
         _ => null
      };
   }

   private static float? ResolveWidth(T source)
   {
      var raw = VariableFont.GetWidth(source);
      return raw switch
      {
         FontWidth fw => FontWidthConverter.ToFloat(fw),
         float f => f,
         int i => (float)i,
         string s => float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var p) ? p : null,
         null => null,
         _ => null
      };
   }

   private static float? ToFloat(object? value) => value switch
   {
      float f => f,
      int i => (float)i,
      double d => (float)d,
      _ => null
   };
}
#endif