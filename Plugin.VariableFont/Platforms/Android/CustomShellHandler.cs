#if ANDROID
using Android.OS;
using Android.Views;
using Android.Widget;
using Microsoft.Maui.Handlers;

namespace Plugin.VariableFont;

[System.Runtime.Versioning.SupportedOSPlatform("android26.0")]
public static partial class CustomShellHandler
{
   public static void Settings()
   {
      ShellHandler.Mapper.AppendToMapping("VariableFontSettings", (handler, view) =>
      {
         if (Build.VERSION.SdkInt < BuildVersionCodes.O) return;
         if (view is Shell shell)
            Apply(shell, handler);
      });
   }

   public static void Apply(Shell shell)
   {
      if (Build.VERSION.SdkInt < BuildVersionCodes.O) return;
      if (shell.Handler is IShellHandler handler)
         Apply(shell, handler);
   }

   private static void Apply(Shell shell, IShellHandler handler)
   {
      if (handler.PlatformView is not ViewGroup rootView) return;
      rootView.Post(() => ApplyToToolbar(shell, rootView));
   }

   private static void ApplyToToolbar(Shell shell, ViewGroup rootView)
   {
      var fontFamily = VariableFont.GetFontFamily(shell);
      if (string.IsNullOrEmpty(fontFamily)) return;

      var toolbar = FindView<AndroidX.AppCompat.Widget.Toolbar>(rootView);
      if (toolbar is null) return;

      var assetName = GetFontAssetName(fontFamily);
      if (assetName is null) return;

      var assetManager = Android.App.Application.Context.Assets;
      if (assetManager is null) return;

      var weight     = VariableFont.GetWeight(shell);
      var width      = VariableFont.GetWidth(shell);
      var fill       = VariableFont.GetFill(shell);
      var opticalSize = VariableFont.GetOpticalSize(shell);
      var grade      = VariableFont.GetGrade(shell);

      var variation = FontVariationSettingsBuilder.CreateFontVariationSettings(weight, width, fill, opticalSize, grade);
      if (string.IsNullOrEmpty(variation)) return;

      var typeface = new Android.Graphics.Typeface.Builder(assetManager, assetName)
         .SetFontVariationSettings(variation)
         .Build();

      for (int i = 0; i < toolbar.ChildCount; i++)
      {
         if (toolbar.GetChildAt(i) is TextView tv)
            tv.Typeface = typeface;
      }
   }

   private static string? GetFontAssetName(string fontFamily)
   {
      var registrar = IPlatformApplication.Current?.Services.GetService<IFontRegistrar>();
      return registrar?.GetFont(fontFamily);
   }

   private static T? FindView<T>(ViewGroup parent) where T : View
   {
      for (int i = 0; i < parent.ChildCount; i++)
      {
         var child = parent.GetChildAt(i);
         if (child is T target) return target;
         if (child is ViewGroup group)
         {
            var found = FindView<T>(group);
            if (found is not null) return found;
         }
      }
      return null;
   }
}
#endif
