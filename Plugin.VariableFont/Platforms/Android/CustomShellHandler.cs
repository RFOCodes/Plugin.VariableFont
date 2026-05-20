#if ANDROID
using Android.OS;
using Android.Widget;
using Microsoft.Maui.Controls;
using Microsoft.Maui.LifecycleEvents;
using Plugin.VariableFont.Helpers;
using System.Runtime.CompilerServices;

namespace Plugin.VariableFont;

[System.Runtime.Versioning.SupportedOSPlatform("android26.0")]
public static partial class CustomShellHandler
{
   private static readonly ConditionalWeakTable<Shell, object> _navigatedHooked = new();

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
      HookNavigation(shell);
      ApplyAsync(shell);
   }

   private static void HookNavigation(Shell shell)
   {
      if (_navigatedHooked.TryGetValue(shell, out _)) return;
      _navigatedHooked.GetOrCreateValue(shell);

      shell.Navigated += (s, e) =>
      {
         // MAUI posts its own toolbar title updates to the main-thread queue after
         // Shell.Navigated fires. We need to wait for those to settle before applying.
         if (s is Shell sh) ApplyAsync(sh);
      };
   }

   private static async void ApplyAsync(Shell shell)
   {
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

      var decorView = Microsoft.Maui.ApplicationModel.Platform.CurrentActivity?.Window?.DecorView
         as Android.Views.ViewGroup;
      if (decorView is null) return;

      var toolbar = FindView<AndroidX.AppCompat.Widget.Toolbar>(decorView);
      if (toolbar is null) return;

      var fontSize = VariableFont.GetFontSize(shell);

      // Toolbar title TextView is created lazily — Post ensures it exists before we iterate.
      // Guard IsDisposed: the toolbar may be destroyed by navigation before the callback runs.
      toolbar.Post(() =>
      {
         if (toolbar.Handle == IntPtr.Zero) return;
         for (int i = 0; i < toolbar.ChildCount; i++)
         {
            if (toolbar.GetChildAt(i) is not TextView tv) continue;
            tv.Typeface = typeface;
            if (fontSize is double size && size > 0)
               tv.SetTextSize(Android.Util.ComplexUnitType.Sp, (float)size);
         }
      });
   }

   internal static T? FindView<T>(Android.Views.ViewGroup parent) where T : Android.Views.View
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
