namespace Plugin.VariableFont.UITests.Shared;

public abstract class ShellTitleTestsBase(TestPlatform platform) : VariableFontUiTestBase(platform)
{
   [Test]
   public void ShellTitle_RemainsStyledAcrossNavigation()
   {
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
      WaitForAccessibilityId("NavigateIconsPageButton");
      TapAccessibilityId("NavigateIconsPageButton");
      WaitForAccessibilityId("IconPageOpenFlyoutButton");
      CaptureAndVerifySnapshot("variable-icon-page");
   }

   [Test]
   public void TabBar_IconSizing_UsesOnlyFontSizeTabBarOnConfiguredItem()
   {
      WaitForAccessibilityId("NavigateIconsPageButton");
      TapAccessibilityId("NavigateIconsPageButton");
      WaitForAccessibilityId("IconPageOpenFlyoutButton");
      CaptureAndVerifySnapshot("tabbar-icon-size-rules");
   }
}
