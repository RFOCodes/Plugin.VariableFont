#if WINDOWS
using System.Runtime.CompilerServices;
using Microsoft.Graphics.Canvas.UI.Xaml;
using Microsoft.Maui.Handlers;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Image = Microsoft.Maui.Controls.Image;
using WImage = Microsoft.UI.Xaml.Controls.Image;

namespace Plugin.VariableFont;

/// <summary>
/// Applies variable font axes to <see cref="FontImageSource"/> glyphs shown by <see cref="Image"/>,
/// <see cref="ImageButton"/> and <see cref="Button"/> on Windows.
/// </summary>
/// <remarks>
/// MAUI loads the image asynchronously and assigns it to the native WinUI Image whenever the source
/// (or anything it depends on) changes. Instead of racing that load, the plugin watches the native
/// Image's Source and swaps every image MAUI assigns for one rendered by
/// <see cref="WindowsGlyphRenderer"/> with the variable font axes applied.
/// </remarks>
public static partial class CustomFontImageSourceHandler
{
   private sealed class Hook
   {
      public WeakReference<FontImageSource>? Source;
      public IMauiContext? Context;
      public double? SizeOverride;
      public bool UseVariableFontSize = true;
      public CanvasImageSource? Rendered;
   }

   private static readonly ConditionalWeakTable<WImage, Hook> _hooks = new();

   public static void Settings()
   {
      // The new key runs once every built-in mapping has run; the source keys follow later changes.
      foreach (var key in new[] { "VariableFontImageSettings", nameof(Microsoft.Maui.IImage.Source) })
      {
         Microsoft.Maui.Handlers.ImageButtonHandler.Mapper.AppendToMapping(key, (handler, view) =>
         {
            if (view is ImageButton button) ApplyImageButton(handler, button);
         });

         Microsoft.Maui.Handlers.ImageHandler.Mapper.AppendToMapping(key, (handler, view) =>
         {
            if (view is Microsoft.Maui.Controls.Image image) ApplyImage(handler, image);
         });
      }

      foreach (var key in new[] { "VariableFontImageSettings", nameof(Microsoft.Maui.Controls.Button.ImageSource) })
      {
         Microsoft.Maui.Handlers.ButtonHandler.Mapper.AppendToMapping(key, (handler, view) =>
         {
            if (view is Microsoft.Maui.Controls.Button button) ApplyButton(handler, button);
         });
      }
   }

   public static void ApplyImageButton(IImageButtonHandler handler, ImageButton button)
   {
      if (handler.PlatformView is not FrameworkElement root) return;
      Update(FindImage(root), button.Source as FontImageSource, handler.MauiContext);
   }

   public static void ApplyButton(IButtonHandler handler, Microsoft.Maui.Controls.Button button)
   {
      if (handler.PlatformView is not FrameworkElement root) return;
      Update(FindImage(root), button.ImageSource as FontImageSource, handler.MauiContext);
   }

   public static void ApplyImage(IImageHandler handler, Microsoft.Maui.Controls.Image image)
   {
      if (image.Source is FontImageSource source) VariableFont._imageElementCache.AddOrUpdate(source, image);
      Update(handler.PlatformView as WImage, image.Source as FontImageSource, handler.MauiContext);
   }

   /// <summary>
   /// Keeps <paramref name="target"/> showing <paramref name="source"/> with its variable font axes,
   /// or hands it back to MAUI when the source has no VariableFont property.
   /// </summary>
   internal static void Update(
      WImage? target,
      FontImageSource? source,
      IMauiContext? context,
      double? sizeOverride = null,
      bool useVariableFontSize = true)
   {
      if (target is null) return;

      if (source is null || !VariableFont.HasAnyProperty(source))
      {
         // Not (or no longer) a variable glyph: leave the image to MAUI.
         if (_hooks.TryGetValue(target, out var stale)) stale.Source = null;
         return;
      }

      if (!_hooks.TryGetValue(target, out var hook))
      {
         hook = new Hook();
         _hooks.Add(target, hook);
         target.RegisterPropertyChangedCallback(WImage.SourceProperty, OnNativeSourceChanged);
      }

      hook.Source = new WeakReference<FontImageSource>(source);
      hook.Context = context;
      hook.SizeOverride = sizeOverride;
      hook.UseVariableFontSize = useVariableFontSize;
      Render(target, hook);
   }

   private static void OnNativeSourceChanged(DependencyObject sender, DependencyProperty property)
   {
      if (sender is not WImage image || !_hooks.TryGetValue(image, out var hook)) return;
      // Our own assignment, or MAUI clearing the image before it loads the next one.
      if (image.Source is null || ReferenceEquals(image.Source, hook.Rendered)) return;
      Render(image, hook);
   }

   private static void Render(WImage target, Hook hook)
   {
      if (hook.Source is null || !hook.Source.TryGetTarget(out var source)) return;
      try
      {
         var rendered = WindowsGlyphRenderer.Render(source, hook.Context, hook.SizeOverride, hook.UseVariableFontSize);
         if (rendered is null) return;
         hook.Rendered = rendered;
         target.Source = rendered;
         target.Visibility = Microsoft.UI.Xaml.Visibility.Visible;
      }
      catch (Exception ex)
      {
         System.Diagnostics.Debug.WriteLine($"[VariableFont] Could not render the variable FontImageSource glyph: {ex.Message}");
      }
   }

   // Button and ImageButton host their image inside the button content.
   internal static WImage? FindImage(DependencyObject? root)
   {
      switch (root)
      {
         case null:
            return null;
         case WImage image:
            return image;
         case ContentControl { Content: DependencyObject content } when FindImage(content) is { } inContent:
            return inContent;
         case Panel panel:
            foreach (var child in panel.Children)
               if (FindImage(child) is { } inPanel) return inPanel;
            break;
         case Microsoft.UI.Xaml.Controls.Border { Child: { } child } when FindImage(child) is { } inBorder:
            return inBorder;
      }

      var count = VisualTreeHelper.GetChildrenCount(root);
      for (var i = 0; i < count; i++)
         if (FindImage(VisualTreeHelper.GetChild(root, i)) is { } inTree) return inTree;
      return null;
   }
}
#endif
