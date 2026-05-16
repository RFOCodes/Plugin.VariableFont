namespace Plugin.VariableFont.Helpers;

public static class GetTag
{
   public static int Get(string tag) => (tag[0] << 24) | (tag[1] << 16) | (tag[2] << 8) | tag[3];
   
   public static string TagToName(int tag)
   {
      var bytes = new[]
      {
         (char)((tag >> 24) & 0xFF),
         (char)((tag >> 16) & 0xFF),
         (char)((tag >> 8) & 0xFF),
         (char)(tag & 0xFF)
      };
      return new string(bytes).Trim();
   }
}