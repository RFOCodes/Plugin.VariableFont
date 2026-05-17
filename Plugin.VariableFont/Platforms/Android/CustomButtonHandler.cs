#if ANDROID
using Microsoft.Maui.Handlers;

namespace Plugin.VariableFont;

[System.Runtime.Versioning.SupportedOSPlatform("android26.0")]
public static partial class CustomButtonHandler
{
   private static readonly Action<IButtonHandler, Button> _apply =
      HandlerMapper.Register<IButton, IButtonHandler, Button>(
         Microsoft.Maui.Handlers.ButtonHandler.Mapper,
         "VariableButtonSettings",
         h => h.PlatformView as Android.Widget.TextView);

   public static void Settings() { }
   public static void Apply(IButtonHandler handler, Button view) => _apply(handler, view);
}
#endif