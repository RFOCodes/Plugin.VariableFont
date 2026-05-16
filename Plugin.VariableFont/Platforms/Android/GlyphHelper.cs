#if ANDROID
namespace Plugin.VariableFont;

public static class GlyphHelper
{
   private static Android.Graphics.Typeface? GetTypeface(string fontFamily)
   {
      var fontManager = IPlatformApplication.Current?.Services.GetService<IFontManager>();

      return fontManager?.GetTypeface(Microsoft.Maui.Font.OfSize(fontFamily, 0));
   }
   
   private static string GetFontAssetName(string fontFamily)
   {
      var registrar = IPlatformApplication.Current?.Services
         .GetService<IFontRegistrar>();

      return registrar?.GetFont(fontFamily) ?? fontFamily;
   }
   
   private static string BuildVariationSettings(FontImageSource source)
   {
      var weight = VariableFont.GetWeight(source);
      var width = VariableFont.GetWidth(source);
      var fill = VariableFont.GetFill(source);
      var size = VariableFont.GetOpticalSize(source);
      var grade = VariableFont.GetGrade(source);

      size ??= (int)source.Size;
      
      return FontVariationSettingsBuilder.CreateFontVariationSettings(weight, width, fill, size, grade);
   }
   
   public static Android.Graphics.Bitmap RenderVariableGlyph(
      string glyph,
      string fontFamily,
      Android.Graphics.Color color,
      float density,
      FontImageSource source)
   {
      var paint = new Android.Graphics.Paint(Android.Graphics.PaintFlags.AntiAlias);
      paint.TextSize = (float)(source.Size * density);
      paint.Color = color;
/*
      size = size switch
      {
         < 20 => 20,
         > 48 => 48,
         _ => size
      };
*/    
      var assetManager = Android.App.Application.Context.Assets!;
      
      var typeface = new Android.Graphics.Typeface.Builder(assetManager, GetFontAssetName(fontFamily))
         .SetFontVariationSettings(BuildVariationSettings(source))
         .Build();

      paint.SetTypeface(typeface);

      var bounds = new Android.Graphics.Rect();
      paint.GetTextBounds(glyph, 0, glyph.Length, bounds);

      int width  = bounds.Width()  > 0 ? bounds.Width()  : (int)(source.Size * density);
      int height = bounds.Height() > 0 ? bounds.Height() : (int)(source.Size * density);

      var bitmap = Android.Graphics.Bitmap.CreateBitmap(
         width, height, Android.Graphics.Bitmap.Config.Argb8888!);

      var canvas = new Android.Graphics.Canvas(bitmap);
      canvas.DrawText(glyph, -bounds.Left, -bounds.Top, paint);

      return bitmap;
   }
}
#endif