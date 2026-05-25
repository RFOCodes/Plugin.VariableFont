namespace Plugin.VariableFont.UITests.Shared;

public abstract class FlyoutTestsBase(TestPlatform platform) : VariableFontUiTestBase(platform)
{
   [Test]
   public void Flyout_FirstOpen_RendersStyledItems()
   {
      IgnoreOnWindowsShellChrome(
         "Windows is not included in Shell flyout regression tests. WinUI 3 NavigationView owns flyout chrome rendering and VariableFont does not support applying custom shell flyout fonts there.");
      WaitForAccessibilityId("OpenFlyoutButton");
      TapAccessibilityId("OpenFlyoutButton");
      System.Threading.Thread.Sleep(1500);
      CaptureAndVerifySnapshot("flyout-first-open", tolerancePercent: 1f);
   }

   [Test]
   public void Flyout_IconFontSize_AffectsOnlyFlyoutIcons()
   {
      IgnoreOnWindowsShellChrome(
         "Windows is not included in Shell flyout icon regression tests. WinUI rasterizes Shell FontImageSource icons through its own glyph pipeline, which exposes no variable-font axis hook.");
      WaitForAccessibilityId("OpenFlyoutButton");
      TapAccessibilityId("OpenFlyoutButton");
      System.Threading.Thread.Sleep(1500);
      CaptureAndVerifySnapshot("flyout-icon-size-rules", tolerancePercent: 1f);
   }
}
