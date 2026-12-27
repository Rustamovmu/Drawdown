"""The fire in the drums, and on whatever a flare has set alight.

It was simulated in Houdini at Unity Labs Paris and given away under CC0: 64 pictures of one flame, 16 beside each other, and after the last comes the first.
https://unity.com/blog/engine-platform/free-vfx-image-sequences-flipbooks (Flame03, flipbooks)

    python3 -I ArtSource/Fire/flames.py <Flame03_16x4.tga> <project>

Only its light is taken: it is added to what lies behind it, so what covers nothing can stay black.
"""
import sys
from PIL import Image

sheet = Image.open(sys.argv[1]).convert("RGB")
assert sheet.size == (1024, 512), sheet.size
sheet.save(sys.argv[2] + "/Assets/_Project/Art/Weapons/FlameSheet.png", optimize=True)
