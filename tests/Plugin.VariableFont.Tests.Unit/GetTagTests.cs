using Plugin.VariableFont.Helpers;

namespace Plugin.VariableFont.Tests.Unit;

public sealed class GetTagTests
{
   [Theory]
   [InlineData("wght")]
   [InlineData("wdth")]
   [InlineData("opsz")]
   [InlineData("FILL")]
   public void Get_And_TagToName_RoundTrip(string tag)
   {
      var encoded = GetTag.Get(tag);
      var decoded = GetTag.TagToName(encoded);
      Assert.Equal(tag, decoded);
   }
}
