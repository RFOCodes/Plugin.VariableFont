#if IOS || MACCATALYST
using Foundation;
using Plugin.VariableFont.Helpers;
using UIKit;

namespace Plugin.VariableFont;

public static class CustomUIFontBuilder<T> where T : BindableObject
{
   public static UIFont Build(T view, string fontName)
   {
      //System.Diagnostics.Debug.WriteLine($"[VariableFont DEBUG] Entrou no Build - Tipo: {view.GetType()}");
      //System.Diagnostics.Debug.WriteLine($"[VariableFont DEBUG] Fonte Inicial: '{fontName}'");
      
      var options = BuildVariationHelper<T>.BuildVariationSettings(view);
      //System.Diagnostics.Debug.WriteLine($"[VariableFont DEBUG] {view.GetType()} - '{options.Count}' properties applied.");
      //System.Diagnostics.Debug.WriteLine($"[VariableFont DEBUG] {string.Join(", ", options)}");

      var size = (double?)VariableFont.GetFontSize(view) ?? view switch
      {
         Label label => label.FontSize,
         Span span => span.FontSize,
         Button button => button.FontSize,
         Entry entry => entry.FontSize,
         Editor editor => editor.FontSize,
         RadioButton rb => rb.FontSize,
         FontImageSource fis => fis.Size,
         SearchBar sb => sb.FontSize,
         DatePicker dp => dp.FontSize,
         TimePicker tp => tp.FontSize,
         Picker picker => picker.FontSize,
         Shell shell => VariableFont.GetFontSize(shell) ?? 14.0,
         _ => 14.0
      };

      //System.Diagnostics.Debug.WriteLine($"[VariableFont DEBUG] '{size}': size.");

      fontName = FontHelper.FontFamily(view) ?? "-apple-system";
      
      /*
      if (string.IsNullOrEmpty(fontName))
         fontName = "-apple-system";
      */
      
      //System.Diagnostics.Debug.WriteLine($"[VariableFont DEBUG] Fonte Utilizada: '{fontName}'");

      var uiFont = CTFont.GetUIFont(fontName, (nfloat)size);
      if (uiFont is null)
         return UIFont.SystemFontOfSize((nfloat)size);

      if (options.Count == 0)
         return uiFont;

      var attrsDict = NSDictionary.FromObjectsAndKeys(
         new NSObject[] { new NSString(uiFont.Name), options },
         new NSObject[] { new NSString("NSFontNameAttribute"), BuildVariationHelper<T>.VariationKey }
      );

      var descriptor = new UIFontDescriptor(attrsDict);
      // A descriptor UIKit cannot resolve gives no font: keep the font without the variations.
      return UIFont.FromDescriptor(descriptor, (nfloat)size) ?? uiFont;
   }
}
#endif
