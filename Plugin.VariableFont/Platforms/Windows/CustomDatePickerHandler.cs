#if WINDOWS
using Microsoft.Maui.Handlers;

namespace Plugin.VariableFont;

public static partial class CustomDatePickerHandler
{
   private static readonly Action<IDatePickerHandler, DatePicker> _apply =
      HandlerMapper.Register<IDatePicker, IDatePickerHandler, DatePicker>(
         Microsoft.Maui.Handlers.DatePickerHandler.Mapper,
         "Font");

   public static void Settings() { }
   public static void Apply(IDatePickerHandler handler, DatePicker view) => _apply(handler, view);
}
#endif
