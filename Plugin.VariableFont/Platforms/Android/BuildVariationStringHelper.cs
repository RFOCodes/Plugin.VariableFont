#if ANDROID
namespace Plugin.VariableFont.Helpers;

public static class BuildVariationStringHelper<T> where T : BindableObject
{
   public static string Build(T source, string? fallbackFontFamily = null)
   {
      // Snap each float axis to its declared step so near-identical animation frames share one
      // TypefaceCache key (int and bool axes are already discrete).
      return VariationAxisStringBuilder.Build(Quantize(
      [
         new("wght", VariationAxisStringBuilder.ResolveWeight(VariableFont.GetWeight(source))),
         new("wdth", VariationAxisStringBuilder.ResolveWidth(VariableFont.GetWidth(source))),
         new("FILL", VariableFont.GetFill(source)),
         new("opsz", VariationAxisStringBuilder.ToNullableSingle(VariableFont.GetOpticalSize(source))),
         new("GRAD", VariationAxisStringBuilder.ToNullableSingle(VariableFont.GetGrade(source))),
         new("slnt", VariationAxisStringBuilder.ToNullableSingle(VariableFont.GetSlant(source))),
         new("CRSV", VariationAxisStringBuilder.ToNullableSingle(VariableFont.GetCursive(source))),
         new("ELSH", VariationAxisStringBuilder.ToNullableSingle(VariableFont.GetElementShape(source))),
         new("ELXP", VariationAxisStringBuilder.ToNullableSingle(VariableFont.GetElementExpansion(source))),
         new("ROND", VariationAxisStringBuilder.ToNullableSingle(VariableFont.GetRoundness(source))),
         new("ital", VariableFont.GetItalic(source)),
         new("WONK", VariableFont.GetWonky(source)),
         new("ARRR", VariationAxisStringBuilder.ToNullableSingle(VariableFont.GetARRetinalResolution(source))),
         new("YTAS", VariationAxisStringBuilder.ToNullableSingle(VariableFont.GetAscenderHeight(source))),
         new("BLED", VariationAxisStringBuilder.ToNullableSingle(VariableFont.GetBleed(source))),
         new("BNCE", VariationAxisStringBuilder.ToNullableSingle(VariableFont.GetBounce(source))),
         new("CASL", VariationAxisStringBuilder.ToNullableSingle(VariableFont.GetCasual(source))),
         new("CTRS", VariationAxisStringBuilder.ToNullableSingle(VariableFont.GetContrast(source))),
         new("XTRA", VariationAxisStringBuilder.ToNullableSingle(VariableFont.GetCounterWidth(source))),
         new("YTDE", VariationAxisStringBuilder.ToNullableSingle(VariableFont.GetDescenderDepth(source))),
         new("EHLT", VariationAxisStringBuilder.ToNullableSingle(VariableFont.GetEdgeHighlight(source))),
         new("ELGR", VariationAxisStringBuilder.ToNullableSingle(VariableFont.GetElementGrid(source))),
         new("EDPT", VariationAxisStringBuilder.ToNullableSingle(VariableFont.GetExtrusionDepth(source))),
         new("YTFI", VariationAxisStringBuilder.ToNullableSingle(VariableFont.GetFigureHeight(source))),
         new("FLAR", VariationAxisStringBuilder.ToNullableSingle(VariableFont.GetFlare(source))),
         new("XELA", VariationAxisStringBuilder.ToNullableSingle(VariableFont.GetHorizontalElementAlignment(source))),
         new("XPN1", VariationAxisStringBuilder.ToNullableSingle(VariableFont.GetHorizontalPositionOfPaint1(source))),
         new("XPN2", VariationAxisStringBuilder.ToNullableSingle(VariableFont.GetHorizontalPositionOfPaint2(source))),
         new("HEXP", VariationAxisStringBuilder.ToNullableSingle(VariableFont.GetHyperExpansion(source))),
         new("INFM", VariationAxisStringBuilder.ToNullableSingle(VariableFont.GetInformality(source))),
         new("YTLC", VariationAxisStringBuilder.ToNullableSingle(VariableFont.GetLowercaseHeight(source))),
         new("MONO", VariationAxisStringBuilder.ToNullableSingle(VariableFont.GetMonospace(source))),
         new("MORF", VariationAxisStringBuilder.ToNullableSingle(VariableFont.GetMorph(source))),
         new("XROT", VariationAxisStringBuilder.ToNullableSingle(VariableFont.GetRotationInX(source))),
         new("YROT", VariationAxisStringBuilder.ToNullableSingle(VariableFont.GetRotationInY(source))),
         new("ZROT", VariationAxisStringBuilder.ToNullableSingle(VariableFont.GetRotationInZ(source))),
         new("SCAN", VariationAxisStringBuilder.ToNullableSingle(VariableFont.GetScanlines(source))),
         new("SHLN", VariationAxisStringBuilder.ToNullableSingle(VariableFont.GetShadowLength(source))),
         new("SHRP", VariationAxisStringBuilder.ToNullableSingle(VariableFont.GetSharpness(source))),
         new("SZP1", VariationAxisStringBuilder.ToNullableSingle(VariableFont.GetSizeOfPaint1(source))),
         new("SZP2", VariationAxisStringBuilder.ToNullableSingle(VariableFont.GetSizeOfPaint2(source))),
         new("SOFT", VariationAxisStringBuilder.ToNullableSingle(VariableFont.GetSoftness(source))),
         new("SPAC", VariationAxisStringBuilder.ToNullableSingle(VariableFont.GetSpacing(source))),
         new("XOPQ", VariationAxisStringBuilder.ToNullableSingle(VariableFont.GetThickStroke(source))),
         new("YOPQ", VariationAxisStringBuilder.ToNullableSingle(VariableFont.GetThinStroke(source))),
         new("YTUC", VariationAxisStringBuilder.ToNullableSingle(VariableFont.GetUppercaseHeight(source))),
         new("YELA", VariationAxisStringBuilder.ToNullableSingle(VariableFont.GetVerticalElementAlignment(source))),
         new("YEXT", VariationAxisStringBuilder.ToNullableSingle(VariableFont.GetVerticalExtension(source))),
         new("YPN1", VariationAxisStringBuilder.ToNullableSingle(VariableFont.GetVerticalPositionOfPaint1(source))),
         new("YPN2", VariationAxisStringBuilder.ToNullableSingle(VariableFont.GetVerticalPositionOfPaint2(source))),
         new("VOLM", VariationAxisStringBuilder.ToNullableSingle(VariableFont.GetVolume(source))),
         new("YEAR", VariationAxisStringBuilder.ToNullableSingle(VariableFont.GetYear(source)))
      ]));
   }

   private static IEnumerable<KeyValuePair<string, object?>> Quantize(KeyValuePair<string, object?>[] axes)
   {
      foreach (var axis in axes)
         yield return axis.Value is float f
            ? new KeyValuePair<string, object?>(axis.Key, AxisInfo.Quantize(axis.Key, f))
            : axis;
   }
}
#endif
