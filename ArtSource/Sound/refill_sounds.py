"""Mixes the third chapter: oars, the wheel of gate two and the water behind it, and the two lines of Nell's that Wren takes with her.

blender --background --factory-startup --python refill_sounds.py -- <download folder> <Audio folder>
Nell comes from Story/NellReel.ogg, which evening_sounds.py makes from a recording in the public domain.
The numbers are recordings by Joseph Sardin, CC0, https://bigsoundbank.com/search?q=<number>:
  1514 rowing slowly, 1513 rowing quickly, 0683 grinding of a metal gate, 1231 metallic squeaks of a hand brake, 1133 winch with a chain hoist,
  0616 gnashing metal door, 1519 and 1521 big splashes, 1534 small splash, 0219 small mountain waterfall
"""
import glob
import os
import sys

import aud
import numpy as np

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from make_sounds import RATE, curve, highpass, lowpass  # noqa: E402

FROM, TO = sys.argv[sys.argv.index("--") + 1:]
rng = np.random.default_rng(1954)


def load(path):
    sound = aud.Sound(path)
    rate, x = int(sound.specs[0]), sound.data().astype(float).mean(axis=1)
    return x if rate == RATE else np.interp(np.arange(0, len(x) - 1, rate / RATE), np.arange(len(x)), x)


def take(name, start=0.0, end=None):
    x = load(glob.glob(os.path.join(FROM, name + ".*"))[0])
    return x[int(start * RATE):int(end * RATE) if end else None].copy()


def mine(name):
    return load(os.path.join(TO, name + ".ogg"))


def slowed(x, speed):
    return np.interp(np.arange(0, len(x) - 1, speed), np.arange(len(x)), x)


def full(x):
    return x / np.abs(x).max()


def level(x, speed=9):
    return np.sqrt(lowpass(x * x, speed).clip(1e-10))


def hall(x, tail, amount, dull=2600):
    n = int(tail * RATE)
    wet = lowpass(rng.standard_normal(n), dull) * np.exp(-np.linspace(0, 6.5, n))
    wet /= np.sqrt((wet ** 2).sum())
    size = len(x) + n
    y = np.fft.irfft(np.fft.rfft(x, size) * np.fft.rfft(wet, size), size)
    return np.concatenate([x, np.zeros(n)]) + amount * y


def add(*parts):
    """(when, what) laid over each other."""
    out = np.zeros(max(int(at * RATE) + len(x) for at, x in parts))
    for at, x in parts:
        out[int(at * RATE):int(at * RATE) + len(x)] += x
    return out


def write(name, x, peak=0.85, quiet_ends=0.006, kbit=88, loop=False):
    path = os.path.join(TO, name + ".ogg")
    os.makedirs(os.path.dirname(path), exist_ok=True)
    x = x.copy()
    if not loop:
        k = int(quiet_ends * RATE)
        x[:k] *= np.linspace(0, 1, k)
        x[-k:] *= np.linspace(1, 0, k)
    x = full(x) * peak
    aud.Sound.buffer(np.ascontiguousarray(x.astype(np.float32).reshape(-1, 1)), RATE).write(path, RATE, 1, aud.FORMAT_FLOAT32, aud.CONTAINER_OGG, aud.CODEC_VORBIS, kbit * 1000)
    print("[sound] %-20s %5.2f s" % (name, len(x) / RATE))


def round_and_round(x, over):
    """Its end runs into its beginning."""
    k = int(over * RATE)
    fade = np.linspace(0, 1, k)
    body = x[k:].copy()
    body[-k:] = body[-k:] * np.sqrt(1 - fade) + x[:k] * np.sqrt(fade)
    return body


# ---- the boat ----
for i, (rec, a, b) in enumerate((("1513", 4.8, 6.5), ("1513", 12.2, 14.0), ("1513", 17.2, 19.1), ("1513", 24.7, 26.4), ("1514", 13.9, 15.4))):
    s = highpass(take(rec, a, b), 70)
    s = s / (level(s, 12) + 0.12 * np.abs(s).max()) ** 0.35
    write("Boat/Oars%d" % (i + 1), s * curve([(0, 0.4), (0.12, 1), ((b - a) * 0.72, 0.85), (b - a, 0)], len(s)), 0.8, 0.02)
for i, (a, b, speed) in enumerate(((0.35, 0.75, 0.52), (1.95, 2.40, 0.60), (5.10, 5.50, 0.5))):
    s = lowpass(highpass(slowed(take("1231", a, b), speed), 140), 2600)
    write("Boat/Creak%d" % (i + 1), s, 0.6, 0.03)
wood = [load(p) for p in sorted(glob.glob(os.path.join(TO, "Steps", "Wood*.wav")))][:3]
for i, s in enumerate(wood):
    s = lowpass(slowed(s, 0.55), 1100)
    t = np.arange(len(s)) / RATE
    write("Boat/Knock%d" % (i + 1), hall(full(s) + 0.7 * np.sin(2 * np.pi * (92 - 11 * i) * t) * np.exp(-t * 16), 0.4, 0.18, 1400), 0.8)
for i, (rec, end) in enumerate((("1534", None), ("1519", 1.9), ("1521", 2.4))):
    write("Boat/Splash%d" % (i + 1), take(rec, 0, end), 0.8, 0.01)

# ---- the wheel ----
grinds = [take("0683", 2.3, 3.3), take("0683", 6.9, 8.0), take("0683", 21.2, 22.6)]
squeaks = [take("1231", 1.95, 2.4), take("1231", 7.15, 7.6), take("1231", 11.6, 12.2)]
for i, (grind, squeak) in enumerate(zip(grinds, squeaks)):
    low = highpass(slowed(grind, 0.74 + 0.05 * i), 90)
    high = lowpass(highpass(slowed(squeak, 0.44 + 0.04 * i), 300), 5200)
    sticks = lowpass(rng.standard_normal(int(0.16 * RATE)), 700) * np.exp(-np.linspace(0, 7, int(0.16 * RATE)))
    write("Story/Wheel%d" % (i + 1), hall(add((0.0, full(sticks) * 0.7), (0.30, full(low)), (0.42, full(high) * 0.55)), 1.4, 0.35, 2200), 0.9)

# ---- the gate, and what has waited behind it since Monday ----
slam = lowpass(slowed(take("0616", 0.05, 1.8), 0.6), 2600)
chain = lowpass(slowed(take("1133", 2.0, 5.0), 0.7), 1800)
chain = chain * curve([(0, 0), (0.5, 0.7), (3.0, 0.8), (len(chain) / RATE, 0)], len(chain))
n = int(6.5 * RATE)
t = np.arange(n) / RATE
roar = lowpass(rng.standard_normal(n), 240) * curve([(0, 0), (1.4, 0.1), (3.2, 1), (6.5, 0.0)], n)
boom = np.sin(2 * np.pi * (31 * t + 5 * (1 - np.exp(-t * 3)))) * np.exp(-np.maximum(0, t - 0.2) * 1.0) * np.clip(t * 6, 0, 1)
write("Story/GateOpens", hall(add((0, full(slam) * 0.8), (0.35, full(chain) * 0.35), (0, full(roar) * 0.8), (0.9, boom * 0.7)), 2.0, 0.35, 1500), 0.95, 0.02)
falls = take("0219", 3, 16)
rush = full(lowpass(slowed(falls, 0.62), 3800)) + 0.9 * full(lowpass(rng.standard_normal(int(len(falls) / 0.62)), 190))[:len(slowed(falls, 0.62))]
write("Story/Rush", round_and_round(rush[:int(13 * RATE)], 1.5), 0.8, loop=True)

# ---- something with a green light passes underneath ----
long = slowed(take("1133", 4, 12), 0.30)[:int(10 * RATE)]
n = len(long)
t = np.arange(n) / RATE
moan = lowpass(highpass(long, 30), 210)
hum = np.sin(2 * np.pi * 43 * t + 1.5 * np.sin(2 * np.pi * 0.31 * t)) + 0.5 * np.sin(2 * np.pi * 64.7 * t)
write("Story/Underneath", (full(moan) + 0.35 * hum) * curve([(0, 0), (3.2, 0.7), (4.8, 1), (6.5, 0.6), (n / RATE, 0)], n), 0.9, 0.05)

# ---- Nell ----
reel = mine("Story/NellReel")
one, two = reel[int(52.33 * RATE):int(56.70 * RATE)], reel[int(57.76 * RATE):int(61.22 * RATE)]
second = 4.35
verse = add((0, one * curve([(0, 1), (4.2, 1), (4.37, 0.3)], len(one))), (second, two))
write("Story/NellVerse", verse, 0.9, 0.012, 112)
print("[sound] her second line begins at %.2f s" % second)

# ---- and what says it has her voice ----
other = reel[int(16.0 * RATE):int(30.0 * RATE)]
piece = lambda a, b: other[int(a * RATE):int(b * RATE)].copy()  # noqa: E731
parts, at = [], 0.0
for a, b, speed, back in ((0.9, 2.3, 0.86, False), (2.4, 3.3, 0.80, True), (0.9, 1.8, 0.74, False), (6.5, 8.0, 0.83, False), (8.2, 9.3, 0.72, True), (10.7, 12.2, 0.80, False), (6.5, 7.4, 0.66, False)):
    s = slowed(piece(a, b), speed)
    s = s[::-1] if back else s
    k = int(0.05 * RATE)
    s[:k] *= np.linspace(0, 1, k)
    s[-k:] *= np.linspace(1, 0, k)
    parts.append((at, s))
    at += len(s) / RATE + 0.35
s = add(*parts)
t = np.arange(len(s)) / RATE
s = 0.7 * s + 0.5 * s * np.sin(2 * np.pi * 57 * t) + 0.35 * np.concatenate([np.zeros(int(0.011 * RATE)), s])[:len(s)]
s = hall(lowpass(highpass(s, 200), 3600), 1.6, 0.45, 2000)
write("Story/Stolen", round_and_round(s, 1.0), 0.85, loop=True)

# ---- the green flame goes out ----
puff = lowpass(highpass(rng.standard_normal(int(0.7 * RATE)), 160), 1300) * np.exp(-np.linspace(0, 6, int(0.7 * RATE)))
down = slowed(mine("Story/LampCatches"), 0.7)[::-1][-int(0.8 * RATE):]
write("Story/GoesOut", hall(add((0, down * np.linspace(0, 1, len(down)) * 0.6), (0.6, full(puff) * 0.7)), 1.2, 0.3), 0.8)
