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

   // Explicit static constructor: without it the class is beforefieldinit and the runtime may defer the
   // field initializer until the field is read (CoreCLR on .NET 11 Android does), so Settings() would
   // return without registering the mapping.
   static CustomDatePickerHandler() { }

   public static void Settings() { }
   public static void Apply(IDatePickerHandler handler, DatePicker view) => _apply(handler, view);
}
#endif