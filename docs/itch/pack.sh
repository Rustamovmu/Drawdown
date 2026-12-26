#!/bin/bash
# pack.sh <Drawdown.app, the folder with Drawdown.exe, or Drawdown.apk> <folder>
# Makes "Drawdown Mac.zip", "Drawdown Windows.zip" or "Drawdown Android.apk" for itch.io: the game, how to open it, and whose work is in it.
set -e
here="$(cd "$(dirname "$0")" && pwd)"; root="$(cd "$here/../.." && pwd)"; game="${1%/}"; mkdir -p "$2"; out="$(cd "$2" && pwd)"
box="$(mktemp -d)"; trap 'rm -rf "$box"' EXIT; mkdir "$box/Drawdown"
licences() { cat "$root/LICENSES.md"; printf '\n\n'; cat "$root/Assets/StreamingAssets/ThirdPartyNotices.txt"; }
if [ "${game%.app}" != "$game" ]; then
  zip="$out/Drawdown Mac.zip"; rm -f "$zip"
  cp -Rc "$game" "$box/Drawdown/Drawdown.app" 2>/dev/null || cp -R "$game" "$box/Drawdown/Drawdown.app"
  cp "$here/Read me, Mac.txt" "$box/Drawdown/READ ME FIRST.txt"
  licences > "$box/Drawdown/LICENSES.txt"
  codesign --verify --deep "$box/Drawdown/Drawdown.app"
  ditto -c -k --norsrc --keepParent "$box/Drawdown" "$zip"
elif [ -f "$game/Drawdown.exe" ]; then
  zip="$out/Drawdown Windows.zip"; rm -f "$zip"
  # Unity puts folders beside the game that are only for whoever builds it, and says so in their names.
  rsync -a --exclude '*DoNotShip*' --exclude '*DontShipIt*' --exclude '.DS_Store' "$game/" "$box/Drawdown/"
  windows() { sed $'s/\r*$/\r/'; } # lines end there with two signs
  windows < "$here/Read me, Windows.txt" > "$box/Drawdown/READ ME FIRST.txt"
  licences | windows > "$box/Drawdown/LICENSES.txt"
  (cd "$box" && zip -q -r -X -9 "$zip" Drawdown)
  mkdir -p "$out/For whoever tries it on Windows"
  windows < "$here/Check this computer.bat" > "$out/For whoever tries it on Windows/Check this computer.bat"
  cp "$here/TRY IT ON WINDOWS.md" "$out/For whoever tries it on Windows/"
elif [ "${game%.apk}" != "$game" ] && [ -f "$game" ]; then
  # A phone opens the file itself and nothing around it, so what there is to read lies beside it.
  zip="$out/Drawdown Android.apk"; cp "$game" "$zip"
  beside="$out/Beside the Android version"; mkdir -p "$beside"
  cp "$root/docs/android/Read me, Android.txt" "$beside/READ ME FIRST.txt"
  licences > "$beside/LICENSES.txt"
  cp "$root/docs/android/TRY IT ON ANDROID.md" "$beside/"
else
  echo "There is no Drawdown.app, no Drawdown.exe and no .apk in $1"; exit 1
fi
du -m "$zip"
