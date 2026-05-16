#if IOS || MACCATALYST
using Microsoft.Maui.Controls;
using UIKit;
using Microsoft.Maui.Hosting;
using Microsoft.Maui.LifecycleEvents;

namespace Plugin.VariableFont;

public static partial class CustomShellHandler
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
      if (shell.Handler?.PlatformView is UIView view)
      {
         ApplyAsync(shell, view);
         return;
      }

      EventHandler? onHandlerChanged = null;
      onHandlerChanged = (s, e) =>
      {
         if (s is not Shell sh) return;
         sh.HandlerChanged -= onHandlerChanged;
         if (sh.Handler?.PlatformView is UIView platformView)
            ApplyAsync(sh, platformView);
      };
      shell.HandlerChanged += onHandlerChanged;
   }

   private static void ApplyAsync(Shell shell, UIView rootView)
   {
      MainThread.BeginInvokeOnMainThread(async () =>
      {
         await Task.Delay(100);

         var fontFamily = VariableFont.GetFontFamily(shell);
         if (!Helpers.FontFamilyValidator.Validate(fontFamily)) return;

         var navBar = Helpers.FindDescendant.Find<UINavigationBar>(rootView);
         if (navBar is null) return;

         var uiFont = CustomUIFontBuilder<Shell>.Build(shell, fontFamily);

         var existingAttrs = navBar.StandardAppearance?.TitleTextAttributes;
         var titleAttrs = new UIStringAttributes
         {
            Font = uiFont,
            ForegroundColor = existingAttrs?.ForegroundColor
         };

         var appearance = new UINavigationBarAppearance();
         appearance.ConfigureWithOpaqueBackground();
         appearance.TitleTextAttributes = titleAttrs;
         appearance.LargeTitleTextAttributes = titleAttrs;

         navBar.StandardAppearance   = appearance;
         navBar.ScrollEdgeAppearance = appearance;
         navBar.CompactAppearance    = appearance;
      });
   }
}
#endif
