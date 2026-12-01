# Test strategy

The repository now has five layers of validation:

1. `Plugin.VariableFont.Tests.Unit`
   - pure logic
   - converters
   - invalid-character normalization
   - OpenType tag helpers
   - variation-axis string serialization

2. `Plugin.VariableFont.Tests.Integration`
   - real MAUI controls on the neutral `net10.0` target
   - attached property round-trips
   - range coercion
   - marker behavior (`HasAnyProperty`, `HasAnySpanProperty`)
   - font-family precedence

3. `Plugin.VariableFont.TestHost`
   - dedicated MAUI host app for regression scenarios
   - fixed Shell title styling
   - flyout items
   - formatted spans
   - font-image glyphs
   - stable `AutomationId`s for device automation

4. `Plugin.VariableFont.Tests.Windows`
   - runs `Plugin.VariableFont.TestHost` on Windows with `VF_WINDOWS_SELFTEST=<folder>`
   - the host's self-test (`Platforms/Windows/WindowsSelfTest.cs`) reads the native WinUI elements and renders them:
     Shell title / tabs / flyout fonts and icons, FontImageSource axes (Weight, Fill, Grade, size, runtime changes),
     Width and Weight interpolation on text, and spans before and after a text change
   - every check becomes a test case; screenshots, the visual tree and `report.json` stay in the output folder

5. `Plugin.VariableFont.UITests.*`
   - Appium/NUnit device tests by platform
   - Android, iOS, MacCatalyst, Windows
   - visual snapshot compare/approve workflow

## Platform limitations

- Android
  - Shell flyout, Shell title, `ShellContent.Icon`, `FontSizeTabBar` on `FontImageSource` and snapshot-based UI coverage are supported.

- iOS
  - Shell flyout, Shell title, `ShellContent.Icon`, `FontSizeTabBar` on `FontImageSource` and snapshot-based UI coverage are supported.

- MacCatalyst
  - Shell flyout, Shell title, `ShellContent.Icon`, `FontSizeTabBar` on `FontImageSource` and snapshot-based UI coverage are supported.
  - First local execution can trigger macOS authorization prompts for launching the host app or the Appium Mac2 stack. If that happens, approve the prompt and rerun the test command.

- Windows
  - Text controls are supported through WinUI font properties (`FontWeight`, `FontStretch`, `FontStyle`).
  - `FontImageSource` (Image, ImageButton, Button, Shell icons) is rendered by the plugin with every axis.
  - Shell title, flyout items, tab labels, `ShellContent.Icon` and `FontSizeTabBar` are supported.
  - Coverage comes from `Plugin.VariableFont.Tests.Windows` (below) instead of the Appium snapshot suite, which
    still skips Windows: the self-test checks the native WinUI font properties and compares rendered pixels.

## Local commands

### Unit

```bash
dotnet test tests/Plugin.VariableFont.Tests.Unit/Plugin.VariableFont.Tests.Unit.csproj
```

### Integration

```bash
dotnet test tests/Plugin.VariableFont.Tests.Integration/Plugin.VariableFont.Tests.Integration.csproj
```

### Build host app

```bash
dotnet build tests/Plugin.VariableFont.TestHost/Plugin.VariableFont.TestHost.csproj -f net10.0-android
dotnet build tests/Plugin.VariableFont.TestHost/Plugin.VariableFont.TestHost.csproj -f net10.0-ios
dotnet build tests/Plugin.VariableFont.TestHost/Plugin.VariableFont.TestHost.csproj -f net10.0-maccatalyst
```

For Android UI automation, prefer a published release package so the app is installed with assemblies embedded into the APK:

```bash
dotnet publish tests/Plugin.VariableFont.TestHost/Plugin.VariableFont.TestHost.csproj -f net10.0-android -c Release
```

On Windows:

```bash
dotnet build tests/Plugin.VariableFont.TestHost/Plugin.VariableFont.TestHost.csproj -f net10.0-windows10.0.19041.0
```

### Windows rendering

```bash
dotnet test tests/Plugin.VariableFont.Tests.Windows/Plugin.VariableFont.Tests.Windows.csproj
```

Builds the Windows test host, runs it in self-test mode (a window opens for about 20 seconds) and reports each check.
Set `VF_WINDOWS_TESTHOST_EXE` to test another build of the host.

### Device tests

Required environment variables depend on the target platform:

- `VF_APPIUM_SERVER`
- `VF_REPO_ROOT`
- `VF_APPROVE_SNAPSHOTS=true|false`
- Android: optional `VF_ANDROID_APP`, `VF_ANDROID_APP_PACKAGE`, `VF_ANDROID_DEVICE_NAME`, `VF_ANDROID_PLATFORM_VERSION`
- iOS: optional `VF_IOS_APP`, `VF_IOS_DEVICE_NAME`, `VF_IOS_PLATFORM_VERSION`
- MacCatalyst: optional `VF_MACCATALYST_APP`, `VF_MACCATALYST_BUNDLE_ID`, `VF_MACCATALYST_DEVICE_NAME`, `VF_MACCATALYST_PLATFORM_VERSION`
- Windows: `VF_WINDOWS_APP_ID`

Additional environment required for Android Appium sessions:

- `ANDROID_HOME`
- `ANDROID_SDK_ROOT`

If the app path environment variable is omitted, the UI tests try the default `TestHost` output paths in this order:

- Android: `bin/Release/publish`, then `bin/Release`, then `bin/Debug`
- iOS: `bin/Release`, then `bin/Debug`
- MacCatalyst: `bin/Release`, then `bin/Debug`

Examples:

```bash
dotnet test tests/Plugin.VariableFont.UITests.Android/Plugin.VariableFont.UITests.Android.csproj
dotnet test tests/Plugin.VariableFont.UITests.iOS/Plugin.VariableFont.UITests.iOS.csproj
dotnet test tests/Plugin.VariableFont.UITests.MacCatalyst/Plugin.VariableFont.UITests.MacCatalyst.csproj
dotnet test tests/Plugin.VariableFont.UITests.Windows/Plugin.VariableFont.UITests.Windows.csproj
```

## Snapshot workflow

First run or intentional visual update:

```bash
VF_APPROVE_SNAPSHOTS=true dotnet test tests/Plugin.VariableFont.UITests.Android/Plugin.VariableFont.UITests.Android.csproj
```

Normal regression run:

```bash
dotnet test tests/Plugin.VariableFont.UITests.Android/Plugin.VariableFont.UITests.Android.csproj
```

Approved baselines live under `tests/Plugin.VariableFont.UITests.Baselines/`.
