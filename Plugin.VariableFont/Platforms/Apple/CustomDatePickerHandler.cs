#if IOS || MACCATALYST
using Microsoft.Maui.Handlers;

namespace Plugin.VariableFont;

public static partial class CustomDatePickerHandler
{
#if IOS
   private static readonly Action<IDatePickerHandler, DatePicker> _apply =
      HandlerMapper.Register<IDatePicker, IDatePickerHandler, DatePicker>(
         Microsoft.Maui.Handlers.DatePickerHandler.Mapper,
         "VariableDatePickerSettings",
         h => h.PlatformView.Font,
         (h, f) => h.PlatformView.Font = f);
#elif MACCATALYST
   private static readonly Action<IDatePickerHandler, DatePicker> _apply =
      HandlerMapper.RegisterSubviewFont<IDatePicker, IDatePickerHandler, DatePicker>(
         Microsoft.Maui.Handlers.DatePickerHandler.Mapper,
         "VariableDatePickerSettings");
#endif

   // Explicit static constructor: without it the class is beforefieldinit and the runtime may defer the
   // field initializer until the field is read (CoreCLR on .NET 11 Android does), so Settings() would
   // return without registering the mapping.
   static CustomDatePickerHandler() { }

   public static void Settings() { }

   public static void Apply(IDatePickerHandler handler, DatePicker view) => _apply(handler, view);
}
#endif