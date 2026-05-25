using Microsoft.Extensions.Logging;

namespace Plugin.VariableFont.TestHost;

public static class MauiProgram
{
   public static MauiApp CreateMauiApp()
   {
      var builder = MauiApp.CreateBuilder();
      builder
         .UseMauiApp<App>()
         .UseVariableFont()
         .ConfigureFonts(fonts =>
         {
            fonts.AddFont("Bitcount.ttf", "Bitcount");
            fonts.AddFont("Fraunces.ttf", "Fraunces");
            fonts.AddFont("GoogleSansFlex.ttf", "GoogleSansFlex");
            fonts.AddFont("MaterialIconsRound-Regular.otf", "MaterialIcons");
            fonts.AddFont("material-symbols-rounded.ttf", "MaterialSymbols");
            fonts.AddFont("Workbench.ttf", "Workbench");
         });

#if DEBUG
      builder.Logging.AddDebug();
#endif

      return builder.Build();
   }
}
