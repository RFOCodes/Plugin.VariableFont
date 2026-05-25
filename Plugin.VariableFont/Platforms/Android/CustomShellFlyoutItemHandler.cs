#if ANDROID
using Android.Widget;
using AndroidX.DrawerLayout.Widget;
using AndroidX.RecyclerView.Widget;
using Google.Android.Material.BottomNavigation;
using Google.Android.Material.Tabs;
using Plugin.VariableFont.Helpers;
using System.Runtime.CompilerServices;

namespace Plugin.VariableFont;

[System.Runtime.Versioning.SupportedOSPlatform("android26.0")]
public static class CustomShellFlyoutItemHandler
{
   private static readonly ConditionalWeakTable<Shell, object> _hookedShells = new();
   private static readonly ConditionalWeakTable<Shell, List<WeakReference<BindableObject>>> _trackedItems = new();
   private static readonly List<WeakReference<BindableObject>> _pendingItems = new();
   private static readonly ConditionalWeakTable<RecyclerView, object> _hookedRecyclers = new();
   private static readonly ConditionalWeakTable<RecyclerView, object> _prewarmedRecyclers = new();

   internal static void EnsureShellHooked(Shell shell)
   {
      if (_hookedShells.TryGetValue(shell, out _)) return;
      _hookedShells.GetOrCreateValue(shell);

      shell.PropertyChanged += (s, e) =>
      {
         if (e.PropertyName != Shell.FlyoutIsPresentedProperty.PropertyName) return;
         if (s is not Shell sh) return;
         ApplyAllFlyoutItemsAsync(sh);
      };

      shell.Navigated += (s, e) =>
      {
         if (s is Shell sh) ApplyToTabLayoutsAsync(sh);
      };

      if (Application.Current is Application app)
      {
         var weakShell = new WeakReference<Shell>(shell);
         app.RequestedThemeChanged += (_, _) =>
         {
            if (!weakShell.TryGetTarget(out var sh)) return;
            ApplyAllFlyoutItemsAsync(sh);
         };
      }

      // Hook the flyout RecyclerView as early as possible so OnChildViewAttachedToWindow
      // fires inside RecyclerView.onLayout() — after all MAUI binding/style resets but
      // before performDraw(). This is the only hook guaranteed to fire before first pixel.
      var decorView = Microsoft.Maui.ApplicationModel.Platform.CurrentActivity?.Window?.DecorView
         as Android.Views.ViewGroup;
      if (decorView is not null)
      {
         HookRecyclerViews(shell, decorView);
         PrewarmFlyoutRecyclerViews(shell, decorView);
      }
   }

   public static void ApplyFlyoutIcon(FontImageSource source)
   {
      var shell = Shell.Current;
      if (shell is null) return;
      ApplyAllFlyoutItemsAsync(shell);
   }

   public static void ApplyShellIcon(FontImageSource source)
   {
      if (Android.OS.Build.VERSION.SdkInt < Android.OS.BuildVersionCodes.O) return;

      var item = source.Parent as BindableObject;
      var shell = item switch
      {
         Element element => FindParentShell(element) ?? Shell.Current,
         _ => Shell.Current
      };

      if (shell is null) return;

      if (item is not null)
      {
         RegisterPending(item);
         TrackItem(shell, item);
         ApplyItemAsync(item);
      }

      EnsureShellHooked(shell);
      ApplyAllFlyoutItemsAsync(shell);
      ApplyToTabLayoutsAsync(shell);
   }

   public static void Apply(BindableObject item)
   {
      if (Android.OS.Build.VERSION.SdkInt < Android.OS.BuildVersionCodes.O) return;
      if (!VariableFont.HasAnyProperty(item)) return;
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
      ApplyItemAsync(item);
      ApplyToTabLayoutsAsync(shell);
   }

   // --- Tab bar (ShellSection with multiple ShellContent) ---

   private static void ApplyToTabLayoutsAsync(Shell shell)
   {
      var decorView = Microsoft.Maui.ApplicationModel.Platform.CurrentActivity?.Window?.DecorView
         as Android.Views.ViewGroup;
      if (decorView is null) return;
      // Post first to exit the current frame, then hook IOnPreDrawListener so we run after ALL
      // pending layout/binding passes — including MAUI's own BNV selection-state updates that
      // are posted after Shell.Navigated when the user navigates via the flyout menu.
      decorView.Post(() =>
      {
         if (decorView.ViewTreeObserver is { IsAlive: true } vto)
            vto.AddOnPreDrawListener(new TabLayoutPreDrawListener(shell, decorView));
         else
            FindAndApplyTabLayouts(shell, decorView);
      });
   }

   private sealed class TabLayoutPreDrawListener
      : Java.Lang.Object, Android.Views.ViewTreeObserver.IOnPreDrawListener
   {
      private readonly Shell _shell;
      private readonly Android.Views.ViewGroup _root;

      internal TabLayoutPreDrawListener(Shell shell, Android.Views.ViewGroup root)
      {
         _shell = shell;
         _root = root;
      }

      public bool OnPreDraw()
      {
         if (_root.ViewTreeObserver is { IsAlive: true } vto)
            vto.RemoveOnPreDrawListener(this);
         FindAndApplyTabLayouts(_shell, _root);
         return true;
      }
   }

   private sealed class FlyoutPreDrawListener
      : Java.Lang.Object, Android.Views.ViewTreeObserver.IOnPreDrawListener
   {
      private readonly Shell _shell;
      private readonly Android.Views.ViewGroup _root;

      internal FlyoutPreDrawListener(Shell shell, Android.Views.ViewGroup root)
      {
         _shell = shell;
         _root = root;
      }

      public bool OnPreDraw()
      {
         if (_root.ViewTreeObserver is { IsAlive: true } vto)
            vto.RemoveOnPreDrawListener(this);
         ExecuteApplyAll(_shell, _root);
         return true;
      }
   }

   private static void FindAndApplyTabLayouts(Shell shell, Android.Views.ViewGroup root)
   {
      // Only search the content area of DrawerLayout (child 0), not the flyout drawer.
      if (root is DrawerLayout drawerLayout)
      {
         if (drawerLayout.ChildCount > 0 && drawerLayout.GetChildAt(0) is Android.Views.ViewGroup content)
            FindAndApplyTabLayouts(shell, content);
         return;
      }

      for (int i = 0; i < root.ChildCount; i++)
      {
         var child = root.GetChildAt(i);
         if (child is TabLayout tabLayout)
            ApplyFontsToTabLayout(shell, tabLayout);
         else if (child is BottomNavigationView bnv)
            ApplyFontsToBottomNavigation(shell, bnv);
         else if (child is Android.Views.ViewGroup vg)
            FindAndApplyTabLayouts(shell, vg);
      }
   }

   private static void ApplyFontsToTabLayout(Shell shell, TabLayout tabLayout)
   {
      for (int t = 0; t < tabLayout.TabCount; t++)
      {
         var tab = tabLayout.GetTabAt(t);
         if (tab?.Text is not string title || string.IsNullOrEmpty(title)) continue;
         var item = FindTrackedItemByTitle(shell, title);
         if (item is null || !VariableFont.HasAnyProperty(item)) continue;
         var typeface = AndroidFontBuilder<BindableObject>.Build(item, Android.App.Application.Context);
         if (typeface is null) continue;
         var fontSize = VariableFont.GetFontSize(item);
         FindAndApplyTypeface(tabLayout, title, typeface, fontSize);
      }
   }

   private static void ApplyFontsToBottomNavigation(Shell shell, BottomNavigationView bnv)
   {
      // BNV's first child is the internal BottomNavigationMenuView.
      // Its children are BottomNavigationItemView instances — one per menu item, in order.
      // Label text can be empty for unselected items in LABEL_VISIBILITY_AUTO mode, so we
      // use positional lookup (index) instead of text-matching to reach every item view.
      if (bnv.ChildCount == 0 || bnv.GetChildAt(0) is not Android.Views.ViewGroup menuView) return;

      var menu = bnv.Menu;

      for (int i = 0; i < menu.Size() && i < menuView.ChildCount; i++)
      {
         var menuItem = menu.GetItem(i);
         var title = menuItem?.TitleFormatted?.ToString();
         if (title is null) continue;
         var item = FindTrackedItemByTitle(shell, title);
         if (item is null) continue;

         var icon = GetVFIcon(item);
         if (icon is not null)
         {
            var iconSize = VariableFont.GetFontSizeTabBar(icon);
            var drawable = CustomFontImageSourceHandler.CreateTabBarDrawable(icon, iconSize);
            if (drawable is not null)
            {
               menuItem?.SetIcon(drawable);
               if (menuView.GetChildAt(i) is Android.Views.ViewGroup iconItemView)
                  ApplyTabBarIconToViewGroup(iconItemView, icon, drawable);
            }
         }

         if (!VariableFont.HasAnyProperty(item)) continue;

         var typeface = AndroidFontBuilder<BindableObject>.Build(item, Android.App.Application.Context);
         if (typeface is null) continue;
         var fontSize = VariableFont.GetFontSizeTabBar(item) ?? VariableFont.GetFontSize(item);
         if (menuView.GetChildAt(i) is Android.Views.ViewGroup itemView)
            ApplyTypefaceToViewGroup(itemView, typeface, fontSize);
      }
   }

   // Recursively applies typeface (and optional size) to every TextView within a view group.
   // Used for BNV item views — applies to both largeLabel and smallLabel regardless of visibility.
   private static void ApplyTypefaceToViewGroup(Android.Views.ViewGroup parent, Android.Graphics.Typeface typeface, double? fontSize)
   {
      for (int i = 0; i < parent.ChildCount; i++)
      {
         var child = parent.GetChildAt(i);
         if (child is TextView tv)
         {
            tv.Typeface = typeface;
            if (fontSize is double size && size > 0)
               tv.SetTextSize(Android.Util.ComplexUnitType.Sp, (float)size);
         }
         else if (child is Android.Views.ViewGroup vg)
            ApplyTypefaceToViewGroup(vg, typeface, fontSize);
      }
   }

   private static void ApplyTabBarIconToViewGroup(
      Android.Views.ViewGroup parent,
      FontImageSource source,
      Android.Graphics.Drawables.Drawable drawable)
   {
      var iconSize = VariableFont.GetFontSizeTabBar(source);
      var baseSize = source.Size > 0 ? source.Size : 24;
      for (int i = 0; i < parent.ChildCount; i++)
      {
         var child = parent.GetChildAt(i);
         if (child is Android.Widget.ImageView imageView)
         {
            imageView.SetImageDrawable(drawable);
            if (iconSize.HasValue && iconSize.Value > baseSize)
               ResizeImageView(imageView, source, iconSize);
         }
         else if (child is Android.Views.ViewGroup viewGroup)
         {
            ApplyTabBarIconToViewGroup(viewGroup, source, drawable);
         }
      }
   }

   // --- RecyclerView child-attach hook ---

   // Walk the view tree and add IOnChildAttachStateChangeListener to every RecyclerView found.
   // Idempotent — skips already-hooked instances via _hookedRecyclers. Immediately applies
   // fonts to any children already attached when the hook is registered.
   private static void HookRecyclerViews(Shell shell, Android.Views.ViewGroup root)
   {
      for (int i = 0; i < root.ChildCount; i++)
      {
         var child = root.GetChildAt(i);
         if (child is AndroidX.AppCompat.Widget.Toolbar) continue;
         if (child is RecyclerView rv)
         {
            if (!_hookedRecyclers.TryGetValue(rv, out _))
            {
               _hookedRecyclers.GetOrCreateValue(rv);
               rv.AddOnChildAttachStateChangeListener(new FlyoutItemAttachListener(shell));

               // Apply immediately to children already attached before the hook was registered.
               for (int j = 0; j < rv.ChildCount; j++)
               {
                  if (rv.GetChildAt(j) is not Android.Views.ViewGroup row) continue;
                  var title = FindFirstText(row);
                  if (title is null) continue;
                  var item = FindTrackedItemByTitle(shell, title);
                  if (item is null) continue;
                  ApplyTypefaceToTitle(title, item, row);
                  var icon = GetVFIcon(item);
                  if (icon is not null)
                     ApplyIconsToViewTree(row, [(title, icon)]);
               }
            }
         }
         else if (child is Android.Views.ViewGroup vg)
            HookRecyclerViews(shell, vg);
      }
   }

   // Fires inside RecyclerView.onLayout() — after onBindViewHolder. However, MAUI may post
   // UpdateFlyoutItemStyles to the main-thread queue from onBindViewHolder, which would run
   // AFTER this listener fires (since we're still in the middle of the layout pass). Deferring
   // with view.Post() ensures we run after those posted style resets.
   private sealed class FlyoutItemAttachListener : Java.Lang.Object, RecyclerView.IOnChildAttachStateChangeListener
   {
      private readonly Shell _shell;
      internal FlyoutItemAttachListener(Shell shell) => _shell = shell;

      public void OnChildViewAttachedToWindow(Android.Views.View view)
      {
         if (view is not Android.Views.ViewGroup row) return;

         ApplyFlyoutRow(_shell, row);

         view.Post(() =>
         {
            if (view.Handle == IntPtr.Zero) return;
            ApplyFlyoutRow(_shell, row);
         });
      }

      public void OnChildViewDetachedFromWindow(Android.Views.View view) { }
   }

   private static string? FindFirstText(Android.Views.ViewGroup root)
   {
      for (int i = 0; i < root.ChildCount; i++)
      {
         var child = root.GetChildAt(i);
         if (child is TextView tv && !string.IsNullOrEmpty(tv.Text)) return tv.Text;
         if (child is Android.Views.ViewGroup vg)
         {
            var t = FindFirstText(vg);
            if (t is not null) return t;
         }
      }
      return null;
   }

   private static BindableObject? FindTrackedItemByTitle(Shell shell, string title)
   {
      if (_trackedItems.TryGetValue(shell, out var tracked))
         lock (tracked)
            foreach (var wr in tracked)
               if (wr.TryGetTarget(out var item) && GetItemTitle(item) == title)
                  return item;
      lock (_pendingItems)
         foreach (var wr in _pendingItems)
            if (wr.TryGetTarget(out var item) && GetItemTitle(item) == title)
               return item;
      return null;
   }

   // --- Fallback tree-traversal (theme changes, non-RecyclerView cases) ---

   private static void ApplyAllFlyoutItemsAsync(Shell shell)
   {
      var decorView = Microsoft.Maui.ApplicationModel.Platform.CurrentActivity?.Window?.DecorView
         as Android.Views.ViewGroup;
      if (decorView is null) return;
      // Re-scan for RecyclerViews (handles late-created views after first open).
      HookRecyclerViews(shell, decorView);
      PrewarmFlyoutRecyclerViews(shell, decorView);
      ExecuteApplyAll(shell, decorView);
      // Post first, then IOnPreDrawListener — ensures we run after ALL MAUI-posted flyout
      // style resets (including UpdateFlyoutItemStyles posts from onBindViewHolder), right
      // before the first draw of the flyout.
      decorView.Post(() =>
      {
         if (decorView.ViewTreeObserver is { IsAlive: true } vto)
            vto.AddOnPreDrawListener(new FlyoutPreDrawListener(shell, decorView));
         else
            ExecuteApplyAll(shell, decorView);
      });
   }

   private static bool ExecuteApplyAll(Shell shell, Android.Views.ViewGroup decorView)
   {
      List<WeakReference<BindableObject>> allTracked = [];
      if (_trackedItems.TryGetValue(shell, out var tracked))
         lock (tracked) allTracked.AddRange(tracked);
      lock (_pendingItems) allTracked.AddRange(_pendingItems);

      var iconItems = new List<(string title, FontImageSource icon)>();
      bool anyFound = false;

      foreach (var wr in allTracked)
      {
         if (!wr.TryGetTarget(out var item)) continue;
         var title = GetItemTitle(item);
         if (title is null) continue;

         if (VariableFont.HasAnyProperty(item) &&
             ApplyTypefaceToTitleChecked(title, item, decorView))
         {
            anyFound = true;
         }

         var icon = GetVFIcon(item);
         if (icon is not null)
            iconItems.Add((title, icon));
      }

      if (iconItems.Count > 0)
         ApplyIconsToViewTree(decorView, iconItems);

      return anyFound;
   }

   private static void ApplyItemAsync(BindableObject item)
   {
      var decorView = Microsoft.Maui.ApplicationModel.Platform.CurrentActivity?.Window?.DecorView
         as Android.Views.ViewGroup;
      if (decorView is null) return;
      decorView.Post(() =>
      {
         ApplyTypefaceToTitle(GetItemTitle(item), item, decorView);
         var title = GetItemTitle(item);
         var icon  = GetVFIcon(item);
         if (title is not null && icon is not null)
            ApplyIconsToViewTree(decorView, [(title, icon)]);
      });
   }

   // --- Helpers ---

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

   private static void ApplyFlyoutRow(Shell shell, Android.Views.ViewGroup row)
   {
      var title = FindFirstText(row);
      if (title is null) return;
      var item = FindTrackedItemByTitle(shell, title);
      if (item is null) return;
      ApplyTypefaceToTitle(title, item, row);
      var icon = GetVFIcon(item);
      if (icon is not null)
         ApplyIconsToViewTree(row, [(title, icon)]);
   }

   private static void PrewarmFlyoutRecyclerViews(Shell shell, Android.Views.ViewGroup root)
   {
      foreach (var recyclerView in FindRecyclerViews(root))
      {
         if (_prewarmedRecyclers.TryGetValue(recyclerView, out _)) continue;
         _prewarmedRecyclers.GetOrCreateValue(recyclerView);
         recyclerView.Post(() => PrewarmRecyclerView(shell, recyclerView));
      }
   }

   private static List<RecyclerView> FindRecyclerViews(Android.Views.ViewGroup root)
   {
      var results = new List<RecyclerView>();
      CollectRecyclerViews(root, results);
      return results;
   }

   private static void CollectRecyclerViews(Android.Views.ViewGroup root, List<RecyclerView> results)
   {
      for (int i = 0; i < root.ChildCount; i++)
      {
         var child = root.GetChildAt(i);
         if (child is AndroidX.AppCompat.Widget.Toolbar) continue;
         if (child is RecyclerView rv)
            results.Add(rv);
         else if (child is Android.Views.ViewGroup vg)
            CollectRecyclerViews(vg, results);
      }
   }

   private static void PrewarmRecyclerView(Shell shell, RecyclerView recyclerView)
   {
      if (recyclerView.Handle == IntPtr.Zero) return;
      var adapter = recyclerView.GetAdapter();
      if (adapter is null) return;

      var itemCount = adapter.ItemCount;
      if (itemCount <= 0) return;

      var pool = recyclerView.GetRecycledViewPool();

      for (int position = 0; position < itemCount; position++)
      {
         RecyclerView.ViewHolder? holder = null;

         try
         {
            var viewType = adapter.GetItemViewType(position);
            holder = (RecyclerView.ViewHolder)adapter.CreateViewHolder(recyclerView, viewType);
            adapter.BindViewHolder(holder, position);

            if (holder.ItemView is Android.Views.ViewGroup row)
               ApplyFlyoutRow(shell, row);
         }
         catch
         {
            return;
         }
         finally
         {
            if (holder is not null)
               pool.PutRecycledView(holder);
         }
      }
   }

   private static void ApplyTypefaceToTitle(string? title, BindableObject item, Android.Views.ViewGroup root)
   {
      if (string.IsNullOrEmpty(title)) return;
      var context = Android.App.Application.Context;
      var typeface = AndroidFontBuilder<BindableObject>.Build(item, context);
      if (typeface is null) return;
      var fontSize = VariableFont.GetFontSize(item);
      FindAndApplyTypeface(root, title, typeface, fontSize);
   }

   private static bool ApplyTypefaceToTitleChecked(string title, BindableObject item, Android.Views.ViewGroup root)
   {
      var context = Android.App.Application.Context;
      var typeface = AndroidFontBuilder<BindableObject>.Build(item, context);
      if (typeface is null) return false;
      var fontSize = VariableFont.GetFontSize(item);
      return FindAndApplyTypefaceChecked(root, title, typeface, fontSize);
   }

   // MAUI's Android Shell flyout uses a custom item layout, not standard NavigationView
   // menu icon slots. We find the ImageView that is a sibling of the matching TextView
   // inside the same ViewGroup row container.
   // Toolbars are skipped by type so we never touch the hamburger/navigation icon.
   private static void ApplyIconsToViewTree(
      Android.Views.ViewGroup root,
      List<(string title, FontImageSource icon)> items)
   {
      for (int i = 0; i < root.ChildCount; i++)
      {
         var child = root.GetChildAt(i);

         if (child is AndroidX.AppCompat.Widget.Toolbar) continue;

         if (child is TextView tv && !string.IsNullOrEmpty(tv.Text))
         {
            foreach (var (title, icon) in items)
            {
               if (tv.Text != title) continue;
               if (tv.Parent is not Android.Views.ViewGroup row) break;

               for (int j = 0; j < row.ChildCount; j++)
               {
                  var sibling = row.GetChildAt(j);
                  if (sibling is Android.Widget.ImageButton) continue;
                  if (sibling is not Android.Widget.ImageView iv) continue;
                  var drawable = CustomFontImageSourceHandler.CreateVariableDrawable(icon);
                  if (drawable is not null)
                  {
                     iv.SetImageDrawable(drawable);
                     ResizeImageView(iv, icon);
                     if (VariableFont._imageElementCache.TryGetValue(icon, out var mauiImage))
                     {
                        var vfSize = VariableFont.GetFontSize(icon);
                        var sz = vfSize is > 0 ? vfSize.Value : icon.Size > 0 ? icon.Size : -1;
                        if (sz > 0)
                        {
                           mauiImage.WidthRequest = sz;
                           mauiImage.HeightRequest = sz;
                        }
                     }
                  }
                  break;
               }
               break;
            }
         }
         else if (child is Android.Views.ViewGroup vg)
         {
            ApplyIconsToViewTree(vg, items);
         }
      }
   }

   private static FontImageSource? GetVFIcon(BindableObject? item)
   {
      var source = item switch
      {
         MenuItem mi  => mi.IconImageSource as FontImageSource,
         BaseShellItem bsi => bsi.Icon as FontImageSource,
         _ => null
      };
      return source is not null && VariableFont.HasAnyProperty(source) ? source : null;
   }

   private static void FindAndApplyTypeface(
      Android.Views.ViewGroup parent,
      string title,
      Android.Graphics.Typeface typeface,
      double? fontSize)
   {
      for (int i = 0; i < parent.ChildCount; i++)
      {
         var child = parent.GetChildAt(i);
         if (child is BottomNavigationView) continue;
         if (child is AndroidX.AppCompat.Widget.Toolbar) continue;
         if (child is TextView tv && tv.Text == title)
         {
            tv.Typeface = typeface;
            if (fontSize is double size && size > 0)
               tv.SetTextSize(Android.Util.ComplexUnitType.Sp, (float)size);
         }
         else if (child is Android.Views.ViewGroup vg)
            FindAndApplyTypeface(vg, title, typeface, fontSize);
      }
   }

   private static bool FindAndApplyTypefaceChecked(
      Android.Views.ViewGroup parent,
      string title,
      Android.Graphics.Typeface typeface,
      double? fontSize)
   {
      for (int i = 0; i < parent.ChildCount; i++)
      {
         var child = parent.GetChildAt(i);
         if (child is BottomNavigationView) continue;
         if (child is AndroidX.AppCompat.Widget.Toolbar) continue;
         if (child is TextView tv && tv.Text == title)
         {
            tv.Typeface = typeface;
            if (fontSize is double size && size > 0)
               tv.SetTextSize(Android.Util.ComplexUnitType.Sp, (float)size);
            return true;
         }
         if (child is Android.Views.ViewGroup vg && FindAndApplyTypefaceChecked(vg, title, typeface, fontSize))
            return true;
      }
      return false;
   }

   private static string? GetItemTitle(BindableObject? item) => item switch
   {
      MenuItem mi => mi.Text,
      BaseShellItem bsi => bsi.Title,
      _ => null
   };

   private static void ResizeImageView(Android.Widget.ImageView iv, FontImageSource source, double? sizeOverride = null)
   {
      var vfSize = sizeOverride ?? VariableFont.GetFontSize(source);
      var size = vfSize is > 0 ? vfSize.Value : source.Size > 0 ? source.Size : 0;
      if (size <= 0) return;

      var density = iv.Context?.Resources?.DisplayMetrics?.Density ?? 1f;
      var px = (int)(size * density);
      var lp = iv.LayoutParameters;
      if (lp is null) return;
      lp.Width  = px;
      lp.Height = px;
      iv.LayoutParameters = lp;
      SetDrawableBounds(iv.Drawable, px);
      iv.RequestLayout();
   }

   private static void SetDrawableBounds(Android.Graphics.Drawables.Drawable? drawable, int px)
   {
      drawable?.SetBounds(0, 0, px, px);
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
