using Plugin.VariableFont.Helpers;

namespace Plugin.VariableFont.Tests.Unit;

public sealed class VariationAxisStringBuilderTests
{
   [Fact]
   public void Build_SerializesSupportedValues_WithInvariantFormatting()
   {
      var result = VariationAxisStringBuilder.Build(
      [
         new("wght", 500f),
         new("FILL", true),
         new("wdth", 112.5d),
         new("skip", null),
         new("opsz", 14)
      ]);

      Assert.Equal("'wght' 500, 'FILL' 1, 'wdth' 112.5, 'opsz' 14", result);
   }

   [Fact]
   public void Build_SkipsBlankTags_AndUnsupportedValues()
   {
      var result = VariationAxisStringBuilder.Build(
      [
         new("", 500f),
         new("   ", 300f),
         new("wght", "500"),
         new("FILL", false)
      ]);

      Assert.Equal("'FILL' 0", result);
   }

   [Fact]
   public void ResolveWeight_ConvertsKnownTypes()
   {
      Assert.Equal(700f, VariationAxisStringBuilder.ResolveWeight(FontWeight.Bold));
      Assert.Equal(500f, VariationAxisStringBuilder.ResolveWeight("500"));
      // Aliases set from C# resolve the same way as in XAML (FontWeightConverter).
      Assert.Equal(700f, VariationAxisStringBuilder.ResolveWeight("bold"));
      Assert.Null(VariationAxisStringBuilder.ResolveWeight("not-a-weight"));
   }

   [Fact]
   public void ResolveWidth_ConvertsKnownTypes()
   {
      Assert.Equal(75f, VariationAxisStringBuilder.ResolveWidth(FontWidth.Condensed));
      Assert.Equal(125f, VariationAxisStringBuilder.ResolveWidth(125));
      Assert.Null(VariationAxisStringBuilder.ResolveWidth("wide"));
   }

   [Fact]
   public void ToNullableSingle_ConvertsNumericInputs()
   {
      Assert.Equal(12f, VariationAxisStringBuilder.ToNullableSingle(12));
      Assert.Equal(12.5f, VariationAxisStringBuilder.ToNullableSingle(12.5d));
      Assert.Null(VariationAxisStringBuilder.ToNullableSingle("12"));
   }
}
