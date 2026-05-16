#if IOS || MACCATALYST
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Handlers;

namespace Plugin.VariableFont;

public static partial class CustomRadioButtonHandler
{
   public static void Settings()
   {
      Microsoft.Maui.Handlers.RadioButtonHandler.Mapper.AppendToMapping("VariableRadioButtonSettings",
         (handler, view) =>
         {
            if (view is not RadioButton radioButton)
               return;

            if (!Helpers.FontFamilyValidator.Validate(radioButton.FontFamily))
               return;

            Apply(handler, radioButton);
         });
   }

   public static void Apply(IRadioButtonHandler handler, RadioButton radioButton)
   {
      var fontFamily = radioButton.FontFamily;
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