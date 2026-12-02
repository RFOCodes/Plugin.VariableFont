# Test strategy

The repository has four layers of validation:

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
   - with `-p:VFSelfTest=true`, the on-device self-test for Android, iOS and Mac Catalyst (below)

4. `Plugin.VariableFont.Tests.Windows`
   - runs `Plugin.VariableFont.TestHost` on Windows with `VF_WINDOWS_SELFTEST=<folder>`
   - the host's self-test (`Platforms/Windows/WindowsSelfTest.cs`) reads the native WinUI elements and renders them:
     Shell title / tabs / flyout fonts and icons, FontImageSource axes (Weight, Fill, Grade, size, runtime changes),
     Width and Weight interpolation on text, and spans before and after a text change
   - every check becomes a test case; screenshots, the visual tree and `report.json` stay in the output folder

The self-tests read the native views each platform creates (fonts, axes) and compare the ink of rendered icons with a
plain twin, so they do not depend on screenshots of a given OS version.

## Local verification (maintainer)

`scripts/verify-local.ps1` runs every check of the GitHub CI on the maintainer's machines, on the merge of the
current branch with `origin/main` (what GitHub would test):

- the branch merges into `origin/main` without conflicts
- the version guard (package files changed => `<Version>` bumped)
- Windows: unit, integration and Windows rendering tests
- Mac over SSH: unit and integration tests, the test host for Android (.NET 10) and iOS / Mac Catalyst (.NET 8),
  the full NuGet package (`build-nuget.sh`), and the test host for .NET 11 (Android, iOS, Mac Catalyst) restored from
  that package, checking that each platform gets the package's `net11.0` build
- with `-Devices`: the on-device self-test on the Android emulator, Mac Catalyst (.NET 10, and .NET 11 from the package)
  and iOS: on the iPhone connected to the Mac when `VF_IOS_CODESIGN_KEY` is set, otherwise on the iOS simulator

When everything passes it pushes the branch and creates a `local-verification` commit status on the head commit,
naming the `main` commit it was verified against. The `local-verification` job in `tests.yml` and `release.yml`
then skips the macOS and Windows jobs, for the pull request and for the push to `main` after it is merged. The
status only counts when the repository owner created it, it was verified against the same `main` commit, and it is
on that exact head commit, so a new commit, a moved `main` or a contributor's pull request runs the full CI.
`version-guard.yml` and tag builds (publishing to nuget.org) always run.

```powershell
pwsh scripts/verify-local.ps1            # checks, push, status
pwsh scripts/verify-local.ps1 -Devices   # also the on-device self-tests
pwsh scripts/verify-local.ps1 -NoPush    # checks only
```

The Mac is set with `VF_MAC_USER`, `VF_MAC_HOSTS` (comma-separated, the first that answers is used) and
`VF_MAC_SSH_KEY`, usually in the git-ignored `scripts/verify-local.local.ps1`. The Mac needs the .NET 8, 10
and 11 SDKs with the MAUI workloads, Xcode 27 (selected) for .NET 11, JDK 17 and the Android SDK with API 34 and 37.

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

### On-device self-test (Android, iOS, macCatalyst)

Building the test host with `-p:VFSelfTest=true` starts `SelfTest/DeviceSelfTestPage.cs` instead of the Shell. It
reads the native views and prints one `VFCHECK|PASS|...` or `VFCHECK|FAIL|...` line per check, then
`VFCHECK|END|passed/total`. Covered: Picker field and item list, placeholders, and (`DeviceChromeSelfTest*.cs`,
with the pages in `ChromeFixtures.cs`) the NavigationPage title before and after a push, toolbar item text and
icons, TabbedPage tab labels (TabbedPage and per-page fonts) and icons, the Shell flyout icon (including that the
button still opens the flyout on Android) and search box, AutoOpticalSize (auto equals an explicit `opsz` at the
same size and differs from `opsz` 9), `AnimateVariableFontAsync` (an intermediate and the final weight) and an
Html label, the Shell back button (`BackButtonBehavior` text and icon, and the flyout icon on a pushed page), swipe items (text and icon) and, on macCatalyst, context menu icons. The Windows self-test covers the same chrome checks, plus the menu bar and context menu items (text and icons) and swipe item icons.

```bash
# Android (device or emulator)
dotnet build tests/Plugin.VariableFont.TestHost -f net10.0-android -p:VFSelfTest=true -p:EmbedAssembliesIntoApk=true
adb install -r tests/Plugin.VariableFont.TestHost/bin/Debug/net10.0-android/com.rafacodes.plugin.variablefont.testhost-Signed.apk
adb logcat -c && adb shell monkey -p com.rafacodes.plugin.variablefont.testhost -c android.intent.category.LAUNCHER 1
adb logcat -d | grep VFCHECK

# iOS simulator
dotnet build tests/Plugin.VariableFont.TestHost -f net10.0-ios -p:VFSelfTest=true -p:RuntimeIdentifier=iossimulator-arm64
xcrun simctl install booted tests/Plugin.VariableFont.TestHost/bin/Debug/net10.0-ios/iossimulator-arm64/Plugin.VariableFont.TestHost.app
xcrun simctl launch --console-pty booted com.rafacodes.plugin.variablefont.testhost | grep VFCHECK

# macCatalyst
dotnet build tests/Plugin.VariableFont.TestHost -f net10.0-maccatalyst -p:VFSelfTest=true -p:RuntimeIdentifier=maccatalyst-arm64
tests/Plugin.VariableFont.TestHost/bin/Debug/net10.0-maccatalyst/maccatalyst-arm64/Plugin.VariableFont.TestHost.app/Contents/MacOS/Plugin.VariableFont.TestHost | grep VFCHECK
```

On a physical iPhone, launch with `xcrun devicectl device process launch --console --device <udid> com.rafacodes.plugin.variablefont.testhost`.

### .NET 8 - 11 matrix

The host builds for another .NET version with `-p:VFTestTfm=net8.0|net9.0|net11.0` (MAUI 8.0.100 / 9.0.0 / 11.0.0), and
can use the packed library instead of the project with `-p:VFPackageVersion=<version>
-p:RestoreAdditionalProjectSources=<folder with the .nupkg>` (build it with `build-nuget.sh`). Use the matching SDK
through `global.json` (8.0.x for net8.0, 11.0.x for net11.0, which also needs Xcode 27.2 and Android API 37).

```bash
dotnet build tests/Plugin.VariableFont.TestHost -f net11.0-android -p:VFTestTfm=net11.0 -p:VFSelfTest=true   -p:VFPackageVersion=1.0.11 -p:RestoreAdditionalProjectSources=$PWD/Plugin.VariableFont/bin/Release
```

On Windows, MAUI 8 / 9 builds of the host are written to `win10-x64`. The MAUI 8 Windows host sometimes crashes at
start-up inside WinUI, with or without the plugin; run it again.
