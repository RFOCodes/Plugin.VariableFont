#if IOS || MACCATALYST
using Microsoft.Maui.Handlers;

namespace Plugin.VariableFont;

public static partial class CustomTimePickerHandler
{
   private static readonly Action<ITimePickerHandler, TimePicker> _apply =
      HandlerMapper.Register<ITimePicker, ITimePickerHandler, TimePicker>(
         Microsoft.Maui.Handlers.TimePickerHandler.Mapper,
         "VariableTimePickerSettings",
         h => h.PlatformView.Font,
         (h, f) => h.PlatformView.Font = f);
   
   public static void Settings() { }

   public static void Apply(ITimePickerHandler handler, TimePicker view) => _apply(handler, view);
}
#endif