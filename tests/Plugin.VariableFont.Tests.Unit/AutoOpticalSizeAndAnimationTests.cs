using Plugin.VariableFont.Helpers;

namespace Plugin.VariableFont.Tests.Unit;

public sealed class AutoOpticalSizeTests
{
   [Fact]
   public void Off_ByDefault()
   {
      var label = new Label { FontSize = 48 };
      Assert.Null(VariableFont.EffectiveOpticalSize(label));
   }

   [Fact]
   public void FollowsControlFontSize()
   {
      var label = new Label { FontSize = 48 };
      VariableFont.SetAutoOpticalSize(label, true);
      Assert.Equal(48f, VariableFont.EffectiveOpticalSize(label));
   }

   [Fact]
   public void PrefersVariableFontSize()
   {
      var label = new Label { FontSize = 48 };
      VariableFont.SetAutoOpticalSize(label, true);
      VariableFont.SetFontSize(label, 20);
      Assert.Equal(20f, VariableFont.EffectiveOpticalSize(label));
   }

   [Fact]
   public void ExplicitOpticalSizeWins()
   {
      var label = new Label { FontSize = 48 };
      VariableFont.SetAutoOpticalSize(label, true);
      VariableFont.SetOpticalSize(label, 9);
      Assert.Equal(9f, VariableFont.EffectiveOpticalSize(label));
   }

   [Fact]
   public void UsesFontImageSourceSize_AndClampsToTheAxisRange()
   {
      var icon = new FontImageSource { Size = 2000 };
      VariableFont.SetAutoOpticalSize(icon, true);
      Assert.Equal(1200f, VariableFont.EffectiveOpticalSize(icon));
   }

   [Fact]
   public void ReachesTheCollectedAxes()
   {
      var label = new Label { FontSize = 36 };
      VariableFont.SetAutoOpticalSize(label, true);
      var opsz = VariationAxes.Collect(label).Single(a => a.Key == "opsz").Value;
      Assert.Equal(36f, opsz);
   }
}

public sealed class VariableFontAnimationTests
{
   [Theory]
   [InlineData("Weight", 450.4, 450.4f)]   // object -> float
   [InlineData("OpticalSize", 12.6, 12.6f)] // float?
   public void Converter_ProducesFloats(string name, double input, float expected)
   {
      var property = Property(name);
      Assert.Equal(expected, (float)VariableFontAnimationExtensions.Converter(property)(input)!, 3);
   }

   [Fact]
   public void Converter_RoundsIntegerAxes()
   {
      var intProperty = typeof(VariableFont).GetFields()
         .Select(f => f.GetValue(null)).OfType<BindableProperty>()
         .First(p => Nullable.GetUnderlyingType(p.ReturnType) == typeof(int));
      Assert.Equal(13, VariableFontAnimationExtensions.Converter(intProperty)(12.6));
   }

   [Fact]
   public void Converter_MapsBooleanAxesAtHalfway()
   {
      var convert = VariableFontAnimationExtensions.Converter(VariableFont.FillProperty);
      Assert.Equal(false, convert(0.4));
      Assert.Equal(true, convert(0.5));
   }

   [Fact]
   public void Converter_RejectsNonAxisProperties()
   {
      Assert.Throws<ArgumentException>(() => VariableFontAnimationExtensions.Converter(Label.FontSizeProperty));
      Assert.Throws<ArgumentException>(() => VariableFontAnimationExtensions.Converter(VariableFont.FontFamilyProperty));
   }

   [Fact]
   public void AnimationName_IsPerTargetAndProperty()
   {
      var a = new Label();
      var b = new Label();
      Assert.NotEqual(
         VariableFontAnimationExtensions.AnimationName(a, VariableFont.WeightProperty),
         VariableFontAnimationExtensions.AnimationName(b, VariableFont.WeightProperty));
      Assert.NotEqual(
         VariableFontAnimationExtensions.AnimationName(a, VariableFont.WeightProperty),
         VariableFontAnimationExtensions.AnimationName(a, VariableFont.WidthProperty));
   }

   private static BindableProperty Property(string name) =>
      (BindableProperty)typeof(VariableFont).GetField(name + "Property")!.GetValue(null)!;
}
