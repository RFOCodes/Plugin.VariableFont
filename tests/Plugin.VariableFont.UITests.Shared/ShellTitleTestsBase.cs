namespace Plugin.VariableFont.UITests.Shared;

public abstract class ShellTitleTestsBase(TestPlatform platform) : VariableFontUiTestBase(platform)
{
   [Test]
   public void ShellTitle_RemainsStyledAcrossNavigation()
   {
      IgnoreOnWindowsShellChrome(
         "Windows is not included in Shell title regression tests. WinUI 3 NavigationView templates own Shell title rendering and do not expose a reliable public API for VariableFont overrides.");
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
      IgnoreOnWindowsShellChrome(
         "Windows is not included in FontImageSource regression tests. WinUI rasterizes FontImageSource through its own glyph pipeline, so VariableFont axes and shell icon overrides are not supported.");
      WaitForAccessibilityId("NavigateIconsPageButton");
      TapAccessibilityId("NavigateIconsPageButton");
      WaitForAccessibilityId("IconPageOpenFlyoutButton");
      CaptureAndVerifySnapshot("variable-icon-page");
   }

   [Test]
   public void TabBar_IconSizing_UsesOnlyFontSizeTabBarOnConfiguredItem()
   {
      IgnoreOnWindowsShellChrome(
         "Windows is not included in Shell tab bar icon sizing tests. WinUI Shell chrome does not expose a supported path to apply VariableFont.FontSizeTabBar on individual Shell FontImageSource icons.");
      WaitForAccessibilityId("NavigateIconsPageButton");
      TapAccessibilityId("NavigateIconsPageButton");
      WaitForAccessibilityId("IconPageOpenFlyoutButton");
      CaptureAndVerifySnapshot("tabbar-icon-size-rules");
   }
}
