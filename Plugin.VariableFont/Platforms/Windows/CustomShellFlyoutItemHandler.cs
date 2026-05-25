#if WINDOWS
using Microsoft.Maui.Hosting;

namespace Plugin.VariableFont;

public static class CustomShellFlyoutItemHandler
{
   private static bool _warned;

   private const string WarningMessage =
      "[VariableFont] WARNING: VariableFont is not supported on Shell flyout items or Shell tab bar icons on Windows and will be ignored. " +
      "WinUI 3 NavigationView owns Shell chrome rendering, and Shell FontImageSource icons are rasterized through a pipeline that exposes no variable-font axis or per-item icon-size hook.";

   public static void Settings(MauiAppBuilder builder) { }

   internal static void EnsureShellHooked(Shell shell) { }

   public static void ApplyFlyoutIcon(FontImageSource source) { }

   public static void ApplyShellIcon(FontImageSource source) => ApplyFlyoutIcon(source);

   public static void Apply(BindableObject item)
   {
      if (_warned) return;
      _warned = true;
      System.Diagnostics.Debug.WriteLine(WarningMessage);
   }
}
#endif
