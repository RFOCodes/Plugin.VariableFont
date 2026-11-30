namespace Plugin.VariableFont.UITests.Shared;

public abstract class FlyoutTestsBase(TestPlatform platform) : VariableFontUiTestBase(platform)
{
   [Test]
   public void Flyout_FirstOpen_RendersStyledItems()
   {
      IgnoreOnWindowsShellChrome(WindowsCoverageNote);
      WaitForAccessibilityId("OpenFlyoutButton");
      TapAccessibilityId("OpenFlyoutButton");
      System.Threading.Thread.Sleep(1500);
      CaptureAndVerifySnapshot("flyout-first-open", tolerancePercent: 1f);
   }

   [Test]
   public void Flyout_IconFontSize_AffectsOnlyFlyoutIcons()
   {
      IgnoreOnWindowsShellChrome(WindowsCoverageNote);
      WaitForAccessibilityId("OpenFlyoutButton");
      TapAccessibilityId("OpenFlyoutButton");
      System.Threading.Thread.Sleep(1500);
      CaptureAndVerifySnapshot("flyout-icon-size-rules", tolerancePercent: 1f);
   }
}
