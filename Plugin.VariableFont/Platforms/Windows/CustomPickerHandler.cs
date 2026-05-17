#if WINDOWS
using Microsoft.Maui.Handlers;

namespace Plugin.VariableFont;

public static partial class CustomPickerHandler
{
   private static readonly Action<IPickerHandler, Picker> _apply =
      HandlerMapper.Register<IPicker, IPickerHandler, Picker>(
         Microsoft.Maui.Handlers.PickerHandler.Mapper,
         "Font");

   public static void Settings() { }
   public static void Apply(IPickerHandler handler, Picker view) => _apply(handler, view);
}
#endif
