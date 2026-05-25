namespace Plugin.VariableFont.TestHost.Views;

public partial class OverviewPage : ContentPage
{
   public OverviewPage()
   {
      InitializeComponent();
   }

   private void OpenFlyoutButton_OnClicked(object? sender, EventArgs e)
   {
      if (Shell.Current is not null)
         Shell.Current.FlyoutIsPresented = true;
   }

   private async void NavigateFormattedPageButton_OnClicked(object? sender, EventArgs e)
   {
      if (Shell.Current is not null)
         await Shell.Current.GoToAsync("//formatted");
   }

   private async void NavigateIconsPageButton_OnClicked(object? sender, EventArgs e)
   {
      if (Shell.Current is not null)
         await Shell.Current.GoToAsync("//icons");
   }
}
