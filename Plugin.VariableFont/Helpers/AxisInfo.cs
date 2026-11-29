namespace Plugin.VariableFont.Helpers;

/// <summary>
/// Range and step of each axis, mirroring the validation declared on the VariableFont attached properties.
/// Used to quantize axis values and to measure distance between variations in TypefaceCache.
/// </summary>
internal static class AxisInfo
{
   internal readonly record struct Axis(float Min, float Max, float Step)
   {
      public float Range => Max - Min;
   }

   private static readonly Axis Fallback = new(0, 1000, 1);

   private static readonly Dictionary<string, Axis> _axes = new()
   {
      ["wght"] = new(1, 1000, 1),       // Weight
      ["wdth"] = new(25, 200, 0.1f),    // Width
      ["FILL"] = new(0, 1, 1),          // Fill
      ["ital"] = new(0, 1, 1),          // Italic
      ["WONK"] = new(0, 1, 1),          // Wonky
      ["opsz"] = new(5, 1200, 0.1f),    // OpticalSize
      ["slnt"] = new(-90, 90, 1),       // Slant
      ["ARRR"] = new(10, 60, 1),        // ARRetinalResolution
      ["YTAS"] = new(0, 1000, 1),       // AscenderHeight
      ["BLED"] = new(0, 100, 1),        // Bleed
      ["BNCE"] = new(-100, 100, 1),     // Bounce
      ["CASL"] = new(0, 1, 0.01f),      // Casual
      ["CTRS"] = new(-100, 100, 1),     // Contrast
      ["XTRA"] = new(-1000, 2000, 1),   // CounterWidth
      ["CRSV"] = new(0, 1, 0.1f),       // Cursive
      ["YTDE"] = new(-1000, 0, 1),      // DescenderDepth
      ["EHLT"] = new(0, 1000, 1),       // EdgeHighlight
      ["ELXP"] = new(0, 100, 1),        // ElementExpansion
      ["ELGR"] = new(1, 2, 0.1f),       // ElementGrid
      ["ELSH"] = new(0, 100, 0.1f),     // ElementShape
      ["EDPT"] = new(0, 1000, 1),       // ExtrusionDepth
      ["YTFI"] = new(-1000, 2000, 1),   // FigureHeight
      ["FLAR"] = new(0, 100, 1),        // Flare
      ["GRAD"] = new(-1000, 1000, 1),   // Grade
      ["XELA"] = new(-100, 100, 1),     // HorizontalElementAlignment
      ["XPN1"] = new(-100, 100, 1),     // HorizontalPositionOfPaint1
      ["XPN2"] = new(-100, 100, 1),     // HorizontalPositionOfPaint2
      ["HEXP"] = new(0, 100, 0.1f),     // HyperExpansion
      ["INFM"] = new(0, 100, 1),        // Informality
      ["YTLC"] = new(0, 1000, 1),       // LowercaseHeight
      ["MONO"] = new(0, 1, 0.01f),      // Monospace
      ["MORF"] = new(0, 60, 1),         // Morph
      ["XROT"] = new(-180, 180, 1),     // RotationInX
      ["YROT"] = new(-180, 180, 1),     // RotationInY
      ["ZROT"] = new(-180, 180, 1),     // RotationInZ
      ["ROND"] = new(0, 100, 1),        // Roundness
      ["SCAN"] = new(-100, 100, 1),     // Scanlines
      ["SHLN"] = new(0, 100, 0.1f),     // ShadowLength
      ["SHRP"] = new(0, 100, 1),        // Sharpness
      ["SZP1"] = new(-100, 100, 1),     // SizeOfPaint1
      ["SZP2"] = new(-100, 100, 1),     // SizeOfPaint2
      ["SOFT"] = new(0, 100, 0.1f),     // Softness
      ["SPAC"] = new(-100, 100, 0.1f),  // Spacing
      ["XOPQ"] = new(-1000, 2000, 1),   // ThickStroke
      ["YOPQ"] = new(-1000, 2000, 1),   // ThinStroke
      ["YTUC"] = new(0, 1000, 1),       // UppercaseHeight
      ["YELA"] = new(-100, 100, 1),     // VerticalElementAlignment
      ["YEXT"] = new(0, 100, 1),        // VerticalExtension
      ["YPN1"] = new(-100, 100, 1),     // VerticalPositionOfPaint1
      ["YPN2"] = new(-100, 100, 1),     // VerticalPositionOfPaint2
      ["VOLM"] = new(0, 100, 1),        // Volume
      ["YEAR"] = new(-4000, 4000, 1),   // Year
   };

   internal static Axis Get(string tag) => _axes.TryGetValue(tag, out var a) ? a : Fallback;

   /// <summary>Snaps a value to the axis step; the final Round(…, 2) strips float noise such as 0.30000001.</summary>
   internal static float Quantize(string tag, float value)
   {
      var step = Get(tag).Step;
      return MathF.Round(MathF.Round(value / step) * step, 2);
   }
}