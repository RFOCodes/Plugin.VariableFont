#if ANDROID
using Microsoft.Maui.Handlers;

namespace Plugin.VariableFont;

[System.Runtime.Versioning.SupportedOSPlatform("android26.0")]
public static partial class CustomPickerHandler
{
   private static readonly Action<IPickerHandler, Picker> _apply =
      HandlerMapper.Register<IPicker, IPickerHandler, Picker>(
         Microsoft.Maui.Handlers.PickerHandler.Mapper,
         "VariablePickerSettings",
         h => h.PlatformView as Android.Widget.TextView);

   public static void Settings() { }
   public static void Apply(IPickerHandler handler, Picker view) => _apply(handler, view);
}
#endif