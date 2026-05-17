#if ANDROID
using Android.Graphics.Drawables;
using Microsoft.Maui.Handlers;

namespace Plugin.VariableFont;

[System.Runtime.Versioning.SupportedOSPlatform("android26.0")]
public static partial class CustomFontImageSourceHandler
{
   public static void Settings()
   {
      Microsoft.Maui.Handlers.ImageButtonHandler.Mapper.AppendToMapping("VariableFontImageSettings", (handler, view) =>
      {
         if (Android.OS.Build.VERSION.SdkInt < Android.OS.BuildVersionCodes.O) return;
         if (view.Source is not FontImageSource source) return;
         if (!VariableFont.HasAnyProperty(source)) return;
         ApplyImageButton(handler, (ImageButton)view);
      });

      Microsoft.Maui.Handlers.ImageHandler.Mapper.AppendToMapping("VariableFontImageSettings", (handler, view) =>
      {
         if (Android.OS.Build.VERSION.SdkInt < Android.OS.BuildVersionCodes.O) return;
         if (view.Source is not FontImageSource source) return;
         if (!VariableFont.HasAnyProperty(source)) return;
         ApplyImage(handler, (Image)view);
      });

      Microsoft.Maui.Handlers.ButtonHandler.Mapper.AppendToMapping(
         nameof(Microsoft.Maui.Controls.Button.ImageSource),
         (handler, view) =>
         {
            if (Android.OS.Build.VERSION.SdkInt < Android.OS.BuildVersionCodes.O) return;
            if (view is not Microsoft.Maui.Controls.Button button) return;
            if (button.ImageSource is not FontImageSource source) return;
            if (!VariableFont.HasAnyProperty(source)) return;
            ApplyButton(handler, button);
         });
   }

   public static void ApplyImageButton(IImageButtonHandler handler, ImageButton button)
   {
      if (button.Source is not FontImageSource source) return;
      var context = handler.PlatformView.Context;
      if (context is null) return;

      var bitmap = GlyphHelper.RenderVariableGlyph(
         source.Glyph, source.FontFamily,
         ToAndroidColor(source.Color), context.Resources?.DisplayMetrics?.Density ?? 1f, source);
      handler.PlatformView.SetImageBitmap(bitmap);
   }

   public static void ApplyButton(IButtonHandler handler, Microsoft.Maui.Controls.Button button)
   {
      if (button.ImageSource is not FontImageSource source) return;
      var context = handler.PlatformView.Context;
      if (context is null) return;

      var bitmap = GlyphHelper.RenderVariableGlyph(
         source.Glyph, source.FontFamily,
         ToAndroidColor(source.Color), context.Resources?.DisplayMetrics?.Density ?? 1f, source);

      // MAUI's ButtonHandler creates a MaterialButton whose image slot is `Icon`,
      // not compound drawables. SetCompoundDrawablesWithIntrinsicBounds is ignored
      // by MaterialButton's rendering pipeline.
      // Post() runs after MAUI's async MapImageSource completes so our Icon wins.
      var drawable = new BitmapDrawable(context.Resources, bitmap);
      handler.PlatformView.Post(() =>
      {
         if (handler.PlatformView is Google.Android.Material.Button.MaterialButton materialButton)
            materialButton.Icon = drawable;
         else
            handler.PlatformView.SetCompoundDrawablesWithIntrinsicBounds(drawable, null, null, null);
      });
   }

   public static void ApplyImage(IImageHandler handler, Image image)
   {
      if (image.Source is not FontImageSource source) return;
      var context = handler.PlatformView.Context;
      if (context is null) return;

      var bitmap = GlyphHelper.RenderVariableGlyph(
         source.Glyph, source.FontFamily,
         ToAndroidColor(source.Color), context.Resources?.DisplayMetrics?.Density ?? 1f, source);
      handler.PlatformView.SetImageBitmap(bitmap);
   }

   private static Android.Graphics.Color ToAndroidColor(Microsoft.Maui.Graphics.Color? color) =>
      color is null ? Android.Graphics.Color.Black
         : Android.Graphics.Color.Argb(
            (int)(color.Alpha * 255),
            (int)(color.Red   * 255),
            (int)(color.Green * 255),
            (int)(color.Blue  * 255));
}
#endif