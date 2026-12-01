#if ANDROID
using Microsoft.Maui.Handlers;

namespace Plugin.VariableFont;

[System.Runtime.Versioning.SupportedOSPlatform("android26.0")]
public static partial class CustomRadioButtonHandler
{
   private static readonly Action<IRadioButtonHandler, RadioButton> _apply =
      HandlerMapper.Register<IRadioButton, IRadioButtonHandler, RadioButton>(
         Microsoft.Maui.Handlers.RadioButtonHandler.Mapper,
         "VariableRadioButtonSettings",
         h => h.PlatformView as Android.Widget.TextView);

   // Explicit static constructor: without it the class is beforefieldinit and the runtime may defer the
   // field initializer until the field is read (CoreCLR on .NET 11 Android does), so Settings() would
   // return without registering the mapping.
   static CustomRadioButtonHandler() { }

   public static void Settings() { }
   public static void Apply(IRadioButtonHandler handler, RadioButton view) => _apply(handler, view);
}
#endif