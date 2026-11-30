#if WINDOWS
using System.Runtime.InteropServices;
using Microsoft.Graphics.Canvas;
using Microsoft.Graphics.Canvas.Text;
using Microsoft.Graphics.Canvas.UI.Xaml;
using Microsoft.Maui.Platform;
using Plugin.VariableFont.Helpers;
using WUTFontStyle = Windows.UI.Text.FontStyle;

namespace Plugin.VariableFont;

/// <summary>
/// Renders a <see cref="FontImageSource"/> glyph with its variable font axes applied.
/// </summary>
/// <remarks>
/// MAUI rasterizes FontImageSource on Windows with a Win2D <see cref="CanvasTextLayout"/>, which only
/// knows family, size, weight, stretch and style. The DirectWrite layout underneath it
/// (IDWriteTextLayout4, Windows 10 1903+) can take explicit values for any axis, so the glyph is
/// rendered the same way MAUI does, after setting every axis on that native layout. Where the
/// interface is not available only weight / width / italic / slant are applied.
/// </remarks>
internal static class WindowsGlyphRenderer
{
   private static readonly Guid IID_ICanvasResourceWrapperNative = new("5F10688D-EA55-4D55-A3B0-4DDB55C0C20A");
   private static readonly Guid IID_IDWriteTextLayout4 = new("05A9BF42-223F-4441-B5FB-8263685F55E9");

   // IUnknown (3) + IDWriteTextFormat (25) + IDWriteTextLayout (39) + IDWriteTextLayout1 (4)
   // + IDWriteTextLayout2 (9) + IDWriteTextLayout3 (4) = 84: SetFontAxisValues is the first
   // method IDWriteTextLayout4 adds.
   private const int SetFontAxisValuesSlot = 84;
   private const int GetNativeResourceSlot = 3;

   [StructLayout(LayoutKind.Sequential)]
   private struct DWRITE_FONT_AXIS_VALUE
   {
      public uint AxisTag;
      public float Value;
   }

   [StructLayout(LayoutKind.Sequential)]
   private struct DWRITE_TEXT_RANGE
   {
      public uint StartPosition;
      public uint Length;
   }

   [UnmanagedFunctionPointer(CallingConvention.StdCall)]
   private delegate int GetNativeResourceFn(IntPtr self, IntPtr device, float dpi, ref Guid iid, out IntPtr resource);

   [UnmanagedFunctionPointer(CallingConvention.StdCall)]
   private delegate int SetFontAxisValuesFn(IntPtr self, [In] DWRITE_FONT_AXIS_VALUE[] values, uint count, DWRITE_TEXT_RANGE range);

   private static bool? _isPackaged;

   /// <summary>Whether the last render could set the axes on the DirectWrite layout (for diagnostics and tests).</summary>
   internal static bool LastRenderAppliedAxes { get; private set; }

   /// <summary>The font size the glyph is rendered at, following the same rules as Android and iOS.</summary>
   internal static double EffectiveSize(FontImageSource source, double? sizeOverride, bool useVariableFontSize)
   {
      if (sizeOverride is > 0) return sizeOverride.Value;
      if (useVariableFontSize && VariableFont.GetFontSize(source) is > 0 and var vf) return vf;
      return source.Size > 0 ? source.Size : 30;
   }

   public static CanvasImageSource? Render(
      FontImageSource source,
      IMauiContext? context,
      double? sizeOverride = null,
      bool useVariableFontSize = true,
      Color? color = null)
   {
      if (string.IsNullOrEmpty(source.Glyph)) return null;

      var size = (float)EffectiveSize(source, sizeOverride, useVariableFontSize);
      var family = ResolveFontSource(FontHelper.FontFamily(source), size, context);
      var glyphColor = (color ?? source.Color ?? Colors.White).ToWindowsColor();
      var axes = VariationAxes.ToNumeric(VariationAxes.Collect(source));

      using var format = new CanvasTextFormat
      {
         FontSize = size,
         HorizontalAlignment = CanvasHorizontalAlignment.Center,
         VerticalAlignment = CanvasVerticalAlignment.Center,
         Options = CanvasDrawTextOptions.Default
      };
      if (!string.IsNullOrEmpty(family)) format.FontFamily = family;

      // Standard properties first: they pick the closest named instance even where the explicit
      // axis values below cannot be applied.
      foreach (var (tag, value) in axes)
      {
         switch (tag)
         {
            case "wght":
               format.FontWeight = new Windows.UI.Text.FontWeight { Weight = (ushort)Math.Clamp(value, 1f, 999f) };
               break;
            case "wdth":
               format.FontStretch = WindowsFontApplier<FontImageSource>.MapStretch(value);
               break;
            case "ital" when value >= 0.5f:
               format.FontStyle = WUTFontStyle.Italic;
               break;
            case "slnt" when value != 0 && format.FontStyle != WUTFontStyle.Italic:
               format.FontStyle = WUTFontStyle.Oblique;
               break;
         }
      }

      var device = CanvasDevice.GetSharedDevice();
      using var layout = new CanvasTextLayout(device, source.Glyph, format, 0, 0);
      LastRenderAppliedAxes = axes.Count > 0 && TrySetAxisValues(layout, device, axes, (uint)source.Glyph.Length);

      // Same layout as MAUI's FontImageSourceService: the glyph's draw bounds plus 1px padding.
      var bounds = layout.DrawBounds;
      var width = (float)Math.Max(1, bounds.Width + 2);
      var height = (float)Math.Max(1, bounds.Height + 2);

      var image = new CanvasImageSource(device, width, height, 96);
      using (var ds = image.CreateDrawingSession(Microsoft.UI.Colors.Transparent))
         ds.DrawTextLayout(layout, (float)(-bounds.X + 1), (float)(-bounds.Y + 1), glyphColor);

      return image;
   }

   private static bool TrySetAxisValues(CanvasTextLayout layout, CanvasDevice device, List<KeyValuePair<string, float>> axes, uint length)
   {
      IntPtr unknown = IntPtr.Zero, wrapper = IntPtr.Zero, deviceUnknown = IntPtr.Zero, dwLayout = IntPtr.Zero;
      try
      {
         unknown = WinRT.MarshalInspectable<object>.FromManaged(layout);
         if (Marshal.QueryInterface(unknown, in IID_ICanvasResourceWrapperNative, out wrapper) != 0) return false;

         deviceUnknown = WinRT.MarshalInspectable<object>.FromManaged(device);
         var getNative = Marshal.GetDelegateForFunctionPointer<GetNativeResourceFn>(Slot(wrapper, GetNativeResourceSlot));
         var iid = IID_IDWriteTextLayout4;
         if (getNative(wrapper, deviceUnknown, 0, ref iid, out dwLayout) != 0 || dwLayout == IntPtr.Zero) return false;

         var values = new DWRITE_FONT_AXIS_VALUE[axes.Count];
         for (var i = 0; i < axes.Count; i++)
            values[i] = new DWRITE_FONT_AXIS_VALUE { AxisTag = VariationAxes.ToTag(axes[i].Key), Value = axes[i].Value };

         var setAxes = Marshal.GetDelegateForFunctionPointer<SetFontAxisValuesFn>(Slot(dwLayout, SetFontAxisValuesSlot));
         return setAxes(dwLayout, values, (uint)values.Length, new DWRITE_TEXT_RANGE { StartPosition = 0, Length = length }) == 0;
      }
      catch (Exception ex)
      {
         System.Diagnostics.Debug.WriteLine($"[VariableFont] Could not set font axes on the DirectWrite layout: {ex.Message}");
         return false;
      }
      finally
      {
         if (dwLayout != IntPtr.Zero) Marshal.Release(dwLayout);
         if (deviceUnknown != IntPtr.Zero) Marshal.Release(deviceUnknown);
         if (wrapper != IntPtr.Zero) Marshal.Release(wrapper);
         if (unknown != IntPtr.Zero) Marshal.Release(unknown);
      }
   }

   private static IntPtr Slot(IntPtr comObject, int index) =>
      Marshal.ReadIntPtr(Marshal.ReadIntPtr(comObject), index * IntPtr.Size);

   /// <summary>The Win2D font family string for a MAUI font alias, resolved like MAUI's FontImageSourceService.</summary>
   internal static string? ResolveFontSource(string? alias, double size, IMauiContext? context)
   {
      var fontManager = context?.Services?.GetService<IFontManager>()
         ?? IPlatformApplication.Current?.Services?.GetService<IFontManager>();
      if (fontManager is null) return alias;

      string source;
      try
      {
         source = fontManager.GetFontFamily(Microsoft.Maui.Font.OfSize(alias, size)).Source;
      }
      catch
      {
         return alias;
      }

      // CanvasTextFormat takes a single family; keep the one that belongs to the alias.
      var families = source.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
      if (families.Length > 1)
         source = families.FirstOrDefault(f => !string.IsNullOrEmpty(alias) && f.Contains(alias, StringComparison.Ordinal)) ?? families[0];

      return IsPackaged() ? source : ToUnpackagedSource(source);
   }

   // Unpackaged apps cannot resolve ms-appx:// URIs in Win2D; point at the copy next to the app.
   private static string ToUnpackagedSource(string source)
   {
      var hash = source.IndexOf('#', StringComparison.Ordinal);
      if (hash < 0) return source;

      var file = source[..hash];
      const string scheme = "ms-appx:///";
      var relative = file.StartsWith(scheme, StringComparison.OrdinalIgnoreCase) ? file[scheme.Length..] : file;
      if (Uri.TryCreate(relative, UriKind.Absolute, out var absolute) && absolute.IsFile) return source;

      var path = Path.Combine(AppContext.BaseDirectory, Uri.UnescapeDataString(relative).Replace('/', Path.DirectorySeparatorChar));
      return File.Exists(path) ? new Uri(path).AbsoluteUri + source[hash..] : source;
   }

   private static bool IsPackaged()
   {
      if (_isPackaged is { } known) return known;
      try
      {
         _ = Windows.ApplicationModel.Package.Current.Id;
         _isPackaged = true;
      }
      catch
      {
         _isPackaged = false;
      }
      return _isPackaged.Value;
   }
}
#endif
