using Plugin.VariableFont.Helpers;

namespace Plugin.VariableFont.Tests.Unit;

public sealed class VariationAxesTests
{
   [Fact]
   public void Collect_ReturnsOnlyNullValues_WhenNothingIsSet()
   {
      var axes = VariationAxes.Collect(new FontImageSource());

      Assert.All(axes, axis => Assert.Null(axis.Value));
      Assert.All(axes, axis => Assert.Equal(4, axis.Key.Length));
      Assert.Equal(axes.Length, axes.Select(a => a.Key).Distinct().Count());
   }

   [Fact]
   public void Collect_ReportsTheAxesSetOnTheControl()
   {
      var icon = new FontImageSource();
      VariableFont.SetWeight(icon, 650);
      VariableFont.SetFill(icon, true);
      VariableFont.SetGrade(icon, -25);

      var set = VariationAxes.Collect(icon).Where(a => a.Value is not null).ToDictionary(a => a.Key, a => a.Value);

      Assert.Equal(3, set.Count);
      Assert.Equal(650f, set["wght"]);
      Assert.Equal(true, set["FILL"]);
      Assert.Equal(-25f, VariationAxisStringBuilder.ToNullableSingle(set["GRAD"]));
   }

   [Fact]
   public void Collect_ResolvesWeightAndWidthAliases()
   {
      var label = new Label();
      VariableFont.SetWeight(label, "Bold");
      VariableFont.SetWidth(label, "Condensed");

      var set = VariationAxes.Collect(label).Where(a => a.Value is not null).ToDictionary(a => a.Key, a => a.Value);

      Assert.Equal(700f, set["wght"]);
      Assert.Equal(75f, set["wdth"]);
   }

   [Fact]
   public void ToNumeric_SkipsUnsetAxes_AndMapsBooleansToZeroOrOne()
   {
      var numeric = VariationAxes.ToNumeric(
      [
         new("wght", 300f),
         new("FILL", true),
         new("ital", false),
         new("GRAD", null),
         new("opsz", 24),
         new("bad", 1f)
      ]);

      Assert.Equal(
      [
         new KeyValuePair<string, float>("wght", 300f),
         new KeyValuePair<string, float>("FILL", 1f),
         new KeyValuePair<string, float>("ital", 0f),
         new KeyValuePair<string, float>("opsz", 24f)
      ], numeric);
   }

   [Theory]
   [InlineData("wght", 0x74686777u)]
   [InlineData("FILL", 0x4C4C4946u)]
   [InlineData("opsz", 0x7A73706Fu)]
   public void ToTag_MatchesDirectWriteTagLayout(string tag, uint expected)
   {
      // DWRITE_MAKE_FONT_AXIS_TAG(a, b, c, d) = a | b << 8 | c << 16 | d << 24
      Assert.Equal(expected, VariationAxes.ToTag(tag));
   }

   [Fact]
   public void ToTag_RejectsTagsThatAreNotFourCharacters()
   {
      Assert.Throws<ArgumentException>(() => VariationAxes.ToTag("wgt"));
   }
}
