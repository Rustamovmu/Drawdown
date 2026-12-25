"""Mixes what the Night Shift sounds like.

blender --background --factory-startup --python night_sounds.py -- <download folder> <Audio folder>
All of it is free of rights. The numbers are recordings by Joseph Sardin, CC0, https://bigsoundbank.com/search?q=<number>:

- 0378 a big key in a lock and 1540 the lock of a barn: the key that is turned in the iron box
- 2655 a wind-up clock: the clock she carries
- 1469 the country at night, 0429 owls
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
    sound = aud.Sound(sorted(glob.glob(os.path.join(FROM, "**", name + ".*"), recursive=True))[0])
    rate, x = int(sound.specs[0]), sound.data().astype(float).mean(axis=1)
    x = x[int(start * rate):int(end * rate) if end else None]
    return x if rate == RATE else np.interp(np.arange(0, len(x) - 1, rate / RATE), np.arange(len(x)), x)


def even(x):
    return x / np.abs(x).max()


def onset(x, share=0.2, before=0.01):
    first = int(np.argmax(np.abs(x) > np.abs(x).max() * share))
    return x[max(0, first - int(before * RATE)):]


def mix(seconds, *parts):
    out = np.zeros(int(seconds * RATE))
    for x, at, loud in parts:
        i = int(at * RATE)
        n = min(len(x), len(out) - i)
        out[i:i + n] += even(x)[:n] * loud
    return out


def write(name, x, peak, first=0.004, last=0.004, rate=88000):
    path = os.path.join(TO, "Night", name + ".ogg")
    os.makedirs(os.path.dirname(path), exist_ok=True)
    x = even(x) * peak
    a, b = int(first * RATE), int(last * RATE)
    x[:a] *= np.linspace(0, 1, a)
    x[-b:] *= np.linspace(1, 0, b)
    aud.Sound.buffer(np.ascontiguousarray(x.astype(np.float32).reshape(-1, 1)), RATE).write(path, RATE, 1, aud.FORMAT_FLOAT32, aud.CONTAINER_OGG, aud.CODEC_VORBIS, rate)
    print("[sound] Night/%-8s %5.2f s" % (name, len(x) / RATE))


def loop(x, seconds):
    """Its end runs into its beginning."""
    k = int(seconds * RATE)
    y = x[:-k].copy()
    t = np.linspace(0, np.pi / 2, k)
    y[:k] = y[:k] * np.sin(t) + x[-k:] * np.cos(t)
    return y


stamp = onset(take("1540", 0.9, 1.6))
for i, (a, b) in enumerate(((0.8, 2.1), (6.6, 7.9), (12.4, 13.7))):  # in, round, and the clock bites the paper
    write("Key%d" % (i + 1), mix(1.5, (onset(take("0378", a, b)), 0.0, 0.8), (stamp, 0.55, 1.0), (lowpass(stamp, 420), 0.56, 0.8)), 0.92, last=0.3)
write("Ticks", loop(highpass(take("2655", 8.0, 21.0), 220), 0.05), 0.6, 0.0005, 0.0005)
write("Air", loop(highpass(take("1469", 20.0, 78.0), 60), 5.0), 0.75, 0.0005, 0.0005, 72000)
write("Owl1", highpass(take("0429", 0.2, 2.6), 180), 0.8, 0.05, 0.4)
write("Owl2", highpass(take("0429", 19.6, 23.4), 180), 0.8, 0.05, 0.4)
