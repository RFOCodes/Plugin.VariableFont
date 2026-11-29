#if IOS || MACCATALYST
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Handlers;

namespace Plugin.VariableFont;

public static partial class CustomRadioButtonHandler
{
   public static void Settings()
   {
      static void Mapped(IRadioButtonHandler handler, IRadioButton view)
      {
         if (view is not RadioButton radioButton)
            return;

         if (!VariableFont.HasAnyProperty(radioButton))
            return;

         var fontFamily = Helpers.FontHelper.FontFamily(radioButton);
         if (!Helpers.FontFamilyValidator.Validate(fontFamily))
            return;

         Apply(handler, radioButton);
      }

      // "Font" re-applies after MAUI resets the font on a runtime FontSize/FontAttributes change.
      Microsoft.Maui.Handlers.RadioButtonHandler.Mapper.AppendToMapping("VariableRadioButtonSettings", Mapped);
      Microsoft.Maui.Handlers.RadioButtonHandler.Mapper.AppendToMapping("Font", Mapped);
   }

   public static void Apply(IRadioButtonHandler handler, RadioButton radioButton)
   {
      var fontFamily = Helpers.FontHelper.FontFamily(radioButton);
      if (string.IsNullOrEmpty(fontFamily)) return;

      var label = Helpers.FindDescendant.Find<UIKit.UILabel>(handler.PlatformView);
      if (label is not null)
      {
         label.Font = CustomUIFontBuilder<RadioButton>.Build(radioButton, fontFamily);
         return;
      }

      var button = Helpers.FindDescendant.Find<UIKit.UIButton>(handler.PlatformView);
      if (button?.TitleLabel is not null)
         button.TitleLabel.Font = CustomUIFontBuilder<RadioButton>.Build(radioButton, fontFamily);
   }
}
#endif