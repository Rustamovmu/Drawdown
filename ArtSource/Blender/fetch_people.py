"""Downloads the free models and motions that people.py prepares. All of them may be used in a game that is sold.

python3 fetch_people.py <download folder>

- Microsoft Rocketbox: MIT, https://github.com/microsoft/Microsoft-Rocketbox
- Quaternius Universal Animation Library: CC0, https://opengameart.org/content/universal-animation-library
"""
import os
import sys
import urllib.request
import zipfile

ROCKETBOX = "https://raw.githubusercontent.com/microsoft/Microsoft-Rocketbox/master/Assets/"
QUATERNIUS = "https://opengameart.org/sites/default/files/universal_animation_librarystandard.zip"
GIRL = "Avatars/Children/Female_Child_01/"
STILL, MOVING = "Animations/all_animations_max_motextr_static/", "Animations/all_animations_max_motextr_xy/"
FILES = ([GIRL + "Export/Female_Child_01_facial.fbx"] + [GIRL + "Textures/cf001_%s.tga" % n for n in ("body_color", "body_normal", "head_color", "head_normal")]
         + [STILL + "f_%s.max.fbx" % n for n in ("idle_neutral_01", "idle_look_around_01", "idle_look_around_02")]
         + [MOVING + "f_%s.max.fbx" % n for n in ("walk_slow_01", "walk_neutral", "walk_fast_01", "run_neutral", "run_fast_01")])

if __name__ == "__main__":
    root = sys.argv[1]
    os.makedirs(os.path.join(root, "rocketbox"), exist_ok=True)
    for name in FILES:
        target = os.path.join(root, "rocketbox", os.path.basename(name))
        if not os.path.exists(target):
            urllib.request.urlretrieve(ROCKETBOX + name, target)
    if not os.path.exists(os.path.join(root, "ual")):
        archive, _ = urllib.request.urlretrieve(QUATERNIUS)
        zipfile.ZipFile(archive).extractall(os.path.join(root, "ual"))
