#if ANDROID
using Android.OS;
using Android.Widget;
using Microsoft.Maui.Controls;
using Microsoft.Maui.LifecycleEvents;
using Plugin.VariableFont.Helpers;

namespace Plugin.VariableFont;

[System.Runtime.Versioning.SupportedOSPlatform("android26.0")]
public static partial class CustomShellHandler
{
   public static void Settings(MauiAppBuilder builder)
   {
      builder.ConfigureLifecycleEvents(lifecycle =>
      {
         lifecycle.AddAndroid(android =>
         {
            android.OnResume(_ =>
            {
               Microsoft.Maui.ApplicationModel.MainThread.BeginInvokeOnMainThread(() =>
               {
#pragma warning disable CS0618
                  if (Application.Current?.MainPage is Shell shell)
#pragma warning restore CS0618
                     Apply(shell);
               });
            });
         });
      });
   }

   public static void Apply(Shell shell)
   {
      if (Build.VERSION.SdkInt < BuildVersionCodes.O) return;
      if (!VariableFont.HasAnyProperty(shell)) return;
      ApplyAsync(shell);
   }

   private static async void ApplyAsync(Shell shell)
   {
      await Task.Delay(150);
      ApplyToToolbar(shell);
   }

   private static void ApplyToToolbar(Shell shell)
   {
      if (!VariableFont.HasAnyProperty(shell)) return;

      var fontFamily = FontHelper.FontFamily(shell);
      if (string.IsNullOrEmpty(fontFamily)) return;

      var assetName = FontAssetResolver.GetAssetName(fontFamily);
      if (assetName is null) return;

      var assetManager = Android.App.Application.Context.Assets;
      if (assetManager is null) return;

      var variation = BuildVariationStringHelper<Shell>.Build(shell, fontFamily);
      var typeface = TypefaceCache.Get(assetManager, assetName, variation);
      if (typeface is null) return;

      // The toolbar lives in the Activity window, not in the Shell's own platform view.
      var decorView = Microsoft.Maui.ApplicationModel.Platform.CurrentActivity?.Window?.DecorView
         as Android.Views.ViewGroup;
      if (decorView is null) return;

      var toolbar = FindView<AndroidX.AppCompat.Widget.Toolbar>(decorView);
      if (toolbar is null) return;

      var fontSize = VariableFont.GetFontSize(shell);

      // The toolbar title is an internal AppCompatTextView child created lazily on first layout.
      // Post a second time so it exists before we iterate.
      toolbar.Post(() =>
      {
         for (int i = 0; i < toolbar.ChildCount; i++)
         {
            if (toolbar.GetChildAt(i) is not TextView tv) continue;
            tv.Typeface = typeface;
            if (fontSize is double size && size > 0)
               tv.SetTextSize(Android.Util.ComplexUnitType.Sp, (float)size);
         }
      });
   }

   private static T? FindView<T>(Android.Views.ViewGroup parent) where T : Android.Views.View
   {
      for (int i = 0; i < parent.ChildCount; i++)
      {
         var child = parent.GetChildAt(i);
         if (child is T target) return target;
         if (child is Android.Views.ViewGroup group)
         {
            var found = FindView<T>(group);
            if (found is not null) return found;
         }
      }
      return null;
   }
}
#endif