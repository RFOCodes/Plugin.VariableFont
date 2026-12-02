#!/bin/bash
set -e
cd "$(dirname "$0")"

PROJECT="Plugin.VariableFont/Plugin.VariableFont.csproj"
ROOT="$(pwd)"
OUTPUT="$ROOT/Plugin.VariableFont/bin/Release"
VERSION=$(grep -m1 '<Version>' "$PROJECT" | sed 's/.*<Version>\(.*\)<\/Version>.*/\1/' | tr -d '[:space:]')
NUPKG="$OUTPUT/Plugin.VariableFont.$VERSION.nupkg"
SDK8_VERSION="8.0.428"
SDK11_VERSION="11.0.100"
# Xcode for the net11.0 Apple targets (MAUI 11 needs Xcode 27); empty keeps the selected Xcode.
XCODE_NET11="${XCODE_NET11:-}"

echo "==> Building Plugin.VariableFont v$VERSION"

# The repository's global.json pins the .NET 10 SDK; each extra SDK step swaps it for another pin
# and always puts it back, even if the build fails.
cp global.json global.json.sdk10
trap 'mv -f global.json.sdk10 global.json 2>/dev/null || true' EXIT

# A compiler server left by one SDK can be picked up by the next one and fail with "Method not found" (CS1504),
# so every SDK switch stops the build servers first.
pin_sdk() {
  dotnet build-server shutdown > /dev/null 2>&1 || true
  echo "{\"sdk\":{\"version\":\"$1\",\"rollForward\":\"latestPatch\"}}" > global.json
}

# ── Step 1: Build net8.0 targets with .NET 8 SDK ──────────────────────────────
echo ""
echo "[1/4] Building net8.0 targets with .NET $SDK8_VERSION SDK..."
dotnet build-server shutdown > /dev/null 2>&1 || true
echo "{\"sdk\":{\"version\":\"$SDK8_VERSION\",\"rollForward\":\"disable\"}}" > global.json
dotnet build "$PROJECT" -c Release \
  -p:EnableWindowsTargeting=true \
  -p:BuildNet8=true \
  --nologo -v:m
echo "      net8.0 build complete."

# ── Step 2: Build net11.0 targets with .NET 11 SDK ────────────────────────────
echo ""
echo "[2/4] Building net11.0 targets with .NET $SDK11_VERSION SDK..."
pin_sdk "$SDK11_VERSION"
(
  if [ -n "$XCODE_NET11" ]; then export DEVELOPER_DIR="$XCODE_NET11/Contents/Developer"; fi
  dotnet build "$PROJECT" -c Release \
    -p:EnableWindowsTargeting=true \
    -p:BuildNet11=true \
    --nologo -v:m
)
echo "      net11.0 build complete."

dotnet build-server shutdown > /dev/null 2>&1 || true
cp global.json.sdk10 global.json

# ── Step 3: Pack net9.0 + net10.0 with .NET 10 SDK ───────────────────────────
echo ""
echo "[3/4] Packing net9.0 + net10.0 targets with .NET 10 SDK..."
dotnet pack "$PROJECT" -c Release \
  -p:EnableWindowsTargeting=true \
  --nologo -v:m
echo "      Pack complete: $NUPKG"

mv -f global.json.sdk10 global.json
trap - EXIT

# ── Step 4: Inject the net8.0 and net11.0 DLLs into the nupkg ────────────────
echo ""
echo "[4/4] Injecting net8.0 and net11.0 DLLs into package..."
TEMP=$(mktemp -d)
cp "$NUPKG" "$TEMP/package.nupkg"
pushd "$TEMP" > /dev/null

unzip -q package.nupkg -d extracted

# Output folders of the separately built targets (only platform targets: net10.0 serves platform-neutral projects).
for TFM_DIR in "$OUTPUT"/net8.0-*/ "$OUTPUT"/net11.0-*/; do
  [ -d "$TFM_DIR" ] || continue
  TFM=$(basename "$TFM_DIR")
  DLL="$TFM_DIR/Plugin.VariableFont.dll"
  if [ ! -f "$DLL" ]; then continue; fi

  # Normalise Windows TFM suffix for lib path (strip trailing .0)
  LIB_TFM=$(echo "$TFM" | sed 's/windows10\.0\.19041\.0/windows10.0.19041/')

  echo "      Adding lib/$LIB_TFM/Plugin.VariableFont.dll"
  mkdir -p "extracted/lib/$LIB_TFM"
  cp "$DLL" "extracted/lib/$LIB_TFM/"

  # Copy XML doc if present
  XML="$TFM_DIR/Plugin.VariableFont.xml"
  [ -f "$XML" ] && cp "$XML" "extracted/lib/$LIB_TFM/"
done

# Update the embedded .nuspec to add the net8.0 and net11.0 dependency groups
NUSPEC=$(find extracted -maxdepth 1 -name "*.nuspec" | head -1)
python3 - "$NUSPEC" "$OUTPUT" "$ROOT/$PROJECT" << 'PYEOF'
import sys, os, glob
from xml.etree import ElementTree as ET

nuspec_path, output_dir, project_path = sys.argv[1], sys.argv[2], sys.argv[3]

# Versions each injected target is compiled against: the PackageReferences conditioned on its .NET version.
project = ET.parse(project_path).getroot()
def versions_for(net):
    return {
        ref.get('Include'): ref.get('Version')
        for ref in project.iter('PackageReference')
        if net in (ref.get('Condition') or '') and ref.get('Include') and ref.get('Version')
    }

NS = 'http://schemas.microsoft.com/packaging/2013/05/nuspec.xsd'
ET.register_namespace('', NS)

tree = ET.parse(nuspec_path)
root = tree.getroot()
deps = root.find(f'.//{{{NS}}}dependencies')

# Use first net9 group as dependency template
template_deps = []
for g in deps.findall(f'{{{NS}}}group'):
    if 'net9.0' in g.get('targetFramework', ''):
        template_deps = list(g)
        break
if not template_deps:
    sys.exit('No net9.0 dependency group in the packed nuspec')

existing = {g.get('targetFramework') for g in deps.findall(f'{{{NS}}}group')}

for net, patterns in (('net8.0', ['net8.0-*']), ('net11.0', ['net11.0-*'])):
    versions = versions_for(net)
    dirs = sorted(d for p in patterns for d in glob.glob(os.path.join(output_dir, p))
                  if os.path.exists(os.path.join(d, 'Plugin.VariableFont.dll')))
    if not dirs:
        sys.exit(f'No {net} build output in {output_dir}')
    for d in dirs:
        tfm = os.path.basename(d).replace('windows10.0.19041.0', 'windows10.0.19041')
        if tfm in existing:
            continue
        group = ET.Element(f'{{{NS}}}group')
        group.set('targetFramework', tfm)
        for dep in template_deps:
            new_dep = ET.SubElement(group, dep.tag)
            new_dep.attrib.update(dep.attrib)
            # Each target needs the MAUI version it was compiled against (a lower minimum would let apps
            # restore a release that lacks APIs the library uses).
            dep_id = new_dep.get('id')
            if dep_id not in versions:
                sys.exit(f'No {net} PackageReference for {dep_id} in {project_path}')
            new_dep.set('version', versions[dep_id])
        deps.insert(0, group)
        existing.add(tfm)
        print(f'  Added dependency group: {tfm}')

tree.write(nuspec_path, xml_declaration=True, encoding='utf-8')
PYEOF

# Repack
rm package.nupkg
cd extracted && zip -qr ../package.nupkg . && cd ..
popd > /dev/null

cp "$TEMP/package.nupkg" "$NUPKG"
rm -rf "$TEMP"

echo ""
echo "Done! Package ready: $NUPKG"
echo ""
echo "To publish:"
echo "  dotnet nuget push \"$NUPKG\" --api-key <KEY> --source https://api.nuget.org/v3/index.json"
