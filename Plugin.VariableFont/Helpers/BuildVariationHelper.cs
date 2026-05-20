#if IOS || MACCATALYST
using System.Globalization;
using Plugin.VariableFont.Converters;
using System.Diagnostics;
using Foundation;

namespace Plugin.VariableFont.Helpers;

public static class BuildVariationHelper<T> where T: BindableObject
{
   
   public static readonly NSString VariationKey = new("NSCTFontVariationAttribute");
   private static readonly int _fillTag = GetTag.Get("FILL");
   private static readonly int _wghtTag = GetTag.Get("wght");
   private static readonly int _wdthTag = GetTag.Get("wdth");
   private static readonly int _gradTag = GetTag.Get("GRAD");
   private static readonly int _opszTag = GetTag.Get("opsz");
   private static readonly int _slntTag = GetTag.Get("slnt");
   private static readonly int _crsvTag = GetTag.Get("CRSV");
   private static readonly int _elshTag = GetTag.Get("ELSH");
   private static readonly int _elxpTag = GetTag.Get("ELXP");
   private static readonly int _rondTag = GetTag.Get("ROND");
   private static readonly int _italTag = GetTag.Get("ital");
   private static readonly int _wonkTag = GetTag.Get("WONK");
   private static readonly int _arrrTag = GetTag.Get("ARRR");
   private static readonly int _ytasTag = GetTag.Get("YTAS");
   private static readonly int _bledTag = GetTag.Get("BLED");
   private static readonly int _bnceTag = GetTag.Get("BNCE");
   private static readonly int _caslTag = GetTag.Get("CASL");
   private static readonly int _ctrsTag = GetTag.Get("CTRS");
   private static readonly int _xtraTag = GetTag.Get("XTRA");
   private static readonly int _ytdeTag = GetTag.Get("YTDE");
   private static readonly int _ehltTag = GetTag.Get("EHLT");
   private static readonly int _elgrTag = GetTag.Get("ELGR");
   private static readonly int _edptTag = GetTag.Get("EDPT");
   private static readonly int _ytfiTag = GetTag.Get("YTFI");
   private static readonly int _flarTag = GetTag.Get("FLAR");
   private static readonly int _xelaTag = GetTag.Get("XELA");
   private static readonly int _xpn1Tag = GetTag.Get("XPN1");
   private static readonly int _xpn2Tag = GetTag.Get("XPN2");
   private static readonly int _hexpTag = GetTag.Get("HEXP");
   private static readonly int _infmTag = GetTag.Get("INFM");
   private static readonly int _ytlcTag = GetTag.Get("YTLC");
   private static readonly int _monoTag = GetTag.Get("MONO");
   private static readonly int _morfTag = GetTag.Get("MORF");
   private static readonly int _xrotTag = GetTag.Get("XROT");
   private static readonly int _yrotTag = GetTag.Get("YROT");
   private static readonly int _zrotTag = GetTag.Get("ZROT");
   private static readonly int _scanTag = GetTag.Get("SCAN");
   private static readonly int _shlnTag = GetTag.Get("SHLN");
   private static readonly int _shrpTag = GetTag.Get("SHRP");
   private static readonly int _szp1Tag = GetTag.Get("SZP1");
   private static readonly int _szp2Tag = GetTag.Get("SZP2");
   private static readonly int _softTag = GetTag.Get("SOFT");
   private static readonly int _spacTag = GetTag.Get("SPAC");
   private static readonly int _xopqTag = GetTag.Get("XOPQ");
   private static readonly int _yopqTag = GetTag.Get("YOPQ");
   private static readonly int _ytucTag = GetTag.Get("YTUC");
   private static readonly int _yelaTag = GetTag.Get("YELA");
   private static readonly int _yextTag = GetTag.Get("YEXT");
   private static readonly int _ypn1Tag = GetTag.Get("YPN1");
   private static readonly int _ypn2Tag = GetTag.Get("YPN2");
   private static readonly int _volmTag = GetTag.Get("VOLM");
   private static readonly int _yearTag = GetTag.Get("YEAR");
   //private static readonly Dictionary<int, Func<T, float?>> _axisResolvers;
   private static readonly Dictionary<int, (Func<T, float?> Resolver, string PropertyName)> _axisResolvers;

   static BuildVariationHelper()
   {
      _axisResolvers = BuildAxisResolvers();
   }

   public static NSMutableDictionary BuildVariationSettings(T source, string? fallbackFontFamily = null)
   {
      var returnValue = new NSMutableDictionary();

      //var fontFamily = FontHelper.FontFamily(source) ?? "-apple-system";
      var fontFamily = FontHelper.FontFamily(source) ?? fallbackFontFamily;

      /*
      var fontFamily = source switch
      {
         Label label => label.FontFamily,
         Span span => span.FontFamily,
         Button button => button.FontFamily,
         Entry entry => entry.FontFamily,
         Editor editor => editor.FontFamily,
         RadioButton rb => rb.FontFamily,
         FontImageSource fis => fis.FontFamily,
         SearchBar sb => sb.FontFamily,
         DatePicker dp => dp.FontFamily,
         TimePicker tp => tp.FontFamily,
         Picker picker => picker.FontFamily,
         Shell shell => VariableFont.GetFontFamily(shell),
         _ => null
      };

      if (string.IsNullOrEmpty(fontFamily))
         return returnValue;
      */
      
      if (string.IsNullOrEmpty(fontFamily))
         return returnValue;
      
      var ctFont = CTFont.GetCTFont(fontFamily, 16);

      if (ctFont is null)
         return returnValue;

      var axes = ctFont.GetVariationAxes();

      if (axes == null || axes.Length == 0)
         return returnValue;
      
      var supportedAxes = axes.ToDictionary(
         a => (int)a.Identifier,
         a => a
      );
      
      foreach (var (tag, (resolver, propertyName)) in _axisResolvers)
      {
         var value = resolver(source);

         if (value is null) continue;

         if (!supportedAxes.TryGetValue(tag, out var axis))
         {
            Debug.WriteLine($"[VariableFont] WARNING: '{fontFamily}' does not support 'VariableFont.{propertyName}'. Property will be ignored.");
            continue;
         }
         
         returnValue.Add(NSNumber.FromInt32(tag), NSNumber.FromFloat(value.Value));
      }

      if (supportedAxes.ContainsKey(_wghtTag))
      {
         if (!returnValue.ContainsKey(NSNumber.FromInt32(_wghtTag)))
         {
            var defaultWeight = supportedAxes.TryGetValue(_wghtTag, out var wghtAxis)
               ? (float)wghtAxis.DefaultValue
               : FontWeightConverter.ToFloat(FontWeight.Regular);
            
            returnValue.Add(NSNumber.FromInt32(_wghtTag), NSNumber.FromFloat(defaultWeight));
         }
      }
      
      return returnValue;
   }

   private static Dictionary<int, (Func<T, float?> Resolver, string PropertyName)> BuildAxisResolvers() =>
      new()
      {
         [_wghtTag] = (ResolveWeight, nameof(VariableFont.WeightProperty).Replace("Property", "")),
         [_wdthTag] = (ResolveWidth, nameof(VariableFont.WidthProperty).Replace("Property", "")),
         [_fillTag] = (s => VariableFont.GetFill(s) is bool b ? (b ? 1f : 0f) : null,
            nameof(VariableFont.FillProperty).Replace("Property", "")),
         [_opszTag] = (s => ToFloat(VariableFont.GetOpticalSize(s)),
            nameof(VariableFont.OpticalSizeProperty).Replace("Property", "")),
         [_gradTag] = (s => ToFloat(VariableFont.GetGrade(s)), nameof(VariableFont.GradeProperty).Replace("Property", "")),
         [_slntTag] = (s => ToFloat(VariableFont.GetSlant(s)), nameof(VariableFont.SlantProperty).Replace("Property", "")),
         [_crsvTag] = (s => ToFloat(VariableFont.GetCursive(s)), nameof(VariableFont.CursiveProperty).Replace("Property", "")),
         [_elshTag] = (s => ToFloat(VariableFont.GetElementShape(s)), nameof(VariableFont.ElementShapeProperty).Replace("Property", "")),
         [_elxpTag] =
            (s => ToFloat(VariableFont.GetElementExpansion(s)), nameof(VariableFont.ElementExpansionProperty).Replace("Property", "")),
         [_rondTag] = (s => ToFloat(VariableFont.GetRoundness(s)), nameof(VariableFont.RoundnessProperty).Replace("Property", "")),
         [_italTag] = (s => VariableFont.GetItalic(s) is bool i ? (i ? 1f : 0f) : null,
            nameof(VariableFont.ItalicProperty).Replace("Property", "")),
         [_wonkTag] = (s => VariableFont.GetWonky(s) is bool w ? (w ? 1f : 0f) : null,
            nameof(VariableFont.WonkyProperty).Replace("Property", "")),
         [_arrrTag] = (s => ToFloat(VariableFont.GetARRetinalResolution(s)),
            nameof(VariableFont.ARRetinalResolutionProperty).Replace("Property", "")),
         [_ytasTag] = (s => ToFloat(VariableFont.GetAscenderHeight(s)),
            nameof(VariableFont.AscenderHeightProperty).Replace("Property", "")),
         [_bledTag] = (s => ToFloat(VariableFont.GetBleed(s)),
            nameof(VariableFont.BleedProperty).Replace("Property", "")),
         [_bnceTag] = (s => ToFloat(VariableFont.GetBounce(s)),
            nameof(VariableFont.BounceProperty).Replace("Property", "")),
         [_caslTag] = (s => ToFloat(VariableFont.GetCasual(s)),
            nameof(VariableFont.CasualProperty).Replace("Property", "")),
         [_ctrsTag] = (s => ToFloat(VariableFont.GetContrast(s)),
            nameof(VariableFont.ContrastProperty).Replace("Property", "")),
         [_xtraTag] = (s => ToFloat(VariableFont.GetCounterWidth(s)),
            nameof(VariableFont.CounterWidthProperty).Replace("Property", "")),
         [_ytdeTag] = (s => ToFloat(VariableFont.GetDescenderDepth(s)),
            nameof(VariableFont.DescenderDepthProperty).Replace("Property", "")),
#pragma warning disable CA1416
         [_ehltTag] = (s => ToFloat(VariableFont.GetEdgeHighlight(s)),
            nameof(VariableFont.EdgeHighlightProperty).Replace("Property", "")),
#pragma warning restore CA1416
         [_elgrTag] = (s => ToFloat(VariableFont.GetElementGrid(s)),
            nameof(VariableFont.ElementGridProperty).Replace("Property", "")),
#pragma warning disable CA1416
         [_edptTag] = (s => ToFloat(VariableFont.GetExtrusionDepth(s)),
            nameof(VariableFont.ExtrusionDepthProperty).Replace("Property", "")),
#pragma warning restore CA1416
         [_ytfiTag] = (s => ToFloat(VariableFont.GetFigureHeight(s)),
            nameof(VariableFont.FigureHeightProperty).Replace("Property", "")),
         [_flarTag] = (s => ToFloat(VariableFont.GetFlare(s)),
            nameof(VariableFont.FlareProperty).Replace("Property", "")),
         [_xelaTag] = (s => ToFloat(VariableFont.GetHorizontalElementAlignment(s)),
            nameof(VariableFont.HorizontalElementAlignmentProperty).Replace("Property", "")),
         [_xpn1Tag] = (s => ToFloat(VariableFont.GetHorizontalPositionOfPaint1(s)),
            nameof(VariableFont.HorizontalPositionOfPaint1Property).Replace("Property", "")),
         [_xpn2Tag] = (s => ToFloat(VariableFont.GetHorizontalPositionOfPaint2(s)),
            nameof(VariableFont.HorizontalPositionOfPaint2Property).Replace("Property", "")),
         [_hexpTag] = (s => ToFloat(VariableFont.GetHyperExpansion(s)),
            nameof(VariableFont.HyperExpansionProperty).Replace("Property", "")),
         [_infmTag] = (s => ToFloat(VariableFont.GetInformality(s)),
            nameof(VariableFont.InformalityProperty).Replace("Property", "")),
         [_ytlcTag] = (s => ToFloat(VariableFont.GetLowercaseHeight(s)),
            nameof(VariableFont.LowercaseHeightProperty).Replace("Property", "")),
         [_monoTag] = (s => ToFloat(VariableFont.GetMonospace(s)),
            nameof(VariableFont.MonospaceProperty).Replace("Property", "")),
         [_morfTag] = (s => ToFloat(VariableFont.GetMorph(s)),
            nameof(VariableFont.MorphProperty).Replace("Property", "")),
         [_xrotTag] = (s => ToFloat(VariableFont.GetRotationInX(s)),
            nameof(VariableFont.RotationInXProperty).Replace("Property", "")),
         [_yrotTag] = (s => ToFloat(VariableFont.GetRotationInY(s)),
            nameof(VariableFont.RotationInYProperty).Replace("Property", "")),
         [_zrotTag] = (s => ToFloat(VariableFont.GetRotationInZ(s)),
            nameof(VariableFont.RotationInZProperty).Replace("Property", "")),
         [_scanTag] = (s => ToFloat(VariableFont.GetScanlines(s)),
            nameof(VariableFont.ScanlinesProperty).Replace("Property", "")),
         [_shlnTag] = (s => ToFloat(VariableFont.GetShadowLength(s)),
            nameof(VariableFont.ShadowLengthProperty).Replace("Property", "")),
         [_shrpTag] = (s => ToFloat(VariableFont.GetSharpness(s)),
            nameof(VariableFont.SharpnessProperty).Replace("Property", "")),
         [_szp1Tag] = (s => ToFloat(VariableFont.GetSizeOfPaint1(s)),
            nameof(VariableFont.SizeOfPaint1Property).Replace("Property", "")),
         [_szp2Tag] = (s => ToFloat(VariableFont.GetSizeOfPaint2(s)),
            nameof(VariableFont.SizeOfPaint2Property).Replace("Property", "")),
         [_softTag] = (s => ToFloat(VariableFont.GetSoftness(s)),
            nameof(VariableFont.SoftnessProperty).Replace("Property", "")),
         [_spacTag] = (s => ToFloat(VariableFont.GetSpacing(s)),
            nameof(VariableFont.SpacingProperty).Replace("Property", "")),
         [_xopqTag] = (s => ToFloat(VariableFont.GetThickStroke(s)),
            nameof(VariableFont.ThickStrokeProperty).Replace("Property", "")),
         [_yopqTag] = (s => ToFloat(VariableFont.GetThinStroke(s)),
            nameof(VariableFont.ThinStrokeProperty).Replace("Property", "")),
         [_ytucTag] = (s => ToFloat(VariableFont.GetUppercaseHeight(s)),
            nameof(VariableFont.UppercaseHeightProperty).Replace("Property", "")),
         [_yelaTag] = (s => ToFloat(VariableFont.GetVerticalElementAlignment(s)),
            nameof(VariableFont.VerticalElementAlignmentProperty).Replace("Property", "")),
         [_yextTag] = (s => ToFloat(VariableFont.GetVerticalExtension(s)),
            nameof(VariableFont.VerticalExtensionProperty).Replace("Property", "")),
         [_ypn1Tag] = (s => ToFloat(VariableFont.GetVerticalPositionOfPaint1(s)),
            nameof(VariableFont.VerticalPositionOfPaint1Property).Replace("Property", "")),
         [_ypn2Tag] = (s => ToFloat(VariableFont.GetVerticalPositionOfPaint2(s)),
            nameof(VariableFont.VerticalPositionOfPaint2Property).Replace("Property", "")),
         [_volmTag] = (s => ToFloat(VariableFont.GetVolume(s)),
            nameof(VariableFont.VolumeProperty).Replace("Property", "")),
         [_yearTag] =
            (s => ToFloat(VariableFont.GetYear(s)), nameof(VariableFont.YearProperty).Replace("Property", "")),
      };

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

   private static float? ResolveOpticalSize(T source)
   {
      var size = VariableFont.GetOpticalSize(source);
      
      size ??= source switch
      {
         Label { FormattedText: null } label => (int)label.FontSize,
         Label label => (int)label.FontSize,
         Span span => (int)span.FontSize,
         RadioButton rb => (int)rb.FontSize,
         Button button => (int)button.FontSize,
         Entry entry => (int)entry.FontSize,
         FontImageSource fs => (int)fs.Size,
         _ => null
      };
      return ToFloat(size);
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