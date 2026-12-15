#!/usr/bin/env bash
# Publishes a self-contained linux-x64 build of the compiler to publish/linux-x64/raptor and archives it to
# publish/raptor-linux-x64.tar.gz. Extra arguments are passed through to dotnet publish.
#
# The Linux native libraries aren't committed, so run ./build-linux.sh first.
set -euo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
COMPILATION="$ROOT/Compiler/Raptor.Compilation"
OUT="$ROOT/publish/linux-x64"
ARCHIVE="$ROOT/publish/raptor-linux-x64.tar.gz"

for file in libRaptor.Llvm.so internals.a Raptor.a; do
    if [[ ! -f "$COMPILATION/$file" ]]; then
        echo "Missing $COMPILATION/$file. Run ./build-linux.sh first." >&2
        exit 1
    fi
done

dotnet publish "$ROOT/Compiler/Raptor.Console/Raptor.Console.csproj" -p:PublishProfile=linux-x64 "$@"

rm -f "$OUT"/raptor/*.pdb

# tar, unlike zip, keeps the executable bits
rm -f "$ARCHIVE"
tar -czf "$ARCHIVE" -C "$OUT" raptor

echo
echo "Published to $OUT/raptor"
echo "Archive: $ARCHIVE"
