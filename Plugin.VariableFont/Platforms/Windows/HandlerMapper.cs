#if WINDOWS
using Microsoft.UI.Xaml;

namespace Plugin.VariableFont;

internal static class HandlerMapper
{
   internal static Action<THandler, TControl> Register<TVirtualView, THandler, TControl>(
      IPropertyMapper<TVirtualView, THandler> mapper,
      string mappingKey)
      where TVirtualView : class, IElement
      where THandler : class, IElementHandler
      where TControl : Element, TVirtualView
   {
      void Apply(THandler handler, TControl control)
      {
         if (!VariableFont.HasAnyProperty(control)) return;
         if (handler.PlatformView is FrameworkElement fe)
            WindowsFontApplier<TControl>.Apply(control, fe);
      }

      mapper.AppendToMapping(mappingKey, (handler, view) =>
      {
         if (view is not TControl control) return;
         Apply(handler, control);
      });

      return Apply;
   }
}
#endif
