"""Mixes what doors, windows and the big wheel sound like.

blender --background --factory-startup --python door_sounds.py -- <download folder> <Audio folder>
All of it is free of rights. The numbers are recordings by Joseph Sardin, CC0, https://bigsoundbank.com/search?q=<number>:

- 3205 and 3207 creaking doors, 1159 a door that squeaks and rubs, 0538 a wooden barn door, 0039 a window
- 0103, 0223 and 0545 doors that slam
- 0148 a glass that bursts, 0387 a mirror, 0771 broken glass
- 2750 a falling tree: that is what a door frame sounds like when it splits
- 2452 and 2455 falling bodies, for what is leaning against the door
"""
import glob
import os
import sys

import aud
import numpy as np

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from make_sounds import RATE, highpass, lowpass  # noqa: E402

FROM, TO = sys.argv[sys.argv.index("--") + 1:]


def take(name, start=0.0, end=None):
    found = glob.glob(os.path.join(FROM, "**", name + ".*"), recursive=True)
    sound = aud.Sound(sorted(found)[0])
    rate, x = int(sound.specs[0]), sound.data().astype(float).mean(axis=1)
    x = x if rate == RATE else np.interp(np.arange(0, len(x) - 1, rate / RATE), np.arange(len(x)), x)
    return x[int(start * RATE):int(end * RATE) if end else None].copy()


def slower(x, share):
    return np.interp(np.arange(0, len(x) - 1, share), np.arange(len(x)), x)


def even(x):
    return x / np.abs(x).max()


def onset(x, before=0.004, share=0.25):
    """From just before the first loud moment."""
    first = int(np.argmax(np.abs(x) > np.abs(x).max() * share))
    return x[max(0, first - int(before * RATE)):]


def mix(seconds, *parts):
    out = np.zeros(int(seconds * RATE))
    for x, at, loud in parts:
        i = int(at * RATE)
        n = min(len(x), len(out) - i)
        out[i:i + n] += even(x)[:n] * loud
    return out


def fades(x, seconds):
    k = min(int(seconds * RATE), len(x))
    x = x.copy()
    x[-k:] *= np.linspace(1, 0, k) ** 1.5
    return x


def write(name, x, peak=0.85, soft=0.004):
    path = os.path.join(TO, "Doors", name + ".ogg")
    os.makedirs(os.path.dirname(path), exist_ok=True)
    x = even(x) * peak
    k = int(soft * RATE)
    x[:k] *= np.linspace(0, 1, k)
    x[-k:] *= np.linspace(1, 0, k)
    aud.Sound.buffer(np.ascontiguousarray(x.astype(np.float32).reshape(-1, 1)), RATE).write(path, RATE, 1, aud.FORMAT_FLOAT32, aud.CONTAINER_OGG, aud.CODEC_VORBIS, 88000)
    print("[sound] Doors/%-10s %5.2f s" % (name, len(x) / RATE))


latch = onset(take("1159", 5.2, 5.75))
write("Creak1", fades(mix(1.0, (latch, 0, 0.35), (highpass(take("3205", 0.35, 1.25), 90), 0.06, 1.0)), 0.25))
write("Creak2", fades(mix(1.1, (latch, 0, 0.3), (highpass(take("3207", 0.35, 1.3), 90), 0.08, 1.0)), 0.3))
write("Creak3", fades(mix(1.2, (latch, 0, 0.35), (highpass(take("1159", 0.55, 1.65), 90), 0.06, 1.0)), 0.3))
for i, (name, a, b) in enumerate((("0545", 3.0, 3.7), ("0545", 5.1, 5.8), ("0103", 1.9, 2.7))):
    write("Shut%d" % (i + 1), fades(mix(0.7, (lowpass(onset(take(name, a, b)), 5200), 0, 1.0), (latch, 0.02, 0.25)), 0.3), 0.7)
for i, (a, b) in enumerate(((0.0, 0.75), (1.7, 2.45), (2.75, 3.4))):
    write("Slam%d" % (i + 1), fades(mix(0.9, (onset(take("0223", a, b)), 0, 1.0), (lowpass(onset(take("0538", 21.7, 22.3)), 900), 0.0, 0.5)), 0.35), 0.95)
rattle = take("1159", 5.1, 6.4)
write("Rattle1", fades(mix(0.9, (onset(rattle), 0, 1.0), (onset(rattle)[:int(0.3 * RATE)], 0.26, 0.8), (onset(rattle)[:int(0.25 * RATE)], 0.46, 0.6)), 0.2), 0.7)
write("Rattle2", fades(mix(0.8, (slower(onset(rattle), 0.9), 0, 1.0), (slower(onset(rattle)[:int(0.3 * RATE)], 0.94), 0.31, 0.75)), 0.2), 0.7)
for i, (blow, body, slow) in enumerate((("0223", "2452", 0.72), ("0545", "2455", 0.66), ("0223", "2455", 0.62))):
    hit = onset(take(blow, 0.0 if blow == "0223" else 0.4, 0.7 if blow == "0223" else 1.1))
    write("Thump%d" % (i + 1), fades(mix(0.8, (lowpass(slower(hit, slow), 1500), 0, 1.0), (lowpass(onset(take(body)), 700), 0.01, 0.8), (latch, 0.03, 0.12)), 0.35), 0.95)
wood = take("2750", 20.5, 25.0)
loud = np.abs(lowpass(np.abs(wood), 12))
split = wood[max(0, int(np.argmax(loud)) - int(0.05 * RATE)):][:int(1.0 * RATE)]
for i, slow in enumerate((1.0, 0.86)):
    write("Gives%d" % (i + 1), fades(mix(1.9, (slower(onset(take("0223", 1.7 * i, 0.75 + 1.7 * i)), 0.8), 0, 1.0), (highpass(slower(split, slow), 120), 0.0, 0.9), (lowpass(onset(take("0538", 21.7, 22.4)), 1400), 0.42, 0.8), (onset(take("0545", 3.0, 3.6)), 0.55, 0.35)), 0.6), 0.98)
tick = highpass(onset(take("0771", 1.4, 2.0)), 900)
write("Tap1", fades(mix(0.35, (tick, 0, 1.0), (lowpass(onset(take("0545", 0.4, 0.7)), 500), 0, 0.4)), 0.2), 0.6)
write("Tap2", fades(mix(0.35, (slower(tick, 0.88), 0, 1.0), (lowpass(onset(take("0545", 3.0, 3.3)), 500), 0, 0.4)), 0.2), 0.6)
falls = highpass(take("0771", 1.5, 4.6), 350)
write("Glass1", fades(mix(2.4, (take("0387"), 0, 1.0), (falls, 0.35, 0.5)), 0.8), 0.98)
write("Glass2", fades(mix(2.3, (take("0148"), 0, 1.0), (slower(falls, 1.08), 0.5, 0.45)), 0.8), 0.98)
write("Glass3", fades(mix(2.6, (slower(take("0387"), 0.88), 0, 0.9), (slower(take("0148"), 1.12), 0.04, 0.8), (falls, 0.6, 0.45)), 0.8), 0.98)

# The big wheel turns by itself: iron on iron, slowly, for eight seconds and round again.
groan = lowpass(slower(highpass(take("3207", 4.0, 6.4), 60), 0.32), 1500)
squeal = lowpass(slower(take("3205", 0.4, 1.3), 0.3), 2200)
whole = mix(8.8, (groan, 0.0, 1.0), (squeal, 3.4, 0.4), (slower(groan, 1.2)[::-1], 2.4, 0.55))
k = int(0.8 * RATE)
loop = whole[:-k].copy()
loop[:k] = loop[:k] * np.linspace(0, 1, k) + whole[-k:] * np.linspace(1, 0, k)
write("Wheel", loop, 0.7, 0.0005)
