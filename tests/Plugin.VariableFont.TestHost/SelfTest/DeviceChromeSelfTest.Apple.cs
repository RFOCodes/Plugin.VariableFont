#if VF_SELFTEST && (IOS || MACCATALYST)
using System.Reflection;
using UIKit;

namespace Plugin.VariableFont.TestHost.SelfTest;

internal sealed partial class DeviceChromeSelfTest
{
   private static UIWindow? KeyWindow =>
      UIApplication.SharedApplication.ConnectedScenes.OfType<UIWindowScene>()
         .SelectMany(s => s.Windows).FirstOrDefault(w => w.IsKeyWindow);

   private static IEnumerable<UIViewController> Controllers(UIViewController? vc)
   {
      if (vc is null) yield break;
      yield return vc;
      foreach (var child in vc.ChildViewControllers)
         foreach (var n in Controllers(child)) yield return n;
      if (vc.PresentedViewController is { } presented)
         foreach (var n in Controllers(presented)) yield return n;
   }

   private static string Describe(UIFont? font) => font is null ? "null" : $"{font.Name} {font.PointSize:0.#}pt";

   private static UIFont? TitleFont(UIStringAttributes? attributes) => attributes?.Font;

   private static string Fields(object o) => string.Join(",",
      o.GetType().GetFields(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)
         .Select(f => $"{f.Name}={f.GetValue(o)?.GetType().Name}"));

   private partial void DumpTree(string stage)
   {
      foreach (var vc in Controllers(KeyWindow?.RootViewController))
      {
         Dump($"{stage}|VC {vc.GetType().FullName} title='{vc.Title}'");
         if (vc is UINavigationController nav)
         {
            var bar = nav.NavigationBar;
            Dump($"{stage}|  navbar std={Describe(TitleFont(bar.StandardAppearance?.TitleTextAttributes))} top='{nav.TopViewController?.NavigationItem.Title}'");
            var item = nav.TopViewController?.NavigationItem;
            if (item is not null)
            {
               Dump($"{stage}|  item std={Describe(TitleFont(item.StandardAppearance?.TitleTextAttributes))} search={item.SearchController?.GetType().Name}");
               foreach (var b in item.RightBarButtonItems ?? Array.Empty<UIBarButtonItem>())
                  Dump($"{stage}|  right {b.GetType().FullName} title='{b.Title}' image={b.Image?.Size} acc='{b.AccessibilityLabel}' font={Describe(b.GetTitleTextAttributes(UIControlState.Normal)?.Font)} fields[{Fields(b)}]");
               foreach (var b in item.LeftBarButtonItems ?? Array.Empty<UIBarButtonItem>())
                  Dump($"{stage}|  left {b.GetType().FullName} title='{b.Title}' image={b.Image?.Size} fields[{Fields(b)}]");
               if (item.SearchController?.SearchBar is { } sb)
                  Dump($"{stage}|  searchbar font={Describe(sb.SearchTextField.Font)} placeholder='{sb.Placeholder}'");
            }
         }
         if (vc is UITabBarController tabs)
         {
            Dump($"{stage}|  tabbar std={Describe(TitleFont(tabs.TabBar.StandardAppearance?.StackedLayoutAppearance.Normal.TitleTextAttributes))}");
            foreach (var t in tabs.TabBar.Items ?? Array.Empty<UITabBarItem>())
               Dump($"{stage}|  tab '{t.Title}' image={t.Image?.Size} itemStd={Describe(TitleFont(t.StandardAppearance?.StackedLayoutAppearance.Normal.TitleTextAttributes))}");
         }
      }
   }

   private static float Wght(UIFont? font) =>
      font is not null
      && font.FontDescriptor.FontAttributes.Dictionary.TryGetValue(new Foundation.NSString("NSCTFontVariationAttribute"), out var v)
      && v is Foundation.NSDictionary axes && axes.TryGetValue(Foundation.NSNumber.FromInt32(0x77676874), out var w)
         ? ((Foundation.NSNumber)w).FloatValue
         : -1;

   private static string Info(UIFont? font) => $"{Describe(font)} wght={Wght(font)}";

   private static double Ink(UIImage? image)
   {
      var cg = image?.CGImage;
      if (cg is null) return 0;
      var w = (int)cg.Width; var h = (int)cg.Height;
      var data = new byte[w * h * 4];
      using var space = CoreGraphics.CGColorSpace.CreateDeviceRGB();
      using var context = new CoreGraphics.CGBitmapContext(data, w, h, 8, w * 4, space, CoreGraphics.CGImageAlphaInfo.PremultipliedLast);
      context.DrawImage(new CoreGraphics.CGRect(0, 0, w, h), cg);
      double sum = 0;
      for (var i = 3; i < data.Length; i += 4) sum += data[i] / 255.0;
      // Normalise by scale so images of different scale compare.
      return sum / (image!.CurrentScale * image.CurrentScale);
   }

   private static UINavigationController? TopNavigation() =>
      Controllers(KeyWindow?.RootViewController).OfType<UINavigationController>().LastOrDefault(n => n.View?.Window is not null);

   private static IEnumerable<UIBarButtonItem> Buttons(UINavigationController? nav) =>
      (nav?.TopViewController?.NavigationItem.RightBarButtonItems ?? []).Concat(nav?.TopViewController?.NavigationItem.LeftBarButtonItems ?? []);

   private partial async Task NavigationChecks(ContentPage root)
   {
      var nav = TopNavigation();
      var titleFont = nav?.TopViewController?.NavigationItem.StandardAppearance?.TitleTextAttributes?.Font
                      ?? nav?.NavigationBar.StandardAppearance?.TitleTextAttributes?.Font;
      _check("Navigation.Title.Font", titleFont?.Name.Contains("Fraunces") == true && Wght(titleFont) == 900 && titleFont.PointSize == 26, Info(titleFont));

      // MAUI's PrimaryToolbarItem keeps its ToolbarItem in "_item" (the accessibility label is not set by every MAUI version).
      static string? ItemText(UIBarButtonItem b) =>
         b.GetType().GetField("_item", BindingFlags.Instance | BindingFlags.NonPublic)?.GetValue(b) is WeakReference<ToolbarItem> r && r.TryGetTarget(out var item)
            ? item.Text
            : null;
      UIBarButtonItem? Button(string text) => Buttons(nav).FirstOrDefault(b => ItemText(b) == text || b.AccessibilityLabel == text || b.Title == text);
      var save = Button("Save")?.GetTitleTextAttributes(UIControlState.Normal)?.Font;
      // What is drawn: the label inside the navigation bar showing the item's text.
      static IEnumerable<UIView> Views(UIView root) => root.Subviews.SelectMany(v => new[] { v }.Concat(Views(v)));
      UIFont? Drawn(string text) => nav is null ? null : Views(nav.NavigationBar).OfType<UILabel>().FirstOrDefault(l => l.Text == text)?.Font
         ?? Views(nav.NavigationBar).OfType<UIButton>().FirstOrDefault(b => b.TitleLabel?.Text == text || b.CurrentTitle == text)?.TitleLabel?.Font;
      var saveDrawn = Drawn("Save");
      _check("Toolbar.Text.Font", saveDrawn?.Name.Contains("Workbench") == true,
         $"drawn {Info(saveDrawn)}, item attributes {Info(save)}; bar views: {string.Join(",", Views(nav!.NavigationBar).Select(v => v.GetType().Name).Distinct().Take(25))}");
      var plain = Drawn("Plain");
      _check("Toolbar.Text.PlainUntouched", plain is null || !plain.Name.Contains("Workbench"), Info(plain));
      var varInk = Ink(Button("VarIcon")?.Image);
      var plainInk = Ink(Button("PlainIcon")?.Image);
      _check("Toolbar.Icon.Rendered", varInk > plainInk * 1.5, $"variable (fill, 700) ink {varInk:0} vs plain {plainInk:0}");

      await root.Navigation.PushAsync(new ContentPage { Title = "Pushed", Content = new Label { Text = "Pushed" } });
      await Task.Delay(1500);
      nav = TopNavigation();
      var pushed = nav?.TopViewController?.NavigationItem.StandardAppearance?.TitleTextAttributes?.Font
                   ?? nav?.NavigationBar.StandardAppearance?.TitleTextAttributes?.Font;
      _check("Navigation.Title.AfterPush", nav?.TopViewController?.NavigationItem.Title == "Pushed" && Wght(pushed) == 900, Info(pushed));
   }

   private partial Task TabChecks()
   {
      var tabs = Controllers(KeyWindow?.RootViewController).OfType<UITabBarController>().FirstOrDefault();
      var items = tabs?.TabBar.Items ?? [];
      UIFont? Font(int i) => i < items.Length ? items[i].StandardAppearance?.StackedLayoutAppearance.Normal.TitleTextAttributes?.Font : null;
      _check("Tabs.FromTabbedPage.Font", Font(0)?.Name.Contains("Fraunces") == true && Wght(Font(0)) == 800 && Wght(Font(2)) == 800,
         $"{Info(Font(0))} / {Info(Font(2))}");
      // Workbench has no wght axis: the font itself is what the tab page asks for.
      _check("Tabs.PageOverride", Font(1)?.Name.Contains("Workbench") == true, Info(Font(1)));
      var firstInk = items.Length > 2 ? Ink(items[0].Image) : 0;
      var thirdInk = items.Length > 2 ? Ink(items[2].Image) : 0;
      _check("Tabs.Icon.Rendered", firstInk > thirdInk * 1.5, $"variable ink {firstInk:0} vs plain {thirdInk:0}");
      return Task.CompletedTask;
   }

   private partial async Task ShellChecks(SearchHandler search)
   {
      var nav = TopNavigation();
      var field = nav?.TopViewController?.NavigationItem.SearchController?.SearchBar.SearchTextField;
      _check("SearchHandler.Font", field?.Font?.Name.Contains("Fraunces") == true && Wght(field.Font) == 900, Info(field?.Font));

      var button = nav?.TopViewController?.NavigationItem.LeftBarButtonItem;
      var filled = Ink(button?.Image);
      var flyoutIcon = (FontImageSource)((Shell)_window.Page!).FlyoutIcon;
      VariableFont.SetFill(flyoutIcon, false);
      VariableFont.SetWeight(flyoutIcon, 100);
      await Task.Delay(1000);
      var thin = Ink(TopNavigation()?.TopViewController?.NavigationItem.LeftBarButtonItem?.Image);
      _check("Shell.FlyoutIcon.Variable", filled > thin * 2, $"fill+700 ink {filled:0} -> fill 0 + 100 ink {thin:0}");

      // MAUI also shows the FlyoutIcon on a pushed page (in place of the back button): it keeps its axes there.
      var shell = (Shell)_window.Page!;
      await shell.Navigation.PushAsync(new ContentPage { Title = "Plain push", Content = new Label { Text = "Plain push" } });
      await Task.Delay(1500);
      VariableFont.SetFill(flyoutIcon, true);
      VariableFont.SetWeight(flyoutIcon, 700);
      await Task.Delay(1200);
      var pushed = Ink(TopNavigation()?.TopViewController?.NavigationItem.LeftBarButtonItem?.Image);
      _check("Shell.FlyoutIcon.PushedPage", pushed > thin * 2, $"pushed page fill+700 ink {pushed:0} (fill 0 + 100 was {thin:0})");
      await shell.Navigation.PopAsync();
      await Task.Delay(600);
   }

   private static IEnumerable<UIView> AllViews(UIView root) => root.Subviews.SelectMany(v => new[] { v }.Concat(AllViews(v)));

   private partial async Task BackButtonChecks(Shell shell)
   {
      // TextOverride in Fraunces 900: the back button title drawn in the navigation bar.
      await shell.Navigation.PushAsync(ChromeFixtures.BackTextPage(out _));
      await Task.Delay(1800);
      DumpTree("back-text");
      var nav = TopNavigation();
      var drawn = nav is null ? null : AllViews(nav.NavigationBar).OfType<UILabel>().FirstOrDefault(l => l.Text == ChromeFixtures.BackText)?.Font;
      UIFont? configured = null;
      if (nav?.TopViewController?.NavigationItem.StandardAppearance?.BackButtonAppearance.Normal.TitleTextAttributes is { } attributes &&
          attributes.TryGetValue(UIStringAttributeKey.Font, out var value))
         configured = value as UIFont;
      _check("BackButton.Text.Font", drawn?.Name.Contains("Fraunces") == true && Wght(drawn) == 900,
         $"drawn {Info(drawn)}, appearance {Info(configured)}");
      await shell.Navigation.PopToRootAsync();
      await Task.Delay(800);

      // IconOverride: a variable glyph, re-rendered when its axes change.
      await shell.Navigation.PushAsync(ChromeFixtures.BackIconPage(out var behavior));
      await Task.Delay(1800);
      var filled = Ink(TopNavigation()?.TopViewController?.NavigationItem.LeftBarButtonItem?.Image);
      var icon = (FontImageSource)behavior.IconOverride;
      VariableFont.SetFill(icon, false);
      VariableFont.SetWeight(icon, 100);
      await Task.Delay(1200);
      var thin = Ink(TopNavigation()?.TopViewController?.NavigationItem.LeftBarButtonItem?.Image);
      _check("BackButton.Icon.Variable", filled > thin * 2, $"fill+700 ink {filled:0} -> fill 0 + 100 ink {thin:0}");
      await shell.Navigation.PopToRootAsync();
      await Task.Delay(600);
   }

   private partial Task SwipeChecks(SwipeItem styled, SwipeItem plain)
   {
      var styledButton = styled.Handler?.PlatformView as UIButton;
      var plainButton = plain.Handler?.PlatformView as UIButton;
      var font = styledButton?.TitleLabel?.Font;
      _check("Swipe.Text.Font", font?.Name.Contains("Fraunces") == true && Wght(font) == 900, Info(font));
      _check("Swipe.Text.PlainUntouched", plainButton is not null && plainButton.TitleLabel?.Font?.Name.Contains("Fraunces") != true,
         Info(plainButton?.TitleLabel?.Font));
      var styledInk = Ink(styledButton?.ImageForState(UIControlState.Normal));
      var plainInk = Ink(plainButton?.ImageForState(UIControlState.Normal));
      _check("Swipe.Icon.Rendered", styledInk > plainInk * 1.5, $"variable (fill, 700) ink {styledInk:0} vs plain {plainInk:0}");
      return Task.CompletedTask;
   }

#if MACCATALYST
   private partial Task MenuChecks(Label target, MenuFlyout context, MenuFlyoutItem styled, MenuFlyoutItem plain)
   {
      // UIKit builds a context menu when it is requested: build it the way MAUI does, from the MenuFlyout.
      var mauiContext = target.Handler?.MauiContext;
      if (context.Handler is null && mauiContext is not null) _ = Microsoft.Maui.Platform.ElementExtensions.ToHandler(context, mauiContext);
      static UIImage? ImageOf(MenuFlyoutItem item) => item.Handler?.PlatformView switch
      {
         UIAction action => action.Image,
         UICommand command => command.Image,
         _ => null,
      };
      var styledInk = Ink(ImageOf(styled));
      var plainInk = Ink(ImageOf(plain));
      _check("Menu.Context.Icon.Rendered", styledInk > plainInk * 1.5,
         $"variable (fill, 700) ink {styledInk:0} vs plain {plainInk:0} ({styled.Handler?.PlatformView?.GetType().Name})");
      return Task.CompletedTask;
   }
#endif

   private partial async Task LabelChecks()
   {
      _window.Page = ChromeFixtures.Labels(out var auto, out var opsz72, out var opsz9, out var animated, out var html);
      await Task.Delay(2000);

      double Width(Label label)
      {
         var view = (UILabel)label.Handler!.PlatformView!;
         return new Foundation.NSString(view.Text ?? "").GetSizeUsingAttributes(new UIStringAttributes { Font = view.Font }).Width;
      }
      var autoWidth = Width(auto);
      var w72 = Width(opsz72);
      var w9 = Width(opsz9);
      _check("AutoOpticalSize.MatchesFontSize", Math.Abs(autoWidth - w72) < 0.5 && Math.Abs(w72 - w9) > 2,
         $"auto {autoWidth:0.0}pt, opsz 72 {w72:0.0}pt, opsz 9 {w9:0.0}pt");

      var view = (UILabel)animated.Handler!.PlatformView!;
      var task = animated.AnimateVariableFontAsync(VariableFont.WeightProperty, 100, 900, 800);
      await Task.Delay(400);
      var middle = Wght(view.Font);
      var cancelled = await task;
      await Task.Delay(100);
      _check("Animation.Weight", !cancelled && middle > 100 && middle < 900 && Wght(view.Font) == 900,
         $"mid-animation {middle}, end {Wght(view.Font)}, cancelled {cancelled}");

      var htmlView = (UILabel)html.Handler!.PlatformView!;
      var htmlFont = htmlView.AttributedText is { Length: > 0 } text
         ? text.GetAttribute(UIStringAttributeKey.Font, 0, out _) as UIFont
         : htmlView.Font;
      _check("Html.Label.Font", htmlFont?.Name.Contains("Fraunces") == true && Wght(htmlFont) == 300, $"{Info(htmlFont)} text '{htmlView.Text}'");
   }

}
#endif
