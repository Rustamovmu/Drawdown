#!/bin/bash
# pack.sh <Drawdown.app> <folder>   Makes "Drawdown Mac.zip" for itch.io: the game, how to open it, and whose work is in it.
set -e
here="$(cd "$(dirname "$0")" && pwd)"; root="$(cd "$here/../.." && pwd)"; app="$1"; out="$2"
box="$(mktemp -d)"; mkdir "$box/Drawdown"
cp -Rc "$app" "$box/Drawdown/Drawdown.app" 2>/dev/null || cp -R "$app" "$box/Drawdown/Drawdown.app"
cp "$here/READ ME FIRST.txt" "$box/Drawdown/"
{ cat "$root/LICENSES.md"; printf '\n\n'; cat "$root/Assets/StreamingAssets/ThirdPartyNotices.txt"; } > "$box/Drawdown/LICENSES.txt"
codesign --verify --deep "$box/Drawdown/Drawdown.app"
mkdir -p "$out"; rm -f "$out/Drawdown Mac.zip"
ditto -c -k --norsrc --keepParent "$box/Drawdown" "$out/Drawdown Mac.zip"
rm -rf "$box"; du -m "$out/Drawdown Mac.zip"
