#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")"
bash prepare.sh
cd build
export MACOSX_DEPLOYMENT_TARGET=13.0
old="old/JPEGli Setup.app/Contents/Resources/JPEGli.app/Contents"
common=(-swift-version 5 -parse-as-library -O -whole-module-optimization -import-objc-header ../Codec.h ../Engine.swift Codec.o webp-build/libwebp.a webp-build/libsharpyuv.a -framework Accelerate)
bundle(){
  local path="$1/Contents" id="$2" name="$3" doctypes="" services=""
  mkdir -p "$path/MacOS" "$path/Resources"
  cp JPEGli.icns "$path/Resources/"
  if [[ "$id" == local.c1jpegli.app ]]; then
    doctypes='<key>CFBundleDocumentTypes</key><array><dict><key>CFBundleTypeRole</key><string>Viewer</string><key>LSHandlerRank</key><string>Alternate</string><key>LSItemContentTypes</key><array><string>public.jpeg</string><string>public.tiff</string><string>public.png</string><string>org.webmproject.webp</string></array></dict></array>'
    services='<key>NSServices</key><array><dict>
      <key>NSMenuItem</key><dict><key>default</key><string>Mit JPEGli exportieren</string></dict>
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
<key>CFBundleName</key><string>$name</string>
<key>CFBundlePackageType</key><string>APPL</string>
<key>CFBundleExecutable</key><string>JPEGli</string>
<key>CFBundleVersion</key><string>1201</string>
<key>CFBundleShortVersionString</key><string>1.2.0</string>
<key>CFBundleIconFile</key><string>JPEGli</string>
<key>LSMinimumSystemVersion</key><string>13.0</string>
$doctypes
$services
</dict></plist>
EOF
}

setup="JPEGli Setup.app"
bundle "$setup" local.c1jpegli.setup "JPEGli Setup"
swiftc -swift-version 5 -O ../Setup.swift -o "$setup/Contents/MacOS/JPEGli"
swiftc "${common[@]}" ../App.swift -o JPEGli
for name in "JPEGli" "JPEGli Export";do
  app="$setup/Contents/Resources/$name.app"
  id=local.c1jpegli.app
  if [[ $name == "JPEGli Export" ]];then id=local.c1jpegli.export;fi
  bundle "$app" "$id" "$name"
  cp JPEGli "$app/Contents/MacOS/"
  res="$app/Contents/Resources"
  ditto "$old/Resources" "$res"
  ditto "$old/Frameworks" "$app/Contents/Frameworks"
  cp webp/COPYING "$res/WebP-COPYING.txt"
  cp webp/PATENTS "$res/WebP-PATENTS.txt"
  plutil -lint "$app/Contents/Info.plist"
  for exe in "$res/cjpegli" "$app/Contents/MacOS/JPEGli"; do
    lipo "$exe" -verify_arch arm64
    if otool -L "$exe" | grep -E '/opt/homebrew|/usr/local|@rpath'; then echo 'Non-system dylib';exit 1;fi
  done
  codesign --force --deep --sign - "$app"
done
codesign --force --deep --sign - "$setup"
codesign --verify --deep --strict "$setup"
ditto -c -k --keepParent "$setup" JPEGli-Apple-Silicon-1.2.0.zip

