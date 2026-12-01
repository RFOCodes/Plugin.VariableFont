#if IOS || MACCATALYST
using Microsoft.Maui.Handlers;

namespace Plugin.VariableFont;

public static partial class CustomTimePickerHandler
{
#if IOS
   private static readonly Action<ITimePickerHandler, TimePicker> _apply =
      HandlerMapper.Register<ITimePicker, ITimePickerHandler, TimePicker>(
         Microsoft.Maui.Handlers.TimePickerHandler.Mapper,
         "VariableTimePickerSettings",
         h => h.PlatformView.Font,
         (h, f) => h.PlatformView.Font = f);
#elif MACCATALYST
   private static readonly Action<ITimePickerHandler, TimePicker> _apply =
      HandlerMapper.RegisterSubviewFont<ITimePicker, ITimePickerHandler, TimePicker>(
         Microsoft.Maui.Handlers.TimePickerHandler.Mapper,
         "VariableTimePickerSettings");
#endif

   // Explicit static constructor: without it the class is beforefieldinit and the runtime may defer the
   // field initializer until the field is read (CoreCLR on .NET 11 Android does), so Settings() would
   // return without registering the mapping.
   static CustomTimePickerHandler() { }

   public static void Settings() { }

   public static void Apply(ITimePickerHandler handler, TimePicker view) => _apply(handler, view);
}
#endif