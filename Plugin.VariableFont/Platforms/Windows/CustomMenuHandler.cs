#if WINDOWS
using System.Runtime.CompilerServices;
using Microsoft.Maui.Handlers;
using Microsoft.UI.Xaml.Controls;
using Plugin.VariableFont.Helpers;
using MenuBarItem = Microsoft.Maui.Controls.MenuBarItem;
using MenuFlyoutItem = Microsoft.Maui.Controls.MenuFlyoutItem;
using MenuFlyoutSubItem = Microsoft.Maui.Controls.MenuFlyoutSubItem;
using WMenuFlyoutItemBase = Microsoft.UI.Xaml.Controls.MenuFlyoutItemBase;

namespace Plugin.VariableFont;

/// <summary>
/// Menu bar titles (<see cref="MenuBarItem"/>) and menu items (<see cref="MenuFlyoutItem"/>,
/// <see cref="MenuFlyoutSubItem"/>) of the window menu bar and of context menus on Windows.
/// </summary>
/// <remarks>
/// They are WinUI controls, so the text takes the font through the Control font properties (Weight, Width,
/// Italic and Slant, like every WinUI text). A variable <see cref="FontImageSource"/> icon is replaced with the
/// glyph rendered with every axis after MAUI sets its own.
/// </remarks>
public static class CustomMenuHandler
{
   private sealed class IconState
   {
      public string Signature = "";
      public ImageIcon? Icon;
   }

   private static readonly ConditionalWeakTable<WMenuFlyoutItemBase, IconState> _icons = new();

   static CustomMenuHandler() { }

   public static void Settings()
   {
      foreach (var key in new[] { "VariableMenuSettings", nameof(IMenuFlyoutItem.Text), nameof(IMenuFlyoutItem.Source) })
      {
         MenuFlyoutItemHandler.Mapper.AppendToMapping(key, (handler, view) =>
         {
            if (view is MenuFlyoutItem item) Apply(item);
         });
         MenuFlyoutSubItemHandler.Mapper.AppendToMapping(key, (handler, view) =>
         {
            if (view is MenuFlyoutItem item) Apply(item);
         });
      }

      foreach (var key in new[] { "VariableMenuSettings", nameof(IMenuBarItem.Text) })
         MenuBarItemHandler.Mapper.AppendToMapping(key, (handler, view) =>
         {
            if (view is MenuBarItem item) Apply(item);
         });
   }

   public static void Apply(MenuBarItem item)
   {
      if (!VariableFont.HasAnyProperty(item)) return;
      if (item.Handler?.PlatformView is Control control)
         WindowsFontApplier<MenuBarItem>.ApplyIfChanged(item, control, item.Handler.MauiContext);
   }

   public static void Apply(MenuFlyoutItem item)
   {
      if (item.Handler?.PlatformView is not WMenuFlyoutItemBase platform) return;
      var context = item.Handler.MauiContext;

      if (VariableFont.HasAnyProperty(item))
         WindowsFontApplier<MenuFlyoutItem>.ApplyIfChanged(item, platform, context);

      if (ChromeSources.VariableIcon(item.IconImageSource) is not { } icon) return;
      if (Icon(platform, icon, context) is not { } image) return;
      switch (platform)
      {
         case Microsoft.UI.Xaml.Controls.MenuFlyoutItem flyoutItem when !ReferenceEquals(flyoutItem.Icon, image):
            flyoutItem.Icon = image;
            break;
         case Microsoft.UI.Xaml.Controls.MenuFlyoutSubItem subItem when !ReferenceEquals(subItem.Icon, image):
            subItem.Icon = image;
            break;
      }
   }

   private static ImageIcon? Icon(WMenuFlyoutItemBase host, FontImageSource icon, IMauiContext? context)
   {
      var signature = string.Join('|', icon.Glyph, icon.FontFamily, icon.Size, icon.Color?.ToArgbHex(),
         VariationAxisStringBuilder.Build(VariationAxes.Collect(icon)), VariableFont.GetFontFamily(icon));
      var state = _icons.GetOrCreateValue(host);
      if (state.Icon is null || state.Signature != signature)
      {
         var color = icon.Color ?? (Microsoft.Maui.Controls.Application.Current?.RequestedTheme == AppTheme.Dark ? Colors.White : Colors.Black);
         if (WindowsGlyphRenderer.Render(icon, context, useVariableFontSize: false, color: color) is not { } rendered) return null;
         state.Icon = new ImageIcon { Source = rendered };
         state.Signature = signature;
      }
      return state.Icon;
   }
}
#endif
