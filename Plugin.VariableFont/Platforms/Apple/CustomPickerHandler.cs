#if IOS || MACCATALYST
using Microsoft.Maui.Handlers;

namespace Plugin.VariableFont;

public static partial class CustomPickerHandler
{
   private static readonly Action<IPickerHandler, Picker> _apply =
      HandlerMapper.Register<IPicker, IPickerHandler, Picker>(
         Microsoft.Maui.Handlers.PickerHandler.Mapper,
         "VariablePickerSettings",
         h => h.PlatformView.Font,
         (h, f) => h.PlatformView.Font = f);
   
   // Explicit static constructor: without it the class is beforefieldinit and the runtime may defer the
   // field initializer until the field is read (CoreCLR on .NET 11 Android does), so Settings() would
   // return without registering the mapping.
   static CustomPickerHandler() { }

   public static void Settings() { }

   public static void Apply(IPickerHandler handler, Picker view) => _apply(handler, view);
}
#endif