"""Mixes what the Pack, the Tenant and the birds on the wires sound like.

blender --background --factory-startup --python street_sounds.py -- <download folder> <Audio folder>
All of it is free of rights:

- wolves16.mp3  Chorus of Wolves at Soda Butte, Yellowstone, 11 January 2016. NPS & MSU Acoustic Atlas / Jennifer Jerrett, public domain
                https://www.nps.gov/yell/learn/photosmultimedia/sounds-wolves.htm
- the numbers are recordings by Joseph Sardin, CC0, https://bigsoundbank.com/search?q=<number>:
  0916, 1544, 2954 dogs that bark, growl and cry, 0486 pigs grunting, 0495 steps in the mud, 1172, 1173 somebody whistling for a dog
  3051 to 3054 parquet that creaks, 0671 a newspaper being torn, 1221, 1225, 1227 pages crumpled, 3239 torn paper, 1345 a woman out of breath
  1905 a flock of starlings, 3462, 3463 crows, 2891 to 2893 wings
"""
import glob
import os
import sys

import aud
import numpy as np

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from make_sounds import RATE, highpass, lowpass  # noqa: E402

FROM, TO = sys.argv[sys.argv.index("--") + 1:]


def read(name, start=0.0, end=None, share=1.0):
    """A piece of a recording. Slower (a share below 1) is also lower."""
    sound = aud.Sound(next(f for kind in (".mp3", ".flac") for f in glob.glob(os.path.join(FROM, name + kind))))
    rate, x = int(sound.specs[0]), sound.data().astype(float)
    x = x[int(start * rate):int(end * rate) if end else None].mean(axis=1)
    x = np.interp(np.arange(0, len(x) - 1, share * rate / RATE), np.arange(len(x)), x)
    k = min(len(x) // 4, int(0.004 * RATE))
    x[:k] *= np.linspace(0, 1, k)
    x[-k:] *= np.linspace(1, 0, k)
    return x / np.abs(x).max()


def write(folder, name, x, peak=0.85, up=0.004, down=0.02):
    path = os.path.join(TO, folder, name + ".ogg")
    os.makedirs(os.path.dirname(path), exist_ok=True)
    x = x / np.abs(x).max() * peak
    a, b = int(up * RATE), int(down * RATE)
    if a:
        x[:a] *= np.linspace(0, 1, a)
        x[-b:] *= np.linspace(1, 0, b)
    aud.Sound.buffer(np.ascontiguousarray(x.astype(np.float32).reshape(-1, 1)), RATE).write(path, RATE, 1, aud.FORMAT_FLOAT32, aud.CONTAINER_OGG, aud.CODEC_VORBIS, 88000)
    print("[sound] %-16s %5.2f s" % (folder + "/" + name, len(x) / RATE))


def ring(x, length, over):
    """Its end runs into its beginning."""
    n, k = int(length * RATE), int(over * RATE)
    y = x[:n].copy()
    up = np.sqrt(np.linspace(0, 1, k))
    y[:k] = y[:k] * up + x[n:n + k] * up[::-1]
    return y


def even(x, share=0.5):
    loud = np.sqrt(lowpass(x * x, 5).clip(1e-8))
    return x / (loud + 0.02 * loud.max()) ** share


def room(x, tail, high, amount, seed):
    n = int(tail * RATE)
    wet = lowpass(np.random.default_rng(seed).standard_normal(n), high) * np.exp(-np.linspace(0, 6.5, n))
    wet /= np.sqrt((wet ** 2).sum())
    size = len(x) + n
    return np.concatenate([x, np.zeros(n)]) + amount * np.fft.irfft(np.fft.rfft(x, size) * np.fft.rfft(wet, size), size)


def together(length, parts):
    y = np.zeros(int(length * RATE))
    for at, x, loud in parts:
        a = int(at * RATE)
        n = min(len(x), len(y) - a)
        if n > 0:
            y[a:a + n] += x[:n] * loud
    return y


def at_once(x, above=0.06):
    """Without the silence before it."""
    return x[max(0, int(np.argmax(np.abs(x) > above * np.abs(x).max())) - int(0.012 * RATE)):]


def shape(x, *points):
    """How loud it is over time: (share of its length, loudness)."""
    return x * np.interp(np.linspace(0, 1, len(x)), [p for p, _ in points], [v for _, v in points])


# ---- the Pack ----
# Wolves, a good deal lower than wolves are, and under them the same ones lower still. The valley answers.
for i, (a, b) in enumerate(((4.1, 9.0), (15.0, 19.6), (23.4, 28.9), (31.6, 36.2))):
    x = lowpass(highpass(read("wolves16", a, b, 0.80), 140), 3800)
    deep = lowpass(highpass(read("wolves16", a + 0.3, b - 0.6, 0.56), 90), 1600)
    x = together(len(x) / RATE, [(0, x / x.std(), 1.0), (0.35, deep / deep.std(), 0.55)])
    write("Pack", "Howl%d" % (i + 1), shape(room(np.tanh(x * 0.30), 2.8, 1500, 0.5, 80 + i), (0, 0), (0.07, 1), (0.6, 1), (1, 0)), 0.9, 0.05, 0.9)

# A throat with water in it: the pig under the dog.
wet = [lowpass(read("0486", a, a + 0.8, 0.62), 1400) for a in (0.1, 2.5, 5.9, 9.2)]
for i, (name, a, b) in enumerate((("0916", 3.7, 4.05), ("0916", 15.6, 16.0), ("2954", 0.02, 0.42), ("2954", 7.95, 8.38))):
    x = at_once(highpass(read(name, a, b, 0.70), 90), 0.22)
    write("Pack", "Bark%d" % (i + 1), room(np.tanh(together(0.75, [(0, x, 2.2), (0.02, wet[i], 0.7)])), 0.5, 2200, 0.16, 90 + i), 0.95, 0.002, 0.2)

growl = even(lowpass(highpass(read("0486", 1.9, 6.4, 0.55), 55), 1700), 0.75)
snore = np.tanh(growl / growl.std() * 0.8)
t = np.arange(len(snore)) / RATE
write("Pack", "Growl", ring(snore * (0.72 + 0.28 * np.sin(2 * np.pi * 27 * t)), 6.0, 0.9), 0.75, 0, 0)
for i, (a, bark) in enumerate(((2.2, ("0916", 25.0, 25.3)), (6.0, ("2954", 5.05, 5.4)))):
    rise = shape(read("0486", a, a + 0.5, 0.6), (0, 0.1), (0.8, 1), (1, 0))
    write("Pack", "Leaps%d" % (i + 1), np.tanh(together(1.05, [(0, rise, 0.8), (0.40, at_once(highpass(read(*bark, 0.6), 80), 0.2), 2.4), (0.42, wet[i], 0.8)])), 0.95, 0.01, 0.15)
x = np.tanh(even(read("0486", 2.0, 4.2, 0.8), 0.7) * 1.6)
t = np.arange(len(x)) / RATE
shakes = 0.35 + 0.65 * np.abs(np.sin(2 * np.pi * 2.6 * t)) ** 1.5
write("Pack", "Worries", together(2.4, [(0, x * shakes, 1.0)] + [(0.19 + 0.385 * k, wet[k % 4], 0.5) for k in range(5)]), 0.9, 0.01, 0.2)
# It cries like any dog, and then the water runs out of it.
cry = even(highpass(highpass(read("1544", 1.18, 3.3, 0.74), 620), 620), 0.6)
mud = lowpass(read("0495", 1.0, 3.2, 0.6), 1500)
write("Pack", "Yelps", together(0.95, [(0, shape(cry[:int(0.7 * RATE)] / np.abs(cry).max(), (0, 1), (0.4, 0.8), (1, 0)), 1.6), (0, shape(wet[1], (0, 1), (0.4, 0)), 0.5)]), 0.8, 0.003, 0.25)
write("Pack", "Dies", room(together(4.0, [(0, shape(cry / np.abs(cry).max(), (0, 1), (0.5, 0.7), (1, 0.05)), 1.5), (0.05, wet[2], 0.35), (1.9, shape(mud, (0, 0.2), (0.3, 1), (1, 0)), 0.5)]), 0.8, 1800, 0.2, 99), 0.85, 0.003, 0.8)
# Four feet: two, and two, and then for a moment none.
steps = [lowpass(read("0495", a, a + 0.17, 1.25), 5200) for a in (0.62, 1.30, 2.02, 2.70)]
beat = [(b * 0.46 + at, steps[(b + k) % 4], loud) for b in range(6) for k, (at, loud) in enumerate(((0.0, 0.8), (0.07, 1.0), (0.19, 0.9), (0.25, 1.0)))]
write("Pack", "Paws", ring(together(3.2, beat), 0.46 * 6, 0.02), 0.8, 0, 0)
# Somebody still calls them in for the night.
one, two = read("1172", 0.02, 0.38, 0.86), read("1172", 0.46, 1.08, 0.86)
write("Pack", "Whistle1", room(lowpass(together(1.35, [(0, one, 0.8), (0.46, two, 1.0)]), 4200), 3.2, 1500, 0.6, 71), 0.7, 0.01, 1.0)
write("Pack", "Whistle2", room(lowpass(together(2.6, [(0, read("1173", 1.62, 2.24, 0.88), 0.9), (1.2, read("1173", 3.30, 3.92, 0.88), 1.0)]), 4200), 3.2, 1500, 0.6, 72), 0.7, 0.01, 1.0)

# ---- the Tenant ----
for i, name in enumerate(("3051", "3052", "3053", "3054")):
    x = np.tanh(even(at_once(lowpass(highpass(read(name, 0.0, None, 0.78), 70), 5200)), 0.3) * 4)
    write("Tenant", "Boards%d" % (i + 1), room(x, 0.7, 1500, 0.25, 30 + i), 0.75, 0.01, 0.3)
x = even(lowpass(highpass(together(12.0, [(0, read("0671", 6.2, 7.2, 0.7), 1), (1.2, read("1221", 0.2, 2.1, 0.6), 0.8), (3.9, read("0671", 8.0, 9.0, 0.7), 1), (5.1, read("1227", 0.8, 2.4, 0.6), 0.8), (7.5, read("0671", 10.1, 10.8, 0.6), 1), (8.4, read("1225", 1.0, 2.0, 0.6), 0.8)]), 260), 4200), 0.6)
write("Tenant", "Rustles", ring(np.tanh(x / x.std() * 0.35), 8.8, 0.9), 0.6, 0, 0)
breath = lowpass(highpass(read("1345", 2.0, 4.0, 0.72), 200), 3200)
for i, tears in enumerate(((0.7, 2.4, 5.3), (6.6, 10.2, 11.7))):
    parts = [(0.24 * k, read("0671", a, a + 1.0, (0.95, 0.78, 0.62)[k]), 1.0 - 0.1 * k) for k, a in enumerate(tears)]
    x = together(3.4, parts + [(0.02, read("3239", 0.12, 0.9, 0.8), 0.9), (0.5, shape(breath, (0, 0.2), (0.4, 1), (1, 0)), 0.5)])
    write("Tenant", "Tears%d" % (i + 1), room(np.tanh(at_once(x, 0.12) * 1.4), 0.6, 2500, 0.15, 50 + i), 0.95, 0.002, 0.6)
write("Tenant", "Holes1", np.tanh(3 * together(0.5, [(0, read("1225", 0.1, 0.45, 1.1), 1), (0.03, read("3239", 0.5, 0.8, 1.2), 0.5)])), 0.8, 0.001, 0.2)
write("Tenant", "Holes2", np.tanh(3 * together(0.5, [(0, read("1227", 0.1, 0.45, 1.0), 1), (0.05, read("3239", 0.3, 0.6, 1.3), 0.5)])), 0.8, 0.001, 0.2)
# It closes round her like a page that somebody crumples.
x = together(2.6, [(0, read("1227", 0.1, 2.4, 0.9), 1.0), (0.3, read("1221", 0.2, 2.0, 0.8), 0.8), (0.1, shape(breath[::-1], (0, 0), (0.85, 1), (1, 0)), 0.8)])
write("Tenant", "Takes", shape(np.tanh(x * 1.6), (0, 0.25), (0.75, 1), (0.97, 1), (1, 0)), 0.95, 0.01, 0.03)

# ---- the birds ----
flock = highpass(read("1905"), 900)
at = np.random.default_rng(5)
crows = [highpass(read("3462", a, a + 0.62, s), 350) for a, s in ((0.0, 0.92), (0.68, 1.18), (1.43, 1.0))] + [highpass(read("3463", a, a + 0.5, s), 350) for a, s in ((0.0, 1.3), (0.66, 0.85), (1.4, 1.1), (2.05, 1.45))]
for i in range(3):
    a = int((8 + 13 * i) * RATE)
    many = flock[a:a + int(2.6 * RATE)]
    parts = [(0, many / many.std() * 0.14, 1.0)] + [(0.0 if k == 0 else 1.7 * at.random(), crows[at.integers(len(crows))], 0.35 + 0.3 * at.random()) for k in range(15)]
    x = np.tanh(together(2.6, parts) * 1.5)
    write("Birds", "Scream%d" % (i + 1), room(shape(x, (0, 0.6), (0.04, 1), (0.6, 0.9), (1, 0)), 1.2, 2600, 0.2, 60 + i), 0.95, 0.004, 0.6)
parts = [(0.9 * at.random() ** 1.5, read(("2891", "2892", "2893")[k % 3], 0.2, 1.9, 0.85 + 0.5 * at.random()), 0.3 + 0.4 * at.random()) for k in range(16)]
write("Birds", "Wings", shape(np.tanh(together(3.2, parts) * 0.8), (0, 0.8), (0.15, 1), (0.5, 0.7), (1, 0)), 0.9, 0.004, 0.8)
for i in range(4):
    a = int((3 + 11 * i) * RATE)
    write("Birds", "Murmur%d" % (i + 1), shape(lowpass(flock[a:a + int(2.4 * RATE)], 6500), (0, 0), (0.25, 1), (0.7, 1), (1, 0)), 0.6, 0.05, 0.3)
