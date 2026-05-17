#if WINDOWS
using System.Collections.Concurrent;
using Microsoft.Maui.Handlers;

namespace Plugin.VariableFont;

public static partial class CustomFontImageSourceHandler
{
   private static readonly ConcurrentDictionary<string, bool> _warned = new();

   private static void Warn()
   {
      if (_warned.TryAdd("fontimagesource", true))
         System.Diagnostics.Debug.WriteLine(
            "[VariableFont] WARNING: Variable Fonts on FontImageSource are not supported on Windows. " +
            "WinUI rasterizes FontImageSource through its own glyph pipeline, which exposes no font-axis hook.");
   }

   public static void Settings()
   {
      Microsoft.Maui.Handlers.ImageButtonHandler.Mapper.AppendToMapping("VariableFontImageSettings", (handler, view) =>
      {
         if (view.Source is not FontImageSource source) return;
         if (!VariableFont.HasAnyProperty(source)) return;
         ApplyImageButton(handler, (ImageButton)view);
      });

      Microsoft.Maui.Handlers.ImageHandler.Mapper.AppendToMapping("VariableFontImageSettings", (handler, view) =>
      {
         if (view.Source is not FontImageSource source) return;
         if (!VariableFont.HasAnyProperty(source)) return;
         ApplyImage(handler, (Image)view);
      });

      Microsoft.Maui.Handlers.ButtonHandler.Mapper.AppendToMapping(
         nameof(Microsoft.Maui.Controls.Button.ImageSource),
         (handler, view) =>
         {
            if (view is not Microsoft.Maui.Controls.Button button) return;
            if (button.ImageSource is not FontImageSource source) return;
            if (!VariableFont.HasAnyProperty(source)) return;
            ApplyButton(handler, button);
         });
   }

   public static void ApplyImageButton(IImageButtonHandler handler, ImageButton button)
   {
      if (button.Source is FontImageSource) Warn();
   }

   public static void ApplyButton(IButtonHandler handler, Microsoft.Maui.Controls.Button button)
   {
      if (button.ImageSource is FontImageSource) Warn();
   }

   public static void ApplyImage(IImageHandler handler, Image image)
   {
      if (image.Source is FontImageSource) Warn();
   }
}
#endif
