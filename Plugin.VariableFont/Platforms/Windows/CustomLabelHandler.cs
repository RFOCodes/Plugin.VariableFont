#if WINDOWS
using Microsoft.Maui;
using Microsoft.Maui.Handlers;
using Microsoft.UI.Xaml.Controls;
using Run = Microsoft.UI.Xaml.Documents.Run;

namespace Plugin.VariableFont;

public static partial class CustomLabelHandler
{
   public static void Settings()
   {
      Microsoft.Maui.Handlers.LabelHandler.Mapper.AppendToMapping("Font", (handler, view) =>
      {
         if (view is not Label label) return;
         if (!VariableFont.HasAnyProperty(label) && !VariableFont.HasAnySpanProperty(label)) return;
         ApplyToView(handler, label);
      });
   }

   public static void ApplyToView(ILabelHandler handler, Label label)
   {
      Helpers.LabelTextHook.Ensure(label);
      if (handler.PlatformView is not TextBlock tb) return;
      var ctx = handler.MauiContext;

      if (label.FormattedText is not null)
         ApplyToSpan(label, tb, ctx);
      else if (VariableFont.HasAnyProperty(label))
         WindowsFontApplier<Label>.Apply(label, tb, ctx);
   }

   private static void ApplyToSpan(Label label, TextBlock tb, IMauiContext? context)
   {
      var spans = label.FormattedText?.Spans;
      if (spans is null) return;

      // MAUI renders each Span as a Run inside TextBlock.Inlines (LineBreak
      // inlines may be interleaved). Walk both sequences in order and apply the
      // span's variable font to its matching Run.
      int spanIndex = 0;
      foreach (var inline in tb.Inlines)
      {
         if (inline is not Run run) continue;
         if (spanIndex >= spans.Count) break;

         var span = spans[spanIndex++];
         if (VariableFont.HasAnyProperty(span))
            WindowsFontApplier<Span>.ApplyToTextElement(span, run, context);
      }
   }
}
#endif
