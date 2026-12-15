#!/usr/bin/env bash
# Publishes a self-contained linux-x64 build of the compiler to publish/linux-x64.
# Extra arguments are passed through to dotnet publish.
#
# The Linux native libraries aren't committed, so run ./build-linux.sh first.
set -euo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
COMPILATION="$ROOT/Compiler/Raptor.Compilation"

for file in libRaptor.Llvm.so internals.a Raptor.a; do
    if [[ ! -f "$COMPILATION/$file" ]]; then
        echo "Missing $COMPILATION/$file. Run ./build-linux.sh first." >&2
        exit 1
    fi
done

dotnet publish "$ROOT/Compiler/Raptor.Console/Raptor.Console.csproj" -p:PublishProfile=linux-x64 "$@"

rm -f "$ROOT"/publish/linux-x64/*.pdb

echo
echo "Published to $ROOT/publish/linux-x64"
