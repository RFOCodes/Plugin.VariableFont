#if IOS || MACCATALYST
using Microsoft.Maui.Controls;
using UIKit;
using Microsoft.Maui.Handlers;
using Microsoft.Maui.Hosting;
using Microsoft.Maui.LifecycleEvents;
using Microsoft.Maui.Platform;

namespace Plugin.VariableFont;

public static class CustomShellHandler
{
   public static void Settings(MauiAppBuilder builder)
   {
      builder.ConfigureLifecycleEvents(lifecycle =>
      {
         lifecycle.AddiOS(ios =>
         {
            ios.SceneWillConnect((scene, session, options) =>
            {
               Microsoft.Maui.ApplicationModel.MainThread.BeginInvokeOnMainThread(() =>
               {
                  if (Application.Current?.MainPage is Shell shell)
                     Apply(shell);
               });
            });
         });
      });
   }

   public static void Apply(Shell shell)
   {
      System.Diagnostics.Debug.WriteLine($"[VariableFont DEBUG] Entrou no Apply");
      shell.HandlerChanged += (s, e) =>
      {
         if (s is not Shell sh) return;

         MainThread.BeginInvokeOnMainThread(async () =>
         {
            await Task.Delay(100);
            
            System.Diagnostics.Debug.WriteLine($"[VariableFont DEBUG] Entrou no Shell");
         
            var platformView = sh.Handler?.PlatformView;
            if (platformView is not UIView view) return;

            var navBar = Helpers.FindDescendant.Find<UINavigationBar>(view);
            if (navBar is null) return;

            System.Diagnostics.Debug.WriteLine($"[VariableFont DEBUG] NavBar nao é nula");
         
            var fontFamily = VariableFont.GetFontFamily(sh);
            if (!Helpers.FontFamilyValidator.Validate(fontFamily)) return;

            System.Diagnostics.Debug.WriteLine($"[VariableFont DEBUG] Validou a fonte");
         
            var uiFont = CustomUIFontBuilder<Shell>.Build(sh, fontFamily);
         
            //var fontName = navBar.TitleTextAttributes?.Font?.Name ?? "-apple-system";
            //var uiFont = CustomUIFontBuilder<Shell>.Build(sh, fontName);

            var appearance = new UINavigationBarAppearance();
            appearance.ConfigureWithOpaqueBackground();
            appearance.TitleTextAttributes = new UIStringAttributes
               { Font = uiFont, ForegroundColor = Colors.Blue.ToPlatform() };
            appearance.LargeTitleTextAttributes = new UIStringAttributes
               { Font = uiFont, ForegroundColor = Colors.Red.ToPlatform() };

            navBar.StandardAppearance   = appearance;
            navBar.ScrollEdgeAppearance = appearance;
            navBar.CompactAppearance    = appearance;
         });
      };
   }
}
#endif