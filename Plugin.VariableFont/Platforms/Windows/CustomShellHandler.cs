#if WINDOWS
using Microsoft.Maui.Hosting;

namespace Plugin.VariableFont;

// Shell font application is not supported on Windows. The WinUI 3 NavigationView
// renders its chrome (title, menu items) through a control template that explicitly
// sets its own font properties, with no public API to override them reliably.
public static partial class CustomShellHandler
{
   private static bool _warned;

   public static void Settings(MauiAppBuilder builder) { }

   public static void Apply(Shell shell)
   {
      if (_warned) return;
      _warned = true;
      System.Diagnostics.Debug.WriteLine(
         "[VariableFont] WARNING: VariableFont is not supported on Shell (Windows) and will be ignored.");
   }
}
#endif
