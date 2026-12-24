"""Downloads the free models and motions that people.py and lamplighter.py prepare. All of them may be used in a game that is sold.

python3 fetch_people.py <download folder>

- Microsoft Rocketbox: MIT, https://github.com/microsoft/Microsoft-Rocketbox
- Poly Haven Lantern_01: CC0, https://polyhaven.com/a/Lantern_01
- Quaternius Universal Animation Library: CC0, https://opengameart.org/content/universal-animation-library
"""
import os
import sys
import urllib.request
import zipfile

ROCKETBOX = "https://raw.githubusercontent.com/microsoft/Microsoft-Rocketbox/master/Assets/"
QUATERNIUS = "https://opengameart.org/sites/default/files/universal_animation_librarystandard.zip"
LANTERN = "https://dl.polyhaven.org/file/ph-assets/Models/"
LANTERN_FILES = ("blend/1k/Lantern_01/Lantern_01_1k.blend", "png/1k/Lantern_01/Lantern_01_brass_diff_1k.png")
GIRL = "Avatars/Children/Female_Child_01/"
STILL, MOVING = "Animations/all_animations_max_motextr_static/", "Animations/all_animations_max_motextr_xy/"
FILES = ([GIRL + "Export/Female_Child_01_facial.fbx"] + [GIRL + "Textures/cf001_%s.tga" % n for n in ("body_color", "body_normal", "head_color", "head_normal")]
         + [STILL + "f_%s.max.fbx" % n for n in ("idle_neutral_01", "idle_look_around_01", "idle_look_around_02")]
         + [MOVING + "f_%s.max.fbx" % n for n in ("walk_slow_01", "walk_neutral", "walk_fast_01", "run_neutral", "run_fast_01")]
         + [STILL + "m_%s.max.fbx" % n for n in ("idle_breathe_02", "listen_door", "idle_look_around_03")] + [MOVING + "m_%s.max.fbx" % n for n in ("walk_bruised", "run_injured")])


def fetch(url, target):
    if not os.path.exists(target):  # some of these sites turn away Python's own name
        with urllib.request.urlopen(urllib.request.Request(url, headers={"User-Agent": "generic-client"})) as page, open(target, "wb") as f:
            f.write(page.read())


if __name__ == "__main__":
    root = sys.argv[1]
    os.makedirs(os.path.join(root, "rocketbox"), exist_ok=True)
    for name in FILES:
        fetch(ROCKETBOX + name, os.path.join(root, "rocketbox", os.path.basename(name)))
    os.makedirs(os.path.join(root, "lantern"), exist_ok=True)
    for name in LANTERN_FILES:
        fetch(LANTERN + name, os.path.join(root, "lantern", os.path.basename(name)))
    if not os.path.exists(os.path.join(root, "ual")):
        archive, _ = urllib.request.urlretrieve(QUATERNIUS)
        zipfile.ZipFile(archive).extractall(os.path.join(root, "ual"))
