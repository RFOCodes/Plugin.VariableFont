#if VF_SELFTEST && (ANDROID || IOS || MACCATALYST)
namespace Plugin.VariableFont.TestHost.SelfTest;

/// <summary>Navigation chrome checks (title, toolbar items, tabs, Shell flyout icon / search, labels).</summary>
internal sealed partial class DeviceChromeSelfTest
{
   private readonly Action<string, bool, string> _check;
   private readonly Window _window;

   public DeviceChromeSelfTest(Window window, Action<string, bool, string> check)
   {
      _window = window;
      _check = check;
   }

   private static void Dump(string line) => Console.WriteLine($"VFDUMP|{line}");

   public async Task RunAsync()
   {
      try
      {
         await RunCoreAsync();
      }
      catch (Exception ex)
      {
         _check("Chrome.Completed", false, ex.ToString().ReplaceLineEndings(" "));
      }
   }

   private async Task RunCoreAsync()
   {
      Console.WriteLine("VFCHECK|INFO|chrome|start");

      // Each phase on its own: a failure (MAUI 9 on macCatalyst cannot create a TabbedPage, for one)
      // is reported without hiding the phases after it.
      await Phase("Navigation", async () =>
      {
         _window.Page = ChromeFixtures.Navigation(out var root);
         await Task.Delay(2500);
         DumpTree("navigation");
         await NavigationChecks(root);
      });

      await Phase("Tabs", async () =>
      {
#if MACCATALYST
         // MAUI 9's TabbedRenderer throws while it is created on Mac Catalyst (DisableiOS18ToolbarTabs ->
         // ViewDidLayoutSubviews -> Element is null), before the plugin runs, and leaves the window unusable.
         // (MAUI assemblies are all version 1.0.0.0: the package version is in the informational version.)
         var mauiVersion = System.Reflection.CustomAttributeExtensions
            .GetCustomAttribute<System.Reflection.AssemblyInformationalVersionAttribute>(typeof(Page).Assembly)?.InformationalVersion;
         if (mauiVersion?.StartsWith("9.", StringComparison.Ordinal) == true)
         {
            Console.WriteLine("VFCHECK|INFO|Tabs|skipped: MAUI 9 cannot create a TabbedPage on Mac Catalyst");
            return;
         }
#endif
         _window.Page = ChromeFixtures.Tabs();
         await Task.Delay(2500);
         DumpTree("tabs");
         await TabChecks();
      });

      await Phase("Shell", async () =>
      {
         _window.Page = ChromeFixtures.ShellWithFlyoutIconAndSearch(out var search);
         await Task.Delay(3000);
         DumpTree("shell");
         await ShellChecks(search);
      });

      await Phase("BackButton", async () =>
      {
         _window.Page = ChromeFixtures.ShellForBackButton();
         await Task.Delay(2500);
         await BackButtonChecks((Shell)_window.Page);
      });

      await Phase("Swipe", async () =>
      {
         _window.Page = ChromeFixtures.Swipe(out var swipe, out var styled, out var plain);
         await Task.Delay(2000);
         swipe.Open(OpenSwipeItem.LeftItems);
         await Task.Delay(1500);
         DumpTree("swipe");
         await SwipeChecks(styled, plain);
      });

#if MACCATALYST
      // iOS has no context menus in MAUI (no MenuFlyout handler); macCatalyst builds them with UIKit menus.
      await Phase("Menus", async () =>
      {
         var page = ChromeFixtures.Menus(out var target, out var context, out var styled, out var plain, out var bar, out var barItem);
         _window.Page = page;
         await Task.Delay(2000);
         await MenuChecks(target, context, styled, plain);
      });
#endif

      await Phase("Labels", LabelChecks);
   }

   private async Task Phase(string name, Func<Task> run)
   {
      try
      {
         await run();
      }
      catch (Exception ex)
      {
         _check($"{name}.Completed", false, ex.ToString().ReplaceLineEndings(" "));
      }
   }

   private partial void DumpTree(string stage);
   private partial Task NavigationChecks(ContentPage root);
   private partial Task TabChecks();
   private partial Task ShellChecks(SearchHandler search);
   private partial Task LabelChecks();
   private partial Task BackButtonChecks(Shell shell);
   private partial Task SwipeChecks(SwipeItem styled, SwipeItem plain);
#if MACCATALYST
   private partial Task MenuChecks(Label target, MenuFlyout context, MenuFlyoutItem styled, MenuFlyoutItem plain);
#endif
}
#endif
