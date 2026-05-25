namespace Plugin.VariableFont.TestHost.Views;

public partial class IconPage : ContentPage
{
   public IconPage()
   {
      InitializeComponent();
   }

   private void OpenFlyoutButton_OnClicked(object? sender, EventArgs e)
   {
      if (Shell.Current is not null)
         Shell.Current.FlyoutIsPresented = true;
   }
}
