namespace Plugin.VariableFont.Tests.Windows;

// Every case names one check of the test host's self-test (tests/Plugin.VariableFont.TestHost/
// Platforms/Windows/WindowsSelfTest.cs). The host renders the controls in a real WinUI window and
// compares native font properties and rendered pixels; see the check detail on failure.

public class FontImageSourceTests
{
   [WindowsTheory]
   [InlineData("FontImageSource.Image.Weight100.LighterThanDefault")]
   [InlineData("FontImageSource.Image.Weight700.HeavierThanDefault")]
   [InlineData("FontImageSource.Image.Fill.CustomAxis")]
   [InlineData("FontImageSource.Image.Fill0.MatchesDefault")]
   [InlineData("FontImageSource.Image.Grade.CustomAxis")]
   [InlineData("FontImageSource.Image.FontSizeOverride")]
   [InlineData("FontImageSource.Image.RuntimeChange")]
   [InlineData("FontImageSource.ImageButton.Applied")]
   [InlineData("FontImageSource.Button.Applied")]
   public void Check(string name) => SelfTestReport.AssertPassed(name);
}

public class ShellTests
{
   [WindowsTheory]
   [InlineData("Shell.Title.start.FontFamily")]
   [InlineData("Shell.Title.start.FontSize")]
   [InlineData("Shell.Title.start.FontWeight")]
   [InlineData("Shell.Title.after-push.FontFamily")]
   [InlineData("Shell.Title.after-push.FontSize")]
   [InlineData("Shell.Title.after-push.FontWeight")]
   [InlineData("Shell.TopTab.Overview.FontFamily")]
   [InlineData("Shell.TopTab.Overview.FontSize")]
   [InlineData("Shell.TopTab.Overview.FontWeight")]
   [InlineData("Shell.TopTab.Formatted.FontFamily")]
   [InlineData("Shell.TopTab.Formatted.FontSize")]
   [InlineData("Shell.TopTab.Formatted.FontWeight")]
   [InlineData("Shell.TopTab.Icons.FontFamily")]
   [InlineData("Shell.TopTab.Icons.FontSize")]
   [InlineData("Shell.TopTab.Icons.FontWeight")]
   [InlineData("Shell.TopTab.Formatted.FontSizeTabBar")]
   [InlineData("Shell.TopTab.Overview.Icon.Variable")]
   [InlineData("Shell.TopTab.Overview.Icon.DefaultSize")]
   [InlineData("Shell.TopTab.Icons.Icon.Variable")]
   [InlineData("Shell.TopTab.Icons.Icon.FontSizeTabBar")]
   [InlineData("Shell.TopTab.Formatted.Icon.Untouched")]
   [InlineData("Shell.Flyout.MenuItem.FontFamily")]
   [InlineData("Shell.Flyout.MenuItem.FontSize")]
   [InlineData("Shell.Flyout.MenuItem.FontWeight")]
   [InlineData("Shell.Flyout.ShellContent.FontFamily")]
   [InlineData("Shell.Flyout.ShellContent.FontSize")]
   [InlineData("Shell.Flyout.ShellContent.FontWeight")]
   [InlineData("Shell.Flyout.Plain.Untouched")]
   [InlineData("Shell.Flyout.Icon.Size")]
   [InlineData("Shell.Flyout.Icon.Fill")]
   public void Check(string name) => SelfTestReport.AssertPassed(name);
}

public class TextTests
{
   [WindowsTheory]
   [InlineData("Text.Width.Narrow.Stretch")]
   [InlineData("Text.Width.Narrow.Rendered")]
   [InlineData("Text.Width.Wide.Rendered")]
   [InlineData("Text.Weight.Interpolated")]
   public void Check(string name) => SelfTestReport.AssertPassed(name);
}

public class SpanTests
{
   [WindowsTheory]
   [InlineData("Span.Initial.RunCount")]
   [InlineData("Span.Initial.Thin.FontFamily")]
   [InlineData("Span.Initial.Thin.FontWeight")]
   [InlineData("Span.Initial.Bold.FontWeight")]
   [InlineData("Span.Initial.Bold.FontSize")]
   [InlineData("Span.Initial.Plain.Untouched")]
   [InlineData("Span.AfterTextChange.RunCount")]
   [InlineData("Span.AfterTextChange.Thin.FontFamily")]
   [InlineData("Span.AfterTextChange.Thin.FontWeight")]
   [InlineData("Span.AfterTextChange.Bold.FontWeight")]
   [InlineData("Span.AfterTextChange.Bold.FontSize")]
   [InlineData("Span.AfterTextChange.Plain.Untouched")]
   [InlineData("Span.AfterTextChange.TextUpdated")]
   public void Check(string name) => SelfTestReport.AssertPassed(name);
}

public class NavigationChromeTests
{
   [WindowsTheory]
   [InlineData("Navigation.Title.FontFamily")]
   [InlineData("Navigation.Title.FontWeight")]
   [InlineData("Navigation.Title.FontSize")]
   [InlineData("Navigation.Title.AfterPush")]
   [InlineData("Toolbar.Text.FontFamily")]
   [InlineData("Toolbar.Text.FontWeight")]
   [InlineData("Toolbar.Text.PlainUntouched")]
   [InlineData("Toolbar.Icon.Variable")]
   [InlineData("Toolbar.Icon.Rendered")]
   [InlineData("Tabs.FromTabbedPage.FontFamily")]
   [InlineData("Tabs.FromTabbedPage.FontWeight")]
   [InlineData("Tabs.PageOverride")]
   [InlineData("Tabs.Icon.Variable")]
   [InlineData("SearchHandler.FontFamily")]
   [InlineData("SearchHandler.FontWeight")]
   [InlineData("Shell.FlyoutIcon.Variable")]
   [InlineData("Html.Label.FontFamily")]
   [InlineData("Animation.Weight")]
   public void Check(string name) => SelfTestReport.AssertPassed(name);
}

public class MenuAndSwipeTests
{
   [WindowsTheory]
   [InlineData("Menu.Context.Text.Font")]
   [InlineData("Menu.Context.Text.PlainUntouched")]
   [InlineData("Menu.Context.Icon.Variable")]
   [InlineData("Menu.Bar.Title.Font")]
   [InlineData("Menu.Bar.Item.Font")]
   [InlineData("Menu.Bar.Item.Drawn")]
   [InlineData("Swipe.Icon.Variable")]
   public void Check(string name) => SelfTestReport.AssertPassed(name);
}

public class SelfTestTests
{
   [WindowsTheory]
   [InlineData("SelfTest.Completed")]
   public void Check(string name) => SelfTestReport.AssertPassed(name);

   // Guards against a check added to the host but never listed above (or a renamed one failing unnoticed).
   [Fact]
   public void NoCheckFails()
   {
      if (!OperatingSystem.IsWindows()) return;
      var result = SelfTestReport.Current;
      Assert.True(result.Error is null, result.Error);
      var failed = result.Checks.Values.Where(c => !c.Passed).Select(c => $"{c.Name}: {c.Detail}").ToList();
      Assert.True(failed.Count == 0, string.Join(Environment.NewLine, failed));
   }
}
