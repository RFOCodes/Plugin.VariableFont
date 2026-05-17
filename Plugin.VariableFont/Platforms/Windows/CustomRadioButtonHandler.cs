#if WINDOWS
using Microsoft.Maui.Handlers;

namespace Plugin.VariableFont;

public static partial class CustomRadioButtonHandler
{
   private static readonly Action<IRadioButtonHandler, RadioButton> _apply =
      HandlerMapper.Register<IRadioButton, IRadioButtonHandler, RadioButton>(
         Microsoft.Maui.Handlers.RadioButtonHandler.Mapper,
         "Font");

   public static void Settings() { }
   public static void Apply(IRadioButtonHandler handler, RadioButton view) => _apply(handler, view);
}
#endif
