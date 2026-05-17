#if WINDOWS
using Microsoft.Maui.Handlers;

namespace Plugin.VariableFont;

public static partial class CustomButtonHandler
{
   private static readonly Action<IButtonHandler, Button> _apply =
      HandlerMapper.Register<IButton, IButtonHandler, Button>(
         Microsoft.Maui.Handlers.ButtonHandler.Mapper,
         "Font");

   public static void Settings() { }
   public static void Apply(IButtonHandler handler, Button view) => _apply(handler, view);
}
#endif
