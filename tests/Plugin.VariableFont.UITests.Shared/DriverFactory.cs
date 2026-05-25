using OpenQA.Selenium.Appium;
using OpenQA.Selenium.Appium.Android;
using OpenQA.Selenium.Appium.iOS;
using OpenQA.Selenium.Appium.Mac;
using OpenQA.Selenium.Appium.Windows;

namespace Plugin.VariableFont.UITests.Shared;

public static class DriverFactory
{
   public static AppiumDriver Create(TestPlatform platform, TestConfiguration configuration)
   {
      var options = new AppiumOptions();
      options.DeviceName = configuration.DeviceName;

      if (!string.IsNullOrWhiteSpace(configuration.PlatformVersion))
         options.PlatformVersion = configuration.PlatformVersion;

      switch (platform)
      {
         case TestPlatform.Android:
            options.PlatformName = "Android";
            options.AutomationName = "UiAutomator2";
            options.App = configuration.AppIdentifierOrPath;
            options.AddAdditionalAppiumOption("autoGrantPermissions", true);
            options.AddAdditionalAppiumOption("enforceAppInstall", true);
            return new AndroidDriver(configuration.AppiumServer, options, TimeSpan.FromMinutes(2));

         case TestPlatform.iOS:
            options.PlatformName = "iOS";
            options.AutomationName = "XCUITest";
            options.App = configuration.AppIdentifierOrPath;
            return new IOSDriver(configuration.AppiumServer, options, TimeSpan.FromMinutes(2));

         case TestPlatform.MacCatalyst:
            options.PlatformName = "mac";
            options.AutomationName = "Mac2";
            options.AddAdditionalAppiumOption("bundleId", configuration.BundleIdentifier ?? "com.rafacodes.plugin.variablefont.testhost");
            options.AddAdditionalAppiumOption("appPath", configuration.AppIdentifierOrPath);
            return new MacDriver(configuration.AppiumServer, options, TimeSpan.FromMinutes(2));

         case TestPlatform.Windows:
            options.PlatformName = "Windows";
            options.AutomationName = "Windows";
            options.App = configuration.AppIdentifierOrPath;
            return new WindowsDriver(configuration.AppiumServer, options, TimeSpan.FromMinutes(2));

         default:
            throw new ArgumentOutOfRangeException(nameof(platform), platform, null);
      }
   }
}
