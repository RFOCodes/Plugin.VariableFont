using Plugin.VariableFont.Helpers;

namespace Plugin.VariableFont.Tests.Unit;

// Quantization bounds how many distinct Typefaces an animation can create on Android.
public sealed class AxisInfoTests
{
   [Theory]
   [InlineData("wght", 400.4f, 400f)]
   [InlineData("wght", 400.6f, 401f)]
   [InlineData("wdth", 87.46f, 87.5f)]
   [InlineData("opsz", 14.04f, 14f)]
   [InlineData("CASL", 0.333f, 0.33f)]
   [InlineData("MONO", 0.999f, 1f)]
   public void Quantize_SnapsToTheAxisStep(string tag, float value, float expected)
   {
      Assert.Equal(expected, AxisInfo.Quantize(tag, value));
   }

   [Fact]
   public void Quantize_RemovesFloatNoise()
   {
      // 3 × 0.1f is 0.30000001f; the variation string must read "0.3".
      var q = AxisInfo.Quantize("CRSV", 0.3f);
      Assert.Equal("0.3", q.ToString("G", System.Globalization.CultureInfo.InvariantCulture));
   }

   [Fact]
   public void Quantize_UsesStepOfOne_ForUnknownTags()
   {
      Assert.Equal(12f, AxisInfo.Quantize("ZZZZ", 12.3f));
   }

   [Fact]
   public void Get_ReturnsDeclaredRange()
   {
      var wght = AxisInfo.Get("wght");
      Assert.Equal(1f, wght.Min);
      Assert.Equal(1000f, wght.Max);
      Assert.Equal(999f, wght.Range);
   }
}
