using System;
using Microsoft.Extensions.Logging;
using Microsoft.Maui.Controls.Hosting;
using Microsoft.Maui.Hosting;

namespace Plugin.VariableFont.Sample;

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
            fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
            fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
            fonts.AddFont("Roboto.ttf", "Roboto");
            fonts.AddFont("MaterialIconsRound-Regular.otf", "MaterialIcons");
            fonts.AddFont("material-symbols-rounded.ttf", "MaterialSymbols");
            fonts.AddFont("GoogleSansFlex.ttf", "GoogleSansFlex");
            fonts.AddFont("Fraunces.ttf", "Fraunces");
            fonts.AddFont("Fraunces-Italic.ttf", "FrauncesItalic");
            fonts.AddFont("ScienceGothic.ttf", "ScienceGothic");
            fonts.AddFont("ShantellSans.ttf", "ShantellSans");
            fonts.AddFont("Nabla.ttf", "Nabla");
            fonts.AddFont("Workbench.ttf", "Workbench");
            fonts.AddFont("Bitcount.ttf", "Bitcount");
            fonts.AddFont("Commissioner.ttf", "Commissioner");
            fonts.AddFont("Danfo.ttf", "Danfo");
            fonts.AddFont("Doto.ttf", "Doto");
            fonts.AddFont("Geologica.ttf", "Geologica");
            fonts.AddFont("GoogleSansCode.ttf", "GoogleSansCode");
            fonts.AddFont("Handjet.ttf", "Handjet");
            fonts.AddFont("Honk.ttf", "Honk");
            fonts.AddFont("Kablammo.ttf", "Kablammo");
            fonts.AddFont("KumbhSans.ttf", "KumbhSans");
            fonts.AddFont("NunitoSans.ttf", "NunitoSans");
            fonts.AddFont("ReadexPro.ttf", "ReadexPro");
            fonts.AddFont("Recursive.ttf", "Recursive");
            fonts.AddFont("RobotoFlex.ttf", "RobotoFlex");
            fonts.AddFont("Sixtyfour.ttf", "Sixtyfour");
            fonts.AddFont("SixtyfourConvergence.ttf", "SixtyfourConvergence");
            fonts.AddFont("TiltNeon.ttf", "TiltNeon");
            fonts.AddFont("Wavefont.ttf", "Wavefont");
         })
         .Services.AddTransient<Views.MainPage>();

#if DEBUG
      builder.Logging.AddDebug();
#endif
      
      return builder.Build();
   }
}