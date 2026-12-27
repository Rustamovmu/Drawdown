"""What puddles, window panes and cars show of the sky: the sky as Sky.shader draws it, turned the same way.

    python3 mirrored_sky.py <the folder Assets/_Project/Art/PellLake/Surfaces>

Reads EveningSky.hdr and NightSky.hdr there and writes EveningReflections.hdr and NightReflections.hdr beside them.
The numbers are those of PellLakeArt.Evening(), NightSetup.Sky() and Sky.shader. Change one of them there, and it has to be changed here
and this has to be run again. SkyTests notices if somebody forgets.
"""
import os, sys
import numpy as np

WIDE, HIGH = 1024, 512
SHARE = 0.5  # of the sky: the rest of what a puddle would show are houses and trees, and those are not in it
COLOURFUL, MIST = 0.72, 0.07
SUN_IN_PHOTO, SUN_AT = 0.605, 322.0 - 360.0  # turns, and degrees from north
MOON_IN_PHOTO, MOON_AT = 0.5991, -20.0


def read(path):
    data = open(path, 'rb').read()
    head = data.index(b'\n\n') + 2
    end = data.index(b'\n', head)
    size = data[head:end].split()
    high, wide = int(size[1]), int(size[3])
    data, at = np.frombuffer(data, np.uint8, offset=end + 1), 0
    rows = np.zeros((high, 4, wide), np.uint8)
    for y in range(high):
        at += 4
        for part in range(4):
            x = 0
            while x < wide:
                many = int(data[at])
                at += 1
                if many > 128:
                    many -= 128
                    rows[y, part, x:x + many] = data[at]
                    at += 1
                else:
                    rows[y, part, x:x + many] = data[at:at + many]
                    at += many
                x += many
    power = rows[:, 3].astype(int)
    scale = np.where(power > 0, np.ldexp(1.0, power - 136), 0.0)
    return np.stack([rows[:, part] * scale for part in range(3)], -1)


def write(path, picture):
    high, wide, _ = picture.shape
    most = np.maximum(picture.max(-1), 1e-9)
    fraction, power = np.frexp(most)
    dots = np.zeros((high, wide, 4), np.uint8)
    dots[..., :3] = np.clip(picture * (fraction * 256.0 / most)[..., None], 0, 255)
    dots[..., 3] = np.clip(power + 128, 0, 255)
    with open(path, 'wb') as file:
        file.write(b'#?RADIANCE\nFORMAT=32-bit_rle_rgbe\n\n-Y %d +X %d\n' % (high, wide))
        for row in dots:
            file.write(bytes((2, 2, wide >> 8, wide & 255)))
            for part in range(4):
                for x in range(0, wide, 128):
                    some = row[x:x + 128, part]
                    file.write(bytes((len(some),)) + some.tobytes())


def linear(*colour):
    c = np.array(colour)
    return np.where(c <= 0.04045, c / 12.92, ((c + 0.055) / 1.055) ** 2.4)


def grey(sky):
    return (sky @ np.array((0.2126, 0.7152, 0.0722)))[..., None]


def mirrored(photo, turn, bright, fog, strength):
    """turn: how far the sky is turned in the game. strength: RenderSettings.reflectionIntensity. Unity takes that for a colour and shows less, so this is made brighter."""
    high, wide, _ = photo.shape
    up = np.sin(np.pi * (0.5 - (np.arange(high) + 0.5) / high))[:, None, None]
    sky = np.minimum(photo * bright, 14.0)
    strong = np.maximum(sky.max(-1, keepdims=True), 0.001)
    sky *= np.where(strong < 0.42, strong, 0.42 + 0.75 * (1.0 - np.exp(-(strong - 0.42) / 1.9))) / strong
    sky = grey(sky) + (sky - grey(sky)) * COLOURFUL
    # Above the ground there is mist, as far as one can see. Below it the photo shows the ground it stood on, and that may stay.
    mist = np.exp(-np.abs(up) / MIST)
    hides = np.clip(mist - np.clip(grey(sky) - 0.6, 0.0, 1.0) * 0.8, 0.0, 1.0)
    sky += (linear(*fog) - sky) * hides
    # In Unity the middle of the picture lies straight ahead, to the north.
    sky = np.roll(sky, -int(round((turn - 0.5) * wide)), axis=1)
    many = high // HIGH, wide // WIDE
    return sky.reshape(HIGH, many[0], WIDE, many[1], 3).mean((1, 3)) * SHARE / linear(strength)


if __name__ == '__main__':
    here = sys.argv[1]
    write(os.path.join(here, 'EveningReflections.hdr'), mirrored(read(os.path.join(here, 'EveningSky.hdr')), SUN_IN_PHOTO - SUN_AT / 360.0, 0.34, (0.40, 0.385, 0.415), 0.42))
    write(os.path.join(here, 'NightReflections.hdr'), mirrored(read(os.path.join(here, 'NightSky.hdr')), MOON_IN_PHOTO - MOON_AT / 360.0, 0.115, (0.030, 0.043, 0.066), 0.35))
