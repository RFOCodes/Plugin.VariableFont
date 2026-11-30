#if IOS || MACCATALYST
using Microsoft.Maui.Handlers;

namespace Plugin.VariableFont;

public static partial class CustomButtonHandler
{
   private static readonly Action<IButtonHandler, Button> _apply =
      HandlerMapper.Register<IButton, IButtonHandler, Button>(
         Microsoft.Maui.Handlers.ButtonHandler.Mapper,
         "VariableButtonSettings",
         h => h.PlatformView?.TitleLabel?.Font,
         (h, f) => { if (h.PlatformView?.TitleLabel is { } lbl) lbl.Font = f; });
   
   // Explicit static constructor: without it the class is beforefieldinit and the runtime may defer the
   // field initializer until the field is read (CoreCLR on .NET 11 Android does), so Settings() would
   // return without registering the mapping.
   static CustomButtonHandler() { }

   public static void Settings() { }

   public static void Apply(IButtonHandler handler, Button view) => _apply(handler, view);
   
   /*
   public static void Settings()
   {
      Microsoft.Maui.Handlers.ButtonHandler.Mapper.AppendToMapping("VariableButtonSettings", (handler, view) =>
      {
         if (view is not Button button)
            return;

         if (!Helpers.FontFamilyValidator.Validate(button.FontFamily))
            return;

         Apply(handler, button);
      });
   }

   public static void Apply(IButtonHandler handler, Button button)
   {
      var fontName = handler.PlatformView?.TitleLabel?.Font?.Name ?? "-apple-system";
      handler.PlatformView?.TitleLabel?.Font = CustomUIFontBuilder<Button>.Build(button, fontName);
   }
   */
}
#endif