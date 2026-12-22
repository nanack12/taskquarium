#!/bin/bash
# Builds Taskquarium.app (unsigned, ad-hoc signed) on macOS. Output: macos/dist/Taskquarium.app
set -euo pipefail
cd "$(dirname "$0")/.."
version=$(sed -n 's/.*AssemblyInformationalVersion("\([0-9][0-9.]*\)").*/\1/p' ../src/AssemblyInfo.cs)
if [[ ! "$version" =~ ^[0-9]+\.[0-9]+\.[0-9]+$ ]]; then
  echo "Invalid Taskquarium release version: $version" >&2
  exit 1
fi
swift build -c release --arch arm64 --arch x86_64
BIN_DIR="$(swift build -c release --arch arm64 --arch x86_64 --show-bin-path)"
APP="dist/Taskquarium.app"
rm -rf "$APP"
mkdir -p "$APP/Contents/MacOS" "$APP/Contents/Resources"
cp "$BIN_DIR/Taskquarium" "$APP/Contents/MacOS/Taskquarium"
cp -R "$BIN_DIR/Taskquarium_Taskquarium.bundle" "$APP/Contents/Resources/"
cat > "$APP/Contents/Info.plist" <<PLIST
<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0"><dict>
  <key>CFBundleName</key><string>Taskquarium</string>
  <key>CFBundleIdentifier</key><string>com.taskquarium.mac</string>
  <key>CFBundleExecutable</key><string>Taskquarium</string>
  <key>CFBundlePackageType</key><string>APPL</string>
  <key>CFBundleShortVersionString</key><string>$version</string>
  <key>CFBundleVersion</key><string>$version</string>
  <key>LSMinimumSystemVersion</key><string>13.0</string>
  <key>LSUIElement</key><true/>
  <key>NSHighResolutionCapable</key><true/>
</dict></plist>
PLIST
codesign --force --deep --sign - "$APP"
echo "Built $PWD/$APP"
