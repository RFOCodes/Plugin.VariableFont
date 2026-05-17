#if WINDOWS
using Microsoft.Maui.Handlers;
using Microsoft.UI.Xaml;

namespace Plugin.VariableFont;

public static partial class CustomEntryHandler
{
   public static void Settings()
   {
      Microsoft.Maui.Handlers.EntryHandler.Mapper.AppendToMapping("Font", (handler, view) =>
      {
         if (view is not Entry entry) return;
         Apply(handler, entry);
      });
   }

   public static void Apply(IEntryHandler handler, Entry view)
   {
      if (!VariableFont.HasAnyProperty(view)) return;
      if (handler.PlatformView is FrameworkElement fe)
         WindowsFontApplier<Entry>.Apply(view, fe, handler.MauiContext);
   }
}
#endif
