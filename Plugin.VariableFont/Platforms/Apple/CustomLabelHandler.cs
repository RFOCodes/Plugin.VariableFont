#if IOS || MACCATALYST
using System;
using System.Diagnostics;
using CoreText;
using CoreGraphics;
using Foundation;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Platform;
using Microsoft.Maui.Handlers;
using Plugin.VariableFont.Helpers;
using UIKit;

namespace Plugin.VariableFont;

public static partial class CustomLabelHandler
{

   public static void Settings()
   {
      static void Mapped(ILabelHandler handler, ILabel view)
      {
         if (view is not Label label)
            return;

         if (!VariableFont.HasAnyProperty(label) && !VariableFont.HasAnySpanProperty(label))
            return;

         // For FormattedText, validation is done per-span inside ApplyToSpan.
         if (label.FormattedText is null && !FontFamilyValidator.Validate(FontHelper.FontFamily(label)))
            return;

         ApplyToView(handler, label);
      }

      // "Font" re-applies after MAUI resets the UIFont on a runtime font change. Text rebuilds are
      // handled by LabelTextHook (see there why the "Text"/"FormattedText" keys cannot be used).
      Microsoft.Maui.Handlers.LabelHandler.Mapper.AppendToMapping("VariableFontSettings", Mapped);
      Microsoft.Maui.Handlers.LabelHandler.Mapper.AppendToMapping("Font", Mapped);
   }

   public static void ApplyToView(ILabelHandler handler, Label label)
   {
      LabelTextHook.Ensure(label);
      if (label.FormattedText is null)
         ApplyToLabel(handler, label);
      else
         ApplyToSpan(handler, label);
   }

   private static void ApplyToLabel(ILabelHandler handler, Label label)
   {
      handler.PlatformView.Font = CustomUIFontBuilder<Label>.Build(label, string.Empty);
   }
   
   private static void ApplyToSpan(ILabelHandler handler, Label label)
   {
      var spanList = label.FormattedText?.Spans;
      if (spanList is null) return;

      var existing = handler.PlatformView.AttributedText;
      var attributed = existing is not null
         ? new NSMutableAttributedString(existing)
         : new NSMutableAttributedString(label.FormattedText?.ToString() ?? "");

      int offset = 0;

      foreach (var span in spanList)
      {
         var spanText = span.Text ?? "";
         int length = spanText.Length;
         var range = new NSRange(offset, length);
         offset += length;

         if (length == 0) continue;

         var effectiveFontFamily = FontHelper.FontFamily(span) ?? FontHelper.FontFamily(label);

         var options = BuildVariationHelper<Span>.BuildVariationSettings(span, effectiveFontFamily);
         if (options.Count == 0) continue;

         nfloat size = VariableFont.GetFontSize(span) is double vfSize && vfSize > 0
            ? (nfloat)vfSize
            : span.FontSize > 0
               ? (nfloat)span.FontSize
               : (nfloat)label.FontSize;

         var resolvedFont = CTFont.GetUIFont(effectiveFontFamily ?? handler.PlatformView.Font?.Name ?? "-apple-system", size);
         var postScriptName = resolvedFont?.Name ?? handler.PlatformView.Font?.Name ?? "-apple-system";

         var uiDescriptor = UIFontDescriptor
            .FromName(postScriptName, size)
            .CreateWithAttributes(new NSDictionary(BuildVariationHelper<Label>.VariationKey, options));

         // AddAttribute throws on a null value: a descriptor UIKit cannot resolve keeps the span's font
         // without the variations.
         var font = UIFont.FromDescriptor(uiDescriptor, size)
            ?? resolvedFont
            ?? handler.PlatformView.Font
            ?? UIFont.SystemFontOfSize(size);

         attributed.AddAttribute(UIStringAttributeKey.Font, font, range);
      }

      handler.PlatformView.AttributedText = attributed;
   }
}
#endif