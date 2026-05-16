#if ANDROID
using Android.OS;
using Microsoft.Maui.Controls.PlatformConfiguration;
using Microsoft.Maui.Platform;

namespace Plugin.VariableFont;

[System.Runtime.Versioning.SupportedOSPlatform("android26.0")]
public static partial class CustomImageButtonHandler
{
   public static void Settings()
   {
      if (Build.VERSION.SdkInt < BuildVersionCodes.O)
         return;

      Microsoft.Maui.Handlers.ImageButtonHandler.Mapper.AppendToMapping("VariableFontImageSettings", (handler, view) =>
      {
         if (view.Source is not FontImageSource source) return;

         handler.PlatformView.Post(() =>
         {
            var bitmap = GlyphHelper.RenderVariableGlyph(
               glyph: source.Glyph,
               fontFamily: source.FontFamily,
               color: source.Color?.ToPlatform() ?? Android.Graphics.Color.Black,
               density: handler.PlatformView.Resources?.DisplayMetrics?.Density ?? 1f,
               source: source);

            var drawable = new Android.Graphics.Drawables.BitmapDrawable(
               handler.PlatformView.Resources, bitmap);

            handler.PlatformView.SetImageDrawable(drawable);
         });
      });
   }

}
#endif