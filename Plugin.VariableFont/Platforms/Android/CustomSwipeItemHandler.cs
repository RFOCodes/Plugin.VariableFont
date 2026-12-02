#if ANDROID
using System.Runtime.CompilerServices;
using Android.Graphics.Drawables;
using Android.Widget;
using Microsoft.Maui.Handlers;
using Plugin.VariableFont.Helpers;

namespace Plugin.VariableFont;

/// <summary>
/// <see cref="SwipeItem"/> text (the item's Android button) and <see cref="FontImageSource"/> icon on Android.
/// </summary>
/// <remarks>
/// MAUI draws the icon as the button's top compound drawable, loaded asynchronously and set again whenever
/// the item is measured, so the variable glyph is put back after each layout of the button.
/// </remarks>
[System.Runtime.Versioning.SupportedOSPlatform("android26.0")]
public static class CustomSwipeItemHandler
{
   private sealed class Hook
   {
      public WeakReference<SwipeItem>? Item;
      public string Signature = "";
      public Drawable? Icon;
   }

   private static readonly ConditionalWeakTable<TextView, Hook> _hooks = new();

   private static readonly Action<ISwipeItemMenuItemHandler, SwipeItem> _applyFont =
      HandlerMapper.Register<ISwipeItemMenuItem, ISwipeItemMenuItemHandler, SwipeItem>(
         SwipeItemMenuItemHandler.Mapper,
         "VariableSwipeItemSettings",
         h => h.PlatformView as TextView);

   // Explicit static constructor: keeps the field initializer (the mapper registration) from being deferred.
   static CustomSwipeItemHandler() { }

   public static void Settings()
   {
      SwipeItemMenuItemHandler.Mapper.AppendToMapping(nameof(ISwipeItemMenuItem.Source), (handler, view) =>
      {
         if (view is SwipeItem item) ApplyIcon(handler, item);
      });
   }

   public static void Apply(SwipeItem item)
   {
      if (item.Handler is not ISwipeItemMenuItemHandler handler) return;
      _applyFont(handler, item);
      ApplyIcon(handler, item);
   }

   private static void ApplyIcon(ISwipeItemMenuItemHandler handler, SwipeItem item)
   {
      if (handler.PlatformView is not TextView button) return;
      if (!_hooks.TryGetValue(button, out var hook))
      {
         if (ChromeSources.VariableIcon(item.IconImageSource) is null) return;
         hook = new Hook();
         _hooks.Add(button, hook);
         button.LayoutChange += (_, _) => Replace(button, hook);
      }
      hook.Item = new WeakReference<SwipeItem>(item);
      button.Post(() => Replace(button, hook));
   }

   private static void Replace(TextView button, Hook hook)
   {
      if (hook.Item is null || !hook.Item.TryGetTarget(out var item)) return;
      if (ChromeSources.VariableIcon(item.IconImageSource) is not { } icon) return;

      var drawables = button.GetCompoundDrawables();
      var current = drawables.Length > 1 ? drawables[1] : null;
      if (current is null || ReferenceEquals(current, hook.Icon)) return;

      var signature = string.Join('|', icon.Glyph, icon.FontFamily, icon.Size, icon.Color?.ToArgbHex(),
         VariationAxisStringBuilder.Build(VariationAxes.Collect(icon)), VariableFont.GetFontFamily(icon));
      if (hook.Icon is null || hook.Signature != signature)
      {
         hook.Icon = CustomFontImageSourceHandler.CreateVariableDrawable(icon, useVariableFontSize: false);
         hook.Signature = signature;
      }
      if (hook.Icon is null) return;

      // Same box and tint MAUI gave its own icon.
      var bounds = current.Bounds;
      hook.Icon.SetBounds(bounds.Left, bounds.Top, bounds.Right, bounds.Bottom);
      hook.Icon.SetColorFilter(current.ColorFilter);
      button.SetCompoundDrawables(drawables[0], hook.Icon, drawables[2], drawables[3]);
   }
}
#endif
