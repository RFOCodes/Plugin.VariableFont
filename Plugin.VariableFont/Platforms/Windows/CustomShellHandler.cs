#if WINDOWS
using Microsoft.Maui.Hosting;

namespace Plugin.VariableFont;

// The Shell title is the title TextBlock of MAUI's toolbar; see WindowsChromeStyler.
public static partial class CustomShellHandler
{
   public static void Settings(MauiAppBuilder builder) { }

   public static void Apply(Shell shell) => WindowsChromeStyler.Attach(shell);
}
#endif
