namespace Plugin.VariableFont.Handlers;

public static class HandlerService
{
   public static void Execute(MauiAppBuilder builder)
   {
      CustomLabelHandler.Settings();
      CustomFontImageSourceHandler.Settings();

#if IOS || MACCATALYST
      CustomEditorHandler.Settings();
      CustomEntryHandler.Settings();
      CustomRadioButtonHandler.Settings();
      CustomButtonHandler.Settings();
      CustomDatePickerHandler.Settings();
      CustomTimePickerHandler.Settings();
      CustomPickerHandler.Settings();
      CustomSearchBarHandler.Settings();
      CustomShellHandler.Settings(builder);
#endif

#if ANDROID
      CustomEditorHandler.Settings();
      CustomEntryHandler.Settings();
      CustomRadioButtonHandler.Settings();
      CustomButtonHandler.Settings();
      CustomDatePickerHandler.Settings();
      CustomTimePickerHandler.Settings();
      CustomPickerHandler.Settings();
      CustomSearchBarHandler.Settings();
      CustomShellHandler.Settings(builder);
#endif
   }
}