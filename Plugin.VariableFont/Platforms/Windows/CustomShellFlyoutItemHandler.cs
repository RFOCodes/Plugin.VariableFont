#if WINDOWS
using Microsoft.Maui.Hosting;

namespace Plugin.VariableFont;

// Flyout items, tab items and their FontImageSource icons; see WindowsChromeStyler.
public static class CustomShellFlyoutItemHandler
{
   public static void Settings(MauiAppBuilder builder) { }

   internal static void EnsureShellHooked(Shell shell) => WindowsChromeStyler.Attach(shell);

   public static void ApplyFlyoutIcon(FontImageSource source) => WindowsChromeStyler.Refresh(source.Parent);

   public static void ApplyShellIcon(FontImageSource source) => ApplyFlyoutIcon(source);

   public static void Apply(BindableObject item) => WindowsChromeStyler.Refresh(item as Element);
}
#endif
