#if ANDROID
using Microsoft.Maui.Controls;
using Plugin.VariableFont.Helpers;
using System.Runtime.CompilerServices;

namespace Plugin.VariableFont;

[System.Runtime.Versioning.SupportedOSPlatform("android26.0")]
internal static class VariableFontWarmup
{
   private static readonly ConditionalWeakTable<Shell, object> _started = new();

   internal static void StartForShell(Shell shell)
   {
      if (Android.OS.Build.VERSION.SdkInt < Android.OS.BuildVersionCodes.O) return;
      if (_started.TryGetValue(shell, out _)) return;
      _started.GetOrCreateValue(shell);

      Task.Run(() => WarmShell(shell));
   }

   private static void WarmShell(Shell shell)
   {
      var context = Android.App.Application.Context;
      if (context?.Assets is null) return;

      WarmBindable(shell, context);

      foreach (var shellItem in shell.Items)
      {
         WarmBindable(shellItem, context);

         foreach (var shellSection in shellItem.Items)
         {
            WarmBindable(shellSection, context);

            foreach (var shellContent in shellSection.Items)
               WarmBindable(shellContent, context);
         }
      }

   }

   private static void WarmBindable(BindableObject bindable, Android.Content.Context context)
   {
      if (VariableFont.HasAnyProperty(bindable) && !string.IsNullOrEmpty(FontHelper.FontFamily(bindable)))
         _ = AndroidFontBuilder<BindableObject>.Build(bindable, context);

      switch (bindable)
      {
         case MenuItem { IconImageSource: FontImageSource source }:
            WarmFontImageSource(source);
            break;
         case BaseShellItem { Icon: FontImageSource source }:
            WarmFontImageSource(source);
            break;
      }
   }

   private static void WarmFontImageSource(FontImageSource source)
   {
      if (!VariableFont.HasAnyProperty(source)) return;
      if (string.IsNullOrEmpty(source.Glyph)) return;
      if (string.IsNullOrEmpty(FontHelper.FontFamily(source)) && string.IsNullOrEmpty(source.FontFamily)) return;

      _ = GlyphHelper.RenderVariableGlyph(
         source.Glyph,
         source.FontFamily,
         CustomFontImageSourceHandler.ToAndroidColor(source.Color),
         Android.App.Application.Context.Resources?.DisplayMetrics?.Density ?? 1f,
         source);
   }
}
#endif
