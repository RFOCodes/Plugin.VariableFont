using Plugin.VariableFont.Converters;

namespace Plugin.VariableFont.Tests.Unit;

public sealed class FontWeightConverterTests
{
   private readonly FontWeightConverter _converter = new();

   [Theory]
   [InlineData("Bold", 700f)]
   [InlineData(" 500 ", 500f)]
   [InlineData("semi-bold", 600f)]
   [InlineData("semi_bold", 600f)]
   [InlineData("semi.bold", 600f)]
   public void ConvertFrom_ConvertsSupportedInputs(string value, float expected)
   {
      var result = _converter.ConvertFrom(value);
      Assert.Equal(expected, Assert.IsType<float>(result));
   }

   [Fact]
   public void ConvertFrom_ConvertsEnumValue()
   {
      var result = _converter.ConvertFrom(FontWeight.Black);
      Assert.Equal(900f, Assert.IsType<float>(result));
   }

   [Theory]
   [InlineData(0)]
   [InlineData(1001)]
   public void ConvertFrom_RejectsOutOfRangeValues(int value)
   {
      var exception = Assert.Throws<InvalidOperationException>(() => _converter.ConvertFrom(value));
      Assert.Contains("between 1", exception.Message);
   }

   [Fact]
   public void ConvertFrom_RejectsUnknownAlias()
   {
      Assert.Throws<InvalidOperationException>(() => _converter.ConvertFrom("UltraMegaBold"));
   }
}
