using Microsoft.UI.Xaml;

namespace Plugin.VariableFont.TestHost.WinUI;

public partial class App : MauiWinUIApplication
{
   public App()
   {
      InitializeComponent();
   }

   protected override MauiApp CreateMauiApp() => MauiProgram.CreateMauiApp();

   protected override void OnLaunched(LaunchActivatedEventArgs args)
   {
      base.OnLaunched(args);
      if (WindowsSelfTest.OutputDirectory is { Length: > 0 } output)
         _ = WindowsSelfTest.RunAsync(output);
   }
}
