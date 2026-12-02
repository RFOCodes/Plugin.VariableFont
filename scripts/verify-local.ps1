<#
.SYNOPSIS
Runs every check of the GitHub CI locally (Windows + a Mac over SSH) on the merge of the current branch with
origin/main, then pushes the branch and marks its head commit as verified on GitHub.

.DESCRIPTION
The `local-verification` gate job in tests.yml and release.yml skips the macOS and Windows jobs when the pull
request head (or, after the merge, the merged head) carries a successful `local-verification` commit status
created by the repository owner for the same main commit. Only users with write access can create commit
statuses, so pull requests from contributors always run the full CI.

Steps:
  1. The branch is clean and not main; origin/main is fetched.
  2. The branch merges into origin/main without conflicts (the merge is what gets tested, like on GitHub).
  3. The version guard (package files changed => <Version> bumped).
  4. Windows: unit, integration and Windows rendering tests.
  5. Mac: unit and integration tests, the test host for Android (.NET 10) and iOS / Mac Catalyst (.NET 8),
     the full NuGet package (build-nuget.sh), and the test host for .NET 11 built from that package.
  6. -Devices: the on-device self-test on the Android emulator, Mac Catalyst and iOS (the iPhone connected to the
     Mac, or the iOS simulator when none is).
  7. Pushes the branch and creates the `local-verification` status on its head commit.

Machine settings come from environment variables, optionally set in scripts/verify-local.local.ps1 (git-ignored):
  VF_MAC_USER        SSH user on the Mac
  VF_MAC_HOSTS       comma-separated host names / addresses; the first one that answers on port 22 is used
  VF_MAC_SSH_KEY     private key for the Mac
  VF_ANDROID_SERIAL  adb serial of the emulator for -Devices (default emulator-5554)
  VF_MAC_XCODE_NET10 Xcode the .NET 10 Apple workload needs, for -Devices (default /Applications/Xcode-26.6.0.app)
  VF_IOS_CODESIGN_KEY             signing identity (name or SHA-1) for a connected iPhone; without it the iOS
                                  self-test always uses the simulator
  VF_MAC_KEYCHAIN_PASSWORD_FILE   file on the Mac with the login keychain password, to unlock it for signing

.EXAMPLE
pwsh scripts/verify-local.ps1
pwsh scripts/verify-local.ps1 -Devices
pwsh scripts/verify-local.ps1 -NoPush
#>
[CmdletBinding()]
param(
   # Run the checks only: do not push the branch nor create the commit status.
   [switch]$NoPush,
   # Also run the on-device self-tests (Android emulator, Mac Catalyst, connected iPhone or iOS simulator).
   [switch]$Devices
)

$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $false

$settings = Join-Path $PSScriptRoot 'verify-local.local.ps1'
if (Test-Path $settings) { . $settings }

$repo = (git -C $PSScriptRoot rev-parse --show-toplevel).Trim()
$results = [System.Collections.Generic.List[object]]::new()
$context = 'local-verification'
$package = 'com.rafacodes.plugin.variablefont.testhost'

function Show-Summary {
   $results | Format-Table -AutoSize | Out-String | Write-Host
}

function Invoke-Step([string]$Name, [scriptblock]$Body) {
   Write-Host "`n==> $Name" -ForegroundColor Cyan
   $watch = [Diagnostics.Stopwatch]::StartNew()
   try {
      & $Body
      $results.Add([pscustomobject]@{ Step = $Name; Result = 'ok'; Time = $watch.Elapsed.ToString('mm\:ss') })
   }
   catch {
      $results.Add([pscustomobject]@{ Step = $Name; Result = 'FAILED'; Time = $watch.Elapsed.ToString('mm\:ss') })
      Show-Summary
      Write-Host "FAILED: $Name`n$($_.Exception.Message)" -ForegroundColor Red
      exit 1
   }
}

# Native commands are called directly (a PowerShell wrapper would parse arguments such as -p:Name=value as its
# own parameters); Assert-Exit right after each one turns a non-zero exit code into a failure.
function Assert-Exit([string]$What) {
   if ($LASTEXITCODE -ne 0) { throw "$What exited with code $LASTEXITCODE" }
}

# Fails unless the self-test printed VFCHECK|END and no VFCHECK|FAIL line.
function Test-SelfTest([string]$Platform, $Lines) {
   $checks = @($Lines | ForEach-Object { "$_" } | Where-Object { $_ -match 'VFCHECK\|' } |
      ForEach-Object { $_.Substring($_.IndexOf('VFCHECK|')) })
   $failed = @($checks | Where-Object { $_ -like 'VFCHECK|FAIL|*' })
   $failed | ForEach-Object { Write-Host $_ -ForegroundColor Red }
   $end = $checks | Where-Object { $_ -like 'VFCHECK|END|*' } | Select-Object -Last 1
   if (-not $end) { throw "$Platform self-test did not finish (no VFCHECK|END line)." }
   if ($failed.Count -gt 0) { throw "$Platform self-test failed: $end" }
   Write-Host "$Platform self-test passed: $end"
}

# ── Mac over SSH ─────────────────────────────────────────────────────────────────────────────────────────
$macHost = $null
$macKey = "$env:VF_MAC_SSH_KEY" -replace '\\', '/'
$macRepo = '~/repos/vf-verify.git'
$macTree = '~/repos/vf-verify-wt'

function Find-Mac {
   if (-not $env:VF_MAC_USER -or -not $env:VF_MAC_HOSTS -or -not $env:VF_MAC_SSH_KEY) {
      throw 'Set VF_MAC_USER, VF_MAC_HOSTS and VF_MAC_SSH_KEY (for example in scripts/verify-local.local.ps1).'
   }
   foreach ($candidate in $env:VF_MAC_HOSTS -split ',') {
      $candidate = $candidate.Trim()
      $client = [Net.Sockets.TcpClient]::new()
      try { if ($client.ConnectAsync($candidate, 22).Wait(3000)) { return $candidate } } catch { } finally { $client.Close() }
   }
   throw "The Mac does not answer on port 22 at $($env:VF_MAC_HOSTS)."
}

function Get-SshOptions {
   @('-i', $macKey, '-o', 'BatchMode=yes', '-o', 'StrictHostKeyChecking=accept-new', '-o', 'ConnectTimeout=10', '-o', 'ServerAliveInterval=30')
}

# Runs a zsh script on the Mac, by default in its checkout of the merge (base64 keeps the quoting intact).
function Invoke-Mac([string]$Script, [switch]$NoCd) {
   $prefix = "set -euo pipefail`nexport JAVA_HOME=`$(/usr/libexec/java_home -v 17) ANDROID_HOME=`$HOME/Library/Android/sdk`nexport DOTNET_NOLOGO=1 DOTNET_CLI_TELEMETRY_OPTOUT=1`n"
   if (-not $NoCd) { $prefix += "cd $macTree`n" }
   $text = ($prefix + $Script) -replace "`r`n", "`n"
   $b64 = [Convert]::ToBase64String([Text.Encoding]::UTF8.GetBytes($text))
   $sshOptions = Get-SshOptions
   & ssh @sshOptions "$($env:VF_MAC_USER)@$macHost" "echo $b64 | base64 -d | zsh -l -s"
   Assert-Exit 'The Mac step'
}

# ── 1. Branch ────────────────────────────────────────────────────────────────────────────────────────────
Invoke-Step 'Branch is clean' {
   $script:branch = (git -C $repo rev-parse --abbrev-ref HEAD).Trim(); Assert-Exit 'git rev-parse'
   if ($branch -in 'HEAD', 'main') { throw "Run it on a feature branch (current: $branch)." }
   $dirty = git -C $repo status --porcelain --untracked-files=no; Assert-Exit 'git status'
   if ($dirty) { throw "Commit or stash the changes first:`n$($dirty -join "`n")" }
   git -C $repo fetch --quiet origin; Assert-Exit 'git fetch'
   $script:base = (git -C $repo rev-parse origin/main).Trim(); Assert-Exit 'git rev-parse origin/main'
   $script:head = (git -C $repo rev-parse HEAD).Trim(); Assert-Exit 'git rev-parse HEAD'
   Write-Host "branch $branch, head $head, origin/main $base"
}

# ── 2. Conflicts ─────────────────────────────────────────────────────────────────────────────────────────
Invoke-Step 'Merges into origin/main without conflicts' {
   git -C $repo merge-base --is-ancestor $base $head
   if ($LASTEXITCODE -eq 0) {
      $script:merge = $head
      Write-Host 'The branch already contains origin/main.'
      return
   }
   $out = @(git -C $repo merge-tree --write-tree --name-only $head $base)
   if ($LASTEXITCODE -eq 1) { throw "Conflicts with origin/main:`n$(($out | Select-Object -Skip 1) -join "`n")" }
   Assert-Exit 'git merge-tree'
   # Same parent order as GitHub's merge commit: main first, then the branch.
   $script:merge = (git -C $repo commit-tree $out[0] -p $base -p $head -m "Local verification of $branch").Trim()
   Assert-Exit 'git commit-tree'
   Write-Host "Testing the merge $merge"
}

# ── 3. Version guard (same rule as .github/workflows/version-guard.yml) ──────────────────────────────────
Invoke-Step 'Version bumped when package files change' {
   $changed = git -C $repo diff --name-only $base $head; Assert-Exit 'git diff'
   $packageFiles = @($changed | Where-Object { $_ -match '^(Plugin\.VariableFont/|README\.md$|LICENSE$)' })
   if ($packageFiles.Count -eq 0) { Write-Host 'No package-affecting files changed.'; return }
   $versionDiff = git -C $repo diff $base $head -- Plugin.VariableFont/Plugin.VariableFont.csproj; Assert-Exit 'git diff'
   if (-not ($versionDiff | Where-Object { $_ -match '^[+-].*<Version>.*</Version>' })) {
      throw "Package files changed without a <Version> bump in Plugin.VariableFont/Plugin.VariableFont.csproj:`n$($packageFiles -join "`n")"
   }
   Write-Host 'Package version bump detected.'
}

# ── 4. Windows ───────────────────────────────────────────────────────────────────────────────────────────
# A persistent worktree next to the repository keeps bin/obj between runs.
$worktree = Join-Path (Split-Path $repo) "$(Split-Path $repo -Leaf).verify"

Invoke-Step 'Windows: prepare the worktree' {
   if (Test-Path $worktree) {
      git -C $worktree checkout --quiet --detach --force $merge; Assert-Exit 'git checkout'
      git -C $worktree clean -ffdq; Assert-Exit 'git clean'
   }
   else {
      git -C $repo worktree add --quiet --detach $worktree $merge; Assert-Exit 'git worktree add'
   }
}

Push-Location $worktree
try {
   Invoke-Step 'Windows: restore' {
      dotnet restore Plugin.VariableFont.slnx --nologo -v q; Assert-Exit 'dotnet restore'
   }
   Invoke-Step 'Windows: unit tests' {
      dotnet test tests/Plugin.VariableFont.Tests.Unit --no-restore --nologo -v q; Assert-Exit 'Unit tests'
   }
   Invoke-Step 'Windows: integration tests' {
      dotnet test tests/Plugin.VariableFont.Tests.Integration --no-restore --nologo -v q; Assert-Exit 'Integration tests'
   }
   Invoke-Step 'Windows: rendering tests' {
      dotnet test tests/Plugin.VariableFont.Tests.Windows --nologo -v q; Assert-Exit 'Windows rendering tests'
   }

   if ($Devices) {
      Invoke-Step 'Android emulator: on-device self-test' {
         $adbCommand = Get-Command adb -ErrorAction SilentlyContinue
         $adb = if ($adbCommand) { $adbCommand.Source } else {
            @($env:ANDROID_HOME, $env:ANDROID_SDK_ROOT, "${env:ProgramFiles(x86)}\Android\android-sdk", "$env:LOCALAPPDATA\Android\Sdk") |
               Where-Object { $_ } | ForEach-Object { Join-Path $_ 'platform-tools\adb.exe' } |
               Where-Object { Test-Path $_ } | Select-Object -First 1
         }
         if (-not $adb) { throw 'adb not found: add platform-tools to PATH or set ANDROID_HOME.' }
         Set-Alias adb $adb -Scope Script
         $serial = if ($env:VF_ANDROID_SERIAL) { $env:VF_ANDROID_SERIAL } else { 'emulator-5554' }
         $state = adb -s $serial get-state 2>$null
         if ("$state".Trim() -ne 'device') { throw "No running emulator $serial (adb get-state: $state)." }
         $abi = "$(adb -s $serial shell getprop ro.product.cpu.abi)".Trim()
         $rid = if ($abi -eq 'arm64-v8a') { 'android-arm64' } else { 'android-x64' }
         dotnet build tests/Plugin.VariableFont.TestHost -f net10.0-android --nologo -v q '-p:VFSelfTest=true' `
            '-p:EmbedAssembliesIntoApk=true' "-p:RuntimeIdentifier=$rid"
         Assert-Exit 'Android self-test build'
         $apk = Get-ChildItem tests/Plugin.VariableFont.TestHost/bin/Debug/net10.0-android -Recurse -Filter '*-Signed.apk' |
            Sort-Object LastWriteTime -Descending | Select-Object -First 1
         if (-not $apk) { throw 'Signed APK not found.' }
         # Replacing the app needs room for both copies, and incremental installs leave files behind: remove the
         # old app and the leftovers first so a nearly full emulator still takes the new build.
         adb -s $serial uninstall com.rafacodes.plugin.variablefont.testhost 2>&1 | Out-Null
         adb -s $serial shell 'rm -rf /data/local/tmp/fastdeploy2 /data/local/tmp/*.apk' 2>&1 | Out-Null
         adb -s $serial install --no-incremental $apk.FullName; Assert-Exit 'adb install'
         adb -s $serial shell am force-stop $package
         adb -s $serial logcat -c; Assert-Exit 'adb logcat -c'
         adb -s $serial shell monkey -p $package -c android.intent.category.LAUNCHER 1 | Out-Null; Assert-Exit 'adb monkey'
         $deadline = (Get-Date).AddMinutes(3)
         do {
            Start-Sleep -Seconds 3
            $lines = @(adb -s $serial logcat -d | Where-Object { $_ -match 'VFCHECK\|' })
         } until (($lines -match 'VFCHECK\|END\|') -or (Get-Date) -gt $deadline)
         adb -s $serial shell am force-stop $package
         Test-SelfTest 'Android' $lines
      }
   }
}
finally { Pop-Location }

# ── 5. Mac ───────────────────────────────────────────────────────────────────────────────────────────────
Invoke-Step 'Mac: send the merge' {
   $script:macHost = Find-Mac
   Write-Host "Mac at $macHost"
   Invoke-Mac -NoCd "test -d $macRepo || git init --quiet --bare $macRepo"
   $env:GIT_SSH_COMMAND = "ssh $((Get-SshOptions) -join ' ')"
   try {
      git -C $repo push --quiet --force "$($env:VF_MAC_USER)@$($macHost):repos/vf-verify.git" "$($merge):refs/heads/verify"
      Assert-Exit 'git push to the Mac'
   }
   finally { Remove-Item Env:GIT_SSH_COMMAND }
   Invoke-Mac -NoCd @"
test -d $macTree || git clone --quiet $macRepo $macTree
cd $macTree
git fetch --quiet origin verify
git checkout --quiet --detach --force FETCH_HEAD
git clean -ffdq
test "`$(git rev-parse HEAD)" = "$merge"
"@
}

Invoke-Step 'Mac: unit and integration tests' {
   Invoke-Mac @'
dotnet restore Plugin.VariableFont.slnx -v q
dotnet test tests/Plugin.VariableFont.Tests.Unit --no-restore -v q
dotnet test tests/Plugin.VariableFont.Tests.Integration --no-restore -v q
'@
}

Invoke-Step 'Mac: test host for Android (.NET 10)' {
   Invoke-Mac 'dotnet build tests/Plugin.VariableFont.TestHost/Plugin.VariableFont.TestHost.csproj -f net10.0-android -v q'
}

Invoke-Step 'Mac: test host for iOS and Mac Catalyst (.NET 8)' {
   Invoke-Mac @'
cp global.json global.json.verify
trap 'mv -f global.json.verify global.json' EXIT
SDK8=$(dotnet --list-sdks | awk '/^8\./ { print $1 }' | tail -n1)
printf '{"sdk":{"version":"%s","rollForward":"disable"}}\n' "$SDK8" > global.json
dotnet build tests/Plugin.VariableFont.TestHost/Plugin.VariableFont.TestHost.csproj -f net8.0-ios -p:BuildNet8=true -v q
dotnet build tests/Plugin.VariableFont.TestHost/Plugin.VariableFont.TestHost.csproj -f net8.0-maccatalyst -p:BuildNet8=true -v q
'@
}

Invoke-Step 'Mac: NuGet package (build-nuget.sh)' {
   Invoke-Mac 'bash ./build-nuget.sh > /tmp/vf-verify-package.log 2>&1 || { tail -n 60 /tmp/vf-verify-package.log; exit 1; }; tail -n 3 /tmp/vf-verify-package.log'
}

# The package's net11.0 build, as a .NET 11 app gets it: the test host restores the package just built, with its own
# package folder so a package left from an earlier run with the same version is never used.
$net11Package = @'
VERSION=$(grep -m1 '<Version>' Plugin.VariableFont/Plugin.VariableFont.csproj | sed 's/.*<Version>\(.*\)<\/Version>.*/\1/' | tr -d '[:space:]')
export NUGET_PACKAGES=$HOME/.vf-verify-nuget
rm -rf "$NUGET_PACKAGES/plugin.variablefont"
cp global.json global.json.verify
trap 'mv -f global.json.verify global.json' EXIT
SDK11=$(dotnet --list-sdks | awk '/^11\./ { print $1 }' | tail -n1)
printf '{"sdk":{"version":"%s","rollForward":"disable"}}\n' "$SDK11" > global.json
NET11=(-p:VFTestTfm=net11.0 "-p:VFPackageVersion=$VERSION" "-p:RestoreAdditionalProjectSources=$PWD/Plugin.VariableFont/bin/Release")

'@

Invoke-Step 'Mac: test host for Android, iOS and Mac Catalyst (.NET 11, from the package)' {
   Invoke-Mac ($net11Package + @'
for TFM in net11.0-android net11.0-ios net11.0-maccatalyst; do
  dotnet build tests/Plugin.VariableFont.TestHost/Plugin.VariableFont.TestHost.csproj -f $TFM "${NET11[@]}" -v q
done
# Each platform restored the package's own net11.0 build.
python3 -c '
import json, sys
targets = json.load(open("tests/Plugin.VariableFont.TestHost/obj/project.assets.json"))["targets"]
for tfm in ("net11.0-android", "net11.0-ios", "net11.0-maccatalyst"):
    lib = next(k for k in targets[tfm] if k.startswith("Plugin.VariableFont/"))
    dll = list(targets[tfm][lib]["compile"])[0]
    print(tfm, "->", dll)
    if not dll.startswith(f"lib/{tfm}/"):
        sys.exit(f"{tfm} restored {dll}")'
'@)
}

if ($Devices) {
   Invoke-Step 'Mac Catalyst: on-device self-test' {
      $xcode = if ($env:VF_MAC_XCODE_NET10) { $env:VF_MAC_XCODE_NET10 } else { '/Applications/Xcode-26.6.0.app' }
      $out = Invoke-Mac ("export DEVELOPER_DIR='$xcode/Contents/Developer'`n" + @'
APP=tests/Plugin.VariableFont.TestHost/bin/Debug/net10.0-maccatalyst/maccatalyst-arm64/Plugin.VariableFont.TestHost.app
LOG=/tmp/vf-verify-maccatalyst.log
dotnet build tests/Plugin.VariableFont.TestHost -f net10.0-maccatalyst -p:VFSelfTest=true -p:RuntimeIdentifier=maccatalyst-arm64 -v q >&2
pkill -f 'Plugin.VariableFont.TestHost.app/Contents/MacOS' || true
rm -f $LOG
open -n --stdout $LOG --stderr $LOG "$APP" < /dev/null
for i in {1..60}; do grep -q 'VFCHECK|END|' $LOG 2>/dev/null && break; sleep 2; done
pkill -f 'Plugin.VariableFont.TestHost.app/Contents/MacOS' || true
grep 'VFCHECK|' $LOG || true
'@)
      Test-SelfTest 'Mac Catalyst' $out
   }

   Invoke-Step 'Mac Catalyst: on-device self-test (.NET 11, from the package)' {
      $out = Invoke-Mac ($net11Package + @'
APP=tests/Plugin.VariableFont.TestHost/bin/Debug/net11.0-maccatalyst/maccatalyst-arm64/Plugin.VariableFont.TestHost.app
LOG=/tmp/vf-verify-maccatalyst-net11.log
dotnet build tests/Plugin.VariableFont.TestHost -f net11.0-maccatalyst "${NET11[@]}" -p:VFSelfTest=true -p:RuntimeIdentifier=maccatalyst-arm64 -v q >&2
pkill -f 'Plugin.VariableFont.TestHost.app/Contents/MacOS' || true
rm -f $LOG
open -n --stdout $LOG --stderr $LOG "$APP" < /dev/null
for i in {1..60}; do grep -q 'VFCHECK|END|' $LOG 2>/dev/null && break; sleep 2; done
pkill -f 'Plugin.VariableFont.TestHost.app/Contents/MacOS' || true
grep 'VFCHECK|' $LOG || true
'@)
      Test-SelfTest 'Mac Catalyst (.NET 11)' $out
   }
}

if ($Devices) {
   Invoke-Step 'iOS: on-device self-test (iPhone, or the simulator)' {
      $xcode = if ($env:VF_MAC_XCODE_NET10) { $env:VF_MAC_XCODE_NET10 } else { '/Applications/Xcode-26.6.0.app' }
      $header = "export DEVELOPER_DIR='$xcode/Contents/Developer'`nBUNDLE=$package`n" +
         "SIGN_KEY='$($env:VF_IOS_CODESIGN_KEY)'`nKEYCHAIN_FILE='$($env:VF_MAC_KEYCHAIN_PASSWORD_FILE)'`n"
      $out = Invoke-Mac ($header + @'
LOG=/tmp/vf-verify-ios.log
rm -f $LOG

# A physical iPhone connected to the Mac (cable or network) with developer mode on.
IPHONE=""
if [ -n "$SIGN_KEY" ] && xcrun devicectl list devices --json-output /tmp/vf-verify-devices.json > /dev/null 2>&1; then
  IPHONE=$(python3 -c '
import json
for d in json.load(open("/tmp/vf-verify-devices.json"))["result"]["devices"]:
    h, c, p = d.get("hardwareProperties", {}), d.get("connectionProperties", {}), d.get("deviceProperties", {})
    if h.get("platform") == "iOS" and h.get("reality") == "physical" and c.get("transportType") in ("wired", "localNetwork") \
            and c.get("pairingState") == "paired" and p.get("developerModeStatus") == "enabled":
        print(h["udid"]); break')
fi

if [ -n "$IPHONE" ]; then
  echo "iPhone $IPHONE connected: running the self-test on it." >&2
  APP=tests/Plugin.VariableFont.TestHost/bin/Debug/net10.0-ios/ios-arm64/Plugin.VariableFont.TestHost.app
  if [ -n "$KEYCHAIN_FILE" ]; then
    security unlock-keychain -p "$(cat "${KEYCHAIN_FILE/#\~/$HOME}")" ~/Library/Keychains/login.keychain-db
  fi
  # A build server started before the keychain was unlocked cannot sign (errSecInternalComponent).
  dotnet build-server shutdown > /dev/null 2>&1 || true
  dotnet build tests/Plugin.VariableFont.TestHost -f net10.0-ios -p:VFSelfTest=true -p:RuntimeIdentifier=ios-arm64 \
    "-p:CodesignKey=$SIGN_KEY" "-p:CodesignProvision=iOS Team Provisioning Profile: *" -nodeReuse:false -v q >&2
  xcrun devicectl device install app --device "$IPHONE" "$APP" > /dev/null
  perl -e 'alarm 180; exec @ARGV' xcrun devicectl device process launch --console --terminate-existing \
    --device "$IPHONE" "$BUNDLE" < /dev/null > $LOG 2>&1 &
  PID=$!
  for i in {1..80}; do grep -q 'VFCHECK|END|' $LOG 2>/dev/null && break; sleep 2; done
  kill $PID 2>/dev/null || true
  grep -q 'VFCHECK|' $LOG || { echo 'No output from the iPhone (is it unlocked?):' >&2; tail -n 20 $LOG >&2; }
else
  echo "No iPhone connected: running the self-test on the iOS simulator." >&2
  APP=tests/Plugin.VariableFont.TestHost/bin/Debug/net10.0-ios/iossimulator-arm64/Plugin.VariableFont.TestHost.app
  dotnet build tests/Plugin.VariableFont.TestHost -f net10.0-ios -p:VFSelfTest=true -p:RuntimeIdentifier=iossimulator-arm64 -v q >&2
  # An iPhone simulator on the newest plain iOS runtime (iOS-<major>-<minor>, not a device-specific one) that is
  # not newer than this Xcode's simulator SDK; plain "iPhone <number>" models first.
  SDK=$(xcrun --sdk iphonesimulator --show-sdk-version)
  UDID=$(xcrun simctl list devices available -j | python3 -c '
import json, re, sys
sdk = [int(p) for p in sys.argv[1].split(".")[:2]]
devices = json.load(sys.stdin)["devices"]
runtimes = []
for key in devices:
    match = re.search(r"\.iOS-(\d+)-(\d+)$", key)
    if match and [int(match[1]), int(match[2])] <= sdk:
        runtimes.append(([int(match[1]), int(match[2])], key))
for _, key in sorted(runtimes, reverse=True):
    phones = [d for d in devices[key] if d["name"].startswith("iPhone")]
    phones.sort(key=lambda d: re.fullmatch(r"iPhone \d+", d["name"]) is None)
    if phones:
        print(phones[0]["udid"]); break' "$SDK")
  if [ -z "$UDID" ]; then echo "No iPhone simulator for iOS $SDK or older." >&2; exit 1; fi
  BOOTED=0
  if ! xcrun simctl list devices | grep "$UDID" | grep -q Booted; then xcrun simctl boot "$UDID"; BOOTED=1; fi
  xcrun simctl bootstatus "$UDID" -b > /dev/null
  xcrun simctl install "$UDID" "$APP"
  perl -e 'alarm 180; exec @ARGV' xcrun simctl launch --console-pty --terminate-running-process "$UDID" "$BUNDLE" < /dev/null > $LOG 2>&1 &
  PID=$!
  for i in {1..80}; do grep -q 'VFCHECK|END|' $LOG 2>/dev/null && break; sleep 2; done
  kill $PID 2>/dev/null || true
  xcrun simctl terminate "$UDID" "$BUNDLE" 2>/dev/null || true
  if [ $BOOTED = 1 ]; then xcrun simctl shutdown "$UDID" || true; fi
fi
grep 'VFCHECK|' $LOG || true
'@)
      Test-SelfTest 'iOS' $out
   }
}

Write-Host ''
Show-Summary

# ── 7. Push and mark as verified ─────────────────────────────────────────────────────────────────────────
if ($NoPush) {
   Write-Host 'All checks passed. -NoPush: the branch was not pushed and no status was created.' -ForegroundColor Green
   exit 0
}

$current = (git -C $repo rev-parse HEAD).Trim()
if ($current -ne $head) { Write-Host "HEAD moved during the verification ($head -> $current); run it again." -ForegroundColor Red; exit 1 }

git -C $repo push --quiet --set-upstream origin "$($branch):refs/heads/$branch"; Assert-Exit 'git push'
$slug = (gh repo view --json nameWithOwner --jq .nameWithOwner).Trim(); Assert-Exit 'gh repo view'
$description = "Full test suite passed locally on the merge with main $base"
gh api --silent "repos/$slug/statuses/$head" -f state=success -f "context=$context" -f "description=$description"
Assert-Exit 'gh api statuses'
Write-Host "Pushed $branch and marked $head as verified against main $base." -ForegroundColor Green
