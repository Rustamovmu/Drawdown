"""Blender writes the folder and account it ran from into every file. This repository is public, so take that out.

Any Python with zstandard will do, and Blender's own has it:  python3.13 clean.py <file> [<file> ...]
"""
import re
import sys

import zstandard

ZSTD = b"\x28\xb5\x2f\xfd"
HOME = re.compile(rb"/(?:Users|home)/[^/\x00-\x1f]+")
FOLDER = re.compile(rb"/(?:Users|home|private|tmp|var)/[^\x00-\x1f]*?(?=/(?:ArtSource|Assets)/)")
ELSEWHERE = re.compile(rb"/(?:private|tmp|var)/[\x20-\x7e]*?\.(?:blend|fbx|png|jpg|jpeg|tga|tif|exr)\b")  # a download it was made from


def forget_where(path):
    """Overwrites the paths with text of the same length, so nothing else in the file moves."""
    with open(path, "rb") as f:
        data = f.read()
    packed = data[:4] == ZSTD
    if packed:
        data = zstandard.ZstdDecompressor().stream_reader(data, read_across_frames=True).read()
    clean = FOLDER.sub(lambda m: b"/Drawdown".ljust(len(m[0]), b"_"), data)
    clean = ELSEWHERE.sub(lambda m: b"/".ljust(len(m[0]), b"\0"), clean)
    clean = HOME.sub(lambda m: b"/".ljust(len(m[0]), b"\0"), clean)
    assert len(clean) == len(data)
    if clean != data:
        with open(path, "wb") as f:
            f.write(zstandard.ZstdCompressor(level=9).compress(clean) if packed else clean)
    return clean != data


if __name__ == "__main__":
    for name in sys.argv[1:]:
        print("cleaned" if forget_where(name) else "nothing to clean", name)
