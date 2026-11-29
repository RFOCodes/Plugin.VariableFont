using Plugin.VariableFont.Converters;
using Plugin.VariableFont.Helpers;

namespace Plugin.VariableFont.Tests.Unit;

// Weight/Width are object-typed attached properties, so values set from C# or bindings can be any
// numeric type or a string alias. All platforms resolve them through VariationAxisStringBuilder.
public sealed class AxisValueResolutionTests
{
   [Fact]
   public void ResolveWeight_AcceptsDouble_FromAnimationCallbacks()
   {
      Assert.Equal(900f, VariationAxisStringBuilder.ResolveWeight(900.0));
   }

   [Fact]
   public void ResolveWeight_AcceptsOtherNumericTypes()
   {
      Assert.Equal(700f, VariationAxisStringBuilder.ResolveWeight(700L));
      Assert.Equal(650.5f, VariationAxisStringBuilder.ResolveWeight(650.5m));
      Assert.Equal(300f, VariationAxisStringBuilder.ResolveWeight((short)300));
   }

   [Theory]
   [InlineData("Bold", 700f)]
   [InlineData("semi-bold", 600f)]
   [InlineData("400.5", 400.5f)]
   public void ResolveWeight_AcceptsStringAliasesAndDecimals(string value, float expected)
   {
      Assert.Equal(expected, VariationAxisStringBuilder.ResolveWeight(value));
   }

   [Theory]
   [InlineData("not-a-weight")]
   [InlineData("5000")]
   [InlineData("NaN")]
   public void ResolveWeight_ReturnsNull_ForInvalidStrings(string value)
   {
      Assert.Null(VariationAxisStringBuilder.ResolveWeight(value));
   }

   [Fact]
   public void ResolveWeight_ReturnsNull_ForNonFiniteNumbers()
   {
      Assert.Null(VariationAxisStringBuilder.ResolveWeight(double.NaN));
      Assert.Null(VariationAxisStringBuilder.ResolveWeight(float.PositiveInfinity));
   }

   [Theory]
   [InlineData(87.5, 87.5f)]
   [InlineData(100, 100f)]
   public void ResolveWidth_AcceptsDouble(double value, float expected)
   {
      Assert.Equal(expected, VariationAxisStringBuilder.ResolveWidth(value));
   }

   [Theory]
   [InlineData("87.5", 87.5f)]
   [InlineData("Condensed", 75f)]
   public void ResolveWidth_AcceptsStringDecimalsAndAliases(string value, float expected)
   {
      Assert.Equal(expected, VariationAxisStringBuilder.ResolveWidth(value));
   }

   [Fact]
   public void ToNullableSingle_RejectsNaN()
   {
      Assert.Null(VariationAxisStringBuilder.ToNullableSingle(double.NaN));
      Assert.Null(VariationAxisStringBuilder.ToNullableSingle(float.NaN));
   }

   [Fact]
   public void Converters_RejectNaN()
   {
      Assert.Throws<InvalidOperationException>(() => new FontWeightConverter().ConvertFrom("NaN"));
      Assert.Throws<InvalidOperationException>(() => new FontWidthConverter().ConvertFrom("NaN"));
   }

   [Fact]
   public void Converters_AcceptDouble()
   {
      Assert.Equal(700f, Assert.IsType<float>(new FontWeightConverter().ConvertFrom(700.0)));
      Assert.Equal(87.5f, Assert.IsType<float>(new FontWidthConverter().ConvertFrom(87.5)));
   }
}
