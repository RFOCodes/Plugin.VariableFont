using Plugin.VariableFont.Helpers;

namespace Plugin.VariableFont.Tests.Integration;

public sealed class VariableFontAttachedPropertyTests
{
   static VariableFontAttachedPropertyTests()
   {
      VariableFont.Enable();
   }

   [Fact]
   public void FontHelper_PrefersAttachedFontFamilyOverControlFontFamily()
   {
      var label = new Label
      {
         FontFamily = "ControlFamily"
      };

      VariableFont.SetFontFamily(label, "AttachedFamily");

      Assert.Equal("AttachedFamily", FontHelper.FontFamily(label));
   }

   [Fact]
   public void FontHelper_FallsBackToSpanFontFamily()
   {
      var span = new Span
      {
         FontFamily = "SpanFamily"
      };

      Assert.Equal("SpanFamily", FontHelper.FontFamily(span));
   }

   [Fact]
   public void FontHelper_FallsBackToFontImageSourceFontFamily()
   {
      var source = new FontImageSource
      {
         FontFamily = "IconFamily"
      };

      Assert.Equal("IconFamily", FontHelper.FontFamily(source));
   }

   [Fact]
   public void SettingVariableFontProperty_MarksBindableObject()
   {
      var label = new Label();

      VariableFont.SetWeight(label, 600f);

      Assert.True(VariableFont.HasAnyProperty(label));
   }

   [Fact]
   public void SettingFontImageSourceProperty_MarksBindableObject()
   {
      var source = new FontImageSource();

      VariableFont.SetWeight(source, 600f);

      Assert.True(VariableFont.HasAnyProperty(source));
   }

   [Fact]
   public void SettingSpanProperty_MarksParentLabelForSpanChecks()
   {
      var span = new Span { Text = "Span" };
      var label = new Label
      {
         FormattedText = new FormattedString
         {
            Spans = { span }
         }
      };

      VariableFont.SetWeight(span, 700f);

      Assert.True(VariableFont.HasAnySpanProperty(label));
   }

   [Fact]
   public void HasAnySpanProperty_ReturnsFalse_WhenNoSpanWasMarked()
   {
      var label = new Label
      {
         FormattedText = new FormattedString
         {
            Spans = { new Span { Text = "Plain" } }
         }
      };

      Assert.False(VariableFont.HasAnySpanProperty(label));
   }

   [Theory]
   [InlineData(5f)]
   [InlineData(1200f)]
   public void OpticalSize_AcceptsBoundaryValues(float value)
   {
      var label = new Label();
      VariableFont.SetOpticalSize(label, value);
      Assert.Equal(value, VariableFont.GetOpticalSize(label));
   }

   [Theory]
   [InlineData(4f)]
   [InlineData(1201f)]
   [InlineData(float.NaN)]
   public void OpticalSize_RejectsOutOfRangeValues(float value)
   {
      var label = new Label();
      Assert.Throws<ArgumentOutOfRangeException>(() => VariableFont.SetOpticalSize(label, value));
   }

   [Fact]
   public void Weight_RoundTripsRawValue()
   {
      var label = new Label();

      VariableFont.SetWeight(label, "500");

      Assert.Equal("500", VariableFont.GetWeight(label));
   }
}
