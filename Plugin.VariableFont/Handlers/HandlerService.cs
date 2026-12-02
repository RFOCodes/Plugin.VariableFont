namespace Plugin.VariableFont.Handlers;

public static class HandlerService
{
   public static void Execute(MauiAppBuilder builder)
   {
#if IOS || MACCATALYST || ANDROID || WINDOWS
      CustomLabelHandler.Settings();
      CustomFontImageSourceHandler.Settings();
      CustomEditorHandler.Settings();
      CustomEntryHandler.Settings();
      CustomRadioButtonHandler.Settings();
      CustomButtonHandler.Settings();
      CustomDatePickerHandler.Settings();
      CustomTimePickerHandler.Settings();
      CustomPickerHandler.Settings();
      CustomSearchBarHandler.Settings();
      CustomShellHandler.Settings(builder);
      CustomSwipeItemHandler.Settings();
#endif
#if IOS || MACCATALYST || WINDOWS
      CustomMenuHandler.Settings();
#endif
   }
}
