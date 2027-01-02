#!/usr/bin/env bash
# Cross-compiles the optional Rust native library for Android arm64-v8a and
# armeabi-v7a and copies the .so files into the Unity Android plugin folders.
#
# Requirements:
#   - rustup with targets: aarch64-linux-android, armv7-linux-androideabi
#       rustup target add aarch64-linux-android armv7-linux-androideabi
#   - Android NDK r26b (or newer) extracted somewhere, exported as ANDROID_NDK_HOME
#       https://dl.google.com/android/repository/android-ndk-r26b-linux.zip
#   - game minSdk is 23, so API 23 clang wrappers are used.
#
# Usage (from repository root):
#   ANDROID_NDK_HOME=/path/to/android-ndk-r26b bash native/build-android.sh
set -euo pipefail

ROOT="$(cd "$(dirname "$0")/.." && pwd)"
NDK="${ANDROID_NDK_HOME:-${ANDROID_NDK_ROOT:-}}"
API="${ANDROID_API_LEVEL:-23}"

if [[ -z "$NDK" || ! -d "$NDK" ]]; then
  echo "error: set ANDROID_NDK_HOME to an extracted Android NDK (r26b)" >&2
  exit 1
fi

HOST_TAG="linux-x86_64"
if [[ "$(uname -s)" == "Darwin" ]]; then
  HOST_TAG="darwin-x86_64"
fi
TOOLCHAIN="$NDK/toolchains/llvm/prebuilt/$HOST_TAG/bin"
if [[ ! -d "$TOOLCHAIN" ]]; then
  echo "error: NDK toolchain not found at $TOOLCHAIN" >&2
  exit 1
fi

export CARGO_TARGET_AARCH64_LINUX_ANDROID_LINKER="$TOOLCHAIN/aarch64-linux-android${API}-clang"
export CARGO_TARGET_ARMV7_LINUX_ANDROIDEABI_LINKER="$TOOLCHAIN/armv7a-linux-androideabi${API}-clang"
export CC_aarch64_linux_android="$TOOLCHAIN/aarch64-linux-android${API}-clang"
export CC_armv7_linux_androideabi="$TOOLCHAIN/armv7a-linux-androideabi${API}-clang"
export AR_aarch64_linux_android="$TOOLCHAIN/llvm-ar"
export AR_armv7_linux_androideabi="$TOOLCHAIN/llvm-ar"

cd "$ROOT/native"

echo "== cargo test (host) =="
cargo test --quiet

echo "== building arm64-v8a =="
cargo build --release --target aarch64-linux-android

echo "== building armeabi-v7a =="
cargo build --release --target armv7-linux-androideabi

OUT_ARM64="$ROOT/game/Assets/Plugins/Android/libs/arm64-v8a"
OUT_ARMV7="$ROOT/game/Assets/Plugins/Android/libs/armeabi-v7a"
mkdir -p "$OUT_ARM64" "$OUT_ARMV7"
cp "target/aarch64-linux-android/release/libmobilerp_native.so" "$OUT_ARM64/libmobilerp_native.so"
cp "target/armv7-linux-androideabi/release/libmobilerp_native.so" "$OUT_ARMV7/libmobilerp_native.so"

echo "built:"
ls -l "$OUT_ARM64/libmobilerp_native.so" "$OUT_ARMV7/libmobilerp_native.so"
file "$OUT_ARM64/libmobilerp_native.so" "$OUT_ARMV7/libmobilerp_native.so" || true
