#if IOS || MACCATALYST || ANDROID || WINDOWS
using System.ComponentModel;
using System.Runtime.CompilerServices;
using Microsoft.Maui.Handlers;

namespace Plugin.VariableFont.Helpers;

/// <summary>
/// Re-applies variable fonts after a Label's text is rebuilt.
/// </summary>
/// <remarks>
/// When <c>Text</c> or <c>FormattedText</c> changes (including a Span's text), MAUI recreates the native
/// spannable / attributed string / inline runs, dropping the per-span fonts the plugin added. Actions
/// appended to the "Text"/"FormattedText" mapper keys are not reliable for this: MAUI Controls replaces
/// those mappings when the app is built. Listening to the Label itself and re-applying on the next
/// dispatcher turn (after the handler update) works regardless of mapper order.
/// </remarks>
internal static class LabelTextHook
{
   private static readonly ConditionalWeakTable<Label, object> _hooked = new();

   public static void Ensure(Label label)
   {
      if (_hooked.TryGetValue(label, out _)) return;
      _hooked.Add(label, new object());
      label.PropertyChanged += OnLabelPropertyChanged;
   }

   private static void OnLabelPropertyChanged(object? sender, PropertyChangedEventArgs e)
   {
      if (sender is not Label label) return;
      if (e.PropertyName is not (nameof(Label.Text) or nameof(Label.FormattedText))) return;
      if (!VariableFont.HasAnyProperty(label) && !VariableFont.HasAnySpanProperty(label)) return;

      label.Dispatcher.Dispatch(() =>
      {
         if (label.Handler is ILabelHandler handler)
            CustomLabelHandler.ApplyToView(handler, label);
      });
   }
}
#endif
