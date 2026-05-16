using System.Buffers;

namespace Plugin.VariableFont.Helpers;

public static class InvalidChars
{
   private static readonly SearchValues<char> _invalidChars = SearchValues.Create(['-', '_', '.', ',', ' ']);
   
   public static string Remove(string input)
   {
      if (!input.AsSpan().ContainsAny(_invalidChars))
         return input;

      Span<char> buffer = stackalloc char[input.Length];
      int pos = 0;

      foreach (var c in input)
      {
         if (!_invalidChars.Contains(c))
            buffer[pos++] = c;
      }

      return new string(buffer[..pos]);
   }
}