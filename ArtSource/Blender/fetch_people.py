"""Downloads the free models and motions that people.py, townspeople.py, lamplighter.py, coats.py, belongings.py and monsters.py prepare. All of them may be used in a game that is sold.

python3 fetch_people.py <download folder>

- Microsoft Rocketbox: MIT, https://github.com/microsoft/Microsoft-Rocketbox
- Poly Haven Lantern_01: CC0, https://polyhaven.com/a/Lantern_01
- Poly Haven vintage_suitcase, painted_wooden_chair_01, vintage_grandfather_clock_01, wicker_basket_02, standing_picture_frame_01
  and Rockingchair_01: CC0, https://polyhaven.com/a/<name>
- Quaternius Universal Animation Library: CC0, https://opengameart.org/content/universal-animation-library

Not downloaded here, because they come as archives to unpack by hand into ual2, monsters/deer and monsters/giant:
- Quaternius Universal Animation Library 2 (Standard): CC0, https://quaternius.itch.io/universal-animation-library-2
- Old Deer (Male): CC0, https://opengameart.org/content/old-deer-male
- Forest Monster: CC0, https://opengameart.org/content/forest-monster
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
         + [STILL + "f_%s.max.fbx" % n for n in ("idle_neutral_01", "idle_look_around_01", "idle_look_around_02", "idle_breathe_02")]
         + [MOVING + "f_%s.max.fbx" % n for n in ("walk_slow_01", "walk_neutral", "walk_fast_01", "run_neutral", "run_fast_01", "walk_injured", "run_injured")]
         + [STILL + "m_%s.max.fbx" % n for n in ("idle_breathe_02", "listen_door", "idle_look_around_03")] + [MOVING + "m_%s.max.fbx" % n for n in ("walk_bruised", "run_injured")])

# The clothes of five adults, and the moves they were caught in. Kept as <avatar>.fbx and <avatar>_body.tga.
COATS = {"Professions/Business_Male_02": "m008", "Professions/Business_Female_03": "f016", "Adults/Male_Adult_03": "m004", "Adults/Female_Adult_15": "f018",
         "Professions/Business_Male_04": "m015"}
FILES += [MOVING + "%s.max.fbx" % n for n in ("m_run_fast_01", "m_run_neutral")] + [STILL + "m_umbrella_idle_01.max.fbx"]
# The people of Pell Lake: which avatar, the number on its pictures, and what else it wears. Kept in folk/ as <avatar>__<file>.
FOLK = {"Professions/Security_Male_01": ("m171", "equipment"), "Professions/Construction_Male_02": ("m101", "helmet"), "Professions/Delivery_Male_01": ("m112", ""),
        "Professions/Business_Female_02": ("f015", "opacity glasses"), "Professions/Wood_Male_01": ("m110", ""), "Adults/Female_Adult_01": ("f001", "opacity"),
        "Adults/Male_Adult_05": ("m009", "opacity"), "Adults/Male_Adult_03": ("m004", "opacity"), "Adults/Female_Adult_09": ("f009", "opacity"),
        "Adults/Male_Adult_12": ("m007", ""), "Adults/Male_Adult_13": ("m010", ""), "Adults/Male_Adult_10": ("m024", "opacity"),
        "Children/Female_Child_02": ("cf011", ""), "Children/Male_Child_01": ("cm001", ""), "Professions/Business_Male_03": ("m020", "opacity"),
        "Professions/Police_Male_02": ("m158", "equipment helmet opacity"), "Children/Male_Child_02": ("cm012", "")}
MOVES = ("idle_neutral_01 idle_breathe_01 idle_look_around_01 idle_waiting_01 idle_touch_face_01 gestic_talk_neutral_01 gestic_talk_relaxed_01 wave_01 sit_chair_idle_neutral_01 "
         "sit_chair_idle_look_around sit_table_idle_relaxed_01 drink_drinking newspaper_hand_idle").split()
# A name, and the pictures of it that are used.
BELONGINGS = {"vintage_suitcase": ["vintage_suitcase_01_diff_1k.png"], "painted_wooden_chair_01": ["painted_wooden_chair_01_diff_1k.jpg"],
              "vintage_grandfather_clock_01": ["vintage_grandfather_clock_01_diff_1k.jpg"], "wicker_basket_02": ["wicker_basket_02_diff_1k.jpg"],
              "standing_picture_frame_01": ["standing_picture_frame_01_diff_1k.jpg", "standing_picture_frame_01_artwork_diff_1k.png"],
              "Rockingchair_01": ["Rockingchair_01_diff_1k.jpg"]}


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
    for name, code in COATS.items():
        who = name.split("/")[1]
        fetch(ROCKETBOX + "Avatars/%s/Export/%s.fbx" % (name, who), os.path.join(root, "rocketbox", who + ".fbx"))
        fetch(ROCKETBOX + "Avatars/%s/Textures/%s_body_color.tga" % (name, code), os.path.join(root, "rocketbox", who + "_body.tga"))
    os.makedirs(os.path.join(root, "folk"), exist_ok=True)
    for name, (code, more) in FOLK.items():
        who = name.split("/")[1]
        files = ["Export/%s_facial.fbx" % who] + ["Textures/%s_%s_%s.tga" % (code, part, kind) for part in ["body", "head"] + [m for m in more.split() if m in ("equipment", "helmet")] for kind in ("color", "normal")]
        files += ["Textures/%s_opacity_color.tga" % code] * ("opacity" in more) + ["Textures/%s_glasses_%s.tga" % (code, kind) for kind in ("opacity_color", "normal")] * ("glasses" in more)
        for f in files:
            fetch(ROCKETBOX + "Avatars/%s/%s" % (name, f), os.path.join(root, "folk", "%s__%s" % (who, f.split("/")[1])))
    for sex in "mf":
        for move in MOVES + ["walk_neutral", "run_fast_01"]:
            fetch(ROCKETBOX + (STILL if move in MOVES else MOVING) + "%s_%s.max.fbx" % (sex, move), os.path.join(root, "folk", "%s_%s.max.fbx" % (sex, move)))
    os.makedirs(os.path.join(root, "poly", "textures"), exist_ok=True)
    for name, pictures in BELONGINGS.items():
        fetch(LANTERN + "blend/1k/%s/%s_1k.blend" % (name, name), os.path.join(root, "poly", name + ".blend"))
        for p in pictures:
            fetch(LANTERN + "%s/1k/%s/%s" % (p.rsplit(".", 1)[1], name, p), os.path.join(root, "poly", "textures", p))
    if not os.path.exists(os.path.join(root, "ual")):
        archive, _ = urllib.request.urlretrieve(QUATERNIUS)
        zipfile.ZipFile(archive).extractall(os.path.join(root, "ual"))
