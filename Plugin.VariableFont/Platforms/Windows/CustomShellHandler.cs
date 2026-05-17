#if WINDOWS
using Microsoft.Maui.Controls;
using Microsoft.Maui.Hosting;
using Microsoft.Maui.LifecycleEvents;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;

namespace Plugin.VariableFont;

public static partial class CustomShellHandler
{
   public static void Settings(MauiAppBuilder builder)
   {
      builder.ConfigureLifecycleEvents(lifecycle =>
      {
         lifecycle.AddWindows(windows =>
         {
            windows.OnWindowCreated(_ =>
            {
               Microsoft.Maui.ApplicationModel.MainThread.BeginInvokeOnMainThread(() =>
               {
#pragma warning disable CS0618
                  if (Microsoft.Maui.Controls.Application.Current?.MainPage is Shell shell)
#pragma warning restore CS0618
                     Apply(shell);
               });
            });
         });
      });
   }

   public static void Apply(Shell shell)
   {
      if (!VariableFont.HasAnyProperty(shell)) return;
      ApplyAsync(shell);
   }

   private static async void ApplyAsync(Shell shell)
   {
      // The Shell chrome (NavigationView) is created after the Shell handler is
      // attached; wait one beat so the visual tree exists before we walk it.
      await Task.Delay(150);

      var root = GetWindowContent(shell);
      if (root is null) return;

      // WinUI font properties inherit down the visual tree, so applying to the
      // NavigationView container styles the title/menu text without having to
      // pinpoint the exact TextBlock (which differs across WinUI versions).
      var navView = FindDescendant<NavigationView>(root);
      if (navView is not null)
         WindowsFontApplier<Shell>.Apply(shell, navView);
      else
         WindowsFontApplier<Shell>.Apply(shell, root);
   }

   private static FrameworkElement? GetWindowContent(Shell shell)
   {
      foreach (var window in Microsoft.Maui.Controls.Application.Current?.Windows ?? [])
      {
         if (window.Handler?.PlatformView is Microsoft.UI.Xaml.Window w &&
             w.Content is FrameworkElement fe)
            return fe;
      }
      return null;
   }

   private static T? FindDescendant<T>(DependencyObject root) where T : DependencyObject
   {
      int count = VisualTreeHelper.GetChildrenCount(root);
      for (int i = 0; i < count; i++)
      {
         var child = VisualTreeHelper.GetChild(root, i);
         if (child is T match) return match;
         var found = FindDescendant<T>(child);
         if (found is not null) return found;
      }
      return null;
   }
}
#endif
