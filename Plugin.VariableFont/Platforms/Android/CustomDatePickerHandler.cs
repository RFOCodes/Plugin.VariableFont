#if ANDROID
using Microsoft.Maui.Handlers;

namespace Plugin.VariableFont;

[System.Runtime.Versioning.SupportedOSPlatform("android26.0")]
public static partial class CustomDatePickerHandler
{
   private static readonly Action<IDatePickerHandler, DatePicker> _apply =
      HandlerMapper.Register<IDatePicker, IDatePickerHandler, DatePicker>(
         Microsoft.Maui.Handlers.DatePickerHandler.Mapper,
         "VariableDatePickerSettings",
         h => h.PlatformView as Android.Widget.TextView);

   public static void Settings() { }
   public static void Apply(IDatePickerHandler handler, DatePicker view) => _apply(handler, view);
}
#endif