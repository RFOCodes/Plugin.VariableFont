#if WINDOWS
using System.Reflection;
using System.Runtime.CompilerServices;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Plugin.VariableFont.Helpers;
using WFrame = Microsoft.UI.Xaml.Controls.Frame;
using Page = Microsoft.Maui.Controls.Page;
using WImage = Microsoft.UI.Xaml.Controls.Image;

namespace Plugin.VariableFont;

/// <summary>
/// Applies variable fonts to a window's navigation chrome on Windows: the title, Shell flyout items, the
/// navigation items MAUI shows as tabs (Shell and TabbedPage), toolbar items, the Shell flyout icon and
/// search box, plus their FontImageSource icons.
/// </summary>
/// <remarks>
/// <para>
/// WinUI builds that chrome from templates (MauiToolbar, NavigationView, CommandBar) and recycles the
/// containers, so there is no single place to set a font once. Instead, after every layout pass of the
/// window the chrome is walked once (page content, hosted in a Frame, is skipped) and each element is
/// matched to the MAUI element behind it: NavigationViewItems through their view model
/// (MAUI's NavigationViewItemViewModel.Data), AppBarButtons through their DataContext (the ToolbarItem).
/// Values are only written when they differ, so a pass that changes nothing does not trigger another
/// layout.
/// </para>
/// <para>
/// Mapping (same as Android / iOS): the innermost NavigationPage with VariableFont properties, else the
/// Shell, styles the title; a ShellItem, ShellSection, ShellContent, MenuItem, ToolbarItem or tab page
/// styles its own text (a tab page falls back to its TabbedPage); on an icon
/// <see cref="FontImageSource"/>, <c>FontSize</c> sizes the flyout icon and <c>FontSizeTabBar</c> the
/// tab icon, and every axis is rendered through <see cref="WindowsGlyphRenderer"/>.
/// </para>
/// </remarks>
internal static class WindowsChromeStyler
{
   private sealed class WindowState
   {
      public WeakReference<Microsoft.Maui.Controls.Window> Window = null!;
      public FrameworkElement? Root;
      public bool Scheduled;
   }

   private sealed class IconState
   {
      public string Signature = "";
      public ImageIcon? Icon;
   }

   private static readonly ConditionalWeakTable<Microsoft.Maui.Controls.Window, WindowState> _windows = new();
   private static readonly ConditionalWeakTable<FrameworkElement, IconState> _icons = new();
   private static readonly ConditionalWeakTable<Shell, object> _shellHooks = new();
   private static PropertyInfo? _dataProperty;
   private static bool _appHooked;

   /// <summary>Starts (or refreshes) chrome styling for the Shell's window.</summary>
   public static void Attach(Shell shell)
   {
      if (!_shellHooks.TryGetValue(shell, out _))
      {
         _shellHooks.Add(shell, new object());
         shell.Navigated += (_, _) => Refresh(shell);
         shell.HandlerChanged += (_, _) => Refresh(shell);
         shell.PropertyChanged += (_, e) =>
         {
            if (e.PropertyName == Shell.FlyoutIsPresentedProperty.PropertyName ||
                e.PropertyName == Shell.FlyoutIconProperty.PropertyName)
               Refresh(shell);
         };
      }
      Refresh(shell);
   }

   /// <summary>Re-applies the chrome of the window an element belongs to (or of every window).</summary>
   public static void Refresh(Element? element)
   {
      HookApplication();
      var app = Microsoft.Maui.Controls.Application.Current;
      if (app is null) return;

      var window = FindWindow(element);
      if (window is not null) Attach(window);
      else
         foreach (var w in app.Windows)
            Attach(w);
   }

   // Pages built before their window exists (XAML) are picked up once a page appears.
   private static void HookApplication()
   {
      if (_appHooked || Microsoft.Maui.Controls.Application.Current is not { } app) return;
      _appHooked = true;
      app.PageAppearing += (_, page) => Refresh(page);
   }

   private static Microsoft.Maui.Controls.Window? FindWindow(Element? element)
   {
      for (var e = element; e is not null; e = e.Parent)
         if (e is Microsoft.Maui.Controls.Window window) return window;
      return null;
   }

   private static void Attach(Microsoft.Maui.Controls.Window window)
   {
      if (!_windows.TryGetValue(window, out var state))
      {
         state = new WindowState { Window = new WeakReference<Microsoft.Maui.Controls.Window>(window) };
         _windows.Add(window, state);
         window.HandlerChanged += (_, _) => Bind(state);
         window.PropertyChanged += (_, e) =>
         {
            if (e.PropertyName == nameof(Microsoft.Maui.Controls.Window.Page)) Schedule(state);
         };
      }

      Bind(state);
      Schedule(state);
   }

   private static void Bind(WindowState state)
   {
      if (!state.Window.TryGetTarget(out var window)) return;
      if (window.Handler?.PlatformView is not Microsoft.UI.Xaml.Window { Content: FrameworkElement root }) return;
      if (ReferenceEquals(root, state.Root)) return;

      state.Root = root;
      root.LayoutUpdated += (_, _) => Schedule(state);
      root.Loaded += (_, _) => Schedule(state);
   }

   private static void Schedule(WindowState state)
   {
      if (state.Scheduled) return;
      var queue = state.Root?.DispatcherQueue ?? DispatcherQueue.GetForCurrentThread();
      if (queue is null) return;

      state.Scheduled = true;
      queue.TryEnqueue(DispatcherQueuePriority.Low, () =>
      {
         state.Scheduled = false;
         if (state.Window.TryGetTarget(out var window) && state.Root is { } root)
            ApplyAll(window, root);
      });
   }

   private sealed record PassContext(IMauiContext? Context, ChromeSources.Chain Chain);

   private static void ApplyAll(Microsoft.Maui.Controls.Window window, FrameworkElement root)
   {
      try
      {
         var chain = ChromeSources.Resolve(window.Page);
         Walk(root, new PassContext(window.Handler?.MauiContext, chain));
      }
      catch (Exception ex)
      {
         System.Diagnostics.Debug.WriteLine($"[VariableFont] Navigation chrome styling failed: {ex.Message}");
      }
   }

   private static void Walk(DependencyObject node, PassContext pass)
   {
      switch (node)
      {
         case WFrame:
            return; // page content: styled by the page's own controls
         case TextBlock { Name: "title" } title when pass.Chain.Title is { } titleSource && IsToolbarTitle(title):
            WindowsFontApplier<BindableObject>.ApplyIfChanged(titleSource, title, pass.Context);
            return;
         case AppBarButton { DataContext: ToolbarItem toolbarItem } button:
            ApplyToToolbarItem(button, toolbarItem, pass.Context);
            return;
         case Microsoft.UI.Xaml.Controls.Button { Name: "TogglePaneButton" } toggle when pass.Chain.Shell is { } shell:
            ApplyFlyoutButtonIcon(toggle, shell, pass.Context);
            break;
         case AutoSuggestBox box when pass.Chain.Leaf is { } leaf && Shell.GetSearchHandler(leaf) is { } search
                                      && VariableFont.HasAnyProperty(search):
            WindowsFontApplier<SearchHandler>.ApplyIfChanged(search, box, pass.Context);
            if (FindDescendant<TextBox>(box, _ => true) is { } input)
               WindowsFontApplier<SearchHandler>.ApplyIfChanged(search, input, pass.Context);
            return;
         case NavigationViewItem item:
            ApplyToItem(item, pass.Context);
            break; // continue: nested items (sub menus) have their own containers
      }

      var count = VisualTreeHelper.GetChildrenCount(node);
      for (var i = 0; i < count; i++)
         Walk(VisualTreeHelper.GetChild(node, i), pass);
   }

   // The title is the "title" TextBlock of MAUI's toolbar (MauiToolbar).
   private static bool IsToolbarTitle(TextBlock title)
   {
      for (var p = VisualTreeHelper.GetParent(title); p is not null; p = VisualTreeHelper.GetParent(p))
         if (p.GetType().Name == "MauiToolbar") return true;
      return false;
   }

   // Toolbar items are AppBarButtons (DataContext = the ToolbarItem): the label TextBlocks take the item's
   // font, and a variable FontImageSource icon is rendered with every axis.
   private static void ApplyToToolbarItem(AppBarButton button, ToolbarItem item, IMauiContext? context)
   {
      if (VariableFont.HasAnyProperty(item))
         foreach (var tb in TextBlocks(button))
            if (tb.Name is "TextLabel" or "OverflowTextLabel")
               WindowsFontApplier<ToolbarItem>.ApplyIfChanged(item, tb, context);

      if (ChromeSources.VariableIcon(item.IconImageSource) is { } icon && RenderedIcon(button, icon, context, null) is { } image)
         if (!ReferenceEquals(button.Icon, image)) button.Icon = image;
   }

   // MAUI shows Shell.FlyoutIcon as an ImageIcon inside the pane toggle button.
   private static void ApplyFlyoutButtonIcon(Microsoft.UI.Xaml.Controls.Button toggle, Shell shell, IMauiContext? context)
   {
      if (ChromeSources.VariableIcon(shell.FlyoutIcon) is not { } icon) return;
      if (FindDescendant<ImageIcon>(toggle, _ => true) is not { } current) return;
      if (RenderedIcon(toggle, icon, context, null) is { Source: { } source } && !ReferenceEquals(current.Source, source))
         current.Source = source;
   }

   /// <summary>An ImageIcon of <paramref name="icon"/> rendered with its axes, cached per host element.</summary>
   private static ImageIcon? RenderedIcon(FrameworkElement host, FontImageSource icon, IMauiContext? context, double? sizeOverride)
   {
      var signature = string.Join('|',
         icon.Glyph, icon.FontFamily, icon.Size, icon.Color?.ToArgbHex(), sizeOverride,
         VariationAxisStringBuilder.Build(VariationAxes.Collect(icon)), VariableFont.GetFontFamily(icon));

      if (!_icons.TryGetValue(host, out var state))
      {
         state = new IconState();
         _icons.Add(host, state);
      }

      if (state.Signature != signature || state.Icon is null)
      {
         var color = icon.Color ?? (Microsoft.Maui.Controls.Application.Current?.RequestedTheme == AppTheme.Dark ? Colors.White : Colors.Black);
         var rendered = WindowsGlyphRenderer.Render(
            icon, context, sizeOverride: sizeOverride, useVariableFontSize: sizeOverride is > 0, color: color);
         if (rendered is null) return null;
         state.Icon = new ImageIcon { Source = rendered };
         state.Signature = signature;
      }
      return state.Icon;
   }

   private static void ApplyToItem(NavigationViewItem item, IMauiContext? context)
   {
      if (ItemData(item) is not Element wrapped) return;
      var data = Unwrap(wrapped);
      var styled = data is Page tabPage ? ChromeSources.TabStyle(tabPage) : StyledItem(data);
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
         var inTabBar = !inFlyout && wrapped is ShellSection or Page or ShellContent { Parent: ShellSection { Items.Count: 1 } };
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
      if (RenderedIcon(item, icon, context, tabSize) is not { } image) return;

      if (!ReferenceEquals(item.Icon, image))
      {
         SetViewModelIcon(item, image);
         if (!ReferenceEquals(item.Icon, image)) item.Icon = image;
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
      Page page => page.Title,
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
            Page page => page.IconImageSource as FontImageSource,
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
