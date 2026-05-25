#if WINDOWS
using Microsoft.Maui.Hosting;

namespace Plugin.VariableFont;

// Shell font application is not supported on Windows. The WinUI 3 NavigationView
// renders its chrome (title, menu items) through a control template that explicitly
// sets its own font properties, with no public API to override them reliably.
public static partial class CustomShellHandler
{
   private static bool _warned;

   private const string WarningMessage =
      "[VariableFont] WARNING: VariableFont is not supported on Shell chrome on Windows and will be ignored. " +
      "WinUI 3 NavigationView templates own the Shell title, flyout items and tab bar presentation, with no reliable public API for VariableFont overrides.";

   public static void Settings(MauiAppBuilder builder) { }

   public static void Apply(Shell shell)
   {
      if (_warned) return;
      _warned = true;
      System.Diagnostics.Debug.WriteLine(WarningMessage);
   }
}
#endif
