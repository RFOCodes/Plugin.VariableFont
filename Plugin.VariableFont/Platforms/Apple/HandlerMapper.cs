#if IOS || MACCATALYST
using System;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Internals;
using Microsoft.Maui.Handlers;
using UIKit;

namespace Plugin.VariableFont;

internal static class HandlerMapper
{
   
   internal static Action<THandler, TControl> Register<TVirtualView, THandler, TControl>(
      IPropertyMapper<TVirtualView, THandler> mapper,
      string mappingKey,
      Func<THandler, UIFont?> getFont,
      Action<THandler, UIFont> setFont)
      where TVirtualView : class, IElement
      where THandler : class, IElementHandler
      where TControl : Element, TVirtualView, IFontElement
   {
      void Apply(THandler handler, TControl control)
      {
         if (!VariableFont.HasAnyProperty(control))
            return;

         var fontFamily = Helpers.FontHelper.FontFamily(control);
         if (!Helpers.FontFamilyValidator.Validate(fontFamily))
            return;

         setFont(handler, CustomUIFontBuilder<TControl>.Build(control, string.Empty));
      }

      void Mapped(THandler handler, TVirtualView view)
      {
         if (view is not TControl control)
            return;

         Apply(handler, control);
      }

      // The custom key runs when the handler connects. "Font" runs whenever MAUI re-applies its own
      // UIFont (e.g. FontSize/FontAttributes/FontFamily changed at runtime), which would otherwise
      // replace the variable font until a vf: property changed again.
      mapper.AppendToMapping(mappingKey, Mapped);
      mapper.AppendToMapping("Font", Mapped);

      return Apply;
   }

   // macCatalyst: UIDatePicker/UITimePicker have no public .Font API.
   // Subview traversal breaks the internal fixed-width column layout and causes overlap.
   // Not supported — emit a one-time warning and skip.
   internal static Action<THandler, TControl> RegisterSubviewFont<TVirtualView, THandler, TControl>(
      IPropertyMapper<TVirtualView, THandler> mapper,
      string mappingKey)
      where TVirtualView : class, IElement
      where THandler : class, IElementHandler
      where TControl : Element, TVirtualView, IFontElement
   {
      bool warned = false;

      mapper.AppendToMapping(mappingKey, (handler, view) =>
      {
         if (view is not TControl control) return;
         if (!VariableFont.HasAnyProperty(control)) return;
         if (!warned)
         {
            warned = true;
            System.Diagnostics.Debug.WriteLine(
               $"[VariableFont] WARNING: Variable Fonts on {typeof(TControl).Name} are not supported on MacCatalyst.");
         }
      });

      return (_, _) => { };
   }
}
#endif