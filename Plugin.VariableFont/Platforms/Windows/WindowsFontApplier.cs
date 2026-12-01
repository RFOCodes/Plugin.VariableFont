#if WINDOWS
using System.Globalization;
using Microsoft.Maui;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Documents;
using Plugin.VariableFont.Converters;
using Plugin.VariableFont.Helpers;
using WUTFontWeight = Windows.UI.Text.FontWeight;
using WUTFontStretch = Windows.UI.Text.FontStretch;
using WUTFontStyle = Windows.UI.Text.FontStyle;
using WFontFamily = Microsoft.UI.Xaml.Media.FontFamily;

namespace Plugin.VariableFont;

// WinUI 3 renders text through DirectWrite, which interpolates a variable font
// along the wght / wdth / ital / slnt axes when the standard FontWeight,
// FontStretch and FontStyle properties are set. There is no public XAML API for
// arbitrary custom axes, so only those four are applied here; everything else is
// reported once via WindowsAxisWarner.
internal static class WindowsFontApplier<T> where T : BindableObject
{
   private readonly record struct Resolved(
      WFontFamily? Family,
      double? Size,
      WUTFontWeight? Weight,
      WUTFontStretch? Stretch,
      WUTFontStyle? Style);

   public static void Apply(T source, FrameworkElement platformView, IMauiContext? context = null)
   {
      WindowsAxisWarner.WarnUnsupported(source);
      var r = Resolve(source, context);

      switch (platformView)
      {
         case TextBlock tb:
            if (r.Family is not null) tb.FontFamily = r.Family;
            if (r.Size is { } sz) tb.FontSize = sz;
            if (r.Weight is { } w) tb.FontWeight = w;
            if (r.Stretch is { } st) tb.FontStretch = st;
            if (r.Style is { } sy) tb.FontStyle = sy;
            break;

         case Control c:
            if (r.Family is not null) c.FontFamily = r.Family;
            if (r.Size is { } csz) c.FontSize = csz;
            if (r.Weight is { } cw) c.FontWeight = cw;
            if (r.Stretch is { } cst) c.FontStretch = cst;
            if (r.Style is { } csy) c.FontStyle = csy;
            break;
      }
   }

   /// <summary>
   /// Like <see cref="Apply"/> for a TextBlock, but only writes the properties whose value differs.
   /// Used by the Shell chrome pass, which runs after layout: rewriting equal values (a new FontFamily
   /// instance in particular) would invalidate the layout and loop.
   /// </summary>
   internal static void ApplyIfChanged(T source, TextBlock tb, IMauiContext? context = null, double? sizeOverride = null)
   {
      WindowsAxisWarner.WarnUnsupported(source);
      var r = Resolve(source, context);
      if (sizeOverride is > 0) r = r with { Size = sizeOverride };

      if (r.Family is not null && tb.FontFamily?.Source != r.Family.Source) tb.FontFamily = r.Family;
      if (r.Size is { } sz && tb.FontSize != sz) tb.FontSize = sz;
      if (r.Weight is { } w && tb.FontWeight.Weight != w.Weight) tb.FontWeight = w;
      if (r.Stretch is { } st && tb.FontStretch != st) tb.FontStretch = st;
      if (r.Style is { } sy && tb.FontStyle != sy) tb.FontStyle = sy;
   }

   /// <inheritdoc cref="ApplyIfChanged(T, TextBlock, IMauiContext?, double?)"/>
   internal static void ApplyIfChanged(T source, Control control, IMauiContext? context = null)
   {
      WindowsAxisWarner.WarnUnsupported(source);
      var r = Resolve(source, context);

      if (r.Family is not null && control.FontFamily?.Source != r.Family.Source) control.FontFamily = r.Family;
      if (r.Size is { } sz && control.FontSize != sz) control.FontSize = sz;
      if (r.Weight is { } w && control.FontWeight.Weight != w.Weight) control.FontWeight = w;
      if (r.Stretch is { } st && control.FontStretch != st) control.FontStretch = st;
      if (r.Style is { } sy && control.FontStyle != sy) control.FontStyle = sy;
   }

   public static void ApplyToTextElement(T source, TextElement element, IMauiContext? context = null)
   {
      WindowsAxisWarner.WarnUnsupported(source);
      var r = Resolve(source, context);

      if (r.Family is not null) element.FontFamily = r.Family;
      if (r.Size is { } sz) element.FontSize = sz;
      if (r.Weight is { } w) element.FontWeight = w;
      if (r.Stretch is { } st) element.FontStretch = st;
      if (r.Style is { } sy) element.FontStyle = sy;
   }

   private static Resolved Resolve(T source, IMauiContext? context)
   {
      WFontFamily? family = null;
      var vfFamily = VariableFont.GetFontFamily(source);
      if (!string.IsNullOrEmpty(vfFamily))
         family = ResolveFontFamily(vfFamily, context);

      double? size = VariableFont.GetFontSize(source) is double d && d > 0 ? d : null;

      WUTFontWeight? weight = ResolveWeight(source) is float fw
         ? new WUTFontWeight { Weight = (ushort)Math.Clamp(fw, 1f, 999f) }
         : null;

      WUTFontStretch? stretch = ResolveWidth(source) is float fwd
         ? MapStretch(fwd)
         : null;

      WUTFontStyle? style = ResolveStyle(source);

      return new Resolved(family, size, weight, stretch, style);
   }

   private static WFontFamily? ResolveFontFamily(string family, IMauiContext? context)
   {
      var fontManager = context?.Services?.GetService<IFontManager>()
         ?? IPlatformApplication.Current?.Services?.GetService<IFontManager>();

      if (fontManager is null) return null;
      try
      {
         return fontManager.GetFontFamily(Microsoft.Maui.Font.OfSize(family, 14));
      }
      catch
      {
         return null;
      }
   }

   private static WUTFontStyle? ResolveStyle(T source)
   {
      var italic = VariableFont.GetItalic(source);
      if (italic == true) return WUTFontStyle.Italic;

      var slant = VariableFont.GetSlant(source);
      if (slant is { } s && s != 0) return WUTFontStyle.Oblique;

      if (italic == false) return WUTFontStyle.Normal;
      return null;
   }

   // Maps an OpenType wdth value (25–200) to the nearest WinUI FontStretch bucket.
   internal static WUTFontStretch MapStretch(float width) => width switch
   {
      <= 56f => WUTFontStretch.UltraCondensed,   // 50
      <= 68f => WUTFontStretch.ExtraCondensed,   // 62.5
      <= 81f => WUTFontStretch.Condensed,        // 75
      <= 93f => WUTFontStretch.SemiCondensed,    // 87.5
      <= 106f => WUTFontStretch.Normal,          // 100
      <= 118f => WUTFontStretch.SemiExpanded,    // 112.5
      <= 137f => WUTFontStretch.Expanded,        // 125
      <= 175f => WUTFontStretch.ExtraExpanded,   // 150
      _ => WUTFontStretch.UltraExpanded          // 200
   };

   private static float? ResolveWeight(T source) => VariationAxisStringBuilder.ResolveWeight(VariableFont.GetWeight(source));

   private static float? ResolveWidth(T source) => VariationAxisStringBuilder.ResolveWidth(VariableFont.GetWidth(source));
}
#endif
