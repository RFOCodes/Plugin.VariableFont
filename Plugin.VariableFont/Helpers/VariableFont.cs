using System;
using System.ComponentModel;
using System.Runtime.Versioning;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Handlers;
using Plugin.VariableFont.Converters;

namespace Plugin.VariableFont;

public static class VariableFont
{

   private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<BindableObject, object> _marked = new();
   internal static readonly System.Runtime.CompilerServices.ConditionalWeakTable<FontImageSource, Microsoft.Maui.Controls.Image> _imageElementCache = new();
   private static bool _initialized = false;
   internal static void Enable() => _initialized = true;

   public static bool HasAnyProperty(BindableObject obj) => _marked.TryGetValue(obj, out _);

   public static bool HasAnySpanProperty(Label label)
   {
      var spans = label.FormattedText?.Spans;
      if (spans is null) return false;
      foreach (var span in spans)
         if (_marked.TryGetValue(span, out _)) return true;
      return false;
   }

   public static readonly BindableProperty WeightProperty =
      BindableProperty.CreateAttached(
         "Weight",
         typeof(object),
         typeof(VariableFont),
         null,
         propertyChanged: OnPropertyChanged);

   public static readonly BindableProperty WidthProperty =
      BindableProperty.CreateAttached(
         "Width",
         typeof(object),
         typeof(VariableFont),
         null,
         propertyChanged: OnPropertyChanged);

   public static readonly BindableProperty ItalicProperty =
      BindableProperty.CreateAttached(
         "Italic",
         typeof(bool?),
         typeof(VariableFont),
         null,
         propertyChanged: OnPropertyChanged);

   public static readonly BindableProperty OpticalSizeProperty =
      BindableProperty.CreateAttached(
         "OpticalSize",
         typeof(float?),
         typeof(VariableFont),
         null,
         propertyChanged: OnPropertyChanged,
         coerceValue: CoerceRange("OpticalSize", 5, 1200, 0.1f, 14f));

   public static readonly BindableProperty SlantProperty =
      BindableProperty.CreateAttached(
         "Slant",
         typeof(int?),
         typeof(VariableFont),
         null,
         propertyChanged: OnPropertyChanged,
         coerceValue: CoerceRange("Slant", -90, 90, 1, 0));

   public static readonly BindableProperty ARRetinalResolutionProperty =
      BindableProperty.CreateAttached(
         "ARRetinalResolution",
         typeof(int?),
         typeof(VariableFont),
         null,
         propertyChanged: OnPropertyChanged,
         coerceValue: CoerceRange("ARRetinalResolution", 10, 60, 1, 10));

   public static readonly BindableProperty AscenderHeightProperty =
      BindableProperty.CreateAttached(
         "AscenderHeight",
         typeof(int?),
         typeof(VariableFont),
         null,
         propertyChanged: OnPropertyChanged,
         coerceValue: CoerceRange("AscenderHeight", 0, 1000, 1, 750));

   public static readonly BindableProperty BleedProperty =
      BindableProperty.CreateAttached(
         "Bleed",
         typeof(int?),
         typeof(VariableFont),
         null,
         propertyChanged: OnPropertyChanged,
         coerceValue: CoerceRange("Bleed", 0, 100, 1, 0));

   public static readonly BindableProperty BounceProperty =
      BindableProperty.CreateAttached(
         "Bounce",
         typeof(int?),
         typeof(VariableFont),
         null,
         propertyChanged: OnPropertyChanged,
         coerceValue: CoerceRange("Bounce", -100, 100, 1, 0));

   public static readonly BindableProperty CasualProperty =
      BindableProperty.CreateAttached(
         "Casual",
         typeof(float?),
         typeof(VariableFont),
         null,
         propertyChanged: OnPropertyChanged,
         coerceValue: CoerceRange("Casual", 0, 1, 0.01f, 0));

   public static readonly BindableProperty ContrastProperty =
      BindableProperty.CreateAttached(
         "Contrast",
         typeof(int?),
         typeof(VariableFont),
         null,
         propertyChanged: OnPropertyChanged,
         coerceValue: CoerceRange("Contrast", -100, 100, 1, 0));

   public static readonly BindableProperty CounterWidthProperty =
      BindableProperty.CreateAttached(
         "CounterWidth",
         typeof(int?),
         typeof(VariableFont),
         null,
         propertyChanged: OnPropertyChanged,
         coerceValue: CoerceRange("CounterWidth", -1000, 2000, 1, 400));

   public static readonly BindableProperty CursiveProperty =
      BindableProperty.CreateAttached(
         "Cursive",
         typeof(float?),
         typeof(VariableFont),
         null,
         propertyChanged: OnPropertyChanged,
         coerceValue: CoerceRange("Cursive", 0, 1, 0.1f, 0.5f));

   public static readonly BindableProperty DescenderDepthProperty =
      BindableProperty.CreateAttached(
         "DescenderDepth",
         typeof(int?),
         typeof(VariableFont),
         null,
         propertyChanged: OnPropertyChanged,
         coerceValue: CoerceRange("DescenderDepth", -1000, 0, 1, -250));

   public static readonly BindableProperty EdgeHighlightProperty =
      BindableProperty.CreateAttached(
         "EdgeHighlight",
         typeof(int?),
         typeof(VariableFont),
         null,
         propertyChanged: OnPropertyChanged,
         coerceValue: CoerceRange("EdgeHighlight", 0, 1000, 1, 12));

   public static readonly BindableProperty ElementExpansionProperty =
      BindableProperty.CreateAttached(
         "ElementExpansion",
         typeof(int?),
         typeof(VariableFont),
         null,
         propertyChanged: OnPropertyChanged,
         coerceValue: CoerceRange("ElementExpansion", 0, 100, 1, 0));

   public static readonly BindableProperty ElementGridProperty =
      BindableProperty.CreateAttached(
         "ElementGrid",
         typeof(float?),
         typeof(VariableFont),
         null,
         propertyChanged: OnPropertyChanged,
         coerceValue: CoerceRange("ElementGrid", 1, 2, 0.1f, 1));

   public static readonly BindableProperty ElementShapeProperty =
      BindableProperty.CreateAttached(
         "ElementShape",
         typeof(float?),
         typeof(VariableFont),
         null,
         propertyChanged: OnPropertyChanged,
         coerceValue: CoerceRange("ElementShape", 0, 100, 0.1f, 0));

   public static readonly BindableProperty ExtrusionDepthProperty =
      BindableProperty.CreateAttached(
         "ExtrusionDepth",
         typeof(int?),
         typeof(VariableFont),
         null,
         propertyChanged: OnPropertyChanged,
         coerceValue: CoerceRange("ExtrusionDepth", 0, 1000, 1, 100));

   public static readonly BindableProperty FigureHeightProperty =
      BindableProperty.CreateAttached(
         "FigureHeight",
         typeof(int?),
         typeof(VariableFont),
         null,
         propertyChanged: OnPropertyChanged,
         coerceValue: CoerceRange("FigureHeight", -1000, 2000, 1, 600));

   public static readonly BindableProperty FillProperty =
      BindableProperty.CreateAttached(
         "Fill",
         typeof(bool?),
         typeof(VariableFont),
         null,
         propertyChanged: OnPropertyChanged);

   public static readonly BindableProperty FlareProperty =
      BindableProperty.CreateAttached(
         "Flare",
         typeof(int?),
         typeof(VariableFont),
         null,
         propertyChanged: OnPropertyChanged,
         coerceValue: CoerceRange("Flare", 0, 100, 1, 0));

   public static readonly BindableProperty GradeProperty =
      BindableProperty.CreateAttached(
         "Grade",
         typeof(int?),
         typeof(VariableFont),
         null,
         propertyChanged: OnPropertyChanged,
         coerceValue: CoerceRange("Grade", -1000, 1000, 1, 0));

   public static readonly BindableProperty HorizontalElementAlignmentProperty =
      BindableProperty.CreateAttached(
         "HorizontalElementAlignment",
         typeof(int?),
         typeof(VariableFont),
         null,
         propertyChanged: OnPropertyChanged,
         coerceValue: CoerceRange("HorizontalElementAlignment", -100, 100, 1, 0));

   public static readonly BindableProperty HorizontalPositionOfPaint1Property =
      BindableProperty.CreateAttached(
         "HorizontalPositionOfPaint1",
         typeof(int?),
         typeof(VariableFont),
         null,
         propertyChanged: OnPropertyChanged,
         coerceValue: CoerceRange("HorizontalPositionOfPaint1", -100, 100, 1, 0));

   public static readonly BindableProperty HorizontalPositionOfPaint2Property =
      BindableProperty.CreateAttached(
         "HorizontalPositionOfPaint2",
         typeof(int?),
         typeof(VariableFont),
         null,
         propertyChanged: OnPropertyChanged,
         coerceValue: CoerceRange("HorizontalPositionOfPaint2", -100, 100, 1, 0));

   public static readonly BindableProperty HyperExpansionProperty =
      BindableProperty.CreateAttached(
         "HyperExpansion",
         typeof(float?),
         typeof(VariableFont),
         null,
         propertyChanged: OnPropertyChanged,
         coerceValue: CoerceRange("HyperExpansion", 0, 100, 0.1f, 0));

   public static readonly BindableProperty InformalityProperty =
      BindableProperty.CreateAttached(
         "Informality",
         typeof(int?),
         typeof(VariableFont),
         null,
         propertyChanged: OnPropertyChanged,
         coerceValue: CoerceRange("Informality", 0, 100, 1, 0));

   public static readonly BindableProperty LowercaseHeightProperty =
      BindableProperty.CreateAttached(
         "LowercaseHeight",
         typeof(int?),
         typeof(VariableFont),
         null,
         propertyChanged: OnPropertyChanged,
         coerceValue: CoerceRange("LowercaseHeight", 0, 1000, 1, 500));

   public static readonly BindableProperty MonospaceProperty =
      BindableProperty.CreateAttached(
         "Monospace",
         typeof(float?),
         typeof(VariableFont),
         null,
         propertyChanged: OnPropertyChanged,
         coerceValue: CoerceRange("Monospace", 0, 1, 0.01f, 0));

   public static readonly BindableProperty MorphProperty =
      BindableProperty.CreateAttached(
         "Morph",
         typeof(int?),
         typeof(VariableFont),
         null,
         propertyChanged: OnPropertyChanged,
         coerceValue: CoerceRange("Morph", 0, 60, 1, 0));

   public static readonly BindableProperty RotationInXProperty =
      BindableProperty.CreateAttached(
         "RotationInX",
         typeof(int?),
         typeof(VariableFont),
         null,
         propertyChanged: OnPropertyChanged,
         coerceValue: CoerceRange("RotationInX", -180, 180, 1, 0));

   public static readonly BindableProperty RotationInYProperty =
      BindableProperty.CreateAttached(
         "RotationInY",
         typeof(int?),
         typeof(VariableFont),
         null,
         propertyChanged: OnPropertyChanged,
         coerceValue: CoerceRange("RotationInY", -180, 180, 1, 0));

   public static readonly BindableProperty RotationInZProperty =
      BindableProperty.CreateAttached(
         "RotationInZ",
         typeof(int?),
         typeof(VariableFont),
         null,
         propertyChanged: OnPropertyChanged,
         coerceValue: CoerceRange("RotationInZ", -180, 180, 1, 0));

   public static readonly BindableProperty RoundnessProperty =
      BindableProperty.CreateAttached(
         "Roundness",
         typeof(int?),
         typeof(VariableFont),
         null,
         propertyChanged: OnPropertyChanged,
         coerceValue: CoerceRange("Roundness", 0, 100, 1, 0));

   public static readonly BindableProperty ScanlinesProperty =
      BindableProperty.CreateAttached(
         "Scanlines",
         typeof(int?),
         typeof(VariableFont),
         null,
         propertyChanged: OnPropertyChanged,
         coerceValue: CoerceRange("Scanlines", -100, 100, 1, 0));

   public static readonly BindableProperty ShadowLengthProperty =
      BindableProperty.CreateAttached(
         "ShadowLength",
         typeof(float?),
         typeof(VariableFont),
         null,
         propertyChanged: OnPropertyChanged,
         coerceValue: CoerceRange("ShadowLength", 0, 100, 0.1f, 50));

   public static readonly BindableProperty SharpnessProperty =
      BindableProperty.CreateAttached(
         "Sharpness",
         typeof(int?),
         typeof(VariableFont),
         null,
         propertyChanged: OnPropertyChanged,
         coerceValue: CoerceRange("Sharpness", 0, 100, 1, 0));

   public static readonly BindableProperty SizeOfPaint1Property =
      BindableProperty.CreateAttached(
         "SizeOfPaint1",
         typeof(int?),
         typeof(VariableFont),
         null,
         propertyChanged: OnPropertyChanged,
         coerceValue: CoerceRange("SizeOfPaint1", -100, 100, 1, 0));

   public static readonly BindableProperty SizeOfPaint2Property =
      BindableProperty.CreateAttached(
         "SizeOfPaint2",
         typeof(int?),
         typeof(VariableFont),
         null,
         propertyChanged: OnPropertyChanged,
         coerceValue: CoerceRange("SizeOfPaint2", -100, 100, 1, 0));

   public static readonly BindableProperty SoftnessProperty =
      BindableProperty.CreateAttached(
         "Softness",
         typeof(float?),
         typeof(VariableFont),
         null,
         propertyChanged: OnPropertyChanged,
         coerceValue: CoerceRange("Softness", 0, 100, 0.1f, 0));

   public static readonly BindableProperty SpacingProperty =
      BindableProperty.CreateAttached(
         "Spacing",
         typeof(float?),
         typeof(VariableFont),
         null,
         propertyChanged: OnPropertyChanged,
         coerceValue: CoerceRange("Spacing", -100, 100, 0.1f, 0));

   public static readonly BindableProperty ThickStrokeProperty =
      BindableProperty.CreateAttached(
         "ThickStroke",
         typeof(int?),
         typeof(VariableFont),
         null,
         propertyChanged: OnPropertyChanged,
         coerceValue: CoerceRange("ThickStroke", -1000, 2000, 1, 88));

   public static readonly BindableProperty ThinStrokeProperty =
      BindableProperty.CreateAttached(
         "ThinStroke",
         typeof(int?),
         typeof(VariableFont),
         null,
         propertyChanged: OnPropertyChanged,
         coerceValue: CoerceRange("ThinStroke", -1000, 2000, 1, 116));

   public static readonly BindableProperty UppercaseHeightProperty =
      BindableProperty.CreateAttached(
         "UppercaseHeight",
         typeof(int?),
         typeof(VariableFont),
         null,
         propertyChanged: OnPropertyChanged,
         coerceValue: CoerceRange("UppercaseHeight", 0, 1000, 1, 725));

   public static readonly BindableProperty VerticalElementAlignmentProperty =
      BindableProperty.CreateAttached(
         "VerticalElementAlignment",
         typeof(int?),
         typeof(VariableFont),
         null,
         propertyChanged: OnPropertyChanged,
         coerceValue: CoerceRange("VerticalElementAlignment", -100, 100, 1, 0));

   public static readonly BindableProperty VerticalExtensionProperty =
      BindableProperty.CreateAttached(
         "VerticalExtension",
         typeof(int?),
         typeof(VariableFont),
         null,
         propertyChanged: OnPropertyChanged,
         coerceValue: CoerceRange("VerticalExtension", 0, 100, 1, 0));

   public static readonly BindableProperty VerticalPositionOfPaint1Property =
      BindableProperty.CreateAttached(
         "VerticalPositionOfPaint1",
         typeof(int?),
         typeof(VariableFont),
         null,
         propertyChanged: OnPropertyChanged,
         coerceValue: CoerceRange("VerticalPositionOfPaint1", -100, 100, 1, 0));

   public static readonly BindableProperty VerticalPositionOfPaint2Property =
      BindableProperty.CreateAttached(
         "VerticalPositionOfPaint2",
         typeof(int?),
         typeof(VariableFont),
         null,
         propertyChanged: OnPropertyChanged,
         coerceValue: CoerceRange("VerticalPositionOfPaint2", -100, 100, 1, 0));

   public static readonly BindableProperty VolumeProperty =
      BindableProperty.CreateAttached(
         "Volume",
         typeof(int?),
         typeof(VariableFont),
         null,
         propertyChanged: OnPropertyChanged,
         coerceValue: CoerceRange("Volume", 0, 100, 1, 0));

   public static readonly BindableProperty WonkyProperty =
      BindableProperty.CreateAttached(
         "Wonky",
         typeof(bool?),
         typeof(VariableFont),
         null,
         propertyChanged: OnPropertyChanged);

   public static readonly BindableProperty YearProperty =
      BindableProperty.CreateAttached(
         "Year",
         typeof(int?),
         typeof(VariableFont),
         null,
         propertyChanged: OnPropertyChanged,
         coerceValue: CoerceRange("Year", -4000, 4000, 1, 2000));

   public static readonly BindableProperty FontFamilyProperty =
      BindableProperty.CreateAttached(
         "FontFamily",
         typeof(string),
         typeof(VariableFont),
         null,
         propertyChanged: OnPropertyChanged);
   
   public static readonly BindableProperty FontSizeProperty =
      BindableProperty.CreateAttached(
         "FontSize",
         typeof(double?),
         typeof(VariableFont),
         null,
         propertyChanged: OnPropertyChanged);

   /// <summary>
   /// When true and <c>OpticalSize</c> is not set, the <c>opsz</c> axis follows the font size
   /// (VariableFont.FontSize, else the control's FontSize, else a FontImageSource's Size), so fonts with
   /// an optical size axis pick the design drawn for that size.
   /// </summary>
   public static readonly BindableProperty AutoOpticalSizeProperty =
      BindableProperty.CreateAttached(
         "AutoOpticalSize",
         typeof(bool?),
         typeof(VariableFont),
         null,
         propertyChanged: OnPropertyChanged);

   public static bool? GetAutoOpticalSize(BindableObject view) => (bool?)view.GetValue(AutoOpticalSizeProperty);
   public static void SetAutoOpticalSize(BindableObject view, bool? value) => view.SetValue(AutoOpticalSizeProperty, value);

   /// <summary>The opsz value to apply: OpticalSize if set, else the font size when AutoOpticalSize is on.</summary>
   internal static float? EffectiveOpticalSize(BindableObject view)
   {
      if (GetOpticalSize(view) is { } explicitSize) return explicitSize;
      if (GetAutoOpticalSize(view) != true) return null;

      double size = GetFontSize(view) is > 0 and var vf ? vf
         : view is Microsoft.Maui.Controls.Internals.IFontElement { FontSize: > 0 } fontElement ? fontElement.FontSize
         : view is FontImageSource { Size: > 0 } icon ? icon.Size
         : 0;
      return size > 0 ? (float)Math.Clamp(size, 5, 1200) : null;
   }

   public static readonly BindableProperty FontSizeTabBarProperty =
      BindableProperty.CreateAttached(
         "FontSizeTabBar",
         typeof(double?),
         typeof(VariableFont),
         null,
         propertyChanged: OnPropertyChanged);

   public static string? GetFontFamily(BindableObject view) => (string?)view.GetValue(FontFamilyProperty);
   public static void SetFontFamily(BindableObject view, string? value) => view.SetValue(FontFamilyProperty, value);

   public static double? GetFontSize(BindableObject view) => (double?)view.GetValue(FontSizeProperty);
   public static void SetFontSize(BindableObject view, double? value) => view.SetValue(FontSizeProperty, value);

   public static double? GetFontSizeTabBar(BindableObject view) => (double?)view.GetValue(FontSizeTabBarProperty);
   public static void SetFontSizeTabBar(BindableObject view, double? value) => view.SetValue(FontSizeTabBarProperty, value);
   
   /// <summary>
   /// Adjust the style from lighter to bolder in typographic color, by varying stroke weights, spacing and kerning, and other aspects of the type. This typically changes overall width, and so may be used in conjunction with Width and Grade axes.
   /// <br/>Default: 400 Min: 1 Max: 1000 Step: 1
   /// </summary>
   [TypeConverter(typeof(FontWeightConverter))]
   public static object? GetWeight(BindableObject view) => view.GetValue(WeightProperty);

   /// <summary>
   /// Adjust the style from lighter to bolder in typographic color, by varying stroke weights, spacing and kerning, and other aspects of the type. This typically changes overall width, and so may be used in conjunction with Width and Grade axes.
   /// <br/>Default: 400 Min: 1 Max: 1000 Step: 1
   /// </summary>
   [TypeConverter(typeof(FontWeightConverter))]
   public static void SetWeight(BindableObject view, object value) => view.SetValue(WeightProperty, value);

   /// <summary>
   /// Adjust the style from narrower to wider, by varying the proportions of counters, strokes, spacing and kerning, and other aspects of the type. This typically changes the typographic color in a subtle way, and so may be used in conjunction with Weight and Grade axes.
   /// <br/>Default: 100 Min: 25 Max: 200 Step: 0.1
   /// </summary>
   [TypeConverter(typeof(FontWidthConverter))]
   public static object? GetWidth(BindableObject view) => (object)view.GetValue(WidthProperty);

   /// <summary>
   /// Adjust the style from narrower to wider, by varying the proportions of counters, strokes, spacing and kerning, and other aspects of the type. This typically changes the typographic color in a subtle way, and so may be used in conjunction with Weight and Grade axes.
   /// <br/>Default: 100 Min: 25 Max: 200 Step: 0.1
   /// </summary>
   [TypeConverter(typeof(FontWidthConverter))]
   public static void SetWidth(BindableObject view, object value) => view.SetValue(WidthProperty, value);

   /// <summary>
   /// Adjust the style from roman to italic. This can be provided as a continuous range within a single font file, like most axes, or as a toggle between two roman and italic files that form a family as a pair.
   /// <br/>Default: 0 Min: 0 Max: 1 Step: 1
   /// </summary>
   public static bool? GetItalic(BindableObject view) => (bool?)view.GetValue(ItalicProperty);

   /// <summary>
   /// Adjust the style from roman to italic. This can be provided as a continuous range within a single font file, like most axes, or as a toggle between two roman and italic files that form a family as a pair.
   /// <br/>Default: 0 Min: 0 Max: 1 Step: 1
   /// </summary>
   public static void SetItalic(BindableObject view, bool? value) => view.SetValue(ItalicProperty, value);

   /// <summary>
   /// Adapt the style to specific text sizes. At smaller sizes, letters typically become optimized for more legibility. At larger sizes, optimized for headlines, with more extreme weights and widths.
   /// <br/>Default: 14 Min: 5 Max: 1200 Step: 0.1
   /// </summary>
   public static float? GetOpticalSize(BindableObject view) => (float?)view.GetValue(OpticalSizeProperty);

   /// <summary>
   /// Adapt the style to specific text sizes. At smaller sizes, letters typically become optimized for more legibility. At larger sizes, optimized for headlines, with more extreme weights and widths.
   /// <br/>Default: 14 Min: 5 Max: 1200 Step: 0.1
   /// </summary>
   public static void SetOpticalSize(BindableObject view, float? value) => view.SetValue(OpticalSizeProperty, value);

   /// <summary>
   /// Adjust the style from upright to slanted. Negative values produce right-leaning forms, also known to typographers as an 'oblique' style. Positive values produce left-leaning forms, also called a 'backslanted' or 'reverse oblique' style.
   /// <br/>Default: 0 Min: -90 Max: 90 Step: 1
   /// </summary>
   public static int? GetSlant(BindableObject view) => (int?)view.GetValue(SlantProperty);

   /// <summary>
   /// Adjust the style from upright to slanted. Negative values produce right-leaning forms, also known to typographers as an 'oblique' style. Positive values produce left-leaning forms, also called a 'backslanted' or 'reverse oblique' style.
   /// <br/>Default: 0 Min: -90 Max: 90 Step: 1
   /// </summary>
   public static void SetSlant(BindableObject view, int? value) => view.SetValue(SlantProperty, value);

   /// <summary>
   /// Resolution-specific enhancements in AR/VR typefaces to optimize rendering across the different resolutions of the headsets making designs accessible and easy to read.
   /// <br/>Default: 10 Min: 10 Max: 60 Step: 1
   /// </summary>
   public static int? GetARRetinalResolution(BindableObject view) => (int?)view.GetValue(ARRetinalResolutionProperty);

   /// <summary>
   /// Resolution-specific enhancements in AR/VR typefaces to optimize rendering across the different resolutions of the headsets making designs accessible and easy to read.
   /// <br/>Default: 10 Min: 10 Max: 60 Step: 1
   /// </summary>
   public static void SetARRetinalResolution(BindableObject view, int? value) =>
      view.SetValue(ARRetinalResolutionProperty, value);

   /// <summary>
   /// A parametric axis for varying the height of lowercase ascenders.
   /// <br/>Default: 750 Min: 0 Max: 1000 Step: 1
   /// </summary>
   public static int? GetAscenderHeight(BindableObject view) => (int?)view.GetValue(AscenderHeightProperty);

   /// <summary>
   /// A parametric axis for varying the height of lowercase ascenders.
   /// <br/>Default: 750 Min: 0 Max: 1000 Step: 1
   /// </summary>
   public static void SetAscenderHeight(BindableObject view, int? value) =>
      view.SetValue(AscenderHeightProperty, value);

   /// <summary>
   /// Bleed adjusts the overall darkness in the typographic color of strokes or other forms, without any changes in overall width, line breaks, or page layout. Negative values make the font appearance lighter, while positive values make it darker, similarly to ink bleed or dot gain on paper.
   /// <br/>Default: 0 Min: 0 Max: 100 Step: 1
   /// </summary>
   public static int? GetBleed(BindableObject view) => (int?)view.GetValue(BleedProperty);

   /// <summary>
   /// Bleed adjusts the overall darkness in the typographic color of strokes or other forms, without any changes in overall width, line breaks, or page layout. Negative values make the font appearance lighter, while positive values make it darker, similarly to ink bleed or dot gain on paper.
   /// <br/>Default: 0 Min: 0 Max: 100 Step: 1
   /// </summary>
   public static void SetBleed(BindableObject view, int? value) => view.SetValue(BleedProperty, value);

   /// <summary>
   /// Shift glyphs up and down in the Y dimension, resulting in an uneven, bouncy baseline.
   /// <br/>Default: 0 Min: -100 Max: 100 Step: 1
   /// </summary>
   public static int? GetBounce(BindableObject view) => (int?)view.GetValue(BounceProperty);

   /// <summary>
   /// Shift glyphs up and down in the Y dimension, resulting in an uneven, bouncy baseline.
   /// <br/>Default: 0 Min: -100 Max: 100 Step: 1
   /// </summary>
   public static void SetBounce(BindableObject view, int? value) => view.SetValue(BounceProperty, value);

   /// <summary>
   /// Adjust stroke curvature, contrast, and terminals from a sturdy, rational Linear style to a friendly, energetic Casual style.
   /// <br/>Default: 0 Min: 0 Max: 1 Step: 0.01
   /// </summary>
   public static float? GetCasual(BindableObject view) => (float?)view.GetValue(CasualProperty);

   /// <summary>
   /// Adjust stroke curvature, contrast, and terminals from a sturdy, rational Linear style to a friendly, energetic Casual style.
   /// <br/>Default: 0 Min: 0 Max: 1 Step: 0.01
   /// </summary>
   public static void SetCasual(BindableObject view, float? value) => view.SetValue(CasualProperty, value);

   /// <summary>
   /// Contrast describes the stroke width difference between the thick and thin parts of the font glyphs. A value of zero indicates no visible/apparent contrast. A positive number indicates an increase in contrast relative to the zero-contrast thickness, achieved by making the thin stroke thinner. A value of 100 indicates that the thin stroke has disappeared completely. A negative value indicates "reverse contrast": the strokes which would conventionally be thick in the writing system are instead made thinner. In western-language fonts this might be perceived as a 19th-century, "circus" or "old West" effect. A value of -100 indicates that the strokes which would normally be thick have disappeared completely.
   /// <br/>Default: 0 Min: -100 Max: 100 Step: 1
   /// </summary>
   public static int? GetContrast(BindableObject view) => (int?)view.GetValue(ContrastProperty);

   /// <summary>
   /// Contrast describes the stroke width difference between the thick and thin parts of the font glyphs. A value of zero indicates no visible/apparent contrast. A positive number indicates an increase in contrast relative to the zero-contrast thickness, achieved by making the thin stroke thinner. A value of 100 indicates that the thin stroke has disappeared completely. A negative value indicates "reverse contrast": the strokes which would conventionally be thick in the writing system are instead made thinner. In western-language fonts this might be perceived as a 19th-century, "circus" or "old West" effect. A value of -100 indicates that the strokes which would normally be thick have disappeared completely.
   /// <br/>Default: 0 Min: -100 Max: 100 Step: 1
   /// </summary>
   public static void SetContrast(BindableObject view, int? value) => view.SetValue(ContrastProperty, value);

   /// <summary>
   /// A parametric axis for varying counter widths in the X dimension.
   /// <br/>Default: 400 Min: -1000 Max: 2000 Step: 1
   /// </summary>
   public static int? GetCounterWidth(BindableObject view) => (int?)view.GetValue(CounterWidthProperty);

   /// <summary>
   /// A parametric axis for varying counter widths in the X dimension.
   /// <br/>Default: 400 Min: -1000 Max: 2000 Step: 1
   /// </summary>
   public static void SetCounterWidth(BindableObject view, int? value) => view.SetValue(CounterWidthProperty, value);

   /// <summary>
   /// Control the substitution of cursive forms along the Slant axis. 'Off' (0) maintains Roman letterforms such as a double-storey a and g, 'Auto' (0.5) allows for Cursive substitution, and 'On' (1) asserts cursive forms even in upright text with a Slant of 0.
   /// <br/>Default: 0.5 Min: 0 Max: 1 Step: 0.1
   /// </summary>
   public static float? GetCursive(BindableObject view) => (float?)view.GetValue(CursiveProperty);

   /// <summary>
   /// Control the substitution of cursive forms along the Slant axis. 'Off' (0) maintains Roman letterforms such as a double-storey a and g, 'Auto' (0.5) allows for Cursive substitution, and 'On' (1) asserts cursive forms even in upright text with a Slant of 0.
   /// <br/>Default: 0.5 Min: 0 Max: 1 Step: 0.1
   /// </summary>
   public static void SetCursive(BindableObject view, float? value) => view.SetValue(CursiveProperty, value);

   /// <summary>
   /// A parametric axis for varying the depth of lowercase descenders.
   /// <br/>Default: -250 Min: -1000 Max: 0 Step: 1
   /// </summary>
   public static int? GetDescenderDepth(BindableObject view) => (int?)view.GetValue(DescenderDepthProperty);

   /// <summary>
   /// A parametric axis for varying the depth of lowercase descenders.
   /// <br/>Default: -250 Min: -1000 Max: 0 Step: 1
   /// </summary>
   public static void SetDescenderDepth(BindableObject view, int? value) =>
      view.SetValue(DescenderDepthProperty, value);

   /// <summary>
   /// Controls thickness of edge highlight details.
   /// <br/><b>Warning: This property does not function as expected on iOS/MacCatalyst</b>
   /// <br/>Default: 12 Min: 0 Max: 1000 Step: 1
   /// </summary>
   [UnsupportedOSPlatform("ios","Warning: This property does not function as expected on iOS")]
   [UnsupportedOSPlatform("maccatalyst", "Warning: This property does not function as expected on MacCatalyst")]
   public static int? GetEdgeHighlight(BindableObject view) => (int?)view.GetValue(EdgeHighlightProperty);

   /// <summary>
   /// Controls thickness of edge highlight details.
   /// <br/><b>Warning: This property does not function as expected on iOS/MacCatalyst</b>
   /// <br/>Default: 12 Min: 0 Max: 1000 Step: 1
   /// </summary>
   [UnsupportedOSPlatform("ios","Warning: This property does not function as expected on iOS")]
   [UnsupportedOSPlatform("maccatalyst", "Warning: This property does not function as expected on MacCatalyst")]
   public static void SetEdgeHighlight(BindableObject view, int? value) => view.SetValue(EdgeHighlightProperty, value);

   /// <summary>
   /// As the Element Expansion axis progresses, the elements move apart.
   /// <br/>Default: 0 Min: 0 Max: 100 Step: 1
   /// </summary>
   public static int? GetElementExpansion(BindableObject view) => (int?)view.GetValue(ElementExpansionProperty);

   /// <summary>
   /// As the Element Expansion axis progresses, the elements move apart.
   /// <br/>Default: 0 Min: 0 Max: 100 Step: 1
   /// </summary>
   public static void SetElementExpansion(BindableObject view, int? value) =>
      view.SetValue(ElementExpansionProperty, value);

   /// <summary>
   /// In modular fonts, where glyphs are composed using multiple copies of the same element, this axis controls how many elements are used per one grid unit.
   /// <br/>Default: 1 Min: 1 Max: 2 Step: 0.1
   /// </summary>
   public static float? GetElementGrid(BindableObject view) => (float?)view.GetValue(ElementGridProperty);

   /// <summary>
   /// In modular fonts, where glyphs are composed using multiple copies of the same element, this axis controls how many elements are used per one grid unit.
   /// <br/>Default: 1 Min: 1 Max: 2 Step: 0.1
   /// </summary>
   public static void SetElementGrid(BindableObject view, float? value) => view.SetValue(ElementGridProperty, value);

   /// <summary>
   /// In modular fonts, where glyphs are composed using multiple copies of the same element, this axis controls the shape of the element
   /// <br/>Default: 0 Min: 0 Max: 100 Step: 0.1
   /// </summary>
   public static float? GetElementShape(BindableObject view) => (float?)view.GetValue(ElementShapeProperty);

   /// <summary>
   /// In modular fonts, where glyphs are composed using multiple copies of the same element, this axis controls the shape of the element
   /// <br/>Default: 0 Min: 0 Max: 100 Step: 0.1
   /// </summary>
   public static void SetElementShape(BindableObject view, float? value) => view.SetValue(ElementShapeProperty, value);

   /// <summary>
   /// Controls the 3D depth on contours.
   /// <br/><b>Warning: This property does not function as expected on iOS/MacCatalyst</b>
   /// <br/>Default: 100 Min: 0 Max: 1000 Step: 1
   /// </summary>
   [UnsupportedOSPlatform("ios","Warning: This property does not function as expected on iOS")]
   [UnsupportedOSPlatform("maccatalyst", "Warning: This property does not function as expected on MacCatalyst")]
   public static int? GetExtrusionDepth(BindableObject view) => (int?)view.GetValue(ExtrusionDepthProperty);

   /// <summary>
   /// Controls the 3D depth on contours.
   /// <br/><b>Warning: This property does not function as expected on iOS/MacCatalyst</b>
   /// <br/>Default: 100 Min: 0 Max: 1000 Step: 1
   /// </summary>
   [UnsupportedOSPlatform("ios","Warning: This property does not function as expected on iOS")]
   [UnsupportedOSPlatform("maccatalyst", "Warning: This property does not function as expected on MacCatalyst")]
   public static void SetExtrusionDepth(BindableObject view, int? value) =>
      view.SetValue(ExtrusionDepthProperty, value);

   /// <summary>
   /// A parametric axis for varying the height of figures.
   /// <br/>Default: 600 Min: -1000 Max: 2000 Step: 1
   /// </summary>
   public static int? GetFigureHeight(BindableObject view) => (int?)view.GetValue(FigureHeightProperty);

   /// <summary>
   /// A parametric axis for varying the height of figures.
   /// <br/>Default: 600 Min: -1000 Max: 2000 Step: 1
   /// </summary>
   public static void SetFigureHeight(BindableObject view, int? value) => view.SetValue(FigureHeightProperty, value);

   /// <summary>
   /// Fill in transparent forms with opaque ones. Sometimes interior opaque forms become transparent, to maintain contrasting shapes. This can be useful in animation or interaction to convey a state transition. Ranges from 0 (no treatment) to 1 (completely filled).
   /// <br/>Default: 0 Min: 0 Max: 1 Step: 0.01
   /// </summary>
   public static bool? GetFill(BindableObject view) => (bool?)view.GetValue(FillProperty);

   /// <summary>
   /// Fill in transparent forms with opaque ones. Sometimes interior opaque forms become transparent, to maintain contrasting shapes. This can be useful in animation or interaction to convey a state transition. Ranges from 0 (no treatment) to 1 (completely filled).
   /// <br/>Default: 0 Min: 0 Max: 1 Step: 0.01
   /// </summary>
   public static void SetFill(BindableObject view, bool? value) => view.SetValue(FillProperty, value);

   /// <summary>
   /// As the flare axis grows, the stem terminals go from straight (0%) to develop a swelling (100%).
   /// <br/>Default: 0 Min: 0 Max: 100 Step: 1
   /// </summary>
   public static int? GetFlare(BindableObject view) => (int?)view.GetValue(FlareProperty);

   /// <summary>
   /// As the flare axis grows, the stem terminals go from straight (0%) to develop a swelling (100%).
   /// <br/>Default: 0 Min: 0 Max: 100 Step: 1
   /// </summary>
   public static void SetFlare(BindableObject view, int? value) => view.SetValue(FlareProperty, value);

   /// <summary>
   /// Finesse the style from lighter to bolder in typographic color, without any changes overall width, line breaks or page layout. Negative grade makes the style lighter, while positive grade makes it bolder. The units are the same as in the Weight axis.
   /// <br/>Default: 0 Min: -1000 Max: 1000 Step: 1
   /// </summary>
   public static int? GetGrade(BindableObject view) => (int?)view.GetValue(GradeProperty);

   /// <summary>
   /// Finesse the style from lighter to bolder in typographic color, without any changes overall width, line breaks or page layout. Negative grade makes the style lighter, while positive grade makes it bolder. The units are the same as in the Weight axis.
   /// <br/>Default: 0 Min: -1000 Max: 1000 Step: 1
   /// </summary>
   public static void SetGrade(BindableObject view, int? value) => view.SetValue(GradeProperty, value);

   /// <summary>
   /// Align glyph elements from their default position (0%), usually the baseline, to a rightmost (100%) or leftmost (-100%) position.
   /// <br/>Default: 0 Min: -100 Max: 100 Step: 1
   /// </summary>
   public static int? GetHorizontalElementAlignment(BindableObject view) =>
      (int?)view.GetValue(HorizontalElementAlignmentProperty);

   /// <summary>
   /// Align glyph elements from their default position (0%), usually the baseline, to a rightmost (100%) or leftmost (-100%) position.
   /// <br/>Default: 0 Min: -100 Max: 100 Step: 1
   /// </summary>
   public static void SetHorizontalElementAlignment(BindableObject view, int? value) =>
      view.SetValue(HorizontalElementAlignmentProperty, value);

   /// <summary>
   /// The position of the paint moves left and right. Negative values move to the left and positive values move to the right, in the X dimension. Paint 1 is behind Paint 2.
   /// <br/>Default: 0 Min: -100 Max: 100 Step: 1
   /// </summary>
   public static int? GetHorizontalPositionOfPaint1(BindableObject view) =>
      (int?)view.GetValue(HorizontalPositionOfPaint1Property);

   /// <summary>
   /// The position of the paint moves left and right. Negative values move to the left and positive values move to the right, in the X dimension. Paint 1 is behind Paint 2.
   /// <br/>Default: 0 Min: -100 Max: 100 Step: 1
   /// </summary>
   public static void SetHorizontalPositionOfPaint1(BindableObject view, int? value) =>
      view.SetValue(HorizontalPositionOfPaint1Property, value);

   /// <summary>
   /// The position of the paint moves left and right. Negative values move to the left and positive values move to the right, in the X dimension. Paint 2 is in front of Paint 1.
   /// <br/>Default: 0 Min: -100 Max: 100 Step: 1
   /// </summary>
   public static int? GetHorizontalPositionOfPaint2(BindableObject view) =>
      (int?)view.GetValue(HorizontalPositionOfPaint2Property);

   /// <summary>
   /// The position of the paint moves left and right. Negative values move to the left and positive values move to the right, in the X dimension. Paint 2 is in front of Paint 1.
   /// <br/>Default: 0 Min: -100 Max: 100 Step: 1
   /// </summary>
   public static void SetHorizontalPositionOfPaint2(BindableObject view, int? value) =>
      view.SetValue(HorizontalPositionOfPaint2Property, value);

   /// <summary>
   /// Expansion of inner and outer space of glyphs.
   /// <br/>Default: 0 Min: 0 Max: 100 Step: 0.1
   /// </summary>
   public static float? GetHyperExpansion(BindableObject view) => (float?)view.GetValue(HyperExpansionProperty);

   /// <summary>
   /// Expansion of inner and outer space of glyphs.
   /// <br/>Default: 0 Min: 0 Max: 100 Step: 0.1
   /// </summary>
   public static void SetHyperExpansion(BindableObject view, float? value) =>
      view.SetValue(HyperExpansionProperty, value);

   /// <summary>
   /// Adjusts overall design from formal and traditional (0%) to informal and unconventional (up to 100%).
   /// <br/>Default: 0 Min: 0 Max: 100 Step: 1
   /// </summary>
   public static int? GetInformality(BindableObject view) => (int?)view.GetValue(InformalityProperty);

   /// <summary>
   /// Adjusts overall design from formal and traditional (0%) to informal and unconventional (up to 100%).
   /// <br/>Default: 0 Min: 0 Max: 100 Step: 1
   /// </summary>
   public static void SetInformality(BindableObject view, int? value) => view.SetValue(InformalityProperty, value);

   /// <summary>
   /// A parametric axis for varying the height of the lowercase.
   /// <br/>Default: 500 Min: 0 Max: 1000 Step: 1
   /// </summary>
   public static int? GetLowercaseHeight(BindableObject view) => (int?)view.GetValue(LowercaseHeightProperty);

   /// <summary>
   /// A parametric axis for varying the height of the lowercase.
   /// <br/>Default: 500 Min: 0 Max: 1000 Step: 1
   /// </summary>
   public static void SetLowercaseHeight(BindableObject view, int? value) =>
      view.SetValue(LowercaseHeightProperty, value);

   /// <summary>
   /// Adjust the style from Proportional (natural widths, default) to Monospace (fixed width). With proportional spacing, each glyph takes up a unique amount of space on a line, while monospace is when all glyphs have the same total character width.
   /// <br/>Default: 0 Min: 0 Max: 1 Step: 0.01
   /// </summary>
   public static float? GetMonospace(BindableObject view) => (float?)view.GetValue(MonospaceProperty);

   /// <summary>
   /// Adjust the style from Proportional (natural widths, default) to Monospace (fixed width). With proportional spacing, each glyph takes up a unique amount of space on a line, while monospace is when all glyphs have the same total character width.
   /// <br/>Default: 0 Min: 0 Max: 1 Step: 0.01
   /// </summary>
   public static void SetMonospace(BindableObject view, float? value) => view.SetValue(MonospaceProperty, value);

   /// <summary>
   /// Letterforms morph: Changing in unconventional ways, that don't alter other attributes, like width or weight. The range from 0 to 60 can be understood as seconds.
   /// <br/>Default: 0 Min: 0 Max: 60 Step: 1
   /// </summary>
   public static int? GetMorph(BindableObject view) => (int?)view.GetValue(MorphProperty);

   /// <summary>
   /// Letterforms morph: Changing in unconventional ways, that don't alter other attributes, like width or weight. The range from 0 to 60 can be understood as seconds.
   /// <br/>Default: 0 Min: 0 Max: 60 Step: 1
   /// </summary>
   public static void SetMorph(BindableObject view, int? value) => view.SetValue(MorphProperty, value);

   /// <summary>
   /// Glyphs rotate left and right, negative values to the left and positive values to the right, in the X dimension.
   /// <br/>Default: 0 Min: -180 Max: 180 Step: 1
   /// </summary>
   public static int? GetRotationInX(BindableObject view) => (int?)view.GetValue(RotationInXProperty);

   /// <summary>
   /// Glyphs rotate left and right, negative values to the left and positive values to the right, in the X dimension.
   /// <br/>Default: 0 Min: -180 Max: 180 Step: 1
   /// </summary>
   public static void SetRotationInX(BindableObject view, int? value) => view.SetValue(RotationInXProperty, value);

   /// <summary>
   /// Glyphs rotate up and down, negative values tilt down and positive values tilt up, in the Y dimension.
   /// <br/>Default: 0 Min: -180 Max: 180 Step: 1
   /// </summary>
   public static int? GetRotationInY(BindableObject view) => (int?)view.GetValue(RotationInYProperty);

   /// <summary>
   /// Glyphs rotate up and down, negative values tilt down and positive values tilt up, in the Y dimension.
   /// <br/>Default: 0 Min: -180 Max: 180 Step: 1
   /// </summary>
   public static void SetRotationInY(BindableObject view, int? value) => view.SetValue(RotationInYProperty, value);

   /// <summary>
   /// Glyphs rotate left and right, negative values to the left and positive values to the right, in the Z dimension.
   /// <br/>Default: 0 Min: -180 Max: 180 Step: 1
   /// </summary>
   public static int? GetRotationInZ(BindableObject view) => (int?)view.GetValue(RotationInZProperty);

   /// <summary>
   /// Glyphs rotate left and right, negative values to the left and positive values to the right, in the Z dimension.
   /// <br/>Default: 0 Min: -180 Max: 180 Step: 1
   /// </summary>
   public static void SetRotationInZ(BindableObject view, int? value) => view.SetValue(RotationInZProperty, value);

   /// <summary>
   /// Adjust shapes from angular defaults (0%) to become increasingly rounded (up to 100%).
   /// <br/>Default: 0 Min: 0 Max: 100 Step: 1
   /// </summary>
   public static int? GetRoundness(BindableObject view) => (int?)view.GetValue(RoundnessProperty);

   /// <summary>
   /// Adjust shapes from angular defaults (0%) to become increasingly rounded (up to 100%).
   /// <br/>Default: 0 Min: 0 Max: 100 Step: 1
   /// </summary>
   public static void SetRoundness(BindableObject view, int? value) => view.SetValue(RoundnessProperty, value);

   /// <summary>
   /// Break up shapes into horizontal segments without any changes in overall width, letter spacing, or kerning, so there are no line breaks or page layout changes. Negative values make the scanlines thinner, and positive values make them thicker.
   /// <br/>Default: 0 Min: -100 Max: 100 Step: 1
   /// </summary>
   public static int? GetScanlines(BindableObject view) => (int?)view.GetValue(ScanlinesProperty);

   /// <summary>
   /// Break up shapes into horizontal segments without any changes in overall width, letter spacing, or kerning, so there are no line breaks or page layout changes. Negative values make the scanlines thinner, and positive values make them thicker.
   /// <br/>Default: 0 Min: -100 Max: 100 Step: 1
   /// </summary>
   public static void SetScanlines(BindableObject view, int? value) => view.SetValue(ScanlinesProperty, value);

   /// <summary>
   /// Adjusts the font's shadow length from no shadow visible (0 %) to a maximum shadow applied (100%) relative to each family design.
   /// <br/>Default: 50 Min: 0 Max: 100 Step: 0.1
   /// </summary>
   public static float? GetShadowLength(BindableObject view) => (float?)view.GetValue(ShadowLengthProperty);

   /// <summary>
   /// Adjusts the font's shadow length from no shadow visible (0 %) to a maximum shadow applied (100%) relative to each family design.
   /// <br/>Default: 50 Min: 0 Max: 100 Step: 0.1
   /// </summary>
   public static void SetShadowLength(BindableObject view, float? value) => view.SetValue(ShadowLengthProperty, value);

   /// <summary>
   /// Adjust shapes from angular or blunt default shapes (0%) to become increasingly sharped forms (up to 100%).
   /// <br/>Default: 0 Min: 0 Max: 100 Step: 1
   /// </summary>
   public static int? GetSharpness(BindableObject view) => (int?)view.GetValue(SharpnessProperty);

   /// <summary>
   /// Adjust shapes from angular or blunt default shapes (0%) to become increasingly sharped forms (up to 100%).
   /// <br/>Default: 0 Min: 0 Max: 100 Step: 1
   /// </summary>
   public static void SetSharpness(BindableObject view, int? value) => view.SetValue(SharpnessProperty, value);

   /// <summary>
   /// Modifies the size of a paint element going from an initial size (0) to positive values that increase the size (100%) or negative values that shrink it down (-100%). Reducing the size can create transparency.
   /// <br/>Default: 0 Min: -100 Max: 100 Step: 1
   /// </summary>
   public static int? GetSizeOfPaint1(BindableObject view) => (int?)view.GetValue(SizeOfPaint1Property);

   /// <summary>
   /// Modifies the size of a paint element going from an initial size (0) to positive values that increase the size (100%) or negative values that shrink it down (-100%). Reducing the size can create transparency.
   /// <br/>Default: 0 Min: -100 Max: 100 Step: 1
   /// </summary>
   public static void SetSizeOfPaint1(BindableObject view, int? value) => view.SetValue(SizeOfPaint1Property, value);

   /// <summary>
   /// Modifies the size of a paint element going from an initial size (0) to positive values that increase the size (100%) or negative values that shrink it down (-100%). Reducing the size can create transparency. Paint 2 is in front of Paint 1.
   /// <br/>Default: 0 Min: -100 Max: 100 Step: 1
   /// </summary>
   public static int? GetSizeOfPaint2(BindableObject view) => (int?)view.GetValue(SizeOfPaint2Property);

   /// <summary>
   /// Modifies the size of a paint element going from an initial size (0) to positive values that increase the size (100%) or negative values that shrink it down (-100%). Reducing the size can create transparency. Paint 2 is in front of Paint 1.
   /// <br/>Default: 0 Min: -100 Max: 100 Step: 1
   /// </summary>
   public static void SetSizeOfPaint2(BindableObject view, int? value) => view.SetValue(SizeOfPaint2Property, value);

   /// <summary>
   /// Adjust letterforms to become more and more soft and rounded.
   /// <br/>Default: 0 Min: 0 Max: 100 Step: 0.1
   /// </summary>
   public static float? GetSoftness(BindableObject view) => (float?)view.GetValue(SoftnessProperty);

   /// <summary>
   /// Adjust letterforms to become more and more soft and rounded.
   /// <br/>Default: 0 Min: 0 Max: 100 Step: 0.1
   /// </summary>
   public static void SetSoftness(BindableObject view, float? value) => view.SetValue(SoftnessProperty, value);

   /// <summary>
   /// Adjusts the overall letter spacing of a font. The range is a relative percentage change from the family's default spacing, so the default value is 0.
   /// <br/>Default: 0 Min: -100 Max: 100 Step: 0.1
   /// </summary>
   public static float? GetSpacing(BindableObject view) => (float?)view.GetValue(SpacingProperty);

   /// <summary>
   /// Adjusts the overall letter spacing of a font. The range is a relative percentage change from the family's default spacing, so the default value is 0.
   /// <br/>Default: 0 Min: -100 Max: 100 Step: 0.1
   /// </summary>
   public static void SetSpacing(BindableObject view, float? value) => view.SetValue(SpacingProperty, value);

   /// <summary>
   /// A parametric axis for varying thick stroke weights, such as stems.
   /// <br/>Default: 88 Min: -1000 Max: 2000 Step: 1
   /// </summary>
   public static int? GetThickStroke(BindableObject view) => (int?)view.GetValue(ThickStrokeProperty);

   /// <summary>
   /// A parametric axis for varying thick stroke weights, such as stems.
   /// <br/>Default: 88 Min: -1000 Max: 2000 Step: 1
   /// </summary>
   public static void SetThickStroke(BindableObject view, int? value) => view.SetValue(ThickStrokeProperty, value);

   /// <summary>
   /// A parametric axis for varying thin stroke weights, such as bars and hairlines.
   /// <br/>Default: 116 Min: -1000 Max: 2000 Step: 1
   /// </summary>
   public static int? GetThinStroke(BindableObject view) => (int?)view.GetValue(ThinStrokeProperty);

   /// <summary>
   /// A parametric axis for varying thin stroke weights, such as bars and hairlines.
   /// <br/>Default: 116 Min: -1000 Max: 2000 Step: 1
   /// </summary>
   public static void SetThinStroke(BindableObject view, int? value) => view.SetValue(ThinStrokeProperty, value);

   /// <summary>
   /// A parametric axis for varying the heights of uppercase letterforms.
   /// <br/>Default: 725 Min: 0 Max: 1000 Step: 1
   /// </summary>
   public static int? GetUppercaseHeight(BindableObject view) => (int?)view.GetValue(UppercaseHeightProperty);

   /// <summary>
   /// A parametric axis for varying the heights of uppercase letterforms.
   /// <br/>Default: 725 Min: 0 Max: 1000 Step: 1
   /// </summary>
   public static void SetUppercaseHeight(BindableObject view, int? value) =>
      view.SetValue(UppercaseHeightProperty, value);

   /// <summary>
   /// Align glyphs elements from their default position (0%), usually the baseline, to an upper (100%) or lower (-100%) position.
   /// <br/>Default: 0 Min: -100 Max: 100 Step: 1
   /// </summary>
   public static int? GetVerticalElementAlignment(BindableObject view) =>
      (int?)view.GetValue(VerticalElementAlignmentProperty);

   /// <summary>
   /// Align glyphs elements from their default position (0%), usually the baseline, to an upper (100%) or lower (-100%) position.
   /// <br/>Default: 0 Min: -100 Max: 100 Step: 1
   /// </summary>
   public static void SetVerticalElementAlignment(BindableObject view, int? value) =>
      view.SetValue(VerticalElementAlignmentProperty, value);

   /// <summary>
   /// The axis extends glyphs in the Y dimension, such as the Cap Height, Ascender and Descender lengths. This is a relative axis, starting at 0% and going to the typeface's individual maximum extent at 100%.
   /// <br/>Default: 0 Min: 0 Max: 100 Step: 1
   /// </summary>
   public static int? GetVerticalExtension(BindableObject view) => (int?)view.GetValue(VerticalExtensionProperty);

   /// <summary>
   /// The axis extends glyphs in the Y dimension, such as the Cap Height, Ascender and Descender lengths. This is a relative axis, starting at 0% and going to the typeface's individual maximum extent at 100%.
   /// <br/>Default: 0 Min: 0 Max: 100 Step: 1
   /// </summary>
   public static void SetVerticalExtension(BindableObject view, int? value) =>
      view.SetValue(VerticalExtensionProperty, value);

   /// <summary>
   /// The position of the paint moves up and down. Negative values move down and positive values move up. Paint 1 is behind Paint 2.
   /// <br/>Default: 0 Min: -100 Max: 100 Step: 1
   /// </summary>
   public static int? GetVerticalPositionOfPaint1(BindableObject view) =>
      (int?)view.GetValue(VerticalPositionOfPaint1Property);

   /// <summary>
   /// The position of the paint moves up and down. Negative values move down and positive values move up. Paint 1 is behind Paint 2.
   /// <br/>Default: 0 Min: -100 Max: 100 Step: 1
   /// </summary>
   public static void SetVerticalPositionOfPaint1(BindableObject view, int? value) =>
      view.SetValue(VerticalPositionOfPaint1Property, value);

   /// <summary>
   /// The position of the paint moves up and down. Negative values move down and positive values move up. Paint 2 is in front of Paint 1.
   /// <br/>Default: 0 Min: -100 Max: 100 Step: 1
   /// </summary>
   public static int? GetVerticalPositionOfPaint2(BindableObject view) =>
      (int?)view.GetValue(VerticalPositionOfPaint2Property);

   /// <summary>
   /// The position of the paint moves up and down. Negative values move down and positive values move up. Paint 2 is in front of Paint 1.
   /// <br/>Default: 0 Min: -100 Max: 100 Step: 1
   /// </summary>
   public static void SetVerticalPositionOfPaint2(BindableObject view, int? value) =>
      view.SetValue(VerticalPositionOfPaint2Property, value);

   /// <summary>
   /// Expands and exaggerates details of a typeface to emphasize the personality. Understood in a percentage amount, it goes from a neutral state (0%) to a maximum level (100%).
   /// <br/>Default: 0 Min: 0 Max: 100 Step: 1
   /// </summary>
   public static int? GetVolume(BindableObject view) => (int?)view.GetValue(VolumeProperty);

   /// <summary>
   /// Expands and exaggerates details of a typeface to emphasize the personality. Understood in a percentage amount, it goes from a neutral state (0%) to a maximum level (100%).
   /// <br/>Default: 0 Min: 0 Max: 100 Step: 1
   /// </summary>
   public static void SetVolume(BindableObject view, int? value) => view.SetValue(VolumeProperty, value);

   /// <summary>
   /// Toggle the substitution of wonky forms. 'Off' (0) maintains more conventional letterforms, while 'On' (1) maintains wonky letterforms, such as leaning stems in roman, or flagged ascenders in italic. These forms are also controlled by Optical Size.
   /// <br/>Default: 0 Min: 0 Max: 1 Step: 1
   /// </summary>
   public static bool? GetWonky(BindableObject view) => (bool?)view.GetValue(WonkyProperty);

   /// <summary>
   /// Toggle the substitution of wonky forms. 'Off' (0) maintains more conventional letterforms, while 'On' (1) maintains wonky letterforms, such as leaning stems in roman, or flagged ascenders in italic. These forms are also controlled by Optical Size.
   /// <br/>Default: 0 Min: 0 Max: 1 Step: 1
   /// </summary>
   public static void SetWonky(BindableObject view, bool? value) => view.SetValue(WonkyProperty, value);

   /// <summary>
   /// Axis that shows in a metaphoric way the effect of time on a chosen topic.
   /// <br/>Default: 2000 Min: -4000 Max: 4000 Step: 1
   /// </summary>
   public static int? GetYear(BindableObject view) => (int?)view.GetValue(YearProperty);

   /// <summary>
   /// Axis that shows in a metaphoric way the effect of time on a chosen topic.
   /// <br/>Default: 2000 Min: -4000 Max: 4000 Step: 1
   /// </summary>
   public static void SetYear(BindableObject view, int? value) => view.SetValue(YearProperty, value);


   private static void OnPropertyChanged(BindableObject bindable, object oldValue, object newValue)
   {
      if (!_initialized) return;
      _marked.GetOrCreateValue(bindable);
      switch (bindable)
      {
#if IOS || MACCATALYST || ANDROID || WINDOWS
         case BindableObject chrome when Helpers.ChromeSources.IsChrome(chrome):
            // NavigationPage, TabbedPage and its tab pages, ToolbarItem, SearchHandler.
            CustomNavigationChromeHandler.Apply(chrome);
            break;
         case Shell sh:
            CustomShellHandler.Apply(sh);
            CustomShellFlyoutItemHandler.EnsureShellHooked(sh);
            CustomNavigationChromeHandler.Apply(sh);
            break;
         case SwipeItem swipeItem:
            CustomSwipeItemHandler.Apply(swipeItem);
            break;
#if WINDOWS || IOS || MACCATALYST
         case MenuFlyoutItem menuItem:
            CustomMenuHandler.Apply(menuItem);
            break;
         case MenuBarItem menuBarItem:
            CustomMenuHandler.Apply(menuBarItem);
            break;
#endif
         case MenuItem mi:
            CustomShellFlyoutItemHandler.Apply(mi);
            break;
         case BaseShellItem shellItem:
            CustomShellFlyoutItemHandler.Apply(shellItem);
            break;
#endif
         case FontImageSource source:
            ApplyFontImageSource(source);
            break;
#if IOS || MACCATALYST || ANDROID || WINDOWS
         case Span span
            when span.Parent is FormattedString fs && fs.Parent is Label { Handler: ILabelHandler spanLh } spanLabel:
            _marked.GetOrCreateValue(spanLabel);
            CustomLabelHandler.ApplyToView(spanLh, spanLabel);
            break;
         case Label {Handler: ILabelHandler h} view:
            CustomLabelHandler.ApplyToView(h, view);
            break;
         case Editor {Handler:IEditorHandler h} view:
            CustomEditorHandler.Apply(h, view);
            break;
         case Entry {Handler:IEntryHandler h} view:
            CustomEntryHandler.Apply(h, view);
            break;
         case RadioButton {Handler:IRadioButtonHandler h} view:
            CustomRadioButtonHandler.Apply(h, view);
            break;
         case Button {Handler:IButtonHandler h} view:
            CustomButtonHandler.Apply(h, view);
            break;
         case DatePicker {Handler:IDatePickerHandler h} view:
            CustomDatePickerHandler.Apply(h, view);
            break;
         case TimePicker {Handler:ITimePickerHandler h} view:
            CustomTimePickerHandler.Apply(h, view);
            break;
         case Picker {Handler:IPickerHandler h} view:
            CustomPickerHandler.Apply(h, view);
            break;
         case SearchBar {Handler:ISearchBarHandler h} view:
            CustomSearchBarHandler.Apply(h, view);
            break;
#endif
      }
   }

   private static void ApplyFontImageSource(FontImageSource source)
   {
#if IOS || MACCATALYST || ANDROID || WINDOWS
      switch (source.Parent)
      {
         case ImageButton {Handler: IImageButtonHandler h} view:
            CustomFontImageSourceHandler.ApplyImageButton(h, view);
            break;
         case Button {Handler: IButtonHandler h} view:
            CustomFontImageSourceHandler.ApplyButton(h, view);
            break;
         case Image {Handler: IImageHandler h} view:
            CustomFontImageSourceHandler.ApplyImage(h, view);
            break;
#if IOS || MACCATALYST || ANDROID || WINDOWS
         case ToolbarItem:
         case Page:
         case null:
            // Toolbar item, tab page and Shell flyout icons (an icon is not always given a parent).
            CustomNavigationChromeHandler.Apply(source);
            break;
         case SwipeItem swipeItem:
            CustomSwipeItemHandler.Apply(swipeItem);
            break;
#if WINDOWS || IOS || MACCATALYST
         case MenuFlyoutItem menuItem:
            CustomMenuHandler.Apply(menuItem);
            break;
#endif
         case BaseShellItem:
         case MenuItem:
            CustomShellFlyoutItemHandler.ApplyShellIcon(source);
            break;
#endif
      }
#endif
   }
   
   private static BindableProperty.CoerceValueDelegate CoerceRange(string propertyName, float min, float max,
      float step, float valueDefault)
   {
      return (bindable, value) =>
      {
         if (value is null) return null;
         Validade((float)value, propertyName, min, max, step, valueDefault);
         return value;
      };
   }

   private static BindableProperty.CoerceValueDelegate CoerceRange(string propertyName, int min, int max, int step,
      int valueDefault)
   {
      return (bindable, value) =>
      {
         if (value is null) return null;
         Validade((int)value, propertyName, min, max, step, valueDefault);
         return value;
      };
   }

   private static void Validade(float value, string propertyName, float min, float max, float step, float valueDefault)
   {
      // NaN fails every comparison, so it must be rejected explicitly.
      if (float.IsNaN(value) || value < min || value > max)
         throw new ArgumentOutOfRangeException(
            propertyName,
            $"""
             [{propertyName}] Value out of range.
               Got:     {value}
               Range:   {min} – {max}
               Default: {valueDefault}
               Step:    {step}
             """);
   }

}
