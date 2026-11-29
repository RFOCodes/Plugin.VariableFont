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

      Microsoft.Maui.Handlers.ImageHandler.Mapper.AppendToMapping(
         nameof(Microsoft.Maui.Controls.Image.Source),
         (handler, view) =>
         {
            if (Android.OS.Build.VERSION.SdkInt < Android.OS.BuildVersionCodes.O) return;
            if (view is not Image image) return;
            if (image.Source is not FontImageSource source) return;
            if (!VariableFont.HasAnyProperty(source)) return;
            ApplyImage(handler, image);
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

      // Flyout item titles: fires when MAUI binds Label.Text during RecyclerView onBindViewHolder,
      // before the view is ever drawn — guarantees zero flash on first flyout open.
      // BindingContext of the flyout cell's Label is the ShellContent/MenuItem with vf: properties.
      Microsoft.Maui.Handlers.LabelHandler.Mapper.AppendToMapping(
         nameof(Microsoft.Maui.Controls.Label.Text),
         (handler, view) =>
         {
            if (Android.OS.Build.VERSION.SdkInt < Android.OS.BuildVersionCodes.O) return;
            if (view is not Label label) return;
            if (label.BindingContext is not BindableObject item) return;
            if (!VariableFont.HasAnyProperty(item)) return;
            var ctx = handler.PlatformView.Context ?? Android.App.Application.Context;
            var typeface = AndroidFontBuilder<BindableObject>.Build(item, ctx);
            if (typeface is null) return;
            handler.PlatformView.Typeface = typeface;
            var fontSize = VariableFont.GetFontSize(item);
            if (fontSize is double size && size > 0)
               handler.PlatformView.SetTextSize(Android.Util.ComplexUnitType.Sp, (float)size);
         });
   }

   public static void ApplyImageButton(IImageButtonHandler handler, ImageButton button)
   {
      if (button.Source is not FontImageSource source) return;
      if (string.IsNullOrEmpty(source.Glyph)) return;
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
      if (string.IsNullOrEmpty(source.Glyph)) return;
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
      if (string.IsNullOrEmpty(source.Glyph)) return;
      var context = handler.PlatformView.Context;
      if (context is null) return;

      var bitmap = GlyphHelper.RenderVariableGlyph(
         source.Glyph, source.FontFamily,
         ToAndroidColor(source.Color), context.Resources?.DisplayMetrics?.Density ?? 1f, source);
      handler.PlatformView.SetImageBitmap(bitmap);
      VariableFont._imageElementCache.AddOrUpdate(source, image);
      var vfSize = VariableFont.GetFontSize(source);
      var size = vfSize is > 0 ? vfSize.Value : source.Size > 0 ? source.Size : -1;
      if (size > 0)
      {
         MainThread.BeginInvokeOnMainThread(() =>
         {
            image.WidthRequest = size;
            image.HeightRequest = size;
         });
      }
   }

   internal static Android.Graphics.Drawables.BitmapDrawable? CreateVariableDrawable(
      FontImageSource source,
      double? sizeOverride = null,
      double? canvasSizeOverride = null,
      bool useVariableFontSize = true)
   {
      if (string.IsNullOrEmpty(source.Glyph)) return null;
      var context = Android.App.Application.Context;
      var density  = context.Resources?.DisplayMetrics?.Density ?? 1f;
      var bitmap   = GlyphHelper.RenderVariableGlyph(
         source.Glyph, source.FontFamily,
         ToAndroidColor(source.Color), density, source, sizeOverride, canvasSizeOverride, useVariableFontSize);
      return new Android.Graphics.Drawables.BitmapDrawable(context.Resources, bitmap);
   }

   internal static Android.Graphics.Drawables.BitmapDrawable? CreateTabBarDrawable(
      FontImageSource source,
      double? targetSize)
   {
      if (string.IsNullOrEmpty(source.Glyph)) return null;

      var context = Android.App.Application.Context;
      var baseSize = source.Size > 0 ? source.Size : 24;
      var renderSize = targetSize is > 0 ? targetSize.Value : baseSize;
      var canvasSize = renderSize < baseSize ? baseSize : renderSize;

      var bitmap = GlyphHelper.RenderVariableGlyph(
         source.Glyph,
         source.FontFamily,
         ToAndroidColor(source.Color),
         context.Resources?.DisplayMetrics?.Density ?? 1f,
         source,
         sizeOverride: renderSize,
         canvasSizeOverride: canvasSize,
         useVariableFontSize: false);

      return new Android.Graphics.Drawables.BitmapDrawable(context.Resources, bitmap);
   }

   internal static Android.Graphics.Color ToAndroidColor(Microsoft.Maui.Graphics.Color? color)
   {
      if (color is null)
         return Application.Current?.RequestedTheme == AppTheme.Dark
            ? Android.Graphics.Color.White
            : Android.Graphics.Color.Black;

      return Android.Graphics.Color.Argb(
         (int)(color.Alpha * 255),
         (int)(color.Red   * 255),
         (int)(color.Green * 255),
         (int)(color.Blue  * 255));
   }
}
#endif
