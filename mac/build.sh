#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")"
mkdir -p build
cd build
export MACOSX_DEPLOYMENT_TARGET=13.0
if [[ $(uname -m) != arm64 ]]; then echo "Apple Silicon required"; exit 1; fi
if [[ ! -d jxl ]]; then
  git clone --depth 1 --branch v0.11.2 https://github.com/libjxl/libjxl.git jxl
fi
test "$(git -C jxl rev-parse HEAD)" = 332feb17d17311c748445f7ee75c4fb55cc38530
git -C jxl submodule update --init --recursive --depth 1 --jobs 4
cmake -S jxl -B obj -DCMAKE_POLICY_VERSION_MINIMUM=3.5 -DCMAKE_BUILD_TYPE=Release -DBUILD_TESTING=OFF -DBUILD_SHARED_LIBS=OFF -DJPEGXL_ENABLE_TOOLS=ON -DJPEGXL_ENABLE_JPEGLI=ON -DJPEGXL_ENABLE_JPEGLI_LIBJPEG=OFF -DJPEGXL_ENABLE_BENCHMARK=OFF -DJPEGXL_ENABLE_EXAMPLES=OFF -DJPEGXL_ENABLE_MANPAGES=OFF -DJPEGXL_ENABLE_DOXYGEN=OFF -DJPEGXL_ENABLE_SJPEG=OFF -DJPEGXL_ENABLE_OPENEXR=OFF -DJPEGXL_ENABLE_JNI=OFF -DJPEGXL_ENABLE_VIEWERS=OFF -DJPEGXL_ENABLE_PLUGINS=OFF -DJPEGXL_BUNDLE_LIBPNG=ON -DJPEGXL_FORCE_SYSTEM_BROTLI=OFF -DJPEGXL_FORCE_SYSTEM_HWY=OFF
cmake --build obj --target cjpegli -j 3
if [[ ! -d exif ]]; then
  git clone -q --depth 1 --branch 13.69 https://github.com/exiftool/exiftool.git exif
fi
test "$(git -C exif rev-parse HEAD)" = 1d9781837a899e285f3ee4a44929e0bfda5d1abf
mkdir -p JPEGli.iconset
for n in 16 32 128 256 512; do
  sips -z "$n" "$n" ../../Icon.png --out "JPEGli.iconset/icon_${n}x$n.png" >/dev/null
  sips -z "$((n*2))" "$((n*2))" ../../Icon.png --out "JPEGli.iconset/icon_${n}x$n@2x.png" >/dev/null
done
iconutil -c icns JPEGli.iconset
bundle(){
  local path="$1/Contents" id="$2" name="$3" doctypes=""
  mkdir -p "$path/MacOS" "$path/Resources"
  cp JPEGli.icns "$path/Resources/"
  if [[ "$id" != local.c1jpegli.setup ]]; then
    doctypes='<key>CFBundleDocumentTypes</key><array><dict><key>CFBundleTypeRole</key><string>Viewer</string><key>LSHandlerRank</key><string>Alternate</string><key>LSItemContentTypes</key><array><string>public.jpeg</string><string>public.tiff</string></array></dict></array>'
  fi
  cat > "$path/Info.plist" <<EOF
<?xml version="1.0" encoding="UTF-8"?>
<plist version="1.0"><dict>
<key>CFBundleIdentifier</key><string>$id</string>
<key>CFBundleName</key><string>$name</string>
<key>CFBundlePackageType</key><string>APPL</string>
<key>CFBundleExecutable</key><string>JPEGli</string>
<key>CFBundleVersion</key><string>1</string>
<key>CFBundleShortVersionString</key><string>1.1.0</string>
<key>CFBundleIconFile</key><string>JPEGli</string>
<key>LSMinimumSystemVersion</key><string>13.0</string>
$doctypes
</dict></plist>
EOF
}
setup="JPEGli Setup.app"
bundle "$setup" local.c1jpegli.setup "JPEGli Setup"
swiftc -swift-version 5 -O ../Setup.swift -o "$setup/Contents/MacOS/JPEGli"
swiftc -swift-version 5 -parse-as-library -O ../App.swift -o JPEGli
for name in "JPEGli" "JPEGli Export";do
  app="$setup/Contents/Resources/$name.app"
  id=local.c1jpegli.app
  if [[ $name == "JPEGli Export" ]];then id=local.c1jpegli.export;fi
  bundle "$app" "$id" "$name"
  cp JPEGli "$app/Contents/MacOS/"
  res="$app/Contents/Resources"
  cp obj/tools/cjpegli "$res/"
  # Include Homebrew's optional image readers with the app, with relative paths.
  mkdir -p "$app/Contents/Frameworks"
  while IFS= read -r dep; do
    lib=$(basename "$dep")
    case "$lib" in
      libgif*.dylib) license=jxl/third_party/giflib/COPYING ;;
      libjpeg*.dylib) license=jxl/third_party/libjpeg-turbo/LICENSE.md ;;
      *) echo "Unexpected dependency $lib";exit 1 ;;
    esac
    dest="$app/Contents/Frameworks/$lib"
    cp -L "$dep" "$dest"
    chmod u+w "$dest"
    install_name_tool -id "@loader_path/$lib" "$dest"
    install_name_tool -change "$dep" "@loader_path/../Frameworks/$lib" "$res/cjpegli"
    if [[ -f "$license" ]]; then cp "$license" "$res/LICENSE-$lib"; fi
    prefix=$(dirname "$(dirname "$dep")")
    find -L "$prefix" -maxdepth 1 -type f \( -name 'COPYING*' -o -name 'LICENSE*' -o -name 'README.ijg' \) | while read -r notice;do cp "$notice" "$res/$lib-$(basename "$notice")";done
    codesign --force --sign - "$dest"
  done < <(otool -L "$res/cjpegli" | awk '/^\t\/(opt\/homebrew|usr\/local)\//{print $1}')
  codesign --force --sign - "$res/cjpegli"
  cp -R exif/lib exif/exiftool exif/README "$res/"
  cp jxl/LICENSE "$res/LICENSE.libjxl"
  find jxl/third_party -name 'LICENSE*' -type f | while read -r f; do cp "$f" "$res/$(echo "$f" | tr / _)";done
  if otool -L "$res/cjpegli" | grep -E '/opt/homebrew|/usr/local|@rpath'; then echo 'Non-system dylib';exit 1;fi
  codesign --force --deep --sign - "$app"
done
codesign --force --deep --sign - "$setup"
codesign --verify --deep --strict "$setup"
printf 'P6\n2 1\n255\nabcdef' > smoke.ppm
"./$setup/Contents/Resources/JPEGli.app/Contents/Resources/cjpegli" smoke.ppm test.jpg -q 90
/usr/bin/perl "$setup/Contents/Resources/JPEGli.app/Contents/Resources/exiftool" -s -ImageWidth -ImageHeight test.jpg
ditto -c -k --keepParent "$setup" JPEGli-Apple-Silicon.zip

