namespace Plugin.VariableFont.TestHost.Views;

public partial class FormattedTextPage : ContentPage
{
   public FormattedTextPage()
   {
      InitializeComponent();
   }

   private async void BackToOverviewButton_OnClicked(object? sender, EventArgs e)
   {
      if (Shell.Current is not null)
         await Shell.Current.GoToAsync("//overview");
   }
}
