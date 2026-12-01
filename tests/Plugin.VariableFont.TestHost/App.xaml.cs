namespace Plugin.VariableFont.TestHost;

public partial class App : Application
{
   public App()
   {
      InitializeComponent();
      Current!.UserAppTheme = AppTheme.Dark;
   }

   protected override Window CreateWindow(IActivationState? activationState)
#if VF_SELFTEST && (ANDROID || IOS || MACCATALYST)
      => new(new NavigationPage(new SelfTest.DeviceSelfTestPage()));
#else
      => new(new AppShell());
#endif
}
