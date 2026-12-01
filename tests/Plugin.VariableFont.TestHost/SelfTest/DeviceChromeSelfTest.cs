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
      _window.Page = ChromeFixtures.Navigation(out var root);
      await Task.Delay(2500);
      DumpTree("navigation");
      await NavigationChecks(root);

      _window.Page = ChromeFixtures.Tabs();
      await Task.Delay(2500);
      DumpTree("tabs");
      await TabChecks();

      _window.Page = ChromeFixtures.ShellWithFlyoutIconAndSearch(out var search);
      await Task.Delay(3000);
      DumpTree("shell");
      await ShellChecks(search);

      await LabelChecks();
   }

   private partial void DumpTree(string stage);
   private partial Task NavigationChecks(ContentPage root);
   private partial Task TabChecks();
   private partial Task ShellChecks(SearchHandler search);
   private partial Task LabelChecks();
}
#endif
