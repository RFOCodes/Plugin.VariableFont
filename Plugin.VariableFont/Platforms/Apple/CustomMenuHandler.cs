#if IOS || MACCATALYST
using Microsoft.Maui.Handlers;
using Plugin.VariableFont.Helpers;
using UIKit;

namespace Plugin.VariableFont;

/// <summary>
/// Icons of menu items (<see cref="MenuFlyoutItem"/>) in context menus and in the macCatalyst menu bar.
/// </summary>
/// <remarks>
/// UIKit draws menu text itself, with no font API (UIAction / UICommand titles are plain strings), so only a
/// variable <see cref="FontImageSource"/> icon can be applied: the item's image is replaced with the glyph
/// rendered with its axes when MAUI creates the item.
/// </remarks>
public static class CustomMenuHandler
{
   private const double DefaultIconSize = 20;

   static CustomMenuHandler() { }

   public static void Settings()
   {
      foreach (var key in new[] { "VariableMenuSettings", nameof(IMenuFlyoutItem.Source) })
         MenuFlyoutItemHandler.Mapper.AppendToMapping(key, (handler, view) =>
         {
            if (view is MenuFlyoutItem item) Apply(item);
         });
   }

   public static void Apply(MenuBarItem item)
   {
      // UIMenu titles have no font API.
   }

   public static void Apply(MenuFlyoutItem item)
   {
      if (ChromeSources.VariableIcon(item.IconImageSource) is not { } icon) return;
      var size = icon.Size > 0 ? icon.Size : DefaultIconSize;
      if (CustomFontImageSourceHandler.CreateVariableImage(icon, size, useVariableFontSize: false) is not { } image) return;
      // Without a colour the glyph follows the menu's text colour (light / dark, highlighted, disabled).
      if (icon.Color is null) image = image.ImageWithRenderingMode(UIImageRenderingMode.AlwaysTemplate);

      switch (item.Handler?.PlatformView)
      {
         case UIAction action:
            action.Image = image;
            break;
         case UICommand command:
            command.Image = image;
            break;
      }
   }
}
#endif
