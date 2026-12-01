#!/bin/bash
set -e
cd "$(dirname "$0")"

PROJECT="Plugin.VariableFont/Plugin.VariableFont.csproj"
ROOT="$(pwd)"
OUTPUT="$ROOT/Plugin.VariableFont/bin/Release"
VERSION=$(grep -m1 '<Version>' "$PROJECT" | sed 's/.*<Version>\(.*\)<\/Version>.*/\1/' | tr -d '[:space:]')
NUPKG="$OUTPUT/Plugin.VariableFont.$VERSION.nupkg"
SDK8_VERSION="8.0.428"

echo "==> Building Plugin.VariableFont v$VERSION"

# ── Step 1: Build net8.0 targets with .NET 8 SDK ──────────────────────────────
echo ""
echo "[1/3] Building net8.0 targets with .NET $SDK8_VERSION SDK..."
# The repository's global.json pins the .NET 10 SDK; swap it for an SDK 8 pin during
# this step and always put it back, even if the build fails.
cp global.json global.json.sdk10
trap 'mv -f global.json.sdk10 global.json 2>/dev/null || true' EXIT
echo "{\"sdk\":{\"version\":\"$SDK8_VERSION\",\"rollForward\":\"disable\"}}" > global.json

dotnet build "$PROJECT" -c Release \
  -p:EnableWindowsTargeting=true \
  -p:BuildNet8=true \
  --nologo -v:m

mv -f global.json.sdk10 global.json
trap - EXIT
echo "      net8.0 build complete."

# ── Step 2: Pack net9.0 + net10.0 with .NET 10 SDK ───────────────────────────
echo ""
echo "[2/3] Packing net9.0 + net10.0 targets with .NET 10 SDK..."
dotnet pack "$PROJECT" -c Release \
  -p:EnableWindowsTargeting=true \
  --nologo -v:m
echo "      Pack complete: $NUPKG"

# ── Step 3: Inject net8.0 DLLs into the nupkg ────────────────────────────────
echo ""
echo "[3/3] Injecting net8.0 DLLs into package..."
TEMP=$(mktemp -d)
cp "$NUPKG" "$TEMP/package.nupkg"
pushd "$TEMP" > /dev/null

unzip -q package.nupkg -d extracted

# Discover actual net8 output folders (name includes platform version from workload)
for TFM_DIR in "$OUTPUT"/net8.0-*/; do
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

# Update the embedded .nuspec to add net8 dependency groups
NUSPEC=$(find extracted -maxdepth 1 -name "*.nuspec" | head -1)
python3 - "$NUSPEC" "$OUTPUT" "$ROOT/$PROJECT" << 'PYEOF'
import sys, os, glob, re
from xml.etree import ElementTree as ET

nuspec_path, output_dir, project_path = sys.argv[1], sys.argv[2], sys.argv[3]

# Versions the net8 targets are compiled against: the PackageReferences conditioned on net8.0 in the csproj.
project = ET.parse(project_path).getroot()
net8_versions = {
    ref.get('Include'): ref.get('Version')
    for ref in project.iter('PackageReference')
    if 'net8.0' in (ref.get('Condition') or '') and ref.get('Include') and ref.get('Version')
}
NS = 'http://schemas.microsoft.com/packaging/2013/05/nuspec.xsd'
ET.register_namespace('', NS)

tree = ET.parse(nuspec_path)
root = tree.getroot()
deps = root.find(f'.//{{{NS}}}dependencies')

# Discover net8 lib dirs that were actually copied
lib_tfms = [
    os.path.basename(d).replace('windows10.0.19041.0', 'windows10.0.19041')
    for d in glob.glob(f'{output_dir}/net8.0-*')
    if os.path.exists(os.path.join(d, 'Plugin.VariableFont.dll'))
]

# Use first net9 group as dependency template
template_deps = []
for g in deps.findall(f'{{{NS}}}group'):
    if 'net9.0' in g.get('targetFramework', ''):
        template_deps = list(g)
        break

for tfm in lib_tfms:
    lib_tfm = tfm.replace('net8.0-', '')
    # Map platform version: android34.0 -> android34.0, ios17.2 -> ios17.2, etc.
    # Use the actual folder name as the nuspec TFM
    group = ET.Element(f'{{{NS}}}group')
    group.set('targetFramework', tfm)
    for dep in template_deps:
        new_dep = ET.SubElement(group, dep.tag)
        new_dep.attrib.update(dep.attrib)
        # The net8 build needs the version it was compiled against (a lower minimum would let apps restore a
        # MAUI 8 release that lacks APIs the library uses).
        dep_id = new_dep.get('id')
        if dep_id not in net8_versions:
            sys.exit(f'No net8.0 PackageReference for {dep_id} in {project_path}')
        new_dep.set('version', net8_versions[dep_id])
    deps.insert(0, group)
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
