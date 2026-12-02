#if IOS || MACCATALYST
using System.Runtime.CompilerServices;
using CoreGraphics;
using Microsoft.Maui.Handlers;
using Plugin.VariableFont.Helpers;
using UIKit;

namespace Plugin.VariableFont;

/// <summary>
/// <see cref="SwipeItem"/> text (the item's UIButton title) and <see cref="FontImageSource"/> icon on iOS
/// and macCatalyst.
/// </summary>
/// <remarks>
/// MAUI sets the icon again (resized to half the button) whenever the button's frame changes, so the variable
/// glyph is put back after each of those updates.
/// </remarks>
public static class CustomSwipeItemHandler
{
   private sealed class Hook
   {
      public WeakReference<SwipeItem>? Item;
      public string Signature = "";
      public UIImage? Icon;
   }

   private static readonly ConditionalWeakTable<UIButton, Hook> _hooks = new();

   static CustomSwipeItemHandler() { }

   public static void Settings()
   {
      foreach (var key in new[] { "VariableSwipeItemSettings", "Font" })
         SwipeItemMenuItemHandler.Mapper.AppendToMapping(key, (handler, view) =>
         {
            if (view is SwipeItem item) ApplyFont(handler, item);
         });

      SwipeItemMenuItemHandler.Mapper.AppendToMapping(nameof(ISwipeItemMenuItem.Source), (handler, view) =>
      {
         if (view is SwipeItem item) ApplyIcon(handler, item);
      });
   }

   public static void Apply(SwipeItem item)
   {
      if (item.Handler is not ISwipeItemMenuItemHandler handler) return;
      ApplyFont(handler, item);
      ApplyIcon(handler, item);
   }

   private static void ApplyFont(ISwipeItemMenuItemHandler handler, SwipeItem item)
   {
      if (!VariableFont.HasAnyProperty(item)) return;
      if (!FontFamilyValidator.Validate(FontHelper.FontFamily(item))) return;
      if (handler.PlatformView?.TitleLabel is not { } label) return;

      var size = VariableFont.GetFontSize(item) is > 0 ? (nfloat)VariableFont.GetFontSize(item)!.Value : label.Font.PointSize;
      var font = CustomUIFontBuilder<SwipeItem>.Build(item, string.Empty);
      label.Font = UIFont.FromDescriptor(font.FontDescriptor, size) ?? font;
   }

   private static void ApplyIcon(ISwipeItemMenuItemHandler handler, SwipeItem item)
   {
      if (handler.PlatformView is not UIButton button) return;
      if (!_hooks.TryGetValue(button, out var hook))
      {
         if (ChromeSources.VariableIcon(item.IconImageSource) is null) return;
         hook = new Hook();
         _hooks.Add(button, hook);
         if (button is SwipeItemButton swipeButton)
            swipeButton.FrameChanged += (_, _) => Schedule(button, hook);
      }
      hook.Item = new WeakReference<SwipeItem>(item);
      Schedule(button, hook);
   }

   // MAUI loads its icon asynchronously after the same updates: replace it on the next run-loop turn.
   private static void Schedule(UIButton button, Hook hook) =>
      Microsoft.Maui.ApplicationModel.MainThread.BeginInvokeOnMainThread(() => Replace(button, hook));

   private static void Replace(UIButton button, Hook hook)
   {
      if (hook.Item is null || !hook.Item.TryGetTarget(out var item)) return;
      if (ChromeSources.VariableIcon(item.IconImageSource) is not { } icon) return;

      var frame = button.Frame;
      if (frame.Width <= 0 || frame.Height <= 0) return;

      // MAUI fits its icon in half the button; the glyph is drawn at that size or its own, whichever is smaller.
      var maxSize = Math.Min(frame.Width, frame.Height) * 0.5;
      var size = Math.Min(icon.Size > 0 ? icon.Size : maxSize, maxSize);
      var signature = string.Join('|', icon.Glyph, icon.FontFamily, size, icon.Color?.ToArgbHex(),
         VariationAxisStringBuilder.Build(VariationAxes.Collect(icon)), VariableFont.GetFontFamily(icon));

      if (hook.Icon is null || hook.Signature != signature)
      {
         hook.Icon = CustomFontImageSourceHandler.CreateVariableImage(icon, size, useVariableFontSize: false)
            ?.ImageWithRenderingMode(UIImageRenderingMode.AlwaysTemplate);
         hook.Signature = signature;
      }

      if (hook.Icon is not null && !ReferenceEquals(button.ImageForState(UIControlState.Normal), hook.Icon))
         button.SetImage(hook.Icon, UIControlState.Normal);
   }
}
#endif
