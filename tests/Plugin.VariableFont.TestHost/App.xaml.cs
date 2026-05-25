namespace Plugin.VariableFont.TestHost;

public partial class App : Application
{
   public App()
   {
      InitializeComponent();
      Current!.UserAppTheme = AppTheme.Dark;
   }

   protected override Window CreateWindow(IActivationState? activationState)
      => new(new AppShell());
}
