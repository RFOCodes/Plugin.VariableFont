namespace Plugin.VariableFont.Sample;

public partial class AppShell : Shell
{
   public AppShell()
   {
      InitializeComponent();
      Plugin.VariableFont.CustomShellHandler.Apply(this);
   }
}