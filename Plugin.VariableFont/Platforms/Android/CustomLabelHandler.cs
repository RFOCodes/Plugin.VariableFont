#if ANDROID
using Android.Text;
using Android.Text.Style;
using Android.Widget;
using Microsoft.Maui.Handlers;
using Plugin.VariableFont.Helpers;

namespace Plugin.VariableFont;

[System.Runtime.Versioning.SupportedOSPlatform("android26.0")]
public static partial class CustomLabelHandler
{
   public static void Settings()
   {
      static void Mapped(ILabelHandler handler, ILabel view)
      {
         if (Android.OS.Build.VERSION.SdkInt < Android.OS.BuildVersionCodes.O) return;
         if (view is not Label label) return;
         if (!VariableFont.HasAnyProperty(label) && !VariableFont.HasAnySpanProperty(label)) return;
         ApplyToView(handler, label);
      }

      // "Font" re-applies after MAUI resets the typeface on a runtime font change. Text rebuilds are
      // handled by LabelTextHook (see there why the "Text"/"FormattedText" keys cannot be used).
      Microsoft.Maui.Handlers.LabelHandler.Mapper.AppendToMapping("VariableFontSettings", Mapped);
      Microsoft.Maui.Handlers.LabelHandler.Mapper.AppendToMapping("Font", Mapped);
   }

   public static void ApplyToView(ILabelHandler handler, Label label)
   {
      LabelTextHook.Ensure(label);
      if (label.FormattedText is not null)
         ApplyToSpan(handler, label);
      else
         ApplyToLabel(handler, label);
   }

   private static void ApplyToLabel(ILabelHandler handler, Label label)
   {
      var tv = handler.PlatformView;
      if (tv?.Context is null) return;

      var typeface = AndroidFontBuilder<Label>.Build(label, tv.Context);
      if (typeface is null) return;

      tv.Typeface = typeface;

      if (VariableFont.GetFontSize(label) is double size && size > 0)
         tv.SetTextSize(Android.Util.ComplexUnitType.Sp, (float)size);
   }

   private static void ApplyToSpan(ILabelHandler handler, Label label)
   {
      var tv = handler.PlatformView;
      if (tv?.Context is null) return;

      var spanList = label.FormattedText?.Spans;
      if (spanList is null) return;

      var formatted = tv.TextFormatted;
      if (formatted is null) return;

      var spannable = new SpannableStringBuilder(formatted);

      int offset = 0;
      foreach (var span in spanList)
      {
         var text = span.Text ?? "";
         int length = text.Length;

         if (length > 0 && VariableFont.HasAnyProperty(span))
         {
            var effectiveFontFamily = FontHelper.FontFamily(span) ?? FontHelper.FontFamily(label);
            if (!string.IsNullOrEmpty(effectiveFontFamily))
            {
               var assetName = FontAssetResolver.GetAssetName(effectiveFontFamily);
               if (assetName is not null && tv.Context.Assets is not null)
               {
                  var variation = BuildVariationStringHelper<Span>.Build(span, effectiveFontFamily);
                  var typeface = TypefaceCache.Get(tv.Context.Assets, assetName, variation);

                  if (typeface is not null)
                     spannable.SetSpan(
                        new VariableTypefaceSpan(typeface),
                        offset, offset + length,
                        SpanTypes.ExclusiveExclusive);
               }
            }

            var vfSize = VariableFont.GetFontSize(span);
            double spanSize = vfSize is double d && d > 0 ? d
               : span.FontSize > 0 ? span.FontSize
               : 0;
            if (spanSize > 0)
               spannable.SetSpan(
                  new Android.Text.Style.AbsoluteSizeSpan((int)spanSize, true),
                  offset, offset + length,
                  SpanTypes.ExclusiveExclusive);
         }

         offset += length;
      }

      tv.TextFormatted = spannable;
   }

   private sealed class VariableTypefaceSpan : MetricAffectingSpan
   {
      private readonly Android.Graphics.Typeface _typeface;

      public VariableTypefaceSpan(Android.Graphics.Typeface typeface)
      {
         _typeface = typeface;
      }

      public override void UpdateDrawState(TextPaint? tp)
      {
         if (tp is null) return;
         Apply(tp);
      }

      public override void UpdateMeasureState(TextPaint? tp)
      {
         if (tp is null) return;
         Apply(tp);
      }

      private void Apply(TextPaint paint)
      {
         paint.SetTypeface(_typeface);
         paint.Flags |= Android.Graphics.PaintFlags.SubpixelText;
      }
   }
}
#endif
