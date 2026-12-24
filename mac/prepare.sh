#!/bin/bash
# SPDX-License-Identifier: GPL-3.0-only
set -euo pipefail
cd "$(dirname "$0")"
mkdir -p build
cd build
export MACOSX_DEPLOYMENT_TARGET=13.0
if [[ "${CROSS_COMPILE:-0}" == 1 ]]; then
  test "$(uname -m)" = x86_64
else
  test "$(uname -m)" = arm64
fi

if [[ ! -f macOS-artifacts.zip ]]; then
  curl -fsSL --retry 3 https://github.com/AOMediaCodec/libavif/releases/download/v1.4.2/macOS-artifacts.zip -o macOS-artifacts.zip
fi
echo '41f9a3db7b7697aa4f9c83d5e07a1b2e00f28f23676d3f27698eef766689a6b6  macOS-artifacts.zip' | shasum -a 256 -c -
unzip -qo macOS-artifacts.zip avifenc avifdec
chmod +x avifenc avifdec

# Only reuse the signed tool binaries and their resource files, never old UI code.
# This keeps the encoder version fixed for repeatable timing comparisons.
if [[ ! -f tools.zip ]]; then
  curl -fsSL --retry 3 https://github.com/herrMartin/capture-one-jpegli/releases/download/v1.1.0-beta.1/JPEGli-Apple-Silicon.zip -o tools.zip
fi
echo '906e5ec79fee71951b8d9ccc49771b044d4000d687b2cf7b0bd1be10b7584fa6  tools.zip' | shasum -a 256 -c -
ditto -x -k tools.zip old
old="old/JPEGli Setup.app/Contents/Resources/JPEGli.app/Contents"
codesign --verify --deep --strict "old/JPEGli Setup.app"
if [[ ! -d webp ]]; then
  git clone --quiet --depth 1 --branch v1.6.0 https://github.com/webmproject/libwebp.git webp
fi
test "$(git -C webp rev-parse HEAD)" = 4fa21912338357f89e4fd51cf2368325b59e9bd9
build_webp(){
  cmake -S webp -B "$1" -DCMAKE_OSX_ARCHITECTURES="$2" -DCMAKE_BUILD_TYPE=Release -DCMAKE_OSX_DEPLOYMENT_TARGET=13.0 \
  -DBUILD_SHARED_LIBS=OFF -DWEBP_BUILD_ANIM_UTILS=OFF -DWEBP_BUILD_CWEBP=OFF \
  -DWEBP_BUILD_DWEBP=OFF -DWEBP_BUILD_GIF2WEBP=OFF -DWEBP_BUILD_IMG2WEBP=OFF \
  -DWEBP_BUILD_VWEBP=OFF -DWEBP_BUILD_WEBPINFO=OFF -DWEBP_BUILD_WEBPMUX=OFF \
  -DWEBP_BUILD_EXTRAS=OFF -DWEBP_ENABLE_SIMD=ON
  cmake --build "$1" --target webp --parallel 3
}
build_webp webp-build arm64
if [[ "${CROSS_COMPILE:-0}" == 1 ]]; then build_webp webp-host x86_64; fi
clang -arch arm64 -O3 -Wall -Werror -Iwebp/src -c ../Codec.c -o Codec.o
mkdir -p JPEGli.iconset
for side in 16 32 128 256 512; do
  double=$((side*2))
  sips -z "$side" "$side" ../../Icon.png --out "JPEGli.iconset/icon_${side}x${side}.png" >/dev/null
  sips -z "$double" "$double" ../../Icon.png --out "JPEGli.iconset/icon_${side}x${side}@2x.png" >/dev/null
done
iconutil -c icns JPEGli.iconset -o JPEGli.icns
