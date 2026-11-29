namespace Plugin.VariableFont;

public static class MauiAppBuilderExtensions
{
   public static MauiAppBuilder UseVariableFont(this MauiAppBuilder builder) => builder.UseVariableFont(null);

   public static MauiAppBuilder UseVariableFont(this MauiAppBuilder builder, Action<VariableFontOptions>? configure)
   {
      var options = new VariableFontOptions();
      configure?.Invoke(options);

#if ANDROID
      if (OperatingSystem.IsAndroidVersionAtLeast(26))
         TypefaceCache.MaxVariationsPerFont = options.MaxVariationsPerFont;
#endif

      VariableFont.Enable();
      Handlers.HandlerService.Execute(builder);
      return builder;
   }
}
