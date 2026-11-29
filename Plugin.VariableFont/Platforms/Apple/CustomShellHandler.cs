#if IOS || MACCATALYST
using Microsoft.Maui.Controls;
using UIKit;
using Microsoft.Maui.Hosting;
using Microsoft.Maui.LifecycleEvents;
using System.Runtime.CompilerServices;

namespace Plugin.VariableFont;

public static partial class CustomShellHandler
{
   private static readonly ConditionalWeakTable<Shell, object> _navigatedHooked = new();

   public static void Settings(MauiAppBuilder builder)
   {
      builder.ConfigureLifecycleEvents(lifecycle =>
      {
         lifecycle.AddiOS(ios =>
         {
            ios.SceneWillConnect((scene, session, options) =>
            {
               Microsoft.Maui.ApplicationModel.MainThread.BeginInvokeOnMainThread(() =>
               {
                  if (Application.Current?.Windows is { Count: > 0 } windows &&
                      windows[0].Page is Shell shell)
                     Apply(shell);
               });
            });
         });
      });
   }

   public static void Apply(Shell shell)
   {
      HookNavigation(shell);

      if (shell.Handler?.PlatformView is UIView view)
      {
         ApplyAsync(shell, view, delayMs: 1);
         HookAllNavControllers(shell);
         return;
      }

      EventHandler? onHandlerChanged = null;
      onHandlerChanged = (s, e) =>
      {
         if (s is not Shell sh) return;
         sh.HandlerChanged -= onHandlerChanged;
         if (sh.Handler?.PlatformView is UIView platformView)
         {
            ApplyAsync(sh, platformView, delayMs: 1);
            HookAllNavControllers(sh);
         }
      };
      shell.HandlerChanged += onHandlerChanged;
   }

   private static void HookNavigation(Shell shell)
   {
      if (_navigatedHooked.TryGetValue(shell, out _)) return;
      _navigatedHooked.GetOrCreateValue(shell);

      shell.Navigated += (s, e) =>
      {
         // Re-scan for new UINavigationControllers added when a section is visited
         // for the first time. DidShowViewController handles the actual font apply.
         if (s is Shell sh) HookAllNavControllers(sh);
      };
   }

   // Install our chained delegate on every UINavigationController in the window's
   // VC hierarchy. Safe to call repeatedly — skips controllers already hooked.
   private static void HookAllNavControllers(Shell shell)
   {
      var window = GetKeyWindow();
      if (window is null) return;

      var navControllers = new List<UINavigationController>();
      CollectNavControllers(window.RootViewController, navControllers);

      foreach (var nc in navControllers)
      {
         if (nc.Delegate is ShellNavDelegate) continue;
         nc.Delegate = new ShellNavDelegate(nc.Delegate, shell);
      }
   }

   private static void CollectNavControllers(UIViewController? vc, List<UINavigationController> results)
   {
      if (vc is null) return;
      if (vc is UINavigationController nc) results.Add(nc);
      foreach (var child in vc.ChildViewControllers)
         CollectNavControllers(child, results);
      if (vc.PresentedViewController is { } presented)
         CollectNavControllers(presented, results);
   }

   internal static void ApplyToNavController(Shell shell, UINavigationController navCtrl)
      => ApplyToBar(shell, navCtrl.NavigationBar, navCtrl.TopViewController?.NavigationItem);

   private static void ApplyAsync(Shell shell, UIView rootView, int delayMs)
   {
      MainThread.BeginInvokeOnMainThread(async () =>
      {
         if (delayMs > 0) await Task.Delay(delayMs);

         var navBar = Helpers.FindDescendant.Find<UINavigationBar>(rootView);
         if (navBar is null) return;

         var navCtrl = navBar.NextResponder as UINavigationController;
         ApplyToBar(shell, navBar, navCtrl?.TopViewController?.NavigationItem);
      });
   }

   private static void ApplyToBar(Shell shell, UINavigationBar navBar, UINavigationItem? navItem)
   {
      var fontFamily = VariableFont.GetFontFamily(shell);
      if (!Helpers.FontFamilyValidator.Validate(fontFamily)) return;

      var uiFont = CustomUIFontBuilder<Shell>.Build(shell, fontFamily!);

      var existingAttrs = navBar.StandardAppearance?.TitleTextAttributes;
      var titleAttrs = new UIStringAttributes
      {
         Font = uiFont,
         ForegroundColor = existingAttrs?.ForegroundColor
      };

      UINavigationBarAppearance appearance;
      if (navBar.StandardAppearance?.Copy() is UINavigationBarAppearance copied)
         appearance = copied;
      else
      {
         appearance = new UINavigationBarAppearance();
         appearance.ConfigureWithDefaultBackground();
      }
      appearance.TitleTextAttributes = titleAttrs;
      appearance.LargeTitleTextAttributes = titleAttrs;

      navBar.StandardAppearance   = appearance;
      navBar.ScrollEdgeAppearance = appearance;
      navBar.CompactAppearance    = appearance;

      if (navItem is not null)
      {
         navItem.StandardAppearance   = appearance;
         navItem.ScrollEdgeAppearance = appearance;
         navItem.CompactAppearance    = appearance;
      }
   }

   private static UIWindow? GetKeyWindow()
   {
      foreach (var scene in UIApplication.SharedApplication.ConnectedScenes)
         if (scene is UIWindowScene ws)
            foreach (var w in ws.Windows)
               if (w.IsKeyWindow) return w;
      return null;
   }

   private sealed class ShellNavDelegate : UINavigationControllerDelegate
   {
      readonly IUINavigationControllerDelegate? _next;
      readonly WeakReference<Shell> _shell;

      internal ShellNavDelegate(IUINavigationControllerDelegate? next, Shell shell)
      {
         _next = next;
         _shell = new(shell);
      }

      // Forwarding an optional protocol method that the original (managed) delegate does not implement
      // runs the generated base method, which throws You_Should_Not_Call_base_In_This_Method — this used
      // to crash every Shell push. RespondsToSelector cannot tell implemented from inherited methods on
      // managed delegates, so the unimplemented case is caught instead.
      //
      // GetAnimationControllerForOperation is deliberately not overridden: MAUI's Shell delegate does not
      // provide custom transitions, and leaving it out lets UIKit use its default push/pop animation.
      private void Forward(Action<IUINavigationControllerDelegate> call)
      {
         if (_next is null) return;
         try
         {
            call(_next);
         }
         catch (Foundation.You_Should_Not_Call_base_In_This_Method)
         {
            // The original delegate does not implement this optional method: nothing to forward.
         }
      }

      public override void DidShowViewController(
         UINavigationController navigationController,
         UIViewController viewController,
         bool animated)
      {
         Forward(next => next.DidShowViewController(navigationController, viewController, animated));
         if (_shell.TryGetTarget(out var shell))
            ApplyToNavController(shell, navigationController);
      }

      public override void WillShowViewController(
         UINavigationController navigationController,
         UIViewController viewController,
         bool animated)
         => Forward(next => next.WillShowViewController(navigationController, viewController, animated));
   }
}
#endif
