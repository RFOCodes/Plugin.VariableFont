namespace Plugin.VariableFont;

public static class MauiAppBuilderExtensions
{
   extension(MauiAppBuilder builder)
   {
      public MauiAppBuilder UseVariableFont()
      {
         VariableFont.Enable();
         Handlers.HandlerService.Execute(builder);
         return builder;
      }
   }
}