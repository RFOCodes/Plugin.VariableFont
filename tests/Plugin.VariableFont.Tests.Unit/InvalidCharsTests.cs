using Plugin.VariableFont.Helpers;

namespace Plugin.VariableFont.Tests.Unit;

public sealed class InvalidCharsTests
{
   [Theory]
   [InlineData("Semi-Bold", "SemiBold")]
   [InlineData("Semi_Bold", "SemiBold")]
   [InlineData("Semi.Bold", "SemiBold")]
   [InlineData("Semi, Bold", "SemiBold")]
   [InlineData("AlreadyClean", "AlreadyClean")]
   public void Remove_StripsFormattingNoise(string input, string expected)
   {
      Assert.Equal(expected, InvalidChars.Remove(input));
   }
}
