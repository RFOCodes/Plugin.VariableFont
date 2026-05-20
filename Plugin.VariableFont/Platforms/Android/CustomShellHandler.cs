#if ANDROID
using Android.Graphics;
using Android.OS;
using Android.Views;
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
   private static readonly ConditionalWeakTable<Shell, object> _handlerChangedHooked = new();
   private static readonly ConditionalWeakTable<AndroidX.AppCompat.Widget.Toolbar, ToolbarLayoutHook> _toolbarHooks = new();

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
      VariableFontWarmup.StartForShell(shell);
      HookNavigation(shell);
      HookHandlerChanged(shell);
      ApplyAsync(shell);
   }

   private static void HookNavigation(Shell shell)
   {
      if (_navigatedHooked.TryGetValue(shell, out _)) return;
      _navigatedHooked.GetOrCreateValue(shell);
      shell.Navigated += (s, e) =>
      {
         if (s is Shell sh) ApplyAsync(sh);
      };
   }

   private static void HookHandlerChanged(Shell shell)
   {
      if (_handlerChangedHooked.TryGetValue(shell, out _)) return;
      _handlerChangedHooked.GetOrCreateValue(shell);

      shell.HandlerChanged += (s, e) =>
      {
         if (s is Shell sh) ApplyAsync(sh);
      };
   }

   private static void ApplyAsync(Shell shell)
   {
      ApplyToToolbars(shell);
   }

   private static void ApplyToToolbars(Shell shell)
   {
      if (!VariableFont.HasAnyProperty(shell)) return;

      var decorView = Microsoft.Maui.ApplicationModel.Platform.CurrentActivity?.Window?.DecorView
         as Android.Views.ViewGroup;
      if (decorView is null) return;

      if (decorView.Handle == IntPtr.Zero) return;

      ApplyToToolbarsCore(shell, decorView);

      if (decorView.ViewTreeObserver is { IsAlive: true } vto)
         vto.AddOnPreDrawListener(new ToolbarPreDrawListener(shell, decorView));

      decorView.Post(() =>
      {
         if (decorView.Handle == IntPtr.Zero) return;
         ApplyToToolbarsCore(shell, decorView);
      });
   }

   private static void ApplyToToolbarsCore(Shell shell, ViewGroup root)
   {
      foreach (var toolbar in FindViews<AndroidX.AppCompat.Widget.Toolbar>(root))
      {
         if (toolbar.Handle == IntPtr.Zero) continue;
         EnsureToolbarHooked(toolbar, shell);
         ApplyToToolbar(shell, toolbar);
         toolbar.Post(() =>
         {
            if (toolbar.Handle == IntPtr.Zero) return;
            ApplyToToolbar(shell, toolbar);
         });
      }
   }

   private static void ApplyToToolbar(Shell shell, AndroidX.AppCompat.Widget.Toolbar toolbar)
   {
      ApplyToolbarText(shell, toolbar, toolbar.Title);

      var subtitle = toolbar.Subtitle;
      if (!string.IsNullOrEmpty(subtitle) && !string.Equals(toolbar.Title, subtitle, StringComparison.Ordinal))
         ApplyToolbarText(shell, toolbar, subtitle);
   }

   private static void ApplyToolbarText(
      Shell shell,
      AndroidX.AppCompat.Widget.Toolbar toolbar,
      string? title)
   {
      if (string.IsNullOrEmpty(title)) return;

      var source = shell;
      if (!VariableFont.HasAnyProperty(source)) return;

      if (toolbar.Context?.Assets is null) return;

      var fontFamily = FontHelper.FontFamily(source);
      if (string.IsNullOrEmpty(fontFamily)) return;

      var assetName = FontAssetResolver.GetAssetName(fontFamily);
      if (assetName is null) return;

      var typeface = AndroidFontBuilder<Shell>.Build(source, toolbar.Context);
      if (typeface is null) return;

      var fontSize = VariableFont.GetFontSize(source);
      var fontSizeSp = fontSize is double sz && sz > 0 ? (float?)sz : null;
      ApplyToMatchingTextViews(toolbar, title, typeface, fontSizeSp);
   }

   private static void EnsureToolbarHooked(AndroidX.AppCompat.Widget.Toolbar toolbar, Shell shell)
   {
      if (_toolbarHooks.TryGetValue(toolbar, out var existing))
      {
         existing.UpdateShell(shell);
         return;
      }

      var hook = new ToolbarLayoutHook(toolbar, shell);
      _toolbarHooks.Add(toolbar, hook);
      toolbar.AddOnLayoutChangeListener(hook);
   }

   private static void ApplyToToolbarText(
      AndroidX.AppCompat.Widget.Toolbar toolbar,
      Typeface typeface,
      float? fontSizeSp)
   {
      ApplyToMatchingTextViews(toolbar, toolbar.Title, typeface, fontSizeSp);

      var subtitle = toolbar.Subtitle;
      if (!string.IsNullOrEmpty(subtitle) && !string.Equals(toolbar.Title, subtitle, StringComparison.Ordinal))
         ApplyToMatchingTextViews(toolbar, subtitle, typeface, fontSizeSp);
   }

   private static void ApplyToMatchingTextViews(
      ViewGroup parent,
      string? expectedText,
      Typeface typeface,
      float? fontSizeSp)
   {
      if (string.IsNullOrEmpty(expectedText)) return;

      for (int i = 0; i < parent.ChildCount; i++)
      {
         var child = parent.GetChildAt(i);
         if (child is TextView tv && string.Equals(tv.Text, expectedText, StringComparison.Ordinal))
         {
            tv.Typeface = typeface;
            if (fontSizeSp.HasValue)
               tv.SetTextSize(Android.Util.ComplexUnitType.Sp, fontSizeSp.Value);
         }
         else if (child is ViewGroup vg)
         {
            ApplyToMatchingTextViews(vg, expectedText, typeface, fontSizeSp);
         }
      }
   }

   internal static List<T> FindViews<T>(Android.Views.ViewGroup parent) where T : Android.Views.View
   {
      var results = new List<T>();
      CollectViews(parent, results);
      return results;
   }

   private static void CollectViews<T>(Android.Views.ViewGroup parent, List<T> results)
      where T : Android.Views.View
   {
      for (int i = 0; i < parent.ChildCount; i++)
      {
         var child = parent.GetChildAt(i);
         if (child is T target) results.Add(target);
         if (child is Android.Views.ViewGroup group)
            CollectViews(group, results);
      }
   }

   private sealed class ToolbarLayoutHook : Java.Lang.Object, Android.Views.View.IOnLayoutChangeListener
   {
      private readonly WeakReference<AndroidX.AppCompat.Widget.Toolbar> _toolbar;
      private WeakReference<Shell> _shell;

      public ToolbarLayoutHook(AndroidX.AppCompat.Widget.Toolbar toolbar, Shell shell)
      {
         _toolbar = new(toolbar);
         _shell = new(shell);
      }

      public void UpdateShell(Shell shell) => _shell.SetTarget(shell);

      public void OnLayoutChange(
         Android.Views.View? v,
         int left,
         int top,
         int right,
         int bottom,
         int oldLeft,
         int oldTop,
         int oldRight,
         int oldBottom)
      {
         if (!_toolbar.TryGetTarget(out var toolbar)) return;
         if (!_shell.TryGetTarget(out var shell)) return;
         if (!VariableFont.HasAnyProperty(shell)) return;
         ApplyToToolbar(shell, toolbar);
         toolbar.Post(() =>
         {
            if (toolbar.Handle == IntPtr.Zero) return;
            if (!_shell.TryGetTarget(out var currentShell)) return;
            if (!VariableFont.HasAnyProperty(currentShell)) return;
            ApplyToToolbar(currentShell, toolbar);
         });
      }
   }

   private sealed class ToolbarPreDrawListener : Java.Lang.Object, ViewTreeObserver.IOnPreDrawListener
   {
      private readonly WeakReference<Shell> _shell;
      private readonly WeakReference<ViewGroup> _root;

      public ToolbarPreDrawListener(Shell shell, ViewGroup root)
      {
         _shell = new(shell);
         _root = new(root);
      }

      public bool OnPreDraw()
      {
         if (!_root.TryGetTarget(out var root)) return true;
         if (root.ViewTreeObserver is { IsAlive: true } vto)
            vto.RemoveOnPreDrawListener(this);

         if (!_shell.TryGetTarget(out var shell)) return true;
         ApplyToToolbarsCore(shell, root);
         return true;
      }
   }
}
#endif
