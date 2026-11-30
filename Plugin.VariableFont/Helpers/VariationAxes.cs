namespace Plugin.VariableFont.Helpers;

/// <summary>
/// The OpenType axis tags and values set on a control through the VariableFont attached properties.
/// </summary>
internal static class VariationAxes
{
   /// <summary>Every axis attached property as (tag, raw value); unset axes have a <c>null</c> value.</summary>
   public static KeyValuePair<string, object?>[] Collect(BindableObject source) =>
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
   ];

   /// <summary>The axes that are set, with their values as numbers (booleans become 0 / 1).</summary>
   public static List<KeyValuePair<string, float>> ToNumeric(IEnumerable<KeyValuePair<string, object?>> axes)
   {
      var result = new List<KeyValuePair<string, float>>();
      foreach (var (tag, value) in axes)
      {
         float? number = value is bool b ? (b ? 1f : 0f) : VariationAxisStringBuilder.ToNullableSingle(value);
         if (number is { } n && tag.Length == 4)
            result.Add(new(tag, n));
      }
      return result;
   }

   /// <summary>The 32-bit OpenType tag of a four-character axis name (DWRITE_MAKE_FONT_AXIS_TAG).</summary>
   public static uint ToTag(string tag) =>
      tag.Length != 4
         ? throw new ArgumentException("An OpenType axis tag has exactly four characters.", nameof(tag))
         : (uint)tag[0] | ((uint)tag[1] << 8) | ((uint)tag[2] << 16) | ((uint)tag[3] << 24);
}
