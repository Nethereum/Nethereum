#!/usr/bin/env bash
# Build rapidsnark native DLL for Windows x64 using MSYS2/MinGW64.
#
# Prerequisites (one-time):
#   winget install MSYS2.MSYS2
#   C:/msys64/usr/bin/bash.exe -lc "pacman -S --noconfirm mingw-w64-x86_64-gcc mingw-w64-x86_64-cmake make m4 diffutils tar xz curl git"
#
# Usage:
#   C:/msys64/usr/bin/env.exe MSYSTEM=MINGW64 C:/msys64/usr/bin/bash.exe -l scripts/build-rapidsnark-windows.sh
#
# Or from MSYS2 MinGW64 shell:
#   bash scripts/build-rapidsnark-windows.sh

set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "$0")" && pwd)"
REPO_ROOT="$(cd "$SCRIPT_DIR/.." && pwd)"
RAPIDSNARK_DIR="${RAPIDSNARK_DIR:-$REPO_ROOT/../rapidsnark}"
OUTPUT_DIR="$REPO_ROOT/src/Nethereum.ZkProofs.RapidSnark/runtimes/win-x64/native"

echo "=== Nethereum rapidsnark Windows build ==="
echo "rapidsnark source: $RAPIDSNARK_DIR"
echo "output dir:        $OUTPUT_DIR"

# Use the Windows port documented in Nethereum.ZkProofs.RapidSnark. It includes
# the MinGW file loader and the thread-pool shutdown fix in its ffiasm submodule.
if [ ! -d "$RAPIDSNARK_DIR" ]; then
    git clone -c core.autocrlf=false --no-checkout https://github.com/Nethereum/rapidsnark.git "$RAPIDSNARK_DIR"
    git -C "$RAPIDSNARK_DIR" checkout --detach 660e84cc517b7f63fbb4467740adada5294f9f30
fi

cd "$RAPIDSNARK_DIR"
git submodule update --init --recursive

if [ ! -f depends/gmp/package/lib/libgmp.a ]; then
    bash build_gmp.sh windows
fi
make windows_x86_64

mkdir -p "$OUTPUT_DIR"
cp build_prover_windows_x86_64/src/librapidsnark.dll "$OUTPUT_DIR/rapidsnark.dll"
