namespace Plugin.VariableFont;

public static class MauiAppBuilderExtensions
{
   extension(MauiAppBuilder builder)
   {
      public MauiAppBuilder UseVariableFont()
      {
         Handlers.HandlerService.Execute(builder);
         return builder;
      }
   }
}