using OpenQA.Selenium;
using OpenQA.Selenium.Appium;
using OpenQA.Selenium.Support.UI;

namespace Plugin.VariableFont.UITests.Shared;

public abstract class VariableFontUiTestBase
{
   private readonly TestPlatform _platform;
   private AppiumDriver? _driver;
   private SnapshotVerifier? _snapshotVerifier;
   private TestConfiguration? _configuration;

   protected VariableFontUiTestBase(TestPlatform platform)
   {
      _platform = platform;
   }

   protected AppiumDriver Driver => _driver ?? throw new InvalidOperationException("Driver not initialized.");
   protected SnapshotVerifier SnapshotVerifier => _snapshotVerifier ?? throw new InvalidOperationException("Snapshot verifier not initialized.");
   protected TestConfiguration Configuration => _configuration ?? throw new InvalidOperationException("Configuration not initialized.");
   protected TestPlatform Platform => _platform;

   [SetUp]
   public void SetUp()
   {
      if (_platform == TestPlatform.Windows)
      {
         Assert.Ignore(
            "The Appium snapshot suite does not run on Windows. Windows rendering (Shell chrome, FontImageSource axes, " +
            "spans) is covered by tests/Plugin.VariableFont.Tests.Windows, which checks native WinUI properties and rendered pixels.");
      }

      var configuration = TestConfiguration.TryCreate(_platform);
      if (configuration is null)
         Assert.Ignore($"Missing test app configuration for {_platform}. Set the VF_* environment variables for this platform.");

      _driver = DriverFactory.Create(_platform, configuration);
      _snapshotVerifier = new SnapshotVerifier(configuration);
      _configuration = configuration;
   }

   [TearDown]
   public void TearDown()
   {
      _driver?.Quit();
      _driver?.Dispose();
      _driver = null;
      _snapshotVerifier = null;
      _configuration = null;
   }

   protected IWebElement WaitForAccessibilityId(string automationId, int timeoutSeconds = 20)
   {
      var wait = new WebDriverWait(new SystemClock(), Driver, TimeSpan.FromSeconds(timeoutSeconds), TimeSpan.FromMilliseconds(200));
      return wait.Until(_ => FindByAutomationId(automationId))!;
   }

   protected IWebElement WaitForText(string text, int timeoutSeconds = 20)
   {
      var wait = new WebDriverWait(new SystemClock(), Driver, TimeSpan.FromSeconds(timeoutSeconds), TimeSpan.FromMilliseconds(200));
      return wait.Until(_ =>
      {
         var selectors = new[]
         {
            $"//*[@text='{text}']",
            $"//*[@label='{text}']",
            $"//*[@name='{text}']"
         };

         foreach (var selector in selectors)
         {
            var matches = Driver.FindElements(By.XPath(selector));
            if (matches.Count > 0)
               return matches[0];
         }

         return null;
      })!;
   }

   protected void TapAccessibilityId(string automationId)
   {
      WaitForAccessibilityId(automationId).Click();
   }

   private IWebElement? FindByAutomationId(string automationId)
   {
      if (_platform == TestPlatform.Android)
      {
         var packageName = Configuration.AppPackage ?? "com.rafacodes.plugin.variablefont.testhost";
         var selectors = new[]
         {
            By.Id($"{packageName}:id/{automationId}"),
            By.Id(automationId),
            MobileBy.AccessibilityId(automationId)
         };

         foreach (var selector in selectors)
         {
            var matches = Driver.FindElements(selector);
            if (matches.Count > 0)
               return matches[0];
         }

         return null;
      }

      var elements = Driver.FindElements(MobileBy.AccessibilityId(automationId));
      return elements.Count > 0 ? elements[0] : null;
   }

   protected string CaptureAndVerifySnapshot(string snapshotName, float tolerancePercent = 0.5f)
   {
      var screenshot = Driver.GetScreenshot();
      return SnapshotVerifier.Verify(snapshotName, screenshot.AsByteArray, tolerancePercent);
   }

   protected const string WindowsCoverageNote =
      "Windows is covered by tests/Plugin.VariableFont.Tests.Windows (native WinUI properties and rendered pixels), not by this Appium snapshot suite.";

   protected void IgnoreOnWindowsShellChrome(string reason)
   {
      if (Platform == TestPlatform.Windows)
         Assert.Ignore(reason);
   }
}
