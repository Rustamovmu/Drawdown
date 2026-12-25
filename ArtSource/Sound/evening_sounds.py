"""Mixes the second chapter: Nell on her reel, the water that Mr. Crewe leaves on a tape, the siren at the pump station.

blender --background --factory-startup --python evening_sounds.py -- <download folder> <Audio folder>
All of it is free of rights:

- nell_all.wav   A Child's Garden of Verses, by Robert Louis Stevenson (1885), read by Arctura for LibriVox, public domain
                 https://librivox.org/a-childs-garden-of-verses-by-robert-louis-stevenson ("The Lamplighter" begins at 28:11 of arctura_1)
- voice.mp3      Crossing the Bar, by Alfred Tennyson, read by David Wales for LibriVox, public domain. Here only its rhythm is used:
                 water that rises and falls the way a man speaks
- siren.ogg      Civil defense siren in St. Paul, Minnesota, by Techtonic, public domain
                 https://commons.wikimedia.org/wiki/File:Civil-defense-siren-constant.ogg
- the numbers are recordings by Joseph Sardin, CC0, https://bigsoundbank.com/search?q=<number>:
  0150 water bubbles, 0183 water bubble 2, 0192 swirl in the water, 1026 gurgling sink 1, 0565 cassette player, play, 0566 cassette player, rewind and stop
"""
import glob
import os
import sys

import aud
import numpy as np

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from make_sounds import RATE, curve, highpass, lowpass  # noqa: E402

FROM, TO = sys.argv[sys.argv.index("--") + 1:]
rng = np.random.default_rng(1151)


def load(path):
    sound = aud.Sound(path)
    rate, x = int(sound.specs[0]), sound.data().astype(float).mean(axis=1)
    return x if rate == RATE else np.interp(np.arange(0, len(x) - 1, rate / RATE), np.arange(len(x)), x)


def take(name, start=0.0, end=None):
    x = load(glob.glob(os.path.join(FROM, name + ".*"))[0])
    return x[int(start * RATE):int(end * RATE) if end else None].copy()


def write(name, x, peak=0.85, quiet_ends=0.006, kbit=88):
    path = os.path.join(TO, "Story", name + ".ogg")
    x = x / np.abs(x).max() * peak
    k = int(quiet_ends * RATE)
    x[:k] *= np.linspace(0, 1, k)
    x[-k:] *= np.linspace(1, 0, k)
    aud.Sound.buffer(np.ascontiguousarray(x.astype(np.float32).reshape(-1, 1)), RATE).write(path, RATE, 1, aud.FORMAT_FLOAT32, aud.CONTAINER_OGG, aud.CODEC_VORBIS, kbit * 1000)
    print("[sound] Story/%-14s %5.2f s" % (name, len(x) / RATE))


def hall(x, tail, amount, dull=2600):
    n = int(tail * RATE)
    wet = lowpass(rng.standard_normal(n), dull) * np.exp(-np.linspace(0, 6.5, n))
    wet /= np.sqrt((wet ** 2).sum())
    size = len(x) + n
    y = np.fft.irfft(np.fft.rfft(x, size) * np.fft.rfft(wet, size), size)
    return np.concatenate([x, np.zeros(n)]) + amount * y


def level(x, speed=9):
    return np.sqrt(lowpass(x * x, speed).clip(1e-10))


# ---- Nell ----
# Three verses, one breath between them. On the tape of 1954 a child of nine reads as well as she can.
begins, ends = 1694.30, 1754.35
nell = highpass(take("nell_all", begins, ends), 90)
nell /= np.abs(nell).max()
t = np.arange(len(nell)) / RATE
drift = np.cumsum(1 + 0.0022 * np.sin(2 * np.pi * 0.42 * t) + 0.0007 * np.sin(2 * np.pi * 5.3 * t))
nell = np.interp(drift / drift[-1] * (len(nell) - 1), np.arange(len(nell)), nell)
nell = nell / (level(nell) + 0.03) ** 0.35
nell = np.tanh(nell / np.abs(nell).max() * 1.9)
nell = lowpass(highpass(nell, 170), 4600)
nell = hall(nell, 0.7, 0.16)[:len(nell)]
lead = int(1.7 * RATE)
whole = np.concatenate([np.zeros(lead), nell / np.abs(nell).max(), np.zeros(int(2.4 * RATE))])
hiss = lowpass(highpass(rng.standard_normal(len(whole)), 900), 5200)
hum = np.sin(2 * np.pi * 60 * np.arange(len(whole)) / RATE) + 0.4 * np.sin(2 * np.pi * 180 * np.arange(len(whole)) / RATE + 1)
turning = 1 + 0.25 * np.sin(2 * np.pi * 0.83 * np.arange(len(whole)) / RATE)  # once round, once round
whole = whole + hiss / hiss.std() * 0.011 * turning + hum * 0.0035
write("NellReel", whole, 0.9, 0.05, 112)
marks = (1694.44, 1699.80, 1704.30, 1709.44, 1715.00, 1719.20, 1723.85, 1728.69, 1735.20, 1739.40, 1744.95, 1750.38)
stops = (1698.54, 1702.95, 1708.45, 1712.30, 1718.25, 1722.55, 1727.75, 1732.45, 1738.40, 1743.30, 1749.35, 1753.80)
print("[sound] her lines: " + ", ".join("(%.2f, %.2f)" % (a - begins + 1.7, b - a) for a, b in zip(marks, stops)))

# ---- what is left of Mr. Crewe ----
water = [take(n) for n in ("0150", "0183", "0192", "1026")]
water = [w / (level(w, 5) + 0.15 * level(w, 5).mean()) for w in water]  # always running, never louder or softer by itself
long = max(len(w) for w in water)
water = sum(np.resize(w, long) * g for w, g in zip(water, (1.0, 0.8, 0.9, 0.7)))
voice = highpass(take("voice"), 70)
edges = [110, 260, 420, 640, 920, 1300, 1800, 2500, 3500, 5000]
for i, (a, b, at) in enumerate(((13.4, 15.9, 1.0), (18.7, 21.4, 8.0), (28.9, 31.5, 15.0))):
    words = voice[int(a * RATE):int(b * RATE)]
    flow = water[int(at * RATE):int(at * RATE) + len(words)]
    out = np.zeros(len(words))
    for lo, hi in zip(edges, edges[1:]):
        out += lowpass(highpass(flow, lo), hi) * level(lowpass(highpass(words, lo), hi), 11) * (hi / 900) ** 0.35
    out = out / np.abs(out).max() + 0.10 * lowpass(flow, 900) / np.abs(flow).max()  # it never quite stops
    write("Crewe%d" % (i + 1), hall(out, 0.9, 0.25, 1800), 0.8, 0.02)

# ---- the siren ----
siren = take("siren", 1.7, 9.3)
siren = siren * curve([(0, 0.5), (1.6, 1), (5.6, 1), (7.6, 0)], len(siren))
write("DamSiren", lowpass(highpass(np.tanh(siren / np.abs(siren).max() * 1.6), 130), 5200), 0.9, 0.02)

# ---- a machine from Odell's cellar ----
keys = take("0565")
loud = level(keys, 40)
peak = int(np.argmax(loud))
clunk = keys[max(0, peak - int(0.12 * RATE)):peak + int(0.5 * RATE)]
stop = take("0566")
last = int(np.argmax(level(stop, 40)[int(4 * RATE):])) + int(4 * RATE)
off = stop[last - int(0.1 * RATE):last + int(0.4 * RATE)]
write("ReelOn", hall(lowpass(clunk, 5200), 0.25, 0.12), 0.75)
write("ReelOff", hall(lowpass(off, 5200), 0.25, 0.12), 0.7)

# ---- he stands behind her ----
steps = [load(p) for p in sorted(glob.glob(os.path.join(TO, "Steps", "Mud*.*"))) if not p.endswith(".meta")][:4]
walk = np.zeros(int(3.0 * RATE))
for i, at in enumerate((0.05, 0.86, 1.70)):
    s = steps[i % len(steps)]
    s = s[:len(walk) - int(at * RATE)]
    walk[int(at * RATE):int(at * RATE) + len(s)] += s / np.abs(s).max() * (0.55 + 0.2 * i)
write("WetSteps", hall(lowpass(walk, 4200), 1.1, 0.3), 0.8)
gulp = take("0183", 5.8, 8.2)
slow = np.interp(np.arange(0, len(gulp) - 1, 0.42), np.arange(len(gulp)), gulp)
slow = slow * curve([(0, 1), (len(slow) / RATE * 0.5, 0.7), (len(slow) / RATE, 0)], len(slow))
t = np.arange(len(slow)) / RATE
thud = np.sin(2 * np.pi * (34 * t + 9 * (1 - np.exp(-t * 7)))) * np.exp(-t * 1.9)
cold = lowpass(highpass(rng.standard_normal(len(slow)), 1800), 5200) * np.exp(-((t - 0.10) / 0.16) ** 2)
write("HeStandsThere", hall(slow / np.abs(slow).max() * 0.75 + thud * 0.95 + cold / np.abs(cold).max() * 0.22, 2.2, 0.4), 0.95)

# ---- every lamp in the street, once ----
catches = load(os.path.join(TO, "Story", "LampCatches.ogg"))
down = np.interp(np.arange(0, len(catches) - 1, 0.62), np.arange(len(catches)), catches)[::-1]
down = down[-int(1.5 * RATE):]
gap = np.zeros(int(0.55 * RATE))
write("LampsDip", np.concatenate([down * np.linspace(0.2, 1, len(down)), gap, catches]), 0.8)
