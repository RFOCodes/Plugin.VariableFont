#if ANDROID
using System.Runtime.CompilerServices;
using Android.Graphics.Drawables;
using Android.Views;
using Android.Widget;
using Plugin.VariableFont.Helpers;
using AView = Android.Views.View;
using Toolbar = AndroidX.AppCompat.Widget.Toolbar;

namespace Plugin.VariableFont;

/// <summary>
/// NavigationPage title, toolbar items (text and FontImageSource icons), TabbedPage tabs (top TabLayout
/// and bottom navigation), the Shell flyout icon and the Shell search box on Android.
/// </summary>
/// <remarks>
/// MAUI rebuilds these views on navigation, menu invalidation and tab changes, so instead of hooking each
/// one the activity's layout is watched: after a layout pass the chrome is styled once (posted, at most
/// once per frame). Typefaces come from the shared cache and are only assigned when they differ; icon
/// drawables are cached per element, so an unchanged pass does not invalidate anything.
/// The Shell title keeps its own handler (CustomShellHandler).
/// </remarks>
[System.Runtime.Versioning.SupportedOSPlatform("android26.0")]
internal static class CustomNavigationChromeHandler
{
   private sealed class IconCache
   {
      public string Signature = "";
      public Drawable? Drawable;
   }

   private static readonly ConditionalWeakTable<BindableObject, IconCache> _icons = new();
   private static readonly ConditionalWeakTable<ViewGroup, object> _hookedRoots = new();
   private static bool _appHooked;
   private static bool _scheduled;

   public static void Apply(BindableObject? element)
   {
      if (Android.OS.Build.VERSION.SdkInt < Android.OS.BuildVersionCodes.O) return;
      HookApplication();
      Schedule();
   }

   private static void HookApplication()
   {
      if (_appHooked || Microsoft.Maui.Controls.Application.Current is not { } app) return;
      _appHooked = true;
      app.PageAppearing += (_, _) => Schedule();
   }

   private static ViewGroup? Decor =>
      Microsoft.Maui.ApplicationModel.Platform.CurrentActivity?.Window?.DecorView as ViewGroup;

   private static void Schedule()
   {
      if (Decor is not { } decor || decor.Handle == IntPtr.Zero) return;

      if (!_hookedRoots.TryGetValue(decor, out _))
      {
         _hookedRoots.Add(decor, new object());
         decor.ViewTreeObserver?.AddOnGlobalLayoutListener(new LayoutListener());
      }

      if (_scheduled) return;
      _scheduled = true;
      decor.Post(() =>
      {
         _scheduled = false;
         try
         {
            ApplyAll(decor);
         }
         catch (Exception ex)
         {
            System.Diagnostics.Debug.WriteLine($"[VariableFont] Navigation chrome styling failed: {ex.Message}");
         }
      });
   }

   private sealed class LayoutListener : Java.Lang.Object, ViewTreeObserver.IOnGlobalLayoutListener
   {
      public void OnGlobalLayout() => Schedule();
   }

   private static void ApplyAll(ViewGroup decor)
   {
      var window = Microsoft.Maui.Controls.Application.Current?.Windows.FirstOrDefault(w =>
         w.Handler?.PlatformView is Android.App.Activity activity && activity.Window?.DecorView == decor);
      if (window?.Page is not { } root) return;

      var chain = ChromeSources.Resolve(root);
      var context = decor.Context!;

      foreach (var toolbar in Find<Toolbar>(decor))
      {
         if (chain.Title is NavigationPage title) StyleTitle(toolbar, title, context);
         if (chain.Leaf is { } leaf) StyleToolbarItems(toolbar, leaf, context);
         if (chain.Shell is { } shell && !StyleBackButton(toolbar, chain.Leaf, context)) StyleFlyoutIcon(toolbar, shell, chain.Leaf);
      }

      if (chain.Leaf is { } page && Shell.GetSearchHandler(page) is { } search && VariableFont.HasAnyProperty(search))
         foreach (var input in Find<AutoCompleteTextView>(decor))
            if (input.Hint == search.Placeholder) StyleText(input, search, context);

      foreach (var tabs in TabbedPages(root))
      {
         foreach (var layout in Find<Google.Android.Material.Tabs.TabLayout>(decor)) StyleTabLayout(layout, tabs, context);
         foreach (var bottom in Find<Google.Android.Material.Navigation.NavigationBarView>(decor)) StyleBottomTabs(bottom, tabs, context);
      }
   }

   private static IEnumerable<TabbedPage> TabbedPages(Page? page)
   {
      for (var guard = 0; page is not null && guard < 32; guard++)
      {
         switch (page)
         {
            case TabbedPage t:
               yield return t;
               page = t.CurrentPage;
               continue;
            case NavigationPage n:
               page = n.CurrentPage;
               continue;
            case FlyoutPage f:
               page = f.Detail;
               continue;
            case Shell s:
               page = s.CurrentPage;
               continue;
         }
         yield break;
      }
   }

   private static void StyleText(TextView view, BindableObject source, Android.Content.Context context)
   {
      var typeface = AndroidFontBuilder<BindableObject>.Build(source, context);
      if (typeface is not null && !ReferenceEquals(view.Typeface, typeface)) view.Typeface = typeface;

      if (VariableFont.GetFontSize(source) is > 0 and var size)
      {
         var px = Android.Util.TypedValue.ApplyDimension(Android.Util.ComplexUnitType.Sp, (float)size, context.Resources?.DisplayMetrics);
         if (Math.Abs(view.TextSize - px) > 0.5f) view.SetTextSize(Android.Util.ComplexUnitType.Sp, (float)size);
      }
   }

   // The title is a TextView child of the toolbar showing toolbar.Title.
   private static void StyleTitle(Toolbar toolbar, NavigationPage source, Android.Content.Context context)
   {
      var title = toolbar.Title;
      if (string.IsNullOrEmpty(title)) return;
      for (var i = 0; i < toolbar.ChildCount; i++)
         if (toolbar.GetChildAt(i) is TextView tv && tv.Text == title)
            StyleText(tv, source, context);
   }

   // Toolbar items are menu items: text items are ActionMenuItemViews showing the text, icons are the
   // menu item's drawable.
   private static void StyleToolbarItems(Toolbar toolbar, Page page, Android.Content.Context context)
   {
      var menu = toolbar.Menu;
      if (menu is null || page.ToolbarItems.Count == 0) return;

      foreach (var item in page.ToolbarItems)
      {
         if (VariableFont.HasAnyProperty(item) && !string.IsNullOrEmpty(item.Text))
            foreach (var view in Find<TextView>(toolbar))
               if (view.GetType().Name == "ActionMenuItemView" && view.Text == item.Text)
                  StyleText(view, item, context);

         if (ChromeSources.VariableIcon(item.IconImageSource) is not { } icon) continue;
         for (var i = 0; i < menu.Size(); i++)
         {
            var menuItem = menu.GetItem(i);
            if (menuItem?.TitleFormatted?.ToString() != item.Text) continue;
            if (Drawable(item, icon, null) is { } drawable && !ReferenceEquals(menuItem.Icon, drawable))
               menuItem.SetIcon(drawable);
         }
      }
   }

   private static void StyleFlyoutIcon(Toolbar toolbar, Shell shell, Page? page)
   {
      if (ChromeSources.VariableIcon(shell.FlyoutIcon) is not { } icon) return;
      // A back button behavior with its own icon replaces the flyout icon (MAUI shows the IconOverride).
      if (page is not null && Shell.GetBackButtonBehavior(page)?.IconOverride is not null) return;
      if (toolbar.NavigationIcon is null) return; // no flyout button on this toolbar (e.g. back arrow pages keep theirs)
      if (toolbar.NavigationContentDescription is { } description && description.Contains("back", StringComparison.OrdinalIgnoreCase)) return;
      if (Drawable(shell, icon, null) is { } drawable && !ReferenceEquals(toolbar.NavigationIcon, drawable))
         toolbar.NavigationIcon = drawable;
   }

   // MAUI draws the Shell back button (and the flyout button) with its private FlyoutIconDrawerDrawable: the
   // BackButtonBehavior's IconOverride as a bitmap, or its TextOverride painted without a typeface.
   private const string MauiNavigationDrawable = "FlyoutIconDrawerDrawable";

   private sealed class BackTextCache
   {
      public string Signature = "";
      public VariableTextDrawable? Drawable;
      // What MAUI's own drawable used: the text size of the theme and the Shell's foreground colour.
      public float DefaultSize = 50f;
      public Android.Graphics.Color Tint = Android.Graphics.Color.White;
   }

   private static readonly ConditionalWeakTable<BackButtonBehavior, BackTextCache> _backTexts = new();

   /// <summary>Styles the Shell back button of <paramref name="page"/>; false when its behavior does not style it.</summary>
   /// <remarks>
   /// Only what MAUI shows for this behavior is replaced (its own drawable), or the drawable the plugin put there
   /// before, re-rendered when a property changed.
   /// </remarks>
   private static bool StyleBackButton(Toolbar toolbar, Page? page, Android.Content.Context context)
   {
      if (ChromeSources.BackButton(page) is not { } behavior) return false;
      var current = toolbar.NavigationIcon;
      if (current is null) return true;
      var isMaui = current.GetType().Name == MauiNavigationDrawable;

      if (ChromeSources.VariableIcon(behavior.IconOverride) is { } icon)
      {
         var ours = _icons.TryGetValue(behavior, out var previous) && ReferenceEquals(previous.Drawable, current);
         var mauiOverride = isMaui && ReferenceEquals(Property(current, "IconBitmapSource"), behavior.IconOverride);
         if ((ours || mauiOverride) && Drawable(behavior, icon, null) is { } drawable && !ReferenceEquals(current, drawable))
            toolbar.NavigationIcon = drawable;
         return true;
      }

      var text = behavior.TextOverride;
      if (!VariableFont.HasAnyProperty(behavior) || string.IsNullOrWhiteSpace(text)) return false;

      var cache = _backTexts.GetOrCreateValue(behavior);
      if (isMaui)
      {
         // With an icon (Shell.FlyoutIcon) MAUI draws the icon, not the text: the flyout icon styling applies.
         if (Property(current, "IconBitmap") is not null) return false;
         if (Property(current, "Text") as string != text) return true;
         if (Field(current, "_defaultSize") is float defaultSize) cache.DefaultSize = defaultSize;
         if (Property(current, "TintColor") is Microsoft.Maui.Graphics.Color tint) cache.Tint = CustomFontImageSourceHandler.ToAndroidColor(tint);
      }
      else if (!ReferenceEquals(current, cache.Drawable))
      {
         return false; // not MAUI's text: what is there (e.g. the flyout icon) is styled as without the behavior
      }

      if (AndroidFontBuilder<BackButtonBehavior>.Build(behavior, context) is not { } typeface) return true;
      var size = VariableFont.GetFontSize(behavior) is > 0 and var sp
         ? Android.Util.TypedValue.ApplyDimension(Android.Util.ComplexUnitType.Sp, (float)sp, context.Resources?.DisplayMetrics)
         : cache.DefaultSize;

      var signature = string.Join('|', text, typeface.GetHashCode(), size, cache.Tint.ToArgb());
      if (cache.Drawable is null || cache.Signature != signature)
      {
         cache.Drawable = new VariableTextDrawable(text, typeface, size, cache.Tint);
         cache.Signature = signature;
      }
      if (!ReferenceEquals(current, cache.Drawable)) toolbar.NavigationIcon = cache.Drawable;
      return true;
   }

   private static object? Property(object target, string name) =>
      target.GetType().GetProperty(name, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic)?.GetValue(target);

   private static object? Field(object target, string name) =>
      target.GetType().GetField(name, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)?.GetValue(target);

   /// <summary>The back button text drawn like MAUI draws it, with the variable typeface.</summary>
   internal sealed class VariableTextDrawable : Drawable
   {
      private readonly Android.Graphics.Paint _paint;
      public string Text { get; }

      public VariableTextDrawable(string text, Android.Graphics.Typeface typeface, float size, Android.Graphics.Color color)
      {
         Text = text;
         _paint = new Android.Graphics.Paint { AntiAlias = true, TextSize = size, Color = color };
         _paint.SetTypeface(typeface);
         _paint.SetStyle(Android.Graphics.Paint.Style.Fill);
      }

      public Android.Graphics.Typeface? Typeface => _paint.Typeface;

      public override int IntrinsicWidth => (int)Math.Ceiling(_paint.MeasureText(Text));
      public override int IntrinsicHeight => (int)Math.Ceiling(_paint.TextSize * 1.25f);

      public override void Draw(Android.Graphics.Canvas canvas)
      {
         var bounds = Bounds;
         var y = bounds.Top + (bounds.Height() + _paint.TextSize) / 2 - _paint.Descent() / 2;
         canvas.DrawText(Text, bounds.Left, y, _paint);
      }

      public override void SetAlpha(int alpha) => _paint.Alpha = alpha;
      public override void SetColorFilter(Android.Graphics.ColorFilter? colorFilter) => _paint.SetColorFilter(colorFilter);
#pragma warning disable CS0672, CS0618 // Drawable.Opacity is obsolete but abstract.
      public override int Opacity => (int)Android.Graphics.Format.Translucent;
#pragma warning restore CS0672, CS0618
   }

   private static void StyleTabLayout(Google.Android.Material.Tabs.TabLayout layout, TabbedPage tabs, Android.Content.Context context)
   {
      if (layout.TabCount != tabs.Children.Count) return;
      for (var i = 0; i < layout.TabCount; i++)
      {
         var tab = layout.GetTabAt(i);
         var page = tabs.Children[i];
         if (tab is null || tab.Text != page.Title) continue;

         if (ChromeSources.TabStyle(page) is { } style && tab.View is ViewGroup tabView)
            foreach (var text in Find<TextView>(tabView))
               if (text.Text == page.Title) StyleText(text, style, context);

         if (ChromeSources.VariableIcon(page.IconImageSource) is { } icon &&
             Drawable(page, icon, VariableFont.GetFontSizeTabBar(icon)) is { } drawable &&
             !ReferenceEquals(tab.Icon, drawable))
            tab.SetIcon(drawable);
      }
   }

   private static void StyleBottomTabs(Google.Android.Material.Navigation.NavigationBarView bar, TabbedPage tabs, Android.Content.Context context)
   {
      var menu = bar.Menu;
      for (var i = 0; i < menu.Size() && i < tabs.Children.Count; i++)
      {
         var menuItem = menu.GetItem(i);
         var page = tabs.Children[i];
         if (menuItem?.TitleFormatted?.ToString() != page.Title) continue;

         if (ChromeSources.TabStyle(page) is { } style)
            foreach (var text in Find<TextView>(bar))
               if (text.Text == page.Title) StyleText(text, style, context);

         if (ChromeSources.VariableIcon(page.IconImageSource) is { } icon &&
             Drawable(page, icon, VariableFont.GetFontSizeTabBar(icon)) is { } drawable &&
             !ReferenceEquals(menuItem.Icon, drawable))
            menuItem.SetIcon(drawable);
      }
   }

   /// <summary>The icon rendered with its axes, cached per owner until one of its properties changes.</summary>
   private static Drawable? Drawable(BindableObject owner, FontImageSource icon, double? sizeOverride)
   {
      var signature = string.Join('|',
         icon.Glyph, icon.FontFamily, icon.Size, icon.Color?.ToArgbHex(), sizeOverride,
         VariationAxisStringBuilder.Build(VariationAxes.Collect(icon)), VariableFont.GetFontFamily(icon));

      var cache = _icons.GetOrCreateValue(owner);
      if (cache.Signature != signature || cache.Drawable is null)
      {
         cache.Drawable = sizeOverride is > 0
            ? CustomFontImageSourceHandler.CreateTabBarDrawable(icon, sizeOverride)
            : CustomFontImageSourceHandler.CreateVariableDrawable(icon, useVariableFontSize: false);
         cache.Signature = signature;
      }
      return cache.Drawable;
   }

   private static IEnumerable<T> Find<T>(ViewGroup root) where T : class
   {
      for (var i = 0; i < root.ChildCount; i++)
      {
         var child = root.GetChildAt(i);
         if (child is T match) yield return match;
         if (child is ViewGroup group)
            foreach (var nested in Find<T>(group))
               yield return nested;
      }
   }
}
#endif
