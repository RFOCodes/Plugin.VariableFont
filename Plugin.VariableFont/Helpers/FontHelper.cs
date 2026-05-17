namespace Plugin.VariableFont.Helpers;

public static class FontHelper
{
   public static string? FontFamily<TControl>(TControl control) where TControl : BindableObject
   {
      var fontFamily = VariableFont.GetFontFamily(control) ?? control switch
      {
         Label label => label.FontFamily,
         Span span => span.FontFamily,
         Button button => button.FontFamily,
         Entry entry => entry.FontFamily,
         Editor editor => editor.FontFamily,
         RadioButton rb => rb.FontFamily,
         FontImageSource fis => fis.FontFamily,
         SearchBar sb => sb.FontFamily,
         DatePicker dp => dp.FontFamily,
         TimePicker tp => tp.FontFamily,
         Picker picker => picker.FontFamily,
         Shell shell => VariableFont.GetFontFamily(shell),
         _ => null
      };
      
      return fontFamily;
   }
}