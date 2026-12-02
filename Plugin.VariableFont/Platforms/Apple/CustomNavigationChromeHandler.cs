#if IOS || MACCATALYST
using System.Reflection;
using System.Runtime.CompilerServices;
using Plugin.VariableFont.Helpers;
using UIKit;

namespace Plugin.VariableFont;

/// <summary>
/// NavigationPage title, toolbar items (text and FontImageSource icons), TabbedPage tabs, the Shell
/// flyout icon and the Shell search box on iOS and macCatalyst.
/// </summary>
/// <remarks>
/// MAUI rebuilds the navigation item and tab bar appearance on navigation, so the chrome is re-styled
/// after every page appearance, push / pop, tab change and Shell navigation (and when a VariableFont
/// property of one of these elements changes), on the next run-loop turns after MAUI's own updates.
/// Titles and tab labels go through the bar appearances (per item for tabs, which UITabBarItem allows
/// since iOS 13); toolbar items use their title text attributes; icons are rendered glyph images.
/// The Shell title keeps its own handler (CustomShellHandler).
/// </remarks>
internal static class CustomNavigationChromeHandler
{
   private sealed class IconCache
   {
      public string Signature = "";
      public UIImage? Image;
   }

   private static readonly ConditionalWeakTable<BindableObject, IconCache> _icons = new();
   private static readonly ConditionalWeakTable<Page, object> _hookedPages = new();
   private static bool _appHooked;
   private static bool _scheduled;
   private static FieldInfo? _toolbarItemField;

   public static void Apply(BindableObject? element)
   {
      HookApplication();
      if (element is Page page) HookPage(page);
      Schedule();
   }

   private static void HookApplication()
   {
      if (_appHooked || Microsoft.Maui.Controls.Application.Current is not { } app) return;
      _appHooked = true;
      app.PageAppearing += (_, page) =>
      {
         HookPage(page);
         Schedule();
      };
   }

   private static void HookPage(Page page)
   {
      for (Element? e = page; e is not null; e = e.Parent)
      {
         if (e is not Page p || _hookedPages.TryGetValue(p, out _)) continue;
         switch (p)
         {
            case NavigationPage n:
               _hookedPages.Add(n, new object());
               n.Pushed += (_, _) => Schedule();
               n.Popped += (_, _) => Schedule();
               break;
            case TabbedPage t:
               _hookedPages.Add(t, new object());
               t.CurrentPageChanged += (_, _) => Schedule();
               break;
            case Shell s:
               _hookedPages.Add(s, new object());
               s.Navigated += (_, _) => Schedule();
               break;
         }
      }
   }

   // MAUI applies its own navigation item / tab bar updates asynchronously after these events: style
   // on the next turns, and once more a little later for transitions.
   private static void Schedule()
   {
      if (_scheduled) return;
      _scheduled = true;
      Microsoft.Maui.ApplicationModel.MainThread.BeginInvokeOnMainThread(async () =>
      {
         try
         {
            await Task.Yield();
            await Task.Yield();
            ApplyAll();
            _scheduled = false;
            await Task.Delay(350);
            ApplyAll();
         }
         catch (Exception ex)
         {
            _scheduled = false;
            System.Diagnostics.Debug.WriteLine($"[VariableFont] Navigation chrome styling failed: {ex.Message}");
         }
      });
   }

   private static void ApplyAll()
   {
      foreach (var window in Microsoft.Maui.Controls.Application.Current?.Windows ?? [])
      {
         if (window.Page is not { } root) continue;
         if (window.Handler?.PlatformView is not UIWindow { RootViewController: { } rootController }) continue;

         var chain = ChromeSources.Resolve(root);
         var pages = AllPages(root).ToList();

         foreach (var controller in Controllers(rootController))
         {
            switch (controller)
            {
               case UINavigationController nav:
                  StyleNavigation(nav, pages, chain);
                  break;
               case UITabBarController tabs:
                  StyleTabs(tabs, pages);
                  break;
            }
         }
      }
   }

   private static IEnumerable<Page> AllPages(Page page)
   {
      yield return page;
      IEnumerable<Page> children = page switch
      {
         NavigationPage n => n.Navigation.NavigationStack,
         TabbedPage t => t.Children,
         FlyoutPage f => new[] { f.Flyout, f.Detail },
         _ => []
      };
      foreach (var child in children)
         if (child is not null)
            foreach (var nested in AllPages(child))
               yield return nested;
   }

   private static IEnumerable<UIViewController> Controllers(UIViewController? vc)
   {
      if (vc is null) yield break;
      yield return vc;
      foreach (var child in vc.ChildViewControllers)
         foreach (var nested in Controllers(child))
            yield return nested;
      if (vc.PresentedViewController is { } presented)
         foreach (var nested in Controllers(presented))
            yield return nested;
   }

   private static UIViewController? ControllerOf(Page page) =>
      (page.Handler as IPlatformViewHandler)?.ViewController;

   /// <summary>The variable font of <paramref name="source"/> at its VariableFont.FontSize, else at <paramref name="defaultSize"/>.</summary>
   private static UIFont? Font(BindableObject source, nfloat defaultSize)
   {
      if (!VariableFont.HasAnyProperty(source)) return null;
      if (string.IsNullOrEmpty(FontHelper.FontFamily(source))) return null;
      var font = CustomUIFontBuilder<BindableObject>.Build(source, string.Empty);
      return VariableFont.GetFontSize(source) is > 0 ? font : UIFont.FromDescriptor(font.FontDescriptor, defaultSize);
   }

   private static void StyleNavigation(UINavigationController nav, List<Page> pages, ChromeSources.Chain chain)
   {
      // NavigationPage title (the Shell title has its own handler).
      var navigationPage = pages.OfType<NavigationPage>().FirstOrDefault(p => ReferenceEquals(ControllerOf(p), nav));
      if (navigationPage is not null && Font(navigationPage, 17) is { } titleFont)
         StyleTitle(nav, titleFont);

      var navigationItem = nav.TopViewController?.NavigationItem;
      if (navigationItem is null) return;

      foreach (var button in (navigationItem.RightBarButtonItems ?? []).Concat(navigationItem.LeftBarButtonItems ?? []))
         if (ToolbarItemOf(button) is { } item)
            StyleToolbarItem(button, item);

      if (chain.Shell is { } shell && navigationPage is null)
      {
         var backButton = ChromeSources.BackButton(chain.Leaf);
         if (backButton is not null) StyleBackButton(nav, navigationItem, backButton);

         // MAUI shows Shell.FlyoutIcon as the page's plain left bar button item (pushed pages included), unless
         // the page's back button behavior has its own icon or a text.
         var behavior = chain.Leaf is null ? null : Shell.GetBackButtonBehavior(chain.Leaf);
         if (behavior?.IconOverride is null && string.IsNullOrWhiteSpace(behavior?.TextOverride) &&
             ChromeSources.VariableIcon(shell.FlyoutIcon) is { } icon &&
             navigationItem.LeftBarButtonItem is { } flyoutButton && ToolbarItemOf(flyoutButton) is null &&
             Image(shell, icon) is { } image && !ReferenceEquals(flyoutButton.Image, image))
            flyoutButton.Image = image;

         if (chain.Leaf is { } leaf && Shell.GetSearchHandler(leaf) is { } search &&
             navigationItem.SearchController?.SearchBar.SearchTextField is { } field &&
             Font(search, field.Font?.PointSize ?? (nfloat)17) is { } searchFont &&
             !FontEquals(field.Font, searchFont))
            field.Font = searchFont;
      }
   }

   // MAUI shows the IconOverride as the page's plain left bar button item, and the TextOverride (on a pushed
   // page without an icon) as the system back button's title, drawn with the top item's back button appearance.
   private static void StyleBackButton(UINavigationController nav, UINavigationItem navigationItem, BackButtonBehavior behavior)
   {
      if (ChromeSources.VariableIcon(behavior.IconOverride) is { } icon)
      {
         if (navigationItem.LeftBarButtonItem is { } button && ToolbarItemOf(button) is null &&
             Image(behavior, icon) is { } image && !ReferenceEquals(button.Image, image))
            button.Image = image;
         return;
      }

      if (string.IsNullOrWhiteSpace(behavior.TextOverride) || nav.ViewControllers is not { Length: >= 2 } controllers) return;
      if (navigationItem.LeftBarButtonItem is not null) return;
      if (Font(behavior, 17) is not { } font) return;

      // The title comes from the previous item's BackBarButtonItem, which MAUI creates with the text.
      if (controllers[^2].NavigationItem.BackBarButtonItem is { } backItem && backItem.Title == behavior.TextOverride &&
          !(_toolbarFonts.TryGetValue(backItem, out var applied) && FontEquals(applied, font)))
      {
         foreach (var state in new[] { UIControlState.Normal, UIControlState.Highlighted, UIControlState.Disabled, UIControlState.Focused })
         {
            var attributes = new UIStringAttributes { Font = font };
            if (backItem.GetTitleTextAttributes(state)?.ForegroundColor is { } color) attributes.ForegroundColor = color;
            backItem.SetTitleTextAttributes(attributes, state);
         }
         _toolbarFonts.AddOrUpdate(backItem, font);
      }

      if (FontEquals(BackTitleFont(navigationItem.StandardAppearance), font)) return;

      var bar = nav.NavigationBar;
      UINavigationBarAppearance Styled(UINavigationBarAppearance? source)
      {
         var appearance = source?.Copy() as UINavigationBarAppearance ?? new UINavigationBarAppearance();
         if (source is null) appearance.ConfigureWithDefaultBackground();
         var back = appearance.BackButtonAppearance;
         foreach (var state in new[] { back.Normal, back.Highlighted, back.Disabled, back.Focused })
         {
            var keys = new List<Foundation.NSString>();
            var values = new List<Foundation.NSObject>();
            foreach (var pair in state.TitleTextAttributes ?? new Foundation.NSDictionary<Foundation.NSString, Foundation.NSObject>())
            {
               if (pair.Key.IsEqual(UIStringAttributeKey.Font)) continue;
               if (pair.Key is not Foundation.NSString key) continue;
               keys.Add(key);
               values.Add(pair.Value);
            }
            keys.Add(UIStringAttributeKey.Font);
            values.Add(font);
            state.TitleTextAttributes = Foundation.NSDictionary<Foundation.NSString, Foundation.NSObject>.FromObjectsAndKeys(
               values.ToArray(), keys.ToArray(), keys.Count);
         }
         return appearance;
      }

      navigationItem.StandardAppearance = Styled(navigationItem.StandardAppearance ?? bar.StandardAppearance);
      navigationItem.ScrollEdgeAppearance = Styled(navigationItem.ScrollEdgeAppearance ?? bar.ScrollEdgeAppearance ?? bar.StandardAppearance);
      navigationItem.CompactAppearance = Styled(navigationItem.CompactAppearance ?? bar.CompactAppearance ?? bar.StandardAppearance);
   }

   private static UIFont? BackTitleFont(UINavigationBarAppearance? appearance) =>
      appearance?.BackButtonAppearance.Normal.TitleTextAttributes is { } attributes &&
      attributes.TryGetValue(UIStringAttributeKey.Font, out var font) ? font as UIFont : null;

   private static void StyleTitle(UINavigationController nav, UIFont font)
   {
      var bar = nav.NavigationBar;
      if (FontEquals(bar.StandardAppearance?.TitleTextAttributes?.Font, font) &&
          FontEquals(nav.TopViewController?.NavigationItem.StandardAppearance?.TitleTextAttributes?.Font, font))
         return;

      UINavigationBarAppearance Styled(UINavigationBarAppearance? source)
      {
         var appearance = source?.Copy() as UINavigationBarAppearance ?? new UINavigationBarAppearance();
         if (source is null) appearance.ConfigureWithDefaultBackground();
         var attributes = appearance.TitleTextAttributes ?? new UIStringAttributes();
         appearance.TitleTextAttributes = new UIStringAttributes(attributes.Dictionary.MutableCopy() as Foundation.NSDictionary) { Font = font };
         var large = appearance.LargeTitleTextAttributes ?? new UIStringAttributes();
         appearance.LargeTitleTextAttributes = new UIStringAttributes(large.Dictionary.MutableCopy() as Foundation.NSDictionary) { Font = UIFont.FromDescriptor(font.FontDescriptor, (nfloat)Math.Max(font.PointSize, 34)) };
         return appearance;
      }

      bar.StandardAppearance = Styled(bar.StandardAppearance);
      bar.ScrollEdgeAppearance = Styled(bar.ScrollEdgeAppearance ?? bar.StandardAppearance);
      bar.CompactAppearance = Styled(bar.CompactAppearance ?? bar.StandardAppearance);

      if (nav.TopViewController?.NavigationItem is { } item)
      {
         item.StandardAppearance = Styled(item.StandardAppearance ?? bar.StandardAppearance);
         item.ScrollEdgeAppearance = Styled(item.ScrollEdgeAppearance ?? bar.ScrollEdgeAppearance);
         item.CompactAppearance = Styled(item.CompactAppearance ?? bar.CompactAppearance);
      }
   }

   // MAUI's PrimaryToolbarItem keeps its ToolbarItem in a private weak reference.
   private static ToolbarItem? ToolbarItemOf(UIBarButtonItem button)
   {
      var type = button.GetType();
      if (type.Name != "PrimaryToolbarItem" && type.Name != "SecondaryToolbarItem") return null;
      var field = _toolbarItemField?.DeclaringType == type
         ? _toolbarItemField
         : type.GetField("_item", BindingFlags.Instance | BindingFlags.NonPublic);
      _toolbarItemField = field;
      return field?.GetValue(button) is WeakReference<ToolbarItem> reference && reference.TryGetTarget(out var item) ? item : null;
   }

   // UIKit does not return per-item title attributes once a bar button item is in a navigation bar
   // (the font is still drawn), so the applied font is remembered per item instead of read back.
   private static readonly ConditionalWeakTable<UIBarButtonItem, UIFont> _toolbarFonts = new();

   private static void StyleToolbarItem(UIBarButtonItem button, ToolbarItem item)
   {
      if (Font(item, 17) is { } font &&
          !(_toolbarFonts.TryGetValue(button, out var applied) && FontEquals(applied, font)))
      {
         foreach (var state in new[] { UIControlState.Normal, UIControlState.Highlighted, UIControlState.Disabled })
         {
            var attributes = new UIStringAttributes { Font = font };
            if (button.GetTitleTextAttributes(state)?.ForegroundColor is { } color) attributes.ForegroundColor = color;
            button.SetTitleTextAttributes(attributes, state);
         }
         _toolbarFonts.AddOrUpdate(button, font);
      }

      if (ChromeSources.VariableIcon(item.IconImageSource) is { } icon && Image(item, icon) is { } image && !ReferenceEquals(button.Image, image))
         button.Image = image;
   }

   private static void StyleTabs(UITabBarController controller, List<Page> pages)
   {
      var tabbedPage = pages.OfType<TabbedPage>().FirstOrDefault(p => ReferenceEquals(ControllerOf(p), controller));
      if (tabbedPage is null) return;

      var items = controller.TabBar.Items ?? [];
      for (var i = 0; i < items.Length && i < tabbedPage.Children.Count; i++)
      {
         var tab = items[i];
         var page = tabbedPage.Children[i];
         if (tab.Title != page.Title) continue;

         if (ChromeSources.TabStyle(page) is { } style && Font(style, 10) is { } font &&
             !FontEquals(tab.StandardAppearance?.StackedLayoutAppearance.Normal.TitleTextAttributes?.Font, font))
         {
            tab.StandardAppearance = TabAppearance(controller.TabBar.StandardAppearance, font);
            if (OperatingSystem.IsIOSVersionAtLeast(15) || OperatingSystem.IsMacCatalystVersionAtLeast(15))
               tab.ScrollEdgeAppearance = TabAppearance(controller.TabBar.ScrollEdgeAppearance ?? controller.TabBar.StandardAppearance, font);
         }

         if (ChromeSources.VariableIcon(page.IconImageSource) is { } icon &&
             Image(page, icon, VariableFont.GetFontSizeTabBar(icon), template: true) is { } image &&
             !ReferenceEquals(tab.Image, image))
         {
            tab.Image = image;
            tab.SelectedImage = image;
         }
      }
   }

   private static UITabBarAppearance TabAppearance(UITabBarAppearance? source, UIFont font)
   {
      var appearance = source?.Copy() as UITabBarAppearance ?? new UITabBarAppearance();
      foreach (var layout in new[] { appearance.StackedLayoutAppearance, appearance.InlineLayoutAppearance, appearance.CompactInlineLayoutAppearance })
      {
         foreach (var state in new[] { layout.Normal, layout.Selected, layout.Focused, layout.Disabled })
         {
            var attributes = state.TitleTextAttributes ?? new UIStringAttributes();
            state.TitleTextAttributes = new UIStringAttributes(attributes.Dictionary.MutableCopy() as Foundation.NSDictionary) { Font = font };
         }
      }
      return appearance;
   }

   /// <summary>The icon rendered with its axes, cached per owner until one of its properties changes.</summary>
   private static UIImage? Image(BindableObject owner, FontImageSource icon, double? sizeOverride = null, bool template = false)
   {
      var signature = string.Join('|',
         icon.Glyph, icon.FontFamily, icon.Size, icon.Color?.ToArgbHex(), sizeOverride, template,
         VariationAxisStringBuilder.Build(VariationAxes.Collect(icon)), VariableFont.GetFontFamily(icon));

      var cache = _icons.GetOrCreateValue(owner);
      if (cache.Signature != signature || cache.Image is null)
      {
         var image = CustomFontImageSourceHandler.CreateVariableImage(icon, sizeOverride, useVariableFontSize: false);
         // Tab icons follow the tab bar's selected / unselected tint, as MAUI's own tab icons do.
         cache.Image = template ? image?.ImageWithRenderingMode(UIImageRenderingMode.AlwaysTemplate) : image;
         cache.Signature = signature;
      }
      return cache.Image;
   }

   private static bool FontEquals(UIFont? a, UIFont? b) =>
      a is not null && b is not null && a.PointSize == b.PointSize &&
      a.FontDescriptor.FontAttributes.Dictionary.IsEqualToDictionary(b.FontDescriptor.FontAttributes.Dictionary);
}
#endif
