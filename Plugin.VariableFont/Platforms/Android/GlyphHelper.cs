#if ANDROID
using Plugin.VariableFont.Helpers;

namespace Plugin.VariableFont;

[System.Runtime.Versioning.SupportedOSPlatform("android26.0")]
public static class GlyphHelper
{
   public static Android.Graphics.Bitmap RenderVariableGlyph(
      string glyph,
      string? fontFamily,
      Android.Graphics.Color color,
      float density,
      FontImageSource source,
      double? sizeOverride = null,
      double? canvasSizeOverride = null,
      bool useVariableFontSize = true)
   {
      double pointSize;
      if (sizeOverride is > 0)
      {
         pointSize = sizeOverride.Value;
      }
      else if (useVariableFontSize && VariableFont.GetFontSize(source) is double vfSize && vfSize > 0)
      {
         pointSize = vfSize;
      }
      else
      {
         pointSize = source.Size > 0 ? source.Size : 14;
      }

      var paint = new Android.Graphics.Paint(Android.Graphics.PaintFlags.AntiAlias);
      paint.TextSize = (float)(pointSize * density);
      paint.Color = color;

      var effectiveFontFamily = Helpers.FontHelper.FontFamily(source) ?? fontFamily;

      // Without a font family there is nothing to vary: draw with the default typeface instead of
      // passing a null asset name down to the cache.
      if (!string.IsNullOrEmpty(effectiveFontFamily))
      {
         var assetManager = Android.App.Application.Context.Assets!;
         var assetName = FontAssetResolver.GetAssetName(effectiveFontFamily) ?? effectiveFontFamily;
         var variation = BuildVariationStringHelper<FontImageSource>.Build(source, effectiveFontFamily);
         paint.SetTypeface(TypefaceCache.Get(assetManager, assetName, variation));
      }

      glyph ??= string.Empty;

      var bounds = new Android.Graphics.Rect();
      paint.GetTextBounds(glyph, 0, glyph.Length, bounds);

      double canvasPointSize = canvasSizeOverride is > 0
         ? canvasSizeOverride.Value
         : pointSize;

      int width  = bounds.Width()  > 0 ? bounds.Width()  : (int)(pointSize * density);
      int height = bounds.Height() > 0 ? bounds.Height() : (int)(pointSize * density);
      int canvasWidth = Math.Max(width, (int)(canvasPointSize * density));
      int canvasHeight = Math.Max(height, (int)(canvasPointSize * density));

      var bitmap = Android.Graphics.Bitmap.CreateBitmap(
         canvasWidth, canvasHeight, Android.Graphics.Bitmap.Config.Argb8888!);

      var canvas = new Android.Graphics.Canvas(bitmap);
      float x = (canvasWidth - bounds.Width()) / 2f - bounds.Left;
      float y = (canvasHeight - bounds.Height()) / 2f - bounds.Top;
      canvas.DrawText(glyph, x, y, paint);

      return bitmap;
   }
}
#endif
