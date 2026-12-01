#if WINDOWS
using System.Reflection;
using System.Runtime.CompilerServices;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Plugin.VariableFont.Helpers;
using WFrame = Microsoft.UI.Xaml.Controls.Frame;
using WImage = Microsoft.UI.Xaml.Controls.Image;

namespace Plugin.VariableFont;

/// <summary>
/// Applies variable fonts to the Shell chrome on Windows: the title, the flyout items and the
/// navigation items MAUI shows as tabs, plus their FontImageSource icons.
/// </summary>
/// <remarks>
/// <para>
/// WinUI's NavigationView builds that chrome from templates and recycles the item containers, so
/// there is no single place to set a font once. Instead, after every layout pass of the Shell's
/// platform view the chrome is walked once (page content, hosted in a Frame, is skipped) and each
/// text or icon element is matched to the MAUI item behind it through the item's view model
/// (MAUI's NavigationViewItemViewModel.Data). Values are only written when they differ, so a pass that
/// changes nothing does not trigger another layout.
/// </para>
/// <para>
/// Mapping (same as Android / iOS): the Shell's properties style the title; a ShellItem,
/// ShellSection, ShellContent or MenuItem styles its own text in the flyout and in the tab strip;
/// on an icon <see cref="FontImageSource"/>, <c>FontSize</c> sizes the flyout icon and
/// <c>FontSizeTabBar</c> the tab icon, and every axis is rendered through
/// <see cref="WindowsGlyphRenderer"/>.
/// </para>
/// </remarks>
internal static class WindowsShellStyler
{
   private sealed class ShellState
   {
      public WeakReference<Shell> Shell = null!;
      public FrameworkElement? Root;
      public bool Scheduled;
   }

   private sealed class IconState
   {
      public string Signature = "";
      public ImageIcon? Icon;
   }

   private static readonly ConditionalWeakTable<Shell, ShellState> _shells = new();
   private static readonly ConditionalWeakTable<NavigationViewItem, IconState> _icons = new();
   private static PropertyInfo? _dataProperty;

   public static void Attach(Shell shell)
   {
      if (!_shells.TryGetValue(shell, out var state))
      {
         state = new ShellState { Shell = new WeakReference<Shell>(shell) };
         _shells.Add(shell, state);
         shell.HandlerChanged += (_, _) => Bind(state);
         shell.Navigated += (_, _) => Schedule(state);
         shell.PropertyChanged += (_, e) =>
         {
            if (e.PropertyName == Shell.FlyoutIsPresentedProperty.PropertyName) Schedule(state);
         };
      }

      Bind(state);
      Schedule(state);
   }

   /// <summary>Re-applies the chrome of the Shell an item belongs to (or of the current Shell).</summary>
   public static void Refresh(Element? item)
   {
      var shell = FindShell(item) ?? Shell.Current;
      if (shell is not null) Attach(shell);
   }

   private static Shell? FindShell(Element? element)
   {
      for (var e = element; e is not null; e = e.Parent)
         if (e is Shell shell) return shell;
      return null;
   }

   private static void Bind(ShellState state)
   {
      if (!state.Shell.TryGetTarget(out var shell)) return;
      if (shell.Handler?.PlatformView is not FrameworkElement root || ReferenceEquals(root, state.Root)) return;

      state.Root = root;
      root.LayoutUpdated += (_, _) => Schedule(state);
      root.Loaded += (_, _) => Schedule(state);
   }

   private static void Schedule(ShellState state)
   {
      if (state.Scheduled) return;
      var queue = state.Root?.DispatcherQueue ?? DispatcherQueue.GetForCurrentThread();
      if (queue is null) return;

      state.Scheduled = true;
      queue.TryEnqueue(DispatcherQueuePriority.Low, () =>
      {
         state.Scheduled = false;
         if (state.Shell.TryGetTarget(out var shell) && state.Root is { } root)
            ApplyAll(shell, root);
      });
   }

   private static void ApplyAll(Shell shell, FrameworkElement root)
   {
      try
      {
         var context = shell.Handler?.MauiContext;
         var styleTitle = VariableFont.HasAnyProperty(shell);
         Walk(root, shell, context, styleTitle);
      }
      catch (Exception ex)
      {
         System.Diagnostics.Debug.WriteLine($"[VariableFont] Shell chrome styling failed: {ex.Message}");
      }
   }

   private static void Walk(DependencyObject node, Shell shell, IMauiContext? context, bool styleTitle)
   {
      switch (node)
      {
         case WFrame:
            return; // page content: styled by the page's own controls
         case TextBlock { Name: "title" } title when styleTitle && IsToolbarTitle(title):
            WindowsFontApplier<Shell>.ApplyIfChanged(shell, title, context);
            return;
         case NavigationViewItem item:
            ApplyToItem(item, context);
            break; // continue: nested items (sub menus) have their own containers
      }

      var count = VisualTreeHelper.GetChildrenCount(node);
      for (var i = 0; i < count; i++)
         Walk(VisualTreeHelper.GetChild(node, i), shell, context, styleTitle);
   }

   // The Shell title is the "title" TextBlock of MAUI's toolbar (MauiToolbar).
   private static bool IsToolbarTitle(TextBlock title)
   {
      for (var p = VisualTreeHelper.GetParent(title); p is not null; p = VisualTreeHelper.GetParent(p))
         if (p.GetType().Name == "MauiToolbar") return true;
      return false;
   }

   private static void ApplyToItem(NavigationViewItem item, IMauiContext? context)
   {
      if (ItemData(item) is not Element wrapped) return;
      var data = Unwrap(wrapped);
      var styled = StyledItem(data);
      var title = TitleOf(data);
      // Flyout entries are ShellNavigationViewItems hosting a ShellFlyoutItemView (MAUI types, matched by
      // name because they are not public in every MAUI version).
      var inFlyout = item.GetType().Name == "ShellNavigationViewItem"
                     || FindDescendant<FrameworkElement>(item, e => e.GetType().Name == "ShellFlyoutItemView") is not null;

      if (styled is not null && !string.IsNullOrEmpty(title))
      {
         // The ShellItem's navigation lists its sections (a single-content section appears as its
         // ShellContent): that is the tab bar, where FontSizeTabBar replaces FontSize. The tabs of a
         // section with several ShellContents keep FontSize.
         var inTabBar = !inFlyout && wrapped is ShellSection or ShellContent { Parent: ShellSection { Items.Count: 1 } };
         var size = inTabBar ? VariableFont.GetFontSizeTabBar(styled) : null;
         foreach (var tb in TextBlocks(item))
            if (tb.Text == title && !IsInsideIcon(tb))
               WindowsFontApplier<BindableObject>.ApplyIfChanged(styled, tb, context, size);
      }

      var icon = IconOf(data);
      if (icon is null || !VariableFont.HasAnyProperty(icon)) return;

      if (inFlyout)
         ApplyFlyoutIcon(item, icon, context);
      else
         ApplyTabIcon(item, icon, context);
   }

   // Flyout entries are MAUI views (ShellFlyoutItemView): the icon is a MAUI Image whose FontImageSource
   // the Image handler already renders with its axes; only its size comes from VariableFont.FontSize.
   private static void ApplyFlyoutIcon(NavigationViewItem item, FontImageSource icon, IMauiContext? context)
   {
      var size = VariableFont.GetFontSize(icon);
      if (size is not > 0) return;
      if (!VariableFont._imageElementCache.TryGetValue(icon, out var image)) return;

      if (image.WidthRequest != size.Value) image.WidthRequest = size.Value;
      if (image.HeightRequest != size.Value) image.HeightRequest = size.Value;
   }

   // Tab items show MAUI's icon as a FontIcon, which cannot take variation axes: it is replaced with an
   // ImageIcon rendered with all of them. FontSizeTabBar resizes the icon box (WinUI scales the icon to it).
   private static void ApplyTabIcon(NavigationViewItem item, FontImageSource icon, IMauiContext? context)
   {
      var tabSize = VariableFont.GetFontSizeTabBar(icon);
      var signature = string.Join('|',
         icon.Glyph, icon.FontFamily, icon.Size, icon.Color?.ToArgbHex(), tabSize,
         VariationAxisStringBuilder.Build(VariationAxes.Collect(icon)), VariableFont.GetFontFamily(icon));

      if (!_icons.TryGetValue(item, out var state))
      {
         state = new IconState();
         _icons.Add(item, state);
      }

      if (state.Signature != signature || state.Icon is null)
      {
         var color = icon.Color ?? (Microsoft.Maui.Controls.Application.Current?.RequestedTheme == AppTheme.Dark ? Colors.White : Colors.Black);
         var rendered = WindowsGlyphRenderer.Render(
            icon, context, sizeOverride: tabSize, useVariableFontSize: tabSize is > 0, color: color);
         if (rendered is null) return;
         state.Icon = new ImageIcon { Source = rendered };
         state.Signature = signature;
      }

      if (!ReferenceEquals(item.Icon, state.Icon))
      {
         SetViewModelIcon(item, state.Icon);
         if (!ReferenceEquals(item.Icon, state.Icon)) item.Icon = state.Icon;
      }

      if (tabSize is > 0 && FindNamed<Viewbox>(item, "IconBox") is { } box)
      {
         if (box.Width != tabSize.Value) box.Width = tabSize.Value;
         if (box.Height != tabSize.Value) box.Height = tabSize.Value;
      }
   }

   // MAUI binds the container's Icon to its view model; updating the model keeps them in sync.
   private static void SetViewModelIcon(NavigationViewItem item, IconElement icon)
   {
      var vm = item.DataContext;
      var property = vm?.GetType().GetProperty("Icon", BindingFlags.Public | BindingFlags.Instance);
      if (property?.CanWrite == true && property.PropertyType.IsAssignableFrom(typeof(ImageIcon)))
         property.SetValue(vm, icon);
   }

   private static object? ItemData(NavigationViewItem item)
   {
      var vm = item.DataContext;
      if (vm is null) return null;
      var property = _dataProperty is not null && _dataProperty.DeclaringType == vm.GetType()
         ? _dataProperty
         : vm.GetType().GetProperty("Data", BindingFlags.Public | BindingFlags.Instance);
      if (property is null) return null;
      _dataProperty = property;
      return property.GetValue(vm);
   }

   /// <summary>
   /// The element whose VariableFont properties style a navigation entry: the item itself, or, for the
   /// implicit ShellItem / ShellSection wrappers MAUI creates around a single child, that child.
   /// </summary>
   internal static BindableObject? StyledItem(Element data)
   {
      for (Element? e = data; e is not null;)
      {
         if (VariableFont.HasAnyProperty(e)) return e;
         e = e switch
         {
            ShellItem { Items.Count: 1 } si => si.Items[0],
            ShellSection { Items.Count: 1 } ss => ss.Items[0],
            _ => null
         };
      }
      return null;
   }

   // MAUI shows a Shell MenuItem through an internal ShellItem wrapper (MenuShellItem) with a MenuItem property.
   private static Element Unwrap(Element data) =>
      data is ShellItem && data.GetType().GetProperty("MenuItem", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(data) is MenuItem menu
         ? menu
         : data;

   private static string? TitleOf(Element data) => data switch
   {
      BaseShellItem item => item.Title,
      MenuItem menu => menu.Text,
      _ => null
   };

   private static FontImageSource? IconOf(Element data)
   {
      for (Element? e = data; e is not null;)
      {
         var icon = e switch
         {
            BaseShellItem item => (item.FlyoutIcon ?? item.Icon) as FontImageSource,
            MenuItem menu => menu.IconImageSource as FontImageSource,
            _ => null
         };
         if (icon is not null && VariableFont.HasAnyProperty(icon)) return icon;
         e = e switch
         {
            ShellItem { Items.Count: 1 } si => si.Items[0],
            ShellSection { Items.Count: 1 } ss => ss.Items[0],
            _ => null
         };
      }
      return null;
   }

   private static bool IsInsideIcon(DependencyObject node)
   {
      for (var p = VisualTreeHelper.GetParent(node); p is not null and not NavigationViewItem; p = VisualTreeHelper.GetParent(p))
         if (p is IconElement) return true;
      return false;
   }

   private static IEnumerable<TextBlock> TextBlocks(DependencyObject root)
   {
      var count = VisualTreeHelper.GetChildrenCount(root);
      for (var i = 0; i < count; i++)
      {
         var child = VisualTreeHelper.GetChild(root, i);
         if (child is NavigationViewItem) continue; // nested items are handled on their own
         if (child is TextBlock tb) yield return tb;
         foreach (var nested in TextBlocks(child)) yield return nested;
      }
   }

   private static T? FindDescendant<T>(DependencyObject root, Func<T, bool> predicate) where T : DependencyObject
   {
      var count = VisualTreeHelper.GetChildrenCount(root);
      for (var i = 0; i < count; i++)
      {
         var child = VisualTreeHelper.GetChild(root, i);
         if (child is T match && predicate(match)) return match;
         if (child is NavigationViewItem) continue;
         if (FindDescendant(child, predicate) is { } nested) return nested;
      }
      return null;
   }

   private static T? FindNamed<T>(DependencyObject root, string name) where T : FrameworkElement
   {
      var count = VisualTreeHelper.GetChildrenCount(root);
      for (var i = 0; i < count; i++)
      {
         var child = VisualTreeHelper.GetChild(root, i);
         if (child is T match && match.Name == name) return match;
         if (child is NavigationViewItem) continue;
         if (FindNamed<T>(child, name) is { } nested) return nested;
      }
      return null;
   }
}
#endif
