using Plugin.VariableFont.Converters;

namespace Plugin.VariableFont.Tests.Unit;

public sealed class FontWidthConverterTests
{
   private readonly FontWidthConverter _converter = new();

   [Theory]
   [InlineData("Condensed", 75f)]
   [InlineData("112.5", 112.5f)]
   [InlineData("semi-expanded", 112.5f)]
   [InlineData("semi_expanded", 112.5f)]
   public void ConvertFrom_ConvertsSupportedInputs(string value, float expected)
   {
      var result = _converter.ConvertFrom(value);
      Assert.Equal(expected, Assert.IsType<float>(result));
   }

   [Fact]
   public void ConvertFrom_ConvertsEnumValue()
   {
      var result = _converter.ConvertFrom(FontWidth.UltraExpanded);
      Assert.Equal(200f, Assert.IsType<float>(result));
   }

   [Theory]
   [InlineData(24)]
   [InlineData(201)]
   public void ConvertFrom_RejectsOutOfRangeValues(int value)
   {
      var exception = Assert.Throws<InvalidOperationException>(() => _converter.ConvertFrom(value));
      Assert.Contains("between 25", exception.Message);
   }
}
