#if IOS || MACCATALYST
using Microsoft.Maui.Handlers;
using Microsoft.Maui.Platform;

namespace Plugin.VariableFont;

public static partial class CustomFontImageSourceHandler
{

   private static UIKit.UIImage? CreateImage(FontImageSource source)
   {
      if (string.IsNullOrEmpty(source.Glyph))
         return null;
      
      var image = GlyphHelper.RenderVariableGlyph(
         glyph:      source.Glyph,
         fontFamily: source.FontFamily,
         color:      source.Color?.ToPlatform() ?? UIKit.UIColor.Black,
         scale:      UIKit.UIScreen.MainScreen.Scale,
         source:     source);

      return image?.ImageWithRenderingMode(UIKit.UIImageRenderingMode.AlwaysOriginal);
   }
   
   public static void Settings()
   {
      Microsoft.Maui.Handlers.ImageButtonHandler.Mapper.AppendToMapping("VariableFontImageSettings", (handler, view) =>
      {
         if (view.Source is not FontImageSource source) return;
         if (!VariableFont.HasAnyProperty(source)) return;
         if (!Helpers.FontFamilyValidator.Validate(source.FontFamily)) return;
         ApplyImageButton(handler, (ImageButton)view);
      });

      Microsoft.Maui.Handlers.ImageHandler.Mapper.AppendToMapping("VariableFontImageSettings", (handler, view) =>
      {
         if (view.Source is not FontImageSource source) return;
         if (!VariableFont.HasAnyProperty(source)) return;
         if (!Helpers.FontFamilyValidator.Validate(source.FontFamily)) return;
         ApplyImage(handler, (Image)view);
      });

      Microsoft.Maui.Handlers.ButtonHandler.Mapper.AppendToMapping(
         nameof(Microsoft.Maui.Controls.Button.ImageSource),
         (handler, view) =>
         {
            if (view is not Microsoft.Maui.Controls.Button button) return;
            if (button.ImageSource is not FontImageSource source) return;
            if (!VariableFont.HasAnyProperty(source)) return;
            if (!Helpers.FontFamilyValidator.Validate(source.FontFamily)) return;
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
   }
   
}
#endif