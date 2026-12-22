#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")"
mkdir -p build
cd build
export MACOSX_DEPLOYMENT_TARGET=13.0
test "$(uname -m)" = arm64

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
cmake -S webp -B webp-build -DCMAKE_BUILD_TYPE=Release -DCMAKE_OSX_DEPLOYMENT_TARGET=13.0 \
  -DBUILD_SHARED_LIBS=OFF -DWEBP_BUILD_ANIM_UTILS=OFF -DWEBP_BUILD_CWEBP=OFF \
  -DWEBP_BUILD_DWEBP=OFF -DWEBP_BUILD_GIF2WEBP=OFF -DWEBP_BUILD_IMG2WEBP=OFF \
  -DWEBP_BUILD_VWEBP=OFF -DWEBP_BUILD_WEBPINFO=OFF -DWEBP_BUILD_WEBPMUX=OFF \
  -DWEBP_BUILD_EXTRAS=OFF -DWEBP_ENABLE_SIMD=ON
cmake --build webp-build --target webp --parallel 3
clang -O3 -Wall -Werror -Iwebp/src -c ../Codec.c -o Codec.o
cp "$old/Resources/JPEGli.icns" JPEGli.icns
