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
            fonts.AddFont("BitcountPropSingle.ttf", "Bitcount");
            fonts.AddFont("GoogleSansFlex.ttf", "GoogleSansFlex");
            fonts.AddFont("Fraunces.ttf", "Fraunces");
            fonts.AddFont("Fraunces-Italic.ttf", "FrauncesItalic");
            fonts.AddFont("ScienceGothic.ttf", "ScienceGothic");
            fonts.AddFont("ShantellSans.ttf", "ShantellSans");
            fonts.AddFont("Nabla.ttf", "Nabla");
            fonts.AddFont("Workbench.ttf", "Workbench");
         });

#if DEBUG
      builder.Logging.AddDebug();
#endif

      
#if IOS || MACCATALYST
      /*
      var allFonts = UIKit.UIFont.FamilyNames
         .SelectMany(family => UIKit.UIFont.FontNamesForFamilyName(family))
         .ToList();

      foreach (var f in allFonts)
      {
         Console.WriteLine($"[FONT] {f}");

         var font = new CoreText.CTFont(f, 16);
         var axes = font.GetVariationAxes();

         if (axes != null)
            foreach (var axis in axes)
               Console.WriteLine($"[AXIS] Identifier={axis.Identifier}, Name={axis.Name}, Min={axis.MinimumValue}, Max={axis.MaximumValue}, Default={axis.DefaultValue}");
      }
      */
#endif
      
      return builder.Build();
   }
}