using Microsoft.Extensions.DependencyInjection;

namespace Plugin.VariableFont.Sample;

public partial class App : Application
{
   public App()
   {
      InitializeComponent();
   }

   protected override Window CreateWindow(IActivationState? activationState)
   {
      return new Window(new AppShell());
   }
}