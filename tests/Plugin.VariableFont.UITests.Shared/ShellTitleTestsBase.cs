namespace Plugin.VariableFont.UITests.Shared;

public abstract class ShellTitleTestsBase(TestPlatform platform) : VariableFontUiTestBase(platform)
{
   [Test]
   public void ShellTitle_RemainsStyledAcrossNavigation()
   {
      IgnoreOnWindowsShellChrome(WindowsCoverageNote);
      WaitForAccessibilityId("NavigateFormattedPageButton");
      CaptureAndVerifySnapshot("shell-title-overview");

      TapAccessibilityId("NavigateFormattedPageButton");
      WaitForAccessibilityId("BackToOverviewButton");
      CaptureAndVerifySnapshot("shell-title-formatted");

      TapAccessibilityId("BackToOverviewButton");
      WaitForAccessibilityId("OpenFlyoutButton");
   }

   [Test]
   public void IconPage_RendersVariableFontGlyph()
   {
      IgnoreOnWindowsShellChrome(WindowsCoverageNote);
      WaitForAccessibilityId("NavigateIconsPageButton");
      TapAccessibilityId("NavigateIconsPageButton");
      WaitForAccessibilityId("IconPageOpenFlyoutButton");
      CaptureAndVerifySnapshot("variable-icon-page");
   }

   [Test]
   public void TabBar_IconSizing_UsesOnlyFontSizeTabBarOnConfiguredItem()
   {
      IgnoreOnWindowsShellChrome(WindowsCoverageNote);
      WaitForAccessibilityId("NavigateIconsPageButton");
      TapAccessibilityId("NavigateIconsPageButton");
      WaitForAccessibilityId("IconPageOpenFlyoutButton");
      CaptureAndVerifySnapshot("tabbar-icon-size-rules");
   }
}
