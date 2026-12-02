#if IOS || MACCATALYST
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Controls;
using UIKit;

namespace Plugin.VariableFont;

public static class CustomShellFlyoutItemHandler
{
   private static readonly ConditionalWeakTable<Shell, object> _hookedShells = new();
   private static readonly ConditionalWeakTable<Shell, List<WeakReference<BindableObject>>> _trackedItems = new();
   private static readonly List<WeakReference<BindableObject>> _pendingItems = new();
   
   internal static void EnsureShellHooked(Shell shell)
   {
      if (_hookedShells.TryGetValue(shell, out _)) return;
      _hookedShells.GetOrCreateValue(shell);

      shell.PropertyChanged += (s, e) =>
      {
         if (e.PropertyName != Shell.FlyoutIsPresentedProperty.PropertyName) return;
         if (s is not Shell sh || !sh.FlyoutIsPresented) return;
         ApplyAllFlyoutItems(sh);
      };

      shell.Navigated += (s, e) =>
      {
         if (s is Shell sh) ApplyToTabItemsAsync(sh);
      };

      if (Application.Current is Application app)
      {
         var weakShell = new WeakReference<Shell>(shell);
         app.RequestedThemeChanged += (_, _) =>
         {
            if (!weakShell.TryGetTarget(out var sh) || !sh.FlyoutIsPresented) return;
            ApplyAllFlyoutItems(sh);
         };
      }
   }

   public static void ApplyShellIcon(FontImageSource source)
   {
      var shell = Shell.Current;
      if (shell is null) return;

      if (shell.FlyoutIsPresented)
         ApplyAllFlyoutItems(shell);

      ApplyToTabItemsAsync(shell);
   }

   public static void Apply(BindableObject item)
   {
      RegisterPending(item);

      if (item is not Element element) return;

      var shell = FindParentShell(element) ?? Shell.Current;

      if (shell is null)
      {
         DeferUntilParentSet(element);
         return;
      }

      TrackItem(shell, item);
      EnsureShellHooked(shell);
      ApplyToTabItemsAsync(shell);

      if (!shell.FlyoutIsPresented) return;

      MainThread.BeginInvokeOnMainThread(() => ApplySingleItemToLabels(item, shell));
   }

   // --- Tab bar (ShellSection with multiple ShellContent) ---

   private static void ApplyToTabItemsAsync(Shell shell)
   {
      MainThread.BeginInvokeOnMainThread(async () =>
      {
         // Yield twice to the iOS run loop so MAUI's own tab-bar selection updates
         // (posted after Shell.Navigated when navigating via the flyout) complete first.
         await Task.Yield();
         await Task.Yield();
         if (shell.Handler?.PlatformView is not UIView rootView) return;
         ApplyFontToTabLabels(rootView, shell, insideTabBar: false);
         ApplyIconsToTabBar(rootView, shell);
      });
   }

   private static void ApplyIconsToTabBar(UIView rootView, Shell shell)
   {
      foreach (var tabBar in FindAllTabBars(rootView))
      {
         var items = tabBar.Items;
         if (items is null) continue;

         foreach (var tabBarItem in items)
         {
            if (string.IsNullOrEmpty(tabBarItem.Title)) continue;

            var item = FindItemByTitle(shell, tabBarItem.Title!);
            var icon = GetVFIcon(item);
            if (icon is null) continue;
            var sizeOverride = VariableFont.GetFontSizeTabBar(icon);

            var image = CustomFontImageSourceHandler.CreateVariableImage(
               icon,
               sizeOverride,
               useVariableFontSize: sizeOverride is > 0);
            if (image is null) continue;

            tabBarItem.Image = image;
            tabBarItem.SelectedImage = image;
         }
      }
   }

   private static void ApplyFontToTabLabels(UIView view, Shell shell, bool insideTabBar)
   {
      // Skip UITableView (flyout cells) and UINavigationBar (Shell title, managed by CustomShellHandler).
      if (view is UITableView) return;
      if (view is UINavigationBar) return;

      // NOTE — UITabBar long-press limitation (iOS 13+):
      // When the user long-presses a bottom tab bar item the system re-renders it from
      // UITabBarAppearance (set by MAUI), which resets the label font to the system default
      // for the duration of the press. Releasing immediately re-applies our font via
      // Shell.Navigated. There is no public API to override this:
      //   • UITabBarItem.SetTitleTextAttributes(_:for:) is ignored when UITabBarAppearance
      //     is active (iOS 13+), which MAUI always enables.
      //   • UITabBarAppearance only supports a single UITabBarItemAppearance shared across
      //     all items — per-item fonts are not possible through that system.
      //   • Subclassing UITabBarButton (Apple private class) or replacing UITabBar entirely
      //     would break MAUI's Shell rendering pipeline.
      // Direct UILabel.Font manipulation (current approach) is the only viable path for
      // per-item variable font support; the brief state-transition flash is a known,
      // unresolvable UIKit constraint.

      bool nowInsideTabBar = insideTabBar || view is UITabBar;

      if (view is UILabel label && !string.IsNullOrEmpty(label.Text))
      {
         var item = FindItemByTitle(shell, label.Text!);
         if (item is not null && VariableFont.HasAnyProperty(item))
         {
            var font = BuildFont(item);
            if (font is not null)
            {
               if (nowInsideTabBar)
               {
                  var tabBarSize = VariableFont.GetFontSizeTabBar(item);
                  if (tabBarSize is > 0) font = font.WithSize((nfloat)tabBarSize.Value) ?? font;
               }
               label.Font = font;
            }
         }
      }
      else if (view is UIButton btn && !string.IsNullOrEmpty(btn.CurrentTitle))
      {
         var item = FindItemByTitle(shell, btn.CurrentTitle!);
         if (item is not null && VariableFont.HasAnyProperty(item))
         {
            var font = BuildFont(item);
            if (font is not null)
            {
               if (nowInsideTabBar)
               {
                  var tabBarSize = VariableFont.GetFontSizeTabBar(item);
                  if (tabBarSize is > 0) font = font.WithSize((nfloat)tabBarSize.Value) ?? font;
               }
               if (btn.TitleLabel is not null) btn.TitleLabel.Font = font;
            }
         }
      }

      foreach (var sub in view.Subviews)
         ApplyFontToTabLabels(sub, shell, nowInsideTabBar);
   }

   private static void DeferUntilParentSet(Element element)
   {
      EventHandler? handler = null;
      handler = (s, _) =>
      {
         if (s is not Element el) return;
         el.BindingContextChanged -= handler;
         Apply(el);
      };
      element.BindingContextChanged += handler;
   }

   private static void TrackItem(Shell shell, BindableObject item)
   {
      var list = _trackedItems.GetOrCreateValue(shell);
      lock (list)
      {
         list.RemoveAll(wr => !wr.TryGetTarget(out _));
         if (!list.Any(wr => wr.TryGetTarget(out var t) && ReferenceEquals(t, item)))
            list.Add(new WeakReference<BindableObject>(item));
      }
   }

   private static void RegisterPending(BindableObject item)
   {
      lock (_pendingItems)
      {
         _pendingItems.RemoveAll(wr => !wr.TryGetTarget(out _));
         if (!_pendingItems.Any(wr => wr.TryGetTarget(out var t) && ReferenceEquals(t, item)))
            _pendingItems.Add(new WeakReference<BindableObject>(item));
      }
   }

   private static void ApplyAllFlyoutItems(Shell shell)
   {
      MainThread.BeginInvokeOnMainThread(async () =>
      {
         var tableView = FindFlyoutTableView(shell);

         if (tableView is null)
            return;

         foreach (var cell in tableView.VisibleCells)
         {
            ApplyFontToLabelsInView(cell.ContentView, shell);
            ApplyIconToCell(cell, shell);
         }
      });
   }

   private static void ApplySingleItemToLabels(BindableObject item, Shell shell)
   {
      MainThread.BeginInvokeOnMainThread(async () =>
      {
         var tableView = FindFlyoutTableView(shell);
         if (tableView is null) return;

         var title = GetItemTitle(item);
         if (title is null) return;

         var font = BuildFont(item);
         if (font is null) return;

         foreach (var cell in tableView.VisibleCells)
            SetFontOnMatchingLabels(cell.ContentView, title, font);
      });
   }

   private static void ApplyFontToLabelsInView(UIView view, Shell shell)
   {
      if (view is UILabel label && !string.IsNullOrEmpty(label.Text))
      {
         var item = FindItemByTitle(shell, label.Text!);
         var hasProps = item is not null && VariableFont.HasAnyProperty(item);

         if (hasProps)
         {
            var font = BuildFont(item!);
            if (font is not null) label.Font = font;
         }
      }

      foreach (var sub in view.Subviews)
         ApplyFontToLabelsInView(sub, shell);
   }

   private static void SetFontOnMatchingLabels(UIView view, string title, UIFont font)
   {
      if (view is UILabel label && label.Text == title)
         label.Font = font;

      foreach (var sub in view.Subviews)
         SetFontOnMatchingLabels(sub, title, font);
   }

   private static void ApplyIconToCell(UITableViewCell cell, Shell shell)
   {
      var labels = new List<UILabel>();
      var imageViews = new List<UIImageView>();
      CollectLabelsAndImageViews(cell.ContentView, labels, imageViews);

      if (imageViews.Count == 0) return;

      foreach (var label in labels)
      {
         if (string.IsNullOrEmpty(label.Text)) continue;
         var item = FindItemByTitle(shell, label.Text!);
         var icon = GetVFIcon(item);
         if (icon is null) continue;
         var image = CustomFontImageSourceHandler.CreateVariableImage(icon);
         if (image is not null)
         {
            imageViews[0].Image = image;
            if (VariableFont._imageElementCache.TryGetValue(icon, out var mauiImage))
            {
               var vfSize = VariableFont.GetFontSize(icon);
               var size = vfSize is > 0 ? vfSize.Value : icon.Size > 0 ? icon.Size : -1;
               if (size > 0)
               {
                  mauiImage.WidthRequest = size;
                  mauiImage.HeightRequest = size;
               }
            }
         }
         break;
      }
   }

   private static void CollectLabelsAndImageViews(UIView view, List<UILabel> labels, List<UIImageView> imageViews)
   {
      if (view is UILabel lbl && !string.IsNullOrEmpty(lbl.Text)) labels.Add(lbl);
      else if (view is UIImageView iv) imageViews.Add(iv);
      foreach (var sub in view.Subviews)
         CollectLabelsAndImageViews(sub, labels, imageViews);
   }

   private static FontImageSource? GetVFIcon(BindableObject? item)
   {
      var source = item switch
      {
         MenuItem mi => mi.IconImageSource as FontImageSource,
         BaseShellItem bsi => bsi.Icon as FontImageSource,
         _ => null
      };
      return source is not null && VariableFont.HasAnyProperty(source) ? source : null;
   }

   private static UIFont? BuildFont(BindableObject item)
   {
      var fontFamily = Helpers.FontHelper.FontFamily(item);
      if (!Helpers.FontFamilyValidator.Validate(fontFamily)) return null;
      return CustomUIFontBuilder<BindableObject>.Build(item, string.Empty);
   }

   private static UITableView? FindFlyoutTableView(Shell shell)
   {
      if (shell.Handler?.PlatformView is not UIView rootView) return null;

      var tv = Helpers.FindDescendant.Find<UITableView>(rootView);
      if (tv is not null) return tv;

      if (rootView.Window is UIWindow window)
         return Helpers.FindDescendant.Find<UITableView>(window);

      return null;
   }

   private static List<UITabBar> FindAllTabBars(UIView rootView)
   {
      var results = new List<UITabBar>();
      CollectTabBars(rootView, results);
      return results;
   }

   private static void CollectTabBars(UIView view, List<UITabBar> results)
   {
      if (view is UITabBar tabBar)
         results.Add(tabBar);

      foreach (var sub in view.Subviews)
         CollectTabBars(sub, results);
   }

   private static string? GetItemTitle(BindableObject item) => item switch
   {
      MenuItem mi => mi.Text,
      BaseShellItem bsi => bsi.Title,
      _ => null
   };

   private static BindableObject? FindItemByTitle(Shell shell, string title)
   {
      if (_trackedItems.TryGetValue(shell, out var tracked))
      {
         lock (tracked)
         {
            foreach (var wr in tracked)
            {
               if (!wr.TryGetTarget(out var candidate)) continue;
               if (GetItemTitle(candidate) == title) return candidate;
            }
         }
      }

      lock (_pendingItems)
      {
         foreach (var wr in _pendingItems)
         {
            if (!wr.TryGetTarget(out var candidate)) continue;
            if (GetItemTitle(candidate) == title) return candidate;
         }
      }

      return null;
   }

   private static Shell? FindParentShell(Element element)
   {
      var parent = element.Parent;
      while (parent is not null)
      {
         if (parent is Shell shell) return shell;
         parent = parent.Parent;
      }
      return null;
   }
}
#endif
