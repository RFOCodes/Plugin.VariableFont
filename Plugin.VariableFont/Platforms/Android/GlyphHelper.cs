#if ANDROID
using Plugin.VariableFont.Helpers;

namespace Plugin.VariableFont;

[System.Runtime.Versioning.SupportedOSPlatform("android26.0")]
public static class GlyphHelper
{
   public static Android.Graphics.Bitmap RenderVariableGlyph(
      string glyph,
      string fontFamily,
      Android.Graphics.Color color,
      float density,
      FontImageSource source)
   {
      // Priority: vf:VariableFont.FontSize → source.Size → 14 (default)
      double pointSize = VariableFont.GetFontSize(source) is double vfSize && vfSize > 0
         ? vfSize
         : source.Size > 0 ? source.Size : 14;

      var paint = new Android.Graphics.Paint(Android.Graphics.PaintFlags.AntiAlias);
      paint.TextSize = (float)(pointSize * density);
      paint.Color = color;

      // Priority: vf:VariableFont.FontFamily → native FontFamily parameter
      var effectiveFontFamily = Helpers.FontHelper.FontFamily(source) ?? fontFamily;

      var assetManager = Android.App.Application.Context.Assets!;
      var assetName = FontAssetResolver.GetAssetName(effectiveFontFamily) ?? effectiveFontFamily;
      var variation = BuildVariationStringHelper<FontImageSource>.Build(source, effectiveFontFamily);

      var typeface = TypefaceCache.Get(assetManager, assetName, variation);
      paint.SetTypeface(typeface);

      var bounds = new Android.Graphics.Rect();
      paint.GetTextBounds(glyph, 0, glyph.Length, bounds);

      int width  = bounds.Width()  > 0 ? bounds.Width()  : (int)(pointSize * density);
      int height = bounds.Height() > 0 ? bounds.Height() : (int)(pointSize * density);

      var bitmap = Android.Graphics.Bitmap.CreateBitmap(
         width, height, Android.Graphics.Bitmap.Config.Argb8888!);

      var canvas = new Android.Graphics.Canvas(bitmap);
      canvas.DrawText(glyph, -bounds.Left, -bounds.Top, paint);

      return bitmap;
   }
}
#endif