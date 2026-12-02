#if WINDOWS
using System.Runtime.CompilerServices;
using Microsoft.Maui.Handlers;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Plugin.VariableFont.Helpers;
using SwipeItem = Microsoft.Maui.Controls.SwipeItem;
using SwipeView = Microsoft.Maui.Controls.SwipeView;
using WSwipeItem = Microsoft.UI.Xaml.Controls.SwipeItem;

namespace Plugin.VariableFont;

/// <summary>
/// <see cref="SwipeItem"/> text and <see cref="FontImageSource"/> icon on Windows.
/// </summary>
/// <remarks>
/// A WinUI SwipeItem has no font: the SwipeControl builds a button for each item when it opens. After each
/// layout of the SwipeControl, the label of every item button gets the item's font (only the values that
/// differ are written, so the pass does not loop). The icon is the item's IconSource, replaced with the
/// glyph rendered with its axes whenever MAUI sets its own.
/// </remarks>
public static class CustomSwipeItemHandler
{
   private sealed class IconHook
   {
      public WeakReference<SwipeItem>? Item;
      public IMauiContext? Context;
      public string Signature = "";
      public ImageIconSource? Icon;
   }

   private static readonly ConditionalWeakTable<WSwipeItem, IconHook> _icons = new();
   private static readonly ConditionalWeakTable<FrameworkElement, WeakReference<SwipeView>> _hookedControls = new();

   static CustomSwipeItemHandler() { }

   public static void Settings()
   {
      foreach (var key in new[] { "VariableSwipeItemSettings", nameof(ISwipeItemMenuItem.Source), nameof(ISwipeItemMenuItem.Text) })
         SwipeItemMenuItemHandler.Mapper.AppendToMapping(key, (handler, view) =>
         {
            if (view is SwipeItem item) Apply(item);
         });
   }

   public static void Apply(SwipeItem item)
   {
      if (item.Handler is not ISwipeItemMenuItemHandler handler) return;
      ApplyIcon(handler, item);
      if (VariableFont.HasAnyProperty(item) && SwipeViewOf(item) is { Handler.PlatformView: FrameworkElement control } swipe)
         HookControl(control, swipe);
   }

   private static SwipeView? SwipeViewOf(SwipeItem item)
   {
      for (Element? e = item.Parent; e is not null; e = e.Parent)
         if (e is SwipeView swipe) return swipe;
      return null;
   }

   private static void HookControl(FrameworkElement control, SwipeView swipe)
   {
      if (!_hookedControls.TryGetValue(control, out _))
      {
         var reference = new WeakReference<SwipeView>(swipe);
         _hookedControls.Add(control, reference);
         control.LayoutUpdated += (_, _) =>
         {
            if (reference.TryGetTarget(out var target)) StyleButtons(control, target);
         };
      }
      StyleButtons(control, swipe);
   }

   // Item buttons are found by their label: the TextBlock that shows a SwipeItem's text.
   private static void StyleButtons(FrameworkElement control, SwipeView swipe)
   {
      var items = swipe.LeftItems.Concat(swipe.RightItems).Concat(swipe.TopItems).Concat(swipe.BottomItems)
         .OfType<SwipeItem>().Where(i => VariableFont.HasAnyProperty(i) && !string.IsNullOrEmpty(i.Text)).ToList();
      if (items.Count == 0) return;

      // The SwipeView's own content is skipped: a label there may show the same text as an item.
      var content = swipe.Content?.Handler?.PlatformView as DependencyObject;
      foreach (var text in Descendants<TextBlock>(control, content))
         if (items.FirstOrDefault(i => i.Text == text.Text) is { } item)
            WindowsFontApplier<SwipeItem>.ApplyIfChanged(item, text, item.Handler?.MauiContext);
   }

   private static void ApplyIcon(ISwipeItemMenuItemHandler handler, SwipeItem item)
   {
      if (handler.PlatformView is not WSwipeItem platform) return;
      if (!_icons.TryGetValue(platform, out var hook))
      {
         if (ChromeSources.VariableIcon(item.IconImageSource) is null) return;
         hook = new IconHook();
         _icons.Add(platform, hook);
         platform.RegisterPropertyChangedCallback(WSwipeItem.IconSourceProperty, (sender, _) =>
         {
            if (sender is WSwipeItem changed && _icons.TryGetValue(changed, out var h)) Replace(changed, h);
         });
      }
      hook.Item = new WeakReference<SwipeItem>(item);
      hook.Context = handler.MauiContext;
      Replace(platform, hook);
   }

   private static void Replace(WSwipeItem platform, IconHook hook)
   {
      if (hook.Item is null || !hook.Item.TryGetTarget(out var item)) return;
      if (ChromeSources.VariableIcon(item.IconImageSource) is not { } icon) return;
      if (platform.IconSource is not null && ReferenceEquals(platform.IconSource, hook.Icon)) return;

      var signature = string.Join('|', icon.Glyph, icon.FontFamily, icon.Size, icon.Color?.ToArgbHex(),
         VariationAxisStringBuilder.Build(VariationAxes.Collect(icon)), VariableFont.GetFontFamily(icon));
      if (hook.Icon is null || hook.Signature != signature)
      {
         var color = icon.Color ?? (Microsoft.Maui.Controls.Application.Current?.RequestedTheme == AppTheme.Dark ? Colors.White : Colors.Black);
         if (WindowsGlyphRenderer.Render(icon, hook.Context, useVariableFontSize: false, color: color) is not { } rendered) return;
         hook.Icon = new ImageIconSource { ImageSource = rendered };
         hook.Signature = signature;
      }
      platform.IconSource = hook.Icon;
   }

   private static IEnumerable<T> Descendants<T>(DependencyObject root, DependencyObject? skip) where T : DependencyObject
   {
      var count = VisualTreeHelper.GetChildrenCount(root);
      for (var i = 0; i < count; i++)
      {
         var child = VisualTreeHelper.GetChild(root, i);
         if (ReferenceEquals(child, skip)) continue;
         if (child is T match) yield return match;
         foreach (var nested in Descendants<T>(child, skip)) yield return nested;
      }
   }
}
#endif
