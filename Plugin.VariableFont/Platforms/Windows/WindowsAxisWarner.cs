#if WINDOWS
using System.Collections.Concurrent;

namespace Plugin.VariableFont.Helpers;

// WinUI 3 text controls only expose the wght (FontWeight), wdth (FontStretch) and
// ital/slnt (FontStyle) OpenType axes. Every other registered axis cannot be
// applied through the XAML text stack, so it is silently ignored — but we emit a
// one-time debug warning per axis (mirroring the Android FontAxisValidator and
// the MacCatalyst unsupported-control warning) so the behaviour is discoverable.
internal static class WindowsAxisWarner
{
   private static readonly ConcurrentDictionary<string, bool> _warned = new();

   public static void WarnUnsupported<T>(T source) where T : BindableObject
   {
      void Check(string name, bool hasValue)
      {
         if (hasValue && _warned.TryAdd(name, true))
            System.Diagnostics.Debug.WriteLine(
               $"[VariableFont] WARNING: 'VariableFont.{name}' is not supported on Windows and will be ignored. " +
               "Windows only supports Weight, Width, Italic and Slant.");
      }

      Check("OpticalSize", VariableFont.GetOpticalSize(source) is not null);
      Check("ARRetinalResolution", VariableFont.GetARRetinalResolution(source) is not null);
      Check("AscenderHeight", VariableFont.GetAscenderHeight(source) is not null);
      Check("Bleed", VariableFont.GetBleed(source) is not null);
      Check("Bounce", VariableFont.GetBounce(source) is not null);
      Check("Casual", VariableFont.GetCasual(source) is not null);
      Check("Contrast", VariableFont.GetContrast(source) is not null);
      Check("CounterWidth", VariableFont.GetCounterWidth(source) is not null);
      Check("Cursive", VariableFont.GetCursive(source) is not null);
      Check("DescenderDepth", VariableFont.GetDescenderDepth(source) is not null);
      Check("EdgeHighlight", VariableFont.GetEdgeHighlight(source) is not null);
      Check("ElementExpansion", VariableFont.GetElementExpansion(source) is not null);
      Check("ElementGrid", VariableFont.GetElementGrid(source) is not null);
      Check("ElementShape", VariableFont.GetElementShape(source) is not null);
      Check("ExtrusionDepth", VariableFont.GetExtrusionDepth(source) is not null);
      Check("FigureHeight", VariableFont.GetFigureHeight(source) is not null);
      Check("Fill", VariableFont.GetFill(source) is not null);
      Check("Flare", VariableFont.GetFlare(source) is not null);
      Check("Grade", VariableFont.GetGrade(source) is not null);
      Check("HorizontalElementAlignment", VariableFont.GetHorizontalElementAlignment(source) is not null);
      Check("HorizontalPositionOfPaint1", VariableFont.GetHorizontalPositionOfPaint1(source) is not null);
      Check("HorizontalPositionOfPaint2", VariableFont.GetHorizontalPositionOfPaint2(source) is not null);
      Check("HyperExpansion", VariableFont.GetHyperExpansion(source) is not null);
      Check("Informality", VariableFont.GetInformality(source) is not null);
      Check("LowercaseHeight", VariableFont.GetLowercaseHeight(source) is not null);
      Check("Monospace", VariableFont.GetMonospace(source) is not null);
      Check("Morph", VariableFont.GetMorph(source) is not null);
      Check("RotationInX", VariableFont.GetRotationInX(source) is not null);
      Check("RotationInY", VariableFont.GetRotationInY(source) is not null);
      Check("RotationInZ", VariableFont.GetRotationInZ(source) is not null);
      Check("Roundness", VariableFont.GetRoundness(source) is not null);
      Check("Scanlines", VariableFont.GetScanlines(source) is not null);
      Check("ShadowLength", VariableFont.GetShadowLength(source) is not null);
      Check("Sharpness", VariableFont.GetSharpness(source) is not null);
      Check("SizeOfPaint1", VariableFont.GetSizeOfPaint1(source) is not null);
      Check("SizeOfPaint2", VariableFont.GetSizeOfPaint2(source) is not null);
      Check("Softness", VariableFont.GetSoftness(source) is not null);
      Check("Spacing", VariableFont.GetSpacing(source) is not null);
      Check("ThickStroke", VariableFont.GetThickStroke(source) is not null);
      Check("ThinStroke", VariableFont.GetThinStroke(source) is not null);
      Check("UppercaseHeight", VariableFont.GetUppercaseHeight(source) is not null);
      Check("VerticalElementAlignment", VariableFont.GetVerticalElementAlignment(source) is not null);
      Check("VerticalExtension", VariableFont.GetVerticalExtension(source) is not null);
      Check("VerticalPositionOfPaint1", VariableFont.GetVerticalPositionOfPaint1(source) is not null);
      Check("VerticalPositionOfPaint2", VariableFont.GetVerticalPositionOfPaint2(source) is not null);
      Check("Volume", VariableFont.GetVolume(source) is not null);
      Check("Wonky", VariableFont.GetWonky(source) is not null);
      Check("Year", VariableFont.GetYear(source) is not null);
   }
}
#endif
