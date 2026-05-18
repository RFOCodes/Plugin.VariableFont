namespace Plugin.VariableFont;

public static class MauiAppBuilderExtensions
{
   public static MauiAppBuilder UseVariableFont(this MauiAppBuilder builder)
   {
      VariableFont.Enable();
      Handlers.HandlerService.Execute(builder);
      return builder;
   }
}