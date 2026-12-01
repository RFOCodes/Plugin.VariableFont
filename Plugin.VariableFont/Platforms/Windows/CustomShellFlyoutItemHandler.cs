#if WINDOWS
using Microsoft.Maui.Hosting;

namespace Plugin.VariableFont;

// Flyout items, tab items and their FontImageSource icons; see WindowsShellStyler.
public static class CustomShellFlyoutItemHandler
{
   public static void Settings(MauiAppBuilder builder) { }

   internal static void EnsureShellHooked(Shell shell) => WindowsShellStyler.Attach(shell);

   public static void ApplyFlyoutIcon(FontImageSource source) => WindowsShellStyler.Refresh(source.Parent);

   public static void ApplyShellIcon(FontImageSource source) => ApplyFlyoutIcon(source);

   public static void Apply(BindableObject item) => WindowsShellStyler.Refresh(item as Element);
}
#endif
