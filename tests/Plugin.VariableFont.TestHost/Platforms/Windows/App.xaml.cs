using Microsoft.UI.Xaml;

namespace Plugin.VariableFont.TestHost.WinUI;

public partial class App : MauiWinUIApplication
{
   public App()
   {
      InitializeComponent();
   }

   protected override MauiApp CreateMauiApp() => MauiProgram.CreateMauiApp();
}
