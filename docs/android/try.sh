#!/bin/bash
# try.sh <Drawdown.apk> [checkup]
# Puts the game on the Android phone that hangs on this computer's cable, and starts it.
# With "checkup" the game goes to seven places by itself and closes again. What it found out comes back: a page of numbers and 21 pictures, in the folder "Checkup" beside the file.
# Nothing is sent anywhere else. "TRY IT ON ANDROID.md" says what to do on the phone first.
set -e
game="com.drawdownteam.drawdown"; file="$1"
[ -f "$file" ] || { echo "Say which file: bash try.sh Builds/Android/Drawdown.apk"; exit 1; }
adb="$(command -v adb || ls -d /Applications/Unity/Hub/Editor/*/PlaybackEngines/AndroidPlayer/SDK/platform-tools/adb 2>/dev/null | tail -1)"
[ -x "$adb" ] || { echo "The tool adb is missing. It comes with Unity's Android part (Unity Hub, Installs, Add modules)."; exit 1; }
phones="$("$adb" devices | awk 'NR > 1 && $2 == "device"' | wc -l | tr -d ' ')"
if [ "$phones" != 1 ]; then
  if "$adb" devices | grep -q unauthorized; then echo "The phone asks whether it may be reached from this computer. Say yes there, and try again."
  else echo "There has to be exactly one phone on a cable, with USB debugging on. Now there are $phones."; fi
  exit 1
fi
echo "Putting the game on the phone. That takes a minute or two."
put() { "$adb" install -r "$file"; }
# Some phones let go of the cable for a moment right after somebody has said yes on them.
put || { echo "The connection broke off. Once more, in a few seconds."; sleep 5; put; }
if [ "$2" != checkup ]; then
  "$adb" shell am start -n "$game/com.unity3d.player.UnityPlayerActivity" > /dev/null
  echo "It starts now. Have fun."; exit 0
fi
there="/sdcard/Android/data/$game/files/Checkup"
"$adb" shell am force-stop "$game"
"$adb" shell rm -rf "$there" # what it found out last time, or that would look like news if the game doesn't get far
"$adb" shell am start -n "$game/com.unity3d.player.UnityPlayerActivity" -e words "-checkup" > /dev/null
echo "The game looks how quick it is on this phone. Please leave the phone alone until it closes, two or three minutes."
# Only the phone itself can say that the game has closed. The connection may break off for a moment, for example when Unity on this computer begins or ends a build.
for i in $(seq 1 120); do sleep 3; [ "$("$adb" shell "pidof $game > /dev/null || echo closed" 2> /dev/null | tr -d '\r')" = closed ] && break; done
box="$(mktemp -d)"; trap 'rm -rf "$box"' EXIT
bring() { rm -rf "$box/Checkup"; "$adb" pull "$there" "$box/Checkup" > /dev/null && [ -f "$box/Checkup/Drawdown checkup.txt" ]; }
bring || { sleep 5; bring; } || { echo "It did not get that far. What the phone says about it:"; "$adb" logcat -d -s Unity:E AndroidRuntime:E | tail -30; exit 1; }
beside="$(cd "$(dirname "$file")" && pwd)/Checkup"; [ -f "$beside/Drawdown checkup.txt" ] && rm -rf "$beside" # the last one
mv "$box/Checkup" "$beside"
cat "$beside/Drawdown checkup.txt"
