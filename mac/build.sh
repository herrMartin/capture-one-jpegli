#!/bin/bash
# SPDX-License-Identifier: GPL-3.0-only
set -euo pipefail
cd "$(dirname "$0")"
bash prepare.sh
cd build
export MACOSX_DEPLOYMENT_TARGET=13.0
old="old/JPEGli Setup.app/Contents/Resources/JPEGli.app/Contents"
clang -arch arm64 -fobjc-arc -O3 -Wall -Werror -c ../MetalEngine.m -o MetalEngine.o
common=(-swift-version 5 -parse-as-library -O -whole-module-optimization -import-objc-header ../Codec.h ../Language.swift ../Engine.swift ../Preset.swift Codec.o MetalEngine.o webp-build/libwebp.a webp-build/libsharpyuv.a -framework Accelerate -framework Metal -framework Foundation)
bundle(){
  local path="$1/Contents" id="$2" name="$3" doctypes="" services=""
  mkdir -p "$path/MacOS" "$path/Resources"
  cp JPEGli.icns ../../LICENSE ../../NOTICE.txt "$path/Resources/"
  if [[ "$id" == local.c1jpegli.app ]]; then
    doctypes='<key>CFBundleDocumentTypes</key><array><dict><key>CFBundleTypeRole</key><string>Viewer</string><key>LSHandlerRank</key><string>Alternate</string><key>LSItemContentTypes</key><array><string>public.jpeg</string><string>public.tiff</string><string>public.png</string><string>org.webmproject.webp</string></array></dict></array>'
    services='<key>NSServices</key><array><dict>
      <key>NSMenuItem</key><dict><key>default</key><string>Export with JPEGli</string></dict>
      <key>NSMessage</key><string>exportImages</string>
      <key>NSPortName</key><string>JPEGli</string>
      <key>NSSendTypes</key><array><string>NSFilenamesPboardType</string><string>public.file-url</string></array>
      <key>NSSendFileTypes</key><array><string>public.jpeg</string><string>public.tiff</string><string>public.png</string><string>org.webmproject.webp</string></array>
      <key>NSRequiredContext</key><dict/>
    </dict></array>'
  elif [[ "$id" == local.c1jpegli.export ]];then
    doctypes='<key>CFBundleDocumentTypes</key><array><dict><key>CFBundleTypeRole</key><string>Viewer</string><key>LSHandlerRank</key><string>Alternate</string><key>LSItemContentTypes</key><array><string>public.tiff</string></array></dict></array>'
  fi
  cat > "$path/Info.plist" <<EOF
<?xml version="1.0" encoding="UTF-8"?>
<plist version="1.0"><dict>
<key>CFBundleIdentifier</key><string>$id</string>
<key>CFBundleDevelopmentRegion</key><string>en</string>
<key>CFBundleLocalizations</key><array><string>de</string><string>en</string></array>
<key>CFBundleName</key><string>$name</string>
<key>CFBundlePackageType</key><string>APPL</string>
<key>CFBundleExecutable</key><string>JPEGli</string>
<key>CFBundleVersion</key><string>1501</string>
<key>CFBundleShortVersionString</key><string>1.5.0</string>
<key>CFBundleIconFile</key><string>JPEGli</string>
<key>LSMinimumSystemVersion</key><string>13.0</string>
$doctypes
$services
</dict></plist>
EOF
}

setup="JPEGli Setup.app"
bundle "$setup" local.c1jpegli.setup "JPEGli Setup"
cp ../Setup.swift main.swift
swiftc -target arm64-apple-macosx13.0 -swift-version 5 -O ../Language.swift ../CaptureOneMenu.swift main.swift -o "$setup/Contents/MacOS/JPEGli"
/usr/bin/osacompile -o "$setup/Contents/Resources/CaptureOneMenu.scpt" ../CaptureOneMenu.applescript
test -s "$setup/Contents/Resources/CaptureOneMenu.scpt"
swiftc -target arm64-apple-macosx13.0 "${common[@]}" ../App.swift ../Interface.swift -o JPEGli
for name in "JPEGli" "JPEGli Export";do
  app="$setup/Contents/Resources/$name.app"
  id=local.c1jpegli.app
  if [[ $name == "JPEGli Export" ]];then id=local.c1jpegli.export;fi
  bundle "$app" "$id" "$name"
  cp JPEGli "$app/Contents/MacOS/"
  res="$app/Contents/Resources"
  ditto "$old/Resources" "$res"
  cp JPEGli.icns "$res/"
  ditto "$old/Frameworks" "$app/Contents/Frameworks"
  if [[ "$name" == "JPEGli" ]]; then
    mkdir -p "$res/de.lproj" "$res/en.lproj"
    echo '"Export with JPEGli" = "Mit JPEGli exportieren";' > "$res/de.lproj/ServicesMenu.strings"
    echo '"Export with JPEGli" = "Export with JPEGli";' > "$res/en.lproj/ServicesMenu.strings"
    plutil -lint "$res/de.lproj/ServicesMenu.strings" "$res/en.lproj/ServicesMenu.strings"
  fi
  cp avifenc avifdec ../../AVIF-NOTICES.txt "$res/"
  cp webp/COPYING "$res/WebP-COPYING.txt"
  cp webp/PATENTS "$res/WebP-PATENTS.txt"
  plutil -lint "$app/Contents/Info.plist"
  for exe in "$res/avifenc" "$res/avifdec" "$res/cjpegli" "$app/Contents/MacOS/JPEGli"; do
    lipo "$exe" -verify_arch arm64
    if otool -L "$exe" | grep -E '/opt/homebrew|/usr/local|@rpath'; then echo 'Non-system dylib';exit 1;fi
  done
  codesign --force --deep --sign - "$app"
done
codesign --force --deep --sign - "$setup"
codesign --verify --deep --strict "$setup"
if [[ "${CROSS_COMPILE:-0}" == 1 ]]; then
  # The shipping package is arm64. Run UI, settings, TIFF and CPU fallback
  # checks in a separate host-only copy. The external encoders are arm64.
  echo "Cross-build only. Full export tests require an arm64 host."
  lipo "$setup/Contents/MacOS/JPEGli" -verify_arch arm64
  ditto "$setup/Contents/Resources/JPEGli.app" HostChecks.app
  clang -O3 -Wall -Werror -Iwebp/src -c ../Codec.c -o HostCodec.o
  clang -fobjc-arc -O3 -Wall -Werror -c ../MetalEngine.m -o HostMetal.o
  swiftc -swift-version 5 -parse-as-library -O -whole-module-optimization -import-objc-header ../Codec.h \
    -D TESTS -D CROSS_HOST ../Language.swift ../Engine.swift ../Preset.swift ../App.swift ../Interface.swift \
    ../MetalChecks.swift ../Checks.swift HostCodec.o HostMetal.o webp-host/libwebp.a webp-host/libsharpyuv.a \
    -framework Accelerate -framework Metal -framework Foundation -o HostChecks.app/Contents/MacOS/JPEGli
  codesign --force --deep --sign - HostChecks.app
  HostChecks.app/Contents/MacOS/JPEGli
elif [[ "${CI:-}" == true || "${RUN_TESTS:-}" == 1 ]]; then
  # Benchmark exactly the original conversion function, using the same
  # generated inputs, encoder, ExifTool and machine as the current version.
  curl -fsSL --retry 3 https://raw.githubusercontent.com/herrMartin/capture-one-jpegli/a760ef42b82a5ee18085c7166ad93bf72bc2df9f/mac/App.swift -o previous.swift
  test "$(git hash-object previous.swift)" = a25a22992d420ff04964936895612f3be3bccc11
  sed '/^final class Model/,$d' previous.swift > main.swift
  cat >> main.swift <<'SWIFT'
let t=ProcessInfo.processInfo.systemUptime
for path in CommandLine.arguments.dropFirst() {
    try autoreleasepool {_ = try convert(URL(fileURLWithPath:path),85,nil,"-baseline",false,false)}
}
print("BENCH 1.1.0 JPG 16 photos, \(ProcessInfo.processInfo.systemUptime-t) s")
SWIFT
  ditto "$setup/Contents/Resources/JPEGli.app" Checks.app
  tools=Checks.app/Contents/MacOS
  swiftc -swift-version 5 -O main.swift -o "$tools/Baseline"
  swiftc "${common[@]}" -D TESTS ../App.swift ../Interface.swift ../MetalChecks.swift ../Checks.swift -o "$tools/JPEGli"
  codesign --force --deep --sign - Checks.app
  report=$("$setup/Contents/Resources/JPEGli.app/Contents/MacOS/JPEGli" --preset-read)
  test "$(printf '%s\n' "$report" | wc -l | tr -d ' ')" = 15
  printf '%s\n' "$report" | tail -n 1 | grep -Eq '^[012]$'
  "$tools/JPEGli"
fi
ditto -c -k --keepParent "$setup" JPEGli-Apple-Silicon-1.5.0.zip
shasum -a 256 JPEGli-Apple-Silicon-1.5.0.zip

