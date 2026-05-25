#if WINDOWS
using Microsoft.Maui.Hosting;

namespace Plugin.VariableFont;

public static class CustomShellFlyoutItemHandler
{
   private static bool _warned;

   public static void Settings(MauiAppBuilder builder) { }

   internal static void EnsureShellHooked(Shell shell) { }

   public static void ApplyFlyoutIcon(FontImageSource source) { }

   public static void ApplyShellIcon(FontImageSource source) => ApplyFlyoutIcon(source);

   public static void Apply(BindableObject item)
   {
      if (_warned) return;
      _warned = true;
      System.Diagnostics.Debug.WriteLine(
         "[VariableFont] WARNING: VariableFont is not supported on Shell flyout items (Windows) and will be ignored.");
   }
}
#endif
