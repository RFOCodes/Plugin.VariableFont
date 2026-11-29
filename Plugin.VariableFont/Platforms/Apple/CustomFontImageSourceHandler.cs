#if IOS || MACCATALYST
using Microsoft.Maui.Handlers;
using Microsoft.Maui.Platform;

namespace Plugin.VariableFont;

public static partial class CustomFontImageSourceHandler
{

   internal static UIKit.UIImage? CreateVariableImage(
      FontImageSource source,
      double? sizeOverride = null,
      bool useVariableFontSize = true) => CreateImage(source, sizeOverride, useVariableFontSize);

   private static UIKit.UIImage? CreateImage(
      FontImageSource source,
      double? sizeOverride = null,
      bool useVariableFontSize = true)
   {
      if (string.IsNullOrEmpty(source.Glyph))
         return null;

      var image = GlyphHelper.RenderVariableGlyph(
         glyph:      source.Glyph,
         fontFamily: Helpers.FontHelper.FontFamily(source),
         color:      source.Color?.ToPlatform() ?? DefaultIconColor(),
         scale:      UIKit.UIScreen.MainScreen.Scale,
         source:     source,
         sizeOverride: sizeOverride,
         useVariableFontSize: useVariableFontSize);

      return image?.ImageWithRenderingMode(UIKit.UIImageRenderingMode.AlwaysOriginal);
   }

   private static UIKit.UIColor DefaultIconColor() =>
      Application.Current?.RequestedTheme == AppTheme.Dark
         ? UIKit.UIColor.White
         : UIKit.UIColor.Black;
   
   public static void Settings()
   {
      Microsoft.Maui.Handlers.ImageButtonHandler.Mapper.AppendToMapping("VariableFontImageSettings", (handler, view) =>
      {
         if (view.Source is not FontImageSource source) return;
         if (!VariableFont.HasAnyProperty(source)) return;
         if (!Helpers.FontFamilyValidator.Validate(Helpers.FontHelper.FontFamily(source))) return;
         ApplyImageButton(handler, (ImageButton)view);
      });

      Microsoft.Maui.Handlers.ImageHandler.Mapper.AppendToMapping(
         nameof(Microsoft.Maui.Controls.Image.Source),
         (handler, view) =>
         {
            if (view is not Image image) return;
            if (image.Source is not FontImageSource source) return;
            if (!VariableFont.HasAnyProperty(source)) return;
            if (!Helpers.FontFamilyValidator.Validate(Helpers.FontHelper.FontFamily(source))) return;
            ApplyImage(handler, image);
         });

      Microsoft.Maui.Handlers.ButtonHandler.Mapper.AppendToMapping(
         nameof(Microsoft.Maui.Controls.Button.ImageSource),
         (handler, view) =>
         {
            if (view is not Microsoft.Maui.Controls.Button button) return;
            if (button.ImageSource is not FontImageSource source) return;
            if (!VariableFont.HasAnyProperty(source)) return;
            if (!Helpers.FontFamilyValidator.Validate(Helpers.FontHelper.FontFamily(source))) return;
            ApplyButton(handler, button);
         });
   }

   public static void ApplyButton(IButtonHandler handler, Button button)
   {
      if (button.ImageSource is not FontImageSource source) return;
      handler.PlatformView.SetImage(CreateImage(source), UIKit.UIControlState.Normal);
   }
   
   public static void ApplyImageButton(IImageButtonHandler handler, ImageButton button)
   {
      if (button.Source is not FontImageSource source) return;
      handler.PlatformView.SetImage(CreateImage(source), UIKit.UIControlState.Normal);
   }
   
   public static void ApplyImage(IImageHandler handler, Image image)
   {
      if (image.Source is not FontImageSource source) return;
      handler.PlatformView.Image = CreateImage(source);
      VariableFont._imageElementCache.AddOrUpdate(source, image);
      var vfSize = VariableFont.GetFontSize(source);
      var size = vfSize is > 0 ? vfSize.Value : source.Size > 0 ? source.Size : -1;
      if (size > 0)
      {
         // Defer so we run after UpdateFlyoutItemStyles (called from BindingContextChanged)
         // which resets WidthRequest/HeightRequest to MAUI's default 22pt via the item style.
         MainThread.BeginInvokeOnMainThread(() =>
         {
            image.WidthRequest = size;
            image.HeightRequest = size;
         });
      }
   }
   
}
#endif
