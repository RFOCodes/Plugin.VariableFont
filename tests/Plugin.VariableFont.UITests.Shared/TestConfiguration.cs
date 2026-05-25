namespace Plugin.VariableFont.UITests.Shared;

public sealed class TestConfiguration
{
   public required Uri AppiumServer { get; init; }
   public required string AppIdentifierOrPath { get; init; }
   public required string DeviceName { get; init; }
   public string? AppPackage { get; init; }
   public string? BundleIdentifier { get; init; }
   public string? PlatformVersion { get; init; }
   public string BaselineRoot { get; init; } = string.Empty;
   public string ArtifactRoot { get; init; } = string.Empty;
   public bool ApproveSnapshots { get; init; }

   public static TestConfiguration? TryCreate(TestPlatform platform)
   {
      var root = ResolveRepositoryRoot();
      var appiumServer = Environment.GetEnvironmentVariable("VF_APPIUM_SERVER") ?? "http://127.0.0.1:4723/";
      var approveSnapshots = string.Equals(Environment.GetEnvironmentVariable("VF_APPROVE_SNAPSHOTS"), "true", StringComparison.OrdinalIgnoreCase);

      var config = platform switch
      {
         TestPlatform.Android => CreateAndroid(appiumServer, root, approveSnapshots),
         TestPlatform.iOS => CreateApple("VF_IOS_APP", "VF_IOS_DEVICE_NAME", "VF_IOS_PLATFORM_VERSION", "iOS Simulator", "ios", appiumServer, root, approveSnapshots),
         TestPlatform.MacCatalyst => CreateApple("VF_MACCATALYST_APP", "VF_MACCATALYST_DEVICE_NAME", "VF_MACCATALYST_PLATFORM_VERSION", "Mac", "maccatalyst", appiumServer, root, approveSnapshots),
         TestPlatform.Windows => CreateWindows(appiumServer, root, approveSnapshots),
         _ => null
      };

      return config;
   }

   private static TestConfiguration? CreateAndroid(string appiumServer, string repoRoot, bool approveSnapshots)
   {
      var app = ResolveAppPath(
         Environment.GetEnvironmentVariable("VF_ANDROID_APP"),
         Path.Combine(repoRoot, "tests", "Plugin.VariableFont.TestHost", "bin", "Release", "net10.0-android", "publish", "com.rafacodes.plugin.variablefont.testhost-Signed.apk"),
         Path.Combine(repoRoot, "tests", "Plugin.VariableFont.TestHost", "bin", "Release", "net10.0-android", "publish", "com.rafacodes.plugin.variablefont.testhost.apk"),
         Path.Combine(repoRoot, "tests", "Plugin.VariableFont.TestHost", "bin", "Release", "net10.0-android", "com.rafacodes.plugin.variablefont.testhost-Signed.apk"),
         Path.Combine(repoRoot, "tests", "Plugin.VariableFont.TestHost", "bin", "Release", "net10.0-android", "com.rafacodes.plugin.variablefont.testhost.apk"),
         Path.Combine(repoRoot, "tests", "Plugin.VariableFont.TestHost", "bin", "Debug", "net10.0-android", "com.rafacodes.plugin.variablefont.testhost-Signed.apk"),
         Path.Combine(repoRoot, "tests", "Plugin.VariableFont.TestHost", "bin", "Debug", "net10.0-android", "com.rafacodes.plugin.variablefont.testhost.apk"));

      if (string.IsNullOrWhiteSpace(app))
         return null;

      return new TestConfiguration
      {
         AppiumServer = new Uri(appiumServer),
         AppIdentifierOrPath = app,
         DeviceName = Environment.GetEnvironmentVariable("VF_ANDROID_DEVICE_NAME") ?? "Android Emulator",
         AppPackage = Environment.GetEnvironmentVariable("VF_ANDROID_APP_PACKAGE") ?? "com.rafacodes.plugin.variablefont.testhost",
         PlatformVersion = Environment.GetEnvironmentVariable("VF_ANDROID_PLATFORM_VERSION"),
         BaselineRoot = Path.Combine(repoRoot, "tests", "Plugin.VariableFont.UITests.Baselines", "android"),
         ArtifactRoot = Path.Combine(repoRoot, "tests", "artifacts", "android"),
         ApproveSnapshots = approveSnapshots
      };
   }

   private static TestConfiguration? CreateApple(
      string appEnv,
      string deviceEnv,
      string versionEnv,
      string fallbackDevice,
      string baselineFolder,
      string appiumServer,
      string repoRoot,
      bool approveSnapshots)
   {
      var app = Environment.GetEnvironmentVariable(appEnv);
      if (string.IsNullOrWhiteSpace(app))
      {
         app = baselineFolder switch
         {
            "ios" => ResolveAppPath(
               null,
               Path.Combine(repoRoot, "tests", "Plugin.VariableFont.TestHost", "bin", "Release", "net10.0-ios", "iossimulator-arm64", "Plugin.VariableFont.TestHost.app"),
               Path.Combine(repoRoot, "tests", "Plugin.VariableFont.TestHost", "bin", "Debug", "net10.0-ios", "iossimulator-arm64", "Plugin.VariableFont.TestHost.app")),
            "maccatalyst" => ResolveAppPath(
               null,
               Path.Combine(repoRoot, "tests", "Plugin.VariableFont.TestHost", "bin", "Release", "net10.0-maccatalyst", "maccatalyst-arm64", "Plugin.VariableFont.TestHost.app"),
               Path.Combine(repoRoot, "tests", "Plugin.VariableFont.TestHost", "bin", "Debug", "net10.0-maccatalyst", "maccatalyst-arm64", "Plugin.VariableFont.TestHost.app")),
            _ => null
         };
      }

      if (string.IsNullOrWhiteSpace(app))
         return null;

      return new TestConfiguration
      {
         AppiumServer = new Uri(appiumServer),
         AppIdentifierOrPath = app,
         DeviceName = Environment.GetEnvironmentVariable(deviceEnv) ?? fallbackDevice,
         BundleIdentifier = baselineFolder == "maccatalyst"
            ? Environment.GetEnvironmentVariable("VF_MACCATALYST_BUNDLE_ID") ?? "com.rafacodes.plugin.variablefont.testhost"
            : null,
         PlatformVersion = Environment.GetEnvironmentVariable(versionEnv),
         BaselineRoot = Path.Combine(repoRoot, "tests", "Plugin.VariableFont.UITests.Baselines", baselineFolder),
         ArtifactRoot = Path.Combine(repoRoot, "tests", "artifacts", baselineFolder),
         ApproveSnapshots = approveSnapshots
      };
   }

   private static TestConfiguration? CreateWindows(string appiumServer, string repoRoot, bool approveSnapshots)
   {
      var appId = Environment.GetEnvironmentVariable("VF_WINDOWS_APP_ID");
      if (string.IsNullOrWhiteSpace(appId))
         return null;

      return new TestConfiguration
      {
         AppiumServer = new Uri(appiumServer),
         AppIdentifierOrPath = appId,
         DeviceName = "WindowsPC",
         BaselineRoot = Path.Combine(repoRoot, "tests", "Plugin.VariableFont.UITests.Baselines", "windows"),
         ArtifactRoot = Path.Combine(repoRoot, "tests", "artifacts", "windows"),
         ApproveSnapshots = approveSnapshots
      };
   }

   private static string ResolveRepositoryRoot()
   {
      var explicitRoot = Environment.GetEnvironmentVariable("VF_REPO_ROOT");
      if (!string.IsNullOrWhiteSpace(explicitRoot))
         return explicitRoot;

      var current = new DirectoryInfo(AppContext.BaseDirectory);
      while (current is not null)
      {
         if (File.Exists(Path.Combine(current.FullName, "Plugin.VariableFont.slnx")))
            return current.FullName;

         current = current.Parent;
      }

      return Directory.GetCurrentDirectory();
   }

   private static string? ResolveAppPath(string? explicitPath, params string[] candidates)
   {
      if (!string.IsNullOrWhiteSpace(explicitPath))
         return explicitPath;

      return candidates.FirstOrDefault(File.Exists);
   }
}
