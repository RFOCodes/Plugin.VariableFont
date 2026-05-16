#if ANDROID
using Android.OS;
using Android.Text;
using Android.Text.Style;
using Microsoft.Maui.Handlers;
using Plugin.VariableFont.Helpers;

namespace Plugin.VariableFont;

[System.Runtime.Versioning.SupportedOSPlatform("android26.0")]
public static partial class CustomLabelHandler
{
   public static void Settings()
   {
      Microsoft.Maui.Handlers.LabelHandler.Mapper.AppendToMapping("VariableFontSettings", (handler, view) =>
      {
         if (Build.VERSION.SdkInt < BuildVersionCodes.O || view is not Label label)
            return; 

         ApplyToView(handler, label);
      });
   }

   public static void ApplyToView(ILabelHandler handler, Label label)
   {
      if (label.FormattedText is null)
         ApplyToLabel(handler, label);
      else
         ApplyToSpan(handler, label);
   }
   
   private static string BuildVariationSettings(Label source)
   {
      var weight = VariableFont.GetWeight(source);
      var width = VariableFont.GetWidth(source);
      var fill = VariableFont.GetFill(source);
      var size = VariableFont.GetOpticalSize(source);
      var grade = VariableFont.GetGrade(source);

      size ??= (int)source.FontSize;
      
      return FontVariationSettingsBuilder.CreateFontVariationSettings(weight, width, fill, size, grade);
   }
   
   private static string BuildVariationSettings(Span source)
   {
      var weight = VariableFont.GetWeight(source);
      var width = VariableFont.GetWidth(source);
      var fill = VariableFont.GetFill(source);
      var size = VariableFont.GetOpticalSize(source);
      var grade = VariableFont.GetGrade(source);

      size ??= (int)source.FontSize;
      
      return FontVariationSettingsBuilder.CreateFontVariationSettings(weight, width, fill, size, grade);
   }
   
   private static void ApplyToLabel(ILabelHandler handler, Label label)
   {
      var options = BuildVariationSettings(label);
      if (!string.IsNullOrEmpty(options))
         handler.PlatformView.SetFontVariationSettings(options);
   }
   
   private static void ApplyToSpan(ILabelHandler handler, Label label)
   {
      var existing = handler.PlatformView.TextFormatted;
      var spannable = existing is SpannableString ss
         ? ss
         : new SpannableString(existing ?? new Java.Lang.String(""));

      var spanList = label.FormattedText.Spans;
      int offset = 0;

      foreach (var span in spanList)
      {
         var spanText = span.Text ?? "";
         int start = offset;
         int end = offset + spanText.Length;
         offset = end;

         var options = BuildVariationSettings(span);

         if (!string.IsNullOrEmpty(options) && start < end)
         {
            var typefaceSpan = new FontVariationSpan(options);
            spannable.SetSpan(typefaceSpan, start, end, SpanTypes.ExclusiveExclusive);
         }
      }

      handler.PlatformView.TextFormatted = spannable;
   }
}

// Wrapper para aplicar FontVariationSettings por trecho de texto
[System.Runtime.Versioning.SupportedOSPlatform("android26.0")]
class FontVariationSpan : MetricAffectingSpan
{
   readonly string _settings;

   public FontVariationSpan(string settings) => _settings = settings;

   public override void UpdateDrawState(TextPaint? tp)
      => Apply(tp);

   public override void UpdateMeasureState(TextPaint tp)
      => Apply(tp);

   void Apply(TextPaint? paint)
   {
      if (paint is null) return;
      paint.SetFontVariationSettings(_settings);
   }
}
#endif