using System.Runtime.InteropServices.WindowsRuntime;
using System.Text.Json;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Documents;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using Plugin.VariableFont.TestHost.Views;
using Windows.Graphics.Imaging;
using Windows.Storage.Streams;
using MImage = Microsoft.Maui.Controls.Image;
using WImage = Microsoft.UI.Xaml.Controls.Image;

namespace Plugin.VariableFont.TestHost.WinUI;

/// <summary>
/// Runs the Windows rendering checks inside the real WinUI app and writes a JSON report.
/// </summary>
/// <remarks>
/// Enabled by the <c>VF_WINDOWS_SELFTEST</c> environment variable (an output folder). Each check reads
/// the native WinUI element MAUI created and either compares its font properties with what the
/// VariableFont attached properties ask for, or renders it and compares the ink (alpha) of two
/// elements that differ only in the property under test. tests/Plugin.VariableFont.Tests.Windows
/// launches the app and turns every entry of the report into a test case.
/// </remarks>
internal sealed class WindowsSelfTest
{
   public sealed record Check(string Name, bool Passed, string Detail);

   private readonly string _outputDir;
   private readonly List<Check> _checks = new();
   private Microsoft.UI.Xaml.Window _window = null!;
   private Shell _shell = null!;

   private WindowsSelfTest(string outputDir) => _outputDir = outputDir;

   public static string? OutputDirectory => Environment.GetEnvironmentVariable("VF_WINDOWS_SELFTEST");

   public static async Task RunAsync(string outputDir)
   {
      Directory.CreateDirectory(outputDir);
      var test = new WindowsSelfTest(outputDir);
      var exitCode = 0;
      try
      {
         await test.RunAllAsync();
      }
      catch (Exception ex)
      {
         test._checks.Add(new Check("SelfTest.Completed", false, ex.ToString()));
         exitCode = 2;
      }

      var json = JsonSerializer.Serialize(test._checks, new JsonSerializerOptions { WriteIndented = true });
      await File.WriteAllTextAsync(Path.Combine(outputDir, "report.json"), json);

      // Quit like a user closing the window (Environment.Exit from here crashes WinUI on MAUI 8's
      // Windows App SDK); exit hard only if the app is still running a few seconds later.
      Microsoft.Maui.Controls.Application.Current?.Quit();
      await Task.Delay(5000);
      Environment.Exit(exitCode);
   }

   private async Task RunAllAsync()
   {
      _window = await WaitFor(() => Microsoft.Maui.Controls.Application.Current?.Windows.FirstOrDefault()?.Handler?.PlatformView as Microsoft.UI.Xaml.Window);
      _shell = await WaitFor(() => Microsoft.Maui.Controls.Application.Current?.Windows.FirstOrDefault()?.Page as Shell);
      await WaitFor(() => FindNamed<TextBlock>(_window.Content, "title") is { Text.Length: > 0 } ? true : (bool?)null);
      await Settle();

      await ShellTitleChecks("start");
      await TopTabChecks();
      await FlyoutChecks();

      var page = new WindowsChecksPage();
      await _shell.Navigation.PushAsync(page);
      await WaitFor(() => (page.FindByName<MImage>("IconRuntime").Handler?.PlatformView as WImage)?.ActualWidth > 0 ? true : (bool?)null);
      await Settle();
      await ShellTitleChecks("after-push");
      await Snapshot(_window.Content, "checks-page");

      await FontImageSourceChecks(page);
      await TextChecks(page);
      await SpanChecks(page);

      await File.WriteAllTextAsync(Path.Combine(_outputDir, "visual-tree.txt"), VisualTreeDump.Dump(_window.Content));
      await ChromeChecks();
      _checks.Add(new Check("SelfTest.Completed", true, $"{_checks.Count} checks"));
   }

   // ---------------------------------------------------------------- Shell

   private async Task ShellTitleChecks(string stage)
   {
      await Settle();
      var title = FindNamed<TextBlock>(_window.Content, "title");
      if (title is null)
      {
         Add($"Shell.Title.{stage}.Found", false, "MauiToolbar title TextBlock not found");
         return;
      }
      await Snapshot(title, $"shell-title-{stage}");
      // AppShell: Bitcount, size 30, weight 500.
      Add($"Shell.Title.{stage}.FontFamily", title.FontFamily?.Source?.Contains("Bitcount") == true, $"'{title.FontFamily?.Source}' text='{title.Text}'");
      Add($"Shell.Title.{stage}.FontSize", Math.Abs(title.FontSize - 30) < 0.01, $"{title.FontSize}");
      Add($"Shell.Title.{stage}.FontWeight", title.FontWeight.Weight == 500, $"{title.FontWeight.Weight}");
   }

   private async Task TopTabChecks()
   {
      await Settle();
      // AppShell's three ShellContents show as top navigation items with their own fonts.
      var expected = new (string Title, string Family, ushort Weight)[]
      {
         ("Overview", "Workbench", 500),
         ("Formatted", "Fraunces", 650),
         ("Icons", "Google Sans Flex", 700),
      };
      foreach (var (text, family, weight) in expected)
      {
         var tb = FindAll<TextBlock>(_window.Content).FirstOrDefault(t => t.Text == text && FindAncestor<NavigationViewItem>(t) is not null);
         if (tb is null)
         {
            Add($"Shell.TopTab.{text}.Found", false, "tab TextBlock not found");
            continue;
         }
         Add($"Shell.TopTab.{text}.FontFamily", tb.FontFamily?.Source?.Contains(family) == true, $"'{tb.FontFamily?.Source}'");
         Add($"Shell.TopTab.{text}.FontSize", Math.Abs(tb.FontSize - 18) < 0.01, $"{tb.FontSize}");
         Add($"Shell.TopTab.{text}.FontWeight", tb.FontWeight.Weight == weight, $"{tb.FontWeight.Weight}");
      }

      // FontSizeTabBar on a ShellContent sizes its label in the tab bar (the ShellItem's navigation).
      var formattedContent = _shell.Items[0].Items.SelectMany(section => section.Items).First(c => c.Title == "Formatted");
      VariableFont.SetFontSizeTabBar(formattedContent, 12);
      await Settle();
      var formattedText = FindAll<TextBlock>(_window.Content).FirstOrDefault(t => t.Text == "Formatted" && FindAncestor<NavigationViewItem>(t) is not null);
      var formattedVm = formattedText is null ? null : FindAncestor<NavigationViewItem>(formattedText)?.DataContext;
      var formattedData = formattedVm?.GetType().GetProperty("Data")?.GetValue(formattedVm);
      Add("Shell.TopTab.Formatted.FontSizeTabBar", formattedText is not null && Math.Abs(formattedText.FontSize - 12) < 0.01, $"{formattedText?.FontSize} (item {formattedData?.GetType().Name})");
      VariableFont.SetFontSizeTabBar(formattedContent, null);
      await Settle();

      // Tab icons: the Overview icon asks for weight 500 and the Icons icon for FILL 1 and a 12px tab bar size.
      var overview = TabItem("Overview");
      var icons = TabItem("Icons");
      var formatted = TabItem("Formatted");
      Add("Shell.TopTab.Overview.Icon.Variable", overview?.Icon is ImageIcon { Source: not null }, $"{overview?.Icon?.GetType().Name}");
      Add("Shell.TopTab.Icons.Icon.Variable", icons?.Icon is ImageIcon { Source: not null }, $"{icons?.Icon?.GetType().Name}");
      Add("Shell.TopTab.Formatted.Icon.Untouched", formatted?.Icon is FontIcon, $"{formatted?.Icon?.GetType().Name} (no variable font properties: MAUI's own icon stays)");
      var iconsBox = icons is null ? null : FindNamed<Viewbox>(icons, "IconBox");
      Add("Shell.TopTab.Icons.Icon.FontSizeTabBar", iconsBox is not null && iconsBox.Height == 12 && iconsBox.Width == 12,
         $"IconBox size {iconsBox?.Width}x{iconsBox?.Height}, actual {iconsBox?.ActualWidth}x{iconsBox?.ActualHeight}, max {iconsBox?.MaxHeight} margin {iconsBox?.Margin}");
      var overviewBox = overview is null ? null : FindNamed<Viewbox>(overview, "IconBox");
      var formattedBox = formatted is null ? null : FindNamed<Viewbox>(formatted, "IconBox");
      Add("Shell.TopTab.Overview.Icon.DefaultSize", overviewBox is not null && formattedBox is not null && overviewBox.Height == formattedBox.Height,
         $"IconBox height {overviewBox?.Height} vs untouched tab {formattedBox?.Height} (no FontSizeTabBar: WinUI's default size)");
      await Snapshot(_window.Content, "shell-start");
   }

   private NavigationViewItem? TabItem(string title) =>
      FindAll<TextBlock>(_window.Content).Where(t => t.Text == title).Select(FindAncestor<NavigationViewItem>).FirstOrDefault(i => i is not null);

   private async Task FlyoutChecks()
   {
      // A flyout item that shows its ShellContents as separate flyout entries, with icons.
      var styled = new ShellContent
      {
         Title = "Styled entry",
         Route = "styledentry",
         ContentTemplate = new Microsoft.Maui.Controls.DataTemplate(() => new ContentPage { Title = "Styled entry" }),
         Icon = new FontImageSource { FontFamily = "MaterialSymbols", Glyph = "", Size = 24, Color = Colors.White },
      };
      VariableFont.SetFontFamily(styled, "Fraunces");
      VariableFont.SetFontSize(styled, 22);
      VariableFont.SetWeight(styled, 800);
      VariableFont.SetFontSize((FontImageSource)styled.Icon, 40);
      VariableFont.SetFill((FontImageSource)styled.Icon, true);
      var plain = new ShellContent
      {
         Title = "Plain entry",
         Route = "plainentry",
         ContentTemplate = new Microsoft.Maui.Controls.DataTemplate(() => new ContentPage { Title = "Plain entry" }),
         Icon = new FontImageSource { FontFamily = "MaterialSymbols", Glyph = "", Size = 24, Color = Colors.White },
      };
      var item = new FlyoutItem { Title = "Extra", FlyoutDisplayOptions = FlyoutDisplayOptions.AsMultipleItems, Route = "extra" };
      item.Items.Add(styled);
      item.Items.Add(plain);
      _shell.Items.Add(item);

      _shell.FlyoutIsPresented = true;
      await Task.Delay(1500);
      await Settle();
      await Snapshot(_window.Content, "flyout-open");

      var help = FindAll<TextBlock>(_window.Content).FirstOrDefault(t => t.Text == "Help");
      Add("Shell.Flyout.MenuItem.FontFamily", help?.FontFamily?.Source?.Contains("Workbench") == true, $"'{help?.FontFamily?.Source}'");
      Add("Shell.Flyout.MenuItem.FontSize", help is not null && Math.Abs(help.FontSize - 18) < 0.01, $"{help?.FontSize}");
      Add("Shell.Flyout.MenuItem.FontWeight", help?.FontWeight.Weight == 400, $"{help?.FontWeight.Weight}");

      var styledText = FindAll<TextBlock>(_window.Content).FirstOrDefault(t => t.Text == "Styled entry");
      Add("Shell.Flyout.ShellContent.FontFamily", styledText?.FontFamily?.Source?.Contains("Fraunces") == true, $"'{styledText?.FontFamily?.Source}'");
      Add("Shell.Flyout.ShellContent.FontSize", styledText is not null && Math.Abs(styledText.FontSize - 22) < 0.01, $"{styledText?.FontSize}");
      Add("Shell.Flyout.ShellContent.FontWeight", styledText?.FontWeight.Weight == 800, $"{styledText?.FontWeight.Weight}");

      var plainText = FindAll<TextBlock>(_window.Content).FirstOrDefault(t => t.Text == "Plain entry");
      Add("Shell.Flyout.Plain.Untouched", plainText is not null && plainText.FontFamily?.Source?.Contains("Fraunces") != true && plainText.FontWeight.Weight == 400,
         $"'{plainText?.FontFamily?.Source}' {plainText?.FontWeight.Weight}");

      var styledIcon = IconNextTo(styledText);
      var plainIcon = IconNextTo(plainText);
      Add("Shell.Flyout.Icon.Size", styledIcon is not null && Math.Abs(styledIcon.ActualHeight - 40) < 1.5,
         $"styled {styledIcon?.ActualWidth}x{styledIcon?.ActualHeight}, plain {plainIcon?.ActualWidth}x{plainIcon?.ActualHeight}");
      if (styledIcon is not null && plainIcon is not null)
      {
         // Same glyph: the filled, larger one must have far more ink than MAUI's plain outline.
         var a = await Ink(styledIcon);
         var b = await Ink(plainIcon);
         Add("Shell.Flyout.Icon.Fill", a > b * 2, $"styled ink {a:0}, plain ink {b:0}");
      }
      else
      {
         Add("Shell.Flyout.Icon.Fill", false, "flyout icons not found");
      }

      _shell.FlyoutIsPresented = false;
      await Task.Delay(800);
      _shell.Items.Remove(item);
      await Settle();
   }

   private static WImage? IconNextTo(TextBlock? text)
   {
      if (text is null) return null;
      DependencyObject? node = text;
      // ShellFlyoutItemView > LayoutPanel > (Image, WrapperView > TextBlock)
      for (var i = 0; i < 4 && node is not null; i++)
      {
         node = VisualTreeHelper.GetParent(node);
         if (node is Panel panel && panel.Children.OfType<WImage>().FirstOrDefault() is { } img) return img;
      }
      return null;
   }

   // ---------------------------------------------------------------- FontImageSource

   private async Task FontImageSourceChecks(WindowsChecksPage page)
   {
      WImage Native(string name) => (WImage)page.FindByName<MImage>(name).Handler!.PlatformView!;

      var plain = await Ink(Native("IconPlain"));
      var thin = await Ink(Native("IconThin"));
      var bold = await Ink(Native("IconBold"));
      Add("FontImageSource.Image.Weight100.LighterThanDefault", thin < plain * 0.85, $"thin {thin:0} vs default {plain:0}");
      Add("FontImageSource.Image.Weight700.HeavierThanDefault", bold > plain * 1.15, $"bold {bold:0} vs default {plain:0}");

      var fill0 = await Ink(Native("IconFill0"));
      var fill1 = await Ink(Native("IconFill1"));
      Add("FontImageSource.Image.Fill.CustomAxis", fill1 > fill0 * 1.5, $"fill1 {fill1:0} vs fill0 {fill0:0}");
      Add("FontImageSource.Image.Fill0.MatchesDefault", Math.Abs(fill0 - plain) < plain * 0.05, $"fill0 {fill0:0} vs default {plain:0}");

      var gradeLow = await Ink(Native("IconGradeLow"));
      var gradeHigh = await Ink(Native("IconGradeHigh"));
      Add("FontImageSource.Image.Grade.CustomAxis", gradeHigh > gradeLow * 1.05, $"grade 200 {gradeHigh:0} vs grade -25 {gradeLow:0}");

      // Same glyph at VariableFont.FontSize 96 (Size 24) vs Size 64: 1.5x the size.
      var sized = Native("IconSized");
      var reference = Native("IconPlain");
      var ratio = sized.ActualHeight / reference.ActualHeight;
      Add("FontImageSource.Image.FontSizeOverride", Math.Abs(ratio - 1.5) < 0.1,
         $"{sized.ActualWidth:0.#}x{sized.ActualHeight:0.#} vs Size=64 {reference.ActualWidth:0.#}x{reference.ActualHeight:0.#} (ratio {ratio:0.00})");

      var runtime = Native("IconRuntime");
      var before = await Ink(runtime);
      VariableFont.SetWeight((FontImageSource)page.FindByName<MImage>("IconRuntime").Source, 700);
      await Settle();
      var after = await Ink(runtime);
      Add("FontImageSource.Image.RuntimeChange", after > before * 1.5, $"weight 100 {before:0} -> weight 700 {after:0}");

      async Task<double> ButtonInk(View view) =>
         await Ink((FrameworkElement)view.Handler!.PlatformView!);
      var ibPlain = await ButtonInk(page.FindByName<ImageButton>("ImageButtonPlain"));
      var ibBold = await ButtonInk(page.FindByName<ImageButton>("ImageButtonBold"));
      Add("FontImageSource.ImageButton.Applied", ibBold > ibPlain * 1.5, $"bold+fill {ibBold:0} vs default {ibPlain:0}");
      var bPlain = await ButtonInk(page.FindByName<Microsoft.Maui.Controls.Button>("ButtonIconPlain"));
      var bBold = await ButtonInk(page.FindByName<Microsoft.Maui.Controls.Button>("ButtonIconBold"));
      Add("FontImageSource.Button.Applied", bBold > bPlain * 1.5, $"bold+fill {bBold:0} vs default {bPlain:0}");

      await Snapshot((FrameworkElement)VisualTreeHelper.GetParent(Native("IconPlain")), "font-image-sources");
   }

   // ---------------------------------------------------------------- Text

   private async Task TextChecks(WindowsChecksPage page)
   {
      TextBlock Native(string name) => (TextBlock)page.FindByName<Label>(name).Handler!.PlatformView!;

      var narrow = Native("WidthNarrow");
      var normal = Native("WidthNormal");
      var wide = Native("WidthWide");
      Add("Text.Width.Narrow.Stretch", narrow.FontStretch == Windows.UI.Text.FontStretch.UltraCondensed, $"{narrow.FontStretch}");
      Add("Text.Width.Narrow.Rendered", narrow.ActualWidth < normal.ActualWidth * 0.9, $"narrow {narrow.ActualWidth:0} vs normal {normal.ActualWidth:0}");
      Add("Text.Width.Wide.Rendered", wide.ActualWidth > normal.ActualWidth * 1.05, $"wide {wide.ActualWidth:0} vs normal {normal.ActualWidth:0}");

      var w300 = await Ink(Native("Weight300"));
      var w350 = await Ink(Native("Weight350"));
      var w400 = await Ink(Native("Weight400"));
      Add("Text.Weight.Interpolated", w300 < w350 && w350 < w400, $"300={w300:0} 350={w350:0} 400={w400:0}");
      await Snapshot((FrameworkElement)VisualTreeHelper.GetParent(narrow), "text-width");
   }

   private async Task SpanChecks(WindowsChecksPage page)
   {
      var label = page.FindByName<Label>("SpansLabel");
      var tb = (TextBlock)label.Handler!.PlatformView!;
      void CheckRuns(string stage)
      {
         var runs = tb.Inlines.OfType<Run>().ToList();
         Add($"Span.{stage}.RunCount", runs.Count == 3, $"{runs.Count}");
         if (runs.Count < 3) return;
         Add($"Span.{stage}.Thin.FontFamily", runs[0].FontFamily?.Source?.Contains("Fraunces") == true, $"'{runs[0].FontFamily?.Source}'");
         Add($"Span.{stage}.Thin.FontWeight", runs[0].FontWeight.Weight == 100, $"{runs[0].FontWeight.Weight}");
         Add($"Span.{stage}.Bold.FontWeight", runs[1].FontWeight.Weight == 900, $"{runs[1].FontWeight.Weight}");
         Add($"Span.{stage}.Bold.FontSize", Math.Abs(runs[1].FontSize - 40) < 0.01, $"{runs[1].FontSize}");
         Add($"Span.{stage}.Plain.Untouched", runs[2].FontWeight.Weight == 400 && runs[2].FontFamily?.Source?.Contains("Fraunces") != true,
            $"'{runs[2].FontFamily?.Source}' {runs[2].FontWeight.Weight}");
      }

      CheckRuns("Initial");
      await Snapshot(tb, "spans-initial");

      page.FindByName<Microsoft.Maui.Controls.Span>("SpanThin").Text = "Changed ";
      await Settle();
      CheckRuns("AfterTextChange");
      Add("Span.AfterTextChange.TextUpdated", tb.Inlines.OfType<Run>().FirstOrDefault()?.Text == "Changed ", $"'{tb.Inlines.OfType<Run>().FirstOrDefault()?.Text}'");
   }

   // ---------------------------------------------------------------- NavigationPage / TabbedPage / Shell chrome

   private async Task ChromeChecks()
   {
      var mauiWindow = Microsoft.Maui.Controls.Application.Current!.Windows[0];

      // NavigationPage title and toolbar items
      mauiWindow.Page = SelfTest.ChromeFixtures.Navigation(out var root);
      await Task.Delay(2500);
      await Settle();
      await File.WriteAllTextAsync(Path.Combine(_outputDir, "tree-navigation.txt"), VisualTreeDump.Dump(_window.Content));
      await Snapshot(_window.Content, "navigation");

      var title = FindNamed<TextBlock>(_window.Content, "title");
      Add("Navigation.Title.FontFamily", title?.FontFamily?.Source?.Contains("Fraunces") == true, $"'{title?.FontFamily?.Source}' text '{title?.Text}'");
      Add("Navigation.Title.FontWeight", title?.FontWeight.Weight == 900, $"{title?.FontWeight.Weight}");
      Add("Navigation.Title.FontSize", title is not null && Math.Abs(title.FontSize - 26) < 0.01, $"{title?.FontSize}");

      AppBarButton? Button(string text) => FindAll<AppBarButton>(_window.Content).FirstOrDefault(b => (b.DataContext as ToolbarItem)?.Text == text);
      TextBlock? Label(AppBarButton? b) => b is null ? null : FindNamed<TextBlock>(b, "TextLabel");
      var save = Label(Button("Save"));
      Add("Toolbar.Text.FontFamily", save?.FontFamily?.Source?.Contains("Workbench") == true, $"'{save?.FontFamily?.Source}'");
      Add("Toolbar.Text.FontWeight", save?.FontWeight.Weight == 700, $"{save?.FontWeight.Weight}");
      var plain = Label(Button("Plain"));
      Add("Toolbar.Text.PlainUntouched", plain is not null && plain.FontFamily?.Source?.Contains("Workbench") != true, $"'{plain?.FontFamily?.Source}'");
      var varIcon = Button("VarIcon");
      var plainIcon = Button("PlainIcon");
      Add("Toolbar.Icon.Variable", varIcon?.Icon is ImageIcon, $"{varIcon?.Icon?.GetType().Name}");
      if (varIcon is not null && plainIcon is not null)
      {
         var a = await Ink(FindNamed<Viewbox>(varIcon, "ContentViewbox")!);
         var b = await Ink(FindNamed<Viewbox>(plainIcon, "ContentViewbox")!);
         Add("Toolbar.Icon.Rendered", a > b * 1.5, $"variable (fill, 700) ink {a:0} vs plain {b:0}");
      }

      // Pushed page keeps the NavigationPage title font.
      await root.Navigation.PushAsync(new ContentPage { Title = "Pushed", Content = new Label { Text = "Pushed" } });
      await Task.Delay(1200);
      await Settle();
      title = FindNamed<TextBlock>(_window.Content, "title");
      Add("Navigation.Title.AfterPush", title?.Text == "Pushed" && title.FontFamily?.Source?.Contains("Fraunces") == true && title.FontWeight.Weight == 900,
         $"'{title?.Text}' '{title?.FontFamily?.Source}' {title?.FontWeight.Weight}");

      // TabbedPage tabs
      mauiWindow.Page = SelfTest.ChromeFixtures.Tabs();
      await Task.Delay(2500);
      await Settle();
      await Snapshot(_window.Content, "tabs");
      TextBlock? Tab(string text) => FindAll<TextBlock>(_window.Content).FirstOrDefault(t => t.Text == text && FindAncestor<NavigationViewItem>(t) is not null);
      var first = Tab("First");
      var second = Tab("Second");
      var third = Tab("Third");
      Add("Tabs.FromTabbedPage.FontFamily", first?.FontFamily?.Source?.Contains("Fraunces") == true && third?.FontFamily?.Source?.Contains("Fraunces") == true,
         $"First '{first?.FontFamily?.Source}', Third '{third?.FontFamily?.Source}'");
      Add("Tabs.FromTabbedPage.FontWeight", first?.FontWeight.Weight == 800 && third?.FontWeight.Weight == 800, $"{first?.FontWeight.Weight} / {third?.FontWeight.Weight}");
      Add("Tabs.PageOverride", second?.FontFamily?.Source?.Contains("Workbench") == true && second.FontWeight.Weight == 400,
         $"'{second?.FontFamily?.Source}' {second?.FontWeight.Weight}");
      var firstItem = first is null ? null : FindAncestor<NavigationViewItem>(first);
      var thirdItem = third is null ? null : FindAncestor<NavigationViewItem>(third);
      Add("Tabs.Icon.Variable", firstItem?.Icon is ImageIcon && thirdItem?.Icon is FontIcon,
         $"First {firstItem?.Icon?.GetType().Name}, Third (plain) {thirdItem?.Icon?.GetType().Name}");

      // Shell flyout icon and search box
      mauiWindow.Page = SelfTest.ChromeFixtures.ShellWithFlyoutIconAndSearch(out var search);
      await Task.Delay(2500);
      await Settle();
      await Snapshot(_window.Content, "shell-search");
      var input = FindAll<AutoSuggestBox>(_window.Content).Select(b => FindAll<TextBox>(b).FirstOrDefault()).FirstOrDefault(t => t is not null);
      Add("SearchHandler.FontFamily", input?.FontFamily?.Source?.Contains("Fraunces") == true, $"'{input?.FontFamily?.Source}'");
      Add("SearchHandler.FontWeight", input?.FontWeight.Weight == 900, $"{input?.FontWeight.Weight}");

      var toggle = FindAll<Microsoft.UI.Xaml.Controls.Button>(_window.Content).FirstOrDefault(b => b.Name == "TogglePaneButton" && b.ActualWidth > 0);
      var toggleIcon = toggle is null ? null : FindAll<ImageIcon>(toggle).FirstOrDefault();
      if (toggleIcon is not null)
      {
         var filled = await Ink(toggleIcon);
         var flyoutIcon = (FontImageSource)((Shell)mauiWindow.Page).FlyoutIcon;
         VariableFont.SetFill(flyoutIcon, false);
         VariableFont.SetWeight(flyoutIcon, 100);
         await Settle();
         var thin = await Ink(toggleIcon);
         Add("Shell.FlyoutIcon.Variable", filled > thin * 2, $"fill+700 ink {filled:0} -> fill 0 + 100 ink {thin:0}");
      }
      else
      {
         Add("Shell.FlyoutIcon.Variable", false, "flyout toggle icon not found");
      }

      await MenuChecks(mauiWindow);
      await SwipeChecks(mauiWindow);

      // Html label, AutoOpticalSize on an icon, animation
      var html = new Label { TextType = TextType.Html, Text = "Html <b>bold</b> text", FontSize = 24 };
      VariableFont.SetFontFamily(html, "Fraunces");
      VariableFont.SetWeight(html, 300);
      var animated = new Label { Text = "Animated", FontFamily = "GoogleSansFlex", FontSize = 32 };
      VariableFont.SetWeight(animated, 100);
      var page = new ContentPage { Content = new VerticalStackLayout { Padding = 20, Children = { html, animated } } };
      mauiWindow.Page = page;
      await Task.Delay(2000);
      await Settle();

      var htmlBlock = html.Handler?.PlatformView as TextBlock;
      var runs = htmlBlock?.Inlines.Count ?? 0;
      Add("Html.Label.FontFamily", htmlBlock?.FontFamily?.Source?.Contains("Fraunces") == true && htmlBlock.FontWeight.Weight == 300,
         $"'{htmlBlock?.FontFamily?.Source}' {htmlBlock?.FontWeight.Weight}, {runs} inlines, text '{htmlBlock?.Text}'");

      var animatedBlock = (TextBlock)animated.Handler!.PlatformView!;
      var task = animated.AnimateVariableFontAsync(VariableFont.WeightProperty, 100, 900, 800);
      await Task.Delay(400);
      var middle = animatedBlock.FontWeight.Weight;
      var cancelled = await task;
      await Task.Delay(100);
      Add("Animation.Weight", !cancelled && middle > 100 && middle < 900 && animatedBlock.FontWeight.Weight == 900,
         $"mid-animation {middle}, end {animatedBlock.FontWeight.Weight}, cancelled {cancelled}");
   }

   // ---------------------------------------------------------------- menus and swipe items

   private async Task MenuChecks(Microsoft.Maui.Controls.Window mauiWindow)
   {
      // MAUI shows the menu bar in the navigation toolbar, so the page goes in a NavigationPage.
      mauiWindow.Page = new NavigationPage(SelfTest.ChromeFixtures.Menus(out _, out _, out var styled, out var plain, out var bar, out var barItem));
      await Task.Delay(2500);
      await Settle();
      await File.WriteAllTextAsync(Path.Combine(_outputDir, "tree-menus.txt"), VisualTreeDump.Dump(_window.Content));

      var styledItem = styled.Handler?.PlatformView as Microsoft.UI.Xaml.Controls.MenuFlyoutItem;
      var plainItem = plain.Handler?.PlatformView as Microsoft.UI.Xaml.Controls.MenuFlyoutItem;
      Add("Menu.Context.Text.Font", styledItem?.FontFamily?.Source?.Contains("Fraunces") == true && styledItem.FontWeight.Weight == 900,
         $"'{styledItem?.FontFamily?.Source}' {styledItem?.FontWeight.Weight}");
      Add("Menu.Context.Text.PlainUntouched", plainItem is not null && plainItem.FontFamily?.Source?.Contains("Fraunces") != true,
         $"'{plainItem?.FontFamily?.Source}' {plainItem?.FontWeight.Weight}");
      Add("Menu.Context.Icon.Variable", styledItem?.Icon is ImageIcon && plainItem?.Icon is not ImageIcon,
         $"styled {styledItem?.Icon?.GetType().Name}, plain {plainItem?.Icon?.GetType().Name}");

      var barControl = bar.Handler?.PlatformView as Microsoft.UI.Xaml.Controls.MenuBarItem;
      Add("Menu.Bar.Title.Font", barControl?.FontFamily?.Source?.Contains("Fraunces") == true && barControl.FontWeight.Weight == 900,
         $"'{barControl?.Title}' '{barControl?.FontFamily?.Source}' {barControl?.FontWeight.Weight}");
      var barFlyoutItem = barItem.Handler?.PlatformView as Microsoft.UI.Xaml.Controls.MenuFlyoutItem;
      Add("Menu.Bar.Item.Font", barFlyoutItem?.FontFamily?.Source?.Contains("Fraunces") == true && barFlyoutItem.FontWeight.Weight == 900 && barFlyoutItem.Icon is ImageIcon,
         $"'{barFlyoutItem?.FontFamily?.Source}' {barFlyoutItem?.FontWeight.Weight} icon {barFlyoutItem?.Icon?.GetType().Name}");

      // What is drawn: open the menu bar item and read the label of the styled item.
      if (barControl is not null)
      {
         // Opened through UI Automation (what a screen reader does), not with injected input.
         var peer = Microsoft.UI.Xaml.Automation.Peers.FrameworkElementAutomationPeer.CreatePeerForElement(barControl);
         (peer?.GetPattern(Microsoft.UI.Xaml.Automation.Peers.PatternInterface.ExpandCollapse) as Microsoft.UI.Xaml.Automation.Provider.IExpandCollapseProvider)?.Expand();
         await Task.Delay(800);
         var popupText = Microsoft.UI.Xaml.Media.VisualTreeHelper.GetOpenPopupsForXamlRoot(_window.Content.XamlRoot)
            .SelectMany(p => p.Child is null ? [] : FindAll<TextBlock>(p.Child)).FirstOrDefault(t => t.Text == barItem.Text);
         Add("Menu.Bar.Item.Drawn", popupText?.FontFamily?.Source?.Contains("Fraunces") == true && popupText.FontWeight.Weight == 900,
            $"label '{popupText?.Text}' '{popupText?.FontFamily?.Source}' {popupText?.FontWeight.Weight}");
         if (popupText is not null) await Snapshot(_window.Content, "menu-bar-open");
         foreach (var popup in Microsoft.UI.Xaml.Media.VisualTreeHelper.GetOpenPopupsForXamlRoot(_window.Content.XamlRoot)) popup.IsOpen = false;
         await Task.Delay(300);
      }
   }

   private async Task SwipeChecks(Microsoft.Maui.Controls.Window mauiWindow)
   {
      mauiWindow.Page = SelfTest.ChromeFixtures.Swipe(out var swipe, out var styled, out var plain);
      await Task.Delay(2500);
      await Settle();

      var styledItem = styled.Handler?.PlatformView as Microsoft.UI.Xaml.Controls.SwipeItem;
      var plainItem = plain.Handler?.PlatformView as Microsoft.UI.Xaml.Controls.SwipeItem;
      Add("Swipe.Icon.Variable", styledItem?.IconSource is ImageIconSource { ImageSource: Microsoft.Graphics.Canvas.UI.Xaml.CanvasImageSource } &&
                                 plainItem?.IconSource is not ImageIconSource { ImageSource: Microsoft.Graphics.Canvas.UI.Xaml.CanvasImageSource },
         $"styled {styledItem?.IconSource?.GetType().Name}, plain {plainItem?.IconSource?.GetType().Name}");

      // WinUI's SwipeControl opens only by touch (no API, no mouse) and builds the item buttons then, so the
      // item text can only be checked on a touch screen; injected touch would go to whatever window is on top.
   }

   // ---------------------------------------------------------------- helpers

   private void Add(string name, bool passed, string detail) => _checks.Add(new Check(name, passed, detail));

   private static async Task Settle()
   {
      for (var i = 0; i < 3; i++) await Task.Delay(250);
   }

   private static async Task<T> WaitFor<T>(Func<T?> probe, int timeoutMs = 30000) where T : class
   {
      var start = Environment.TickCount64;
      while (Environment.TickCount64 - start < timeoutMs)
      {
         if (probe() is { } value) return value;
         await Task.Delay(200);
      }
      throw new TimeoutException("Timed out waiting for the app to be ready.");
   }

   private static async Task WaitFor(Func<bool?> probe, int timeoutMs = 30000)
   {
      var start = Environment.TickCount64;
      while (Environment.TickCount64 - start < timeoutMs)
      {
         if (probe() == true) return;
         await Task.Delay(200);
      }
      throw new TimeoutException("Timed out waiting for the app to be ready.");
   }

   /// <summary>Sum of the rendered alpha of an element: more / thicker strokes give more ink.</summary>
   private static async Task<double> Ink(FrameworkElement element)
   {
      var rtb = new RenderTargetBitmap();
      await rtb.RenderAsync(element);
      var pixels = (await rtb.GetPixelsAsync()).ToArray();
      double sum = 0;
      for (var i = 3; i < pixels.Length; i += 4)
      {
         // Count bright (white glyph / text) pixels so a button background does not dominate.
         var luminance = (pixels[i - 1] + pixels[i - 2] + pixels[i - 3]) / 3.0;
         if (pixels[i] > 0 && luminance > 128) sum += luminance / 255.0;
      }
      return sum;
   }

   private async Task Snapshot(UIElement element, string name)
   {
      try
      {
         var rtb = new RenderTargetBitmap();
         await rtb.RenderAsync(element);
         var pixels = await rtb.GetPixelsAsync();
         var path = Path.Combine(_outputDir, name + ".png");
         using var stream = new InMemoryRandomAccessStream();
         var encoder = await BitmapEncoder.CreateAsync(BitmapEncoder.PngEncoderId, stream);
         encoder.SetPixelData(BitmapPixelFormat.Bgra8, BitmapAlphaMode.Premultiplied,
            (uint)rtb.PixelWidth, (uint)rtb.PixelHeight, 96, 96, pixels.ToArray());
         await encoder.FlushAsync();
         var bytes = new byte[stream.Size];
         stream.Seek(0);
         await stream.ReadAsync(bytes.AsBuffer(), (uint)bytes.Length, InputStreamOptions.None);
         await File.WriteAllBytesAsync(path, bytes);
      }
      catch (Exception ex)
      {
         System.Diagnostics.Debug.WriteLine($"Snapshot {name} failed: {ex.Message}");
      }
   }

   private static T? FindNamed<T>(DependencyObject root, string name) where T : FrameworkElement =>
      FindAll<T>(root).FirstOrDefault(e => e.Name == name);

   private static IEnumerable<T> FindAll<T>(DependencyObject root) where T : DependencyObject
   {
      var stack = new Stack<DependencyObject>();
      stack.Push(root);
      while (stack.Count > 0)
      {
         var node = stack.Pop();
         if (node is T match) yield return match;
         var count = VisualTreeHelper.GetChildrenCount(node);
         for (var i = count - 1; i >= 0; i--) stack.Push(VisualTreeHelper.GetChild(node, i));
      }
   }

   private static T? FindAncestor<T>(DependencyObject node) where T : DependencyObject
   {
      for (var p = VisualTreeHelper.GetParent(node); p is not null; p = VisualTreeHelper.GetParent(p))
         if (p is T match) return match;
      return null;
   }
}
