namespace Plugin.VariableFont.TestHost.SelfTest;

/// <summary>
/// Pages used by the Windows and on-device self-tests for navigation chrome: a NavigationPage title
/// and toolbar items, TabbedPage tabs, and a Shell's flyout icon and search box. Each styled element has
/// a plain twin so a check can tell the plugin's rendering from the platform default.
/// </summary>
internal static class ChromeFixtures
{
   public const string Glyph = ""; // Material Symbols "home"

   public static FontImageSource Icon(bool variable, double size = 24)
   {
      var icon = new FontImageSource { FontFamily = "MaterialSymbols", Glyph = Glyph, Size = size, Color = Colors.White };
      if (variable)
      {
         VariableFont.SetWeight(icon, 700);
         VariableFont.SetFill(icon, true);
      }
      return icon;
   }

   public static NavigationPage Navigation(out ContentPage root)
   {
      root = new ContentPage
      {
         Title = "Nav title",
         Content = new Label { Text = "Navigation page", Margin = 20 },
      };

      var save = new ToolbarItem { Text = "Save", Order = ToolbarItemOrder.Primary };
      VariableFont.SetFontFamily(save, "Workbench");
      VariableFont.SetWeight(save, 700);
      var plainText = new ToolbarItem { Text = "Plain", Order = ToolbarItemOrder.Primary };
      var plainIcon = new ToolbarItem { Text = "PlainIcon", IconImageSource = Icon(false), Order = ToolbarItemOrder.Primary };
      var varIcon = new ToolbarItem { Text = "VarIcon", IconImageSource = Icon(true), Order = ToolbarItemOrder.Primary };
      foreach (var item in new[] { save, plainText, plainIcon, varIcon }) root.ToolbarItems.Add(item);

      var navigation = new NavigationPage(root);
      VariableFont.SetFontFamily(navigation, "Fraunces");
      VariableFont.SetFontSize(navigation, 26);
      VariableFont.SetWeight(navigation, 900);
      return navigation;
   }

   public static TabbedPage Tabs()
   {
      var tabs = new TabbedPage();
      VariableFont.SetFontFamily(tabs, "Fraunces");
      VariableFont.SetWeight(tabs, 800);

      var first = new ContentPage { Title = "First", IconImageSource = Icon(true), Content = new Label { Text = "First tab" } };
      var second = new ContentPage { Title = "Second", IconImageSource = Icon(false), Content = new Label { Text = "Second tab" } };
      VariableFont.SetFontFamily(second, "Workbench");
      VariableFont.SetWeight(second, 400);
      var third = new ContentPage { Title = "Third", IconImageSource = Icon(false), Content = new Label { Text = "Third tab" } };
      tabs.Children.Add(first);
      tabs.Children.Add(second);
      tabs.Children.Add(third);
      return tabs;
   }

   public static Shell ShellWithFlyoutIconAndSearch(out SearchHandler search)
   {
      search = new SearchHandler { Placeholder = "Search here", ShowsResults = false };
      VariableFont.SetFontFamily(search, "Fraunces");
      VariableFont.SetWeight(search, 900);

      var page = new ContentPage { Title = "Shell page", Content = new Label { Text = "Shell page", Margin = 20 } };
      Shell.SetSearchHandler(page, search);

      var shell = new Shell
      {
         FlyoutBehavior = FlyoutBehavior.Flyout,
         FlyoutIcon = Icon(true, 24),
      };
      shell.Items.Add(new ShellContent { Title = "Shell page", Content = page });
      return shell;
   }

   /// <summary>
   /// A Shell with a variable flyout icon. Its pages are pushed by the checks: <see cref="BackTextPage"/> and
   /// <see cref="BackIconPage"/> style the back button, a plain page keeps the platform back arrow.
   /// </summary>
   public static Shell ShellForBackButton()
   {
      var root = new ContentPage { Title = "Back root", Content = new Label { Text = "Back root", Margin = 20 } };
      var shell = new Shell { FlyoutBehavior = FlyoutBehavior.Flyout, FlyoutIcon = Icon(true, 24) };
      shell.Items.Add(new ShellContent { Title = "Back root", Content = root });
      return shell;
   }

   public const string BackText = "Go back";

   /// <summary>A page whose back button shows <see cref="BackText"/> in Fraunces 900.</summary>
   public static ContentPage BackTextPage(out BackButtonBehavior behavior)
   {
      behavior = new BackButtonBehavior { TextOverride = BackText };
      VariableFont.SetFontFamily(behavior, "Fraunces");
      VariableFont.SetWeight(behavior, 900);
      var page = new ContentPage { Title = "Back text", Content = new Label { Text = "Back text", Margin = 20 } };
      Shell.SetBackButtonBehavior(page, behavior);
      return page;
   }

   /// <summary>A page whose back button is a variable icon (fill, weight 700).</summary>
   public static ContentPage BackIconPage(out BackButtonBehavior behavior)
   {
      behavior = new BackButtonBehavior { IconOverride = Icon(true, 24) };
      var page = new ContentPage { Title = "Back icon", Content = new Label { Text = "Back icon", Margin = 20 } };
      Shell.SetBackButtonBehavior(page, behavior);
      return page;
   }

   /// <summary>
   /// A SwipeView whose left items are a styled item (Fraunces 900, variable icon) and a plain twin.
   /// </summary>
   public static ContentPage Swipe(out SwipeView swipe, out SwipeItem styled, out SwipeItem plain)
   {
      styled = new SwipeItem { Text = "Archive", IconImageSource = Icon(true), BackgroundColor = Colors.DarkSlateBlue };
      VariableFont.SetFontFamily(styled, "Fraunces");
      VariableFont.SetWeight(styled, 900);
      plain = new SwipeItem { Text = "Plain", IconImageSource = Icon(false), BackgroundColor = Colors.DarkSlateBlue };

      swipe = new SwipeView
      {
         HeightRequest = 120,
         LeftItems = new SwipeItems { styled, plain },
         Content = new Grid { BackgroundColor = Colors.LightGray, Children = { new Label { Text = "Swipe me", Margin = 20 } } },
      };
      return new ContentPage { Content = new VerticalStackLayout { Padding = 20, Children = { swipe } } };
   }

   /// <summary>
   /// A page with a menu bar (styled title and items) and a context menu on a label: a styled item
   /// (Fraunces 900, variable icon) and a plain twin.
   /// </summary>
   public static ContentPage Menus(out Label target, out MenuFlyout context, out MenuFlyoutItem styled, out MenuFlyoutItem plain,
      out MenuBarItem bar, out MenuFlyoutItem barItem)
   {
      MenuFlyoutItem Styled(string text)
      {
         var item = new MenuFlyoutItem { Text = text, IconImageSource = Icon(true, 20) };
         VariableFont.SetFontFamily(item, "Fraunces");
         VariableFont.SetWeight(item, 900);
         return item;
      }

      styled = Styled("Copy");
      plain = new MenuFlyoutItem { Text = "Paste", IconImageSource = Icon(false, 20) };
      context = new MenuFlyout { styled, plain };
      target = new Label { Text = "Context menu here", Margin = 20, FontSize = 24 };
      FlyoutBase.SetContextFlyout(target, context);

      barItem = Styled("Open");
      bar = new MenuBarItem { Text = "File" };
      VariableFont.SetFontFamily(bar, "Fraunces");
      VariableFont.SetWeight(bar, 900);
      bar.Add(barItem);
      bar.Add(new MenuFlyoutItem { Text = "Close" });

      var page = new ContentPage { Content = new VerticalStackLayout { Padding = 20, Children = { target } } };
      page.MenuBarItems.Add(bar);
      return page;
   }

   /// <summary>
   /// Labels for AutoOpticalSize (auto vs explicit opsz at the same size), animation and an Html label.
   /// Fraunces has an opsz axis (9 - 144), which changes letter shapes and widths.
   /// </summary>
   public static ContentPage Labels(out Label auto, out Label opsz72, out Label opsz9, out Label animated, out Label html)
   {
      Label Fraunces(string text)
      {
         var label = new Label { Text = text, FontSize = 72, LineBreakMode = LineBreakMode.NoWrap };
         VariableFont.SetFontFamily(label, "Fraunces");
         VariableFont.SetWeight(label, 400);
         return label;
      }

      auto = Fraunces("Optical");
      VariableFont.SetAutoOpticalSize(auto, true);
      opsz72 = Fraunces("Optical");
      VariableFont.SetOpticalSize(opsz72, 72);
      opsz9 = Fraunces("Optical");
      VariableFont.SetOpticalSize(opsz9, 9);

      animated = new Label { Text = "Animated", FontSize = 32 };
      VariableFont.SetFontFamily(animated, "GoogleSansFlex");
      VariableFont.SetWeight(animated, 100);

      html = new Label { TextType = TextType.Html, Text = "Html <b>bold</b> text", FontSize = 24 };
      VariableFont.SetFontFamily(html, "Fraunces");
      VariableFont.SetWeight(html, 300);

      return new ContentPage
      {
         Content = new VerticalStackLayout { Padding = 20, Spacing = 4, Children = { auto, opsz72, opsz9, animated, html } }
      };
   }
}
