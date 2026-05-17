#if ANDROID
using Android.Widget;

namespace Plugin.VariableFont;

[System.Runtime.Versioning.SupportedOSPlatform("android26.0")]
internal static class HandlerMapper
{
   internal static Action<THandler, TControl> Register<TVirtualView, THandler, TControl>(
      IPropertyMapper<TVirtualView, THandler> mapper,
      string mappingKey,
      Func<THandler, TextView?> getTextView)
      where TVirtualView : class, IElement
      where THandler : class, IElementHandler
      where TControl : Element, TVirtualView
   {
      void Apply(THandler handler, TControl control)
      {
         if (!VariableFont.HasAnyProperty(control)) return;

         var tv = getTextView(handler);
         if (tv?.Context is null) return;

         var typeface = AndroidFontBuilder<TControl>.Build(control, tv.Context);
         if (typeface is null) return;

         tv.Typeface = typeface;

         if (VariableFont.GetFontSize(control) is double size && size > 0)
            tv.SetTextSize(Android.Util.ComplexUnitType.Sp, (float)size);
      }

      mapper.AppendToMapping(mappingKey, (handler, view) =>
      {
         if (Android.OS.Build.VERSION.SdkInt < Android.OS.BuildVersionCodes.O) return;
         if (view is not TControl control) return;
         Apply(handler, control);
      });

      return Apply;
   }
}
#endif