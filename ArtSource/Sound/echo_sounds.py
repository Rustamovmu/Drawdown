"""Mixes what the Echo sounds like: the voices it calls with, what is left of them when it comes nearer, and how it breaks.

blender --background --factory-startup --python echo_sounds.py -- <download folder> <Audio folder>
All of it is free of rights:

- listeners/*.mp3  The Listeners, by Walter de la Mare (1912), read by twelve volunteers for LibriVox, public domain
                   https://librivox.org/the-listeners-by-walter-de-la-mare/
                   Odell's is Nemo's voice, Ada's is Rosemarie DeSapio's. When it breaks, all twelve are in it.
- the numbers are recordings by Joseph Sardin, CC0, https://bigsoundbank.com/search?q=<number>:
  1643 to 1650 plates that break on concrete, 1641 the pieces being swept up, 1345 a woman out of breath
"""
import glob
import os
import sys

import aud
import numpy as np

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from make_sounds import RATE, highpass, lowpass  # noqa: E402

FROM, TO = sys.argv[sys.argv.index("--") + 1:]

# "Is there anybody there?", twice, and "Tell them I came, and no one answered, that I kept my word."
CALLS = {"Man": ("nr", (9.00, 10.42), (30.00, 31.70), (90.52, 95.60)), "Woman": ("rd", (8.20, 9.62), (26.78, 28.42), (84.62, 88.30))}
# Where each of the twelve asks for the second time.
ALL = {"ag": (27.05, 28.95), "bk": (32.95, 34.80), "dl": (31.30, 33.25), "lah": (29.50, 31.35), "lcw": (24.50, 26.20), "mas": (27.20, 28.75), "nr": (30.00, 31.70),
       "ps": (23.95, 25.65), "rd": (26.78, 28.42), "ta": (28.95, 30.50), "tp": (30.80, 33.05), "vb": (29.90, 31.50)}


def read(name, start=0.0, end=None):
    sound = aud.Sound(next(f for kind in (".flac", ".mp3") for f in glob.glob(os.path.join(FROM, name + kind))))
    rate, x = int(sound.specs[0]), sound.data().astype(float)
    x = x[int(start * rate):int(end * rate) if end else None].mean(axis=1)
    return x if rate == RATE else np.interp(np.arange(0, len(x) - 1, rate / RATE), np.arange(len(x)), x)


def write(name, x, peak=0.85, up=0.006, down=0.006):
    path = os.path.join(TO, "Echo", name + ".ogg")
    os.makedirs(os.path.dirname(path), exist_ok=True)
    x = x / np.abs(x).max() * peak
    a, b = int(up * RATE), int(down * RATE)
    if a:
        x[:a] *= np.linspace(0, 1, a)
        x[-b:] *= np.linspace(1, 0, b)
    aud.Sound.buffer(np.ascontiguousarray(x.astype(np.float32).reshape(-1, 1)), RATE).write(path, RATE, 1, aud.FORMAT_FLOAT32, aud.CONTAINER_OGG, aud.CODEC_VORBIS, 88000)
    print("[sound] %-12s %5.2f s" % (name, len(x) / RATE))


def quiet_near(x, at, within=0.2):
    loud = lowpass(x * x, 14)
    a, b = max(0, int((at - within) * RATE)), min(len(x), int((at + within) * RATE))
    return a + int(np.argmin(loud[a:b]))


def ring(x, length, over):
    n, k = int(length * RATE), int(over * RATE)
    y = x[:n].copy()
    up = np.sqrt(np.linspace(0, 1, k))
    y[:k] = y[:k] * up + x[n:n + k] * up[::-1]
    return y


def even(x, share=0.5):
    loud = np.sqrt(lowpass(x * x, 5).clip(1e-8))
    return x / (loud + 0.02 * loud.max()) ** share


def slower(x, share):
    return np.interp(np.arange(0, len(x) - 1, share), np.arange(len(x)), x)


def room(x, tail, high, amount, seed):
    n = int(tail * RATE)
    wet = lowpass(np.random.default_rng(seed).standard_normal(n), high) * np.exp(-np.linspace(0, 6.5, n))
    wet /= np.sqrt((wet ** 2).sum())
    size = len(x) + n
    return np.concatenate([x, np.zeros(n)]) + amount * np.fft.irfft(np.fft.rfft(x, size) * np.fft.rfft(wet, size), size)


def said(who, start, end, near=0.08):
    x = read("listeners/" + who)
    x = x[quiet_near(x, start, near):quiet_near(x, end, near)]
    x = even(lowpass(highpass(x, 170), 6500), 0.35)
    return x / np.sqrt((x ** 2).mean())


def together(length, parts):
    y = np.zeros(int(length * RATE))
    for at, x in parts:
        a = int(at * RATE)
        n = min(len(x), len(y) - a)
        y[a:a + n] += x[:n]
    return y


for i, (name, (who, *lines)) in enumerate(CALLS.items()):
    for ending, (start, end) in zip(("1", "2", "Goes"), lines):
        # Across a street at night, and exactly the same every time.
        x = slower(said(who, start, end), 0.97)
        write(name + ending, room(np.tanh(x * 0.5), 1.3, 2200, 0.34, 7 + i), 0.85, 0.02, 0.5)

# What it does while it walks: the same voices, the wrong way round, with nothing said loudly.
parts = [read("listeners/" + who, 40 + 3 * i, 56 + 3 * i)[::-1] for i, who in enumerate(("nr", "rd", "vb", "mas"))]
x = sum(even(lowpass(highpass(p, 420), 2500), 0.6)[:15 * RATE] / p.std() * w for p, w in zip(parts, (1.0, 0.9, 0.5, 0.5)))
write("Backwards", ring(x, 13, 1.5), 0.6, 0, 0)
x = slower(highpass(read("1641"), 300), 0.55)
x = even(lowpass(x, 3800), 0.45)
write("Grinds", ring(x[int(1.0 * RATE):], 9, 0.8), 0.7, 0, 0)

# It has her: every voice drawn in at once, and cut off.
breath = highpass(read("1345"), 250)
loud = np.convolve(breath ** 2, np.ones(RATE // 2), "same")
at = int(np.argmax(loud[RATE:-2 * RATE])) + RATE
x = together(1.7, [(0.0, said(w, *ALL[w])[::-1] * (0.4 + 0.1 * k)) for k, w in enumerate(("vb", "mas", "rd", "nr"))])
gasp = breath[at:at + int(1.7 * RATE)][::-1]
x = (x / x.std() + 1.1 * gasp / gasp.std()) * np.linspace(0.02, 1, len(x)) ** 2.2
write("Takes", np.tanh(x * 0.7), 0.95, 0.01, 0.015)

# It breaks. First the plates, then all of them, and one after the other they have been let go.
for take, plates in enumerate((("1643", "1646", "1650"), ("1645", "1647", "1649"))):
    parts = [(0.03 * k + 0.05 * k * k, slower(highpass(read(p), 120), (0.62, 0.8, 1.0)[k]) / 1.0) for k, p in enumerate(plates)]
    write("Breaks%d" % (take + 1), room(together(2.4, [(a, p / np.abs(p).max()) for a, p in parts]), 0.5, 3000, 0.2, 40 + take), 0.95, 0.001, 0.4)
dice, parts = np.random.default_rng(12), []
for k, who in enumerate(dice.permutation(list(ALL))):
    x = said(who, *ALL[who])
    for again in range(1 + (11 - k) // 4):
        parts.append((0.10 * k + again * (1.7 + 0.13 * k) + 0.2 * dice.random(), x * (0.75 - 0.18 * again)))
last = said("rd", *ALL["rd"])
x = together(8.6, parts + [(6.0, last * 0.35)])
fade = np.ones(len(x))
a, b = int(1.5 * RATE), int(6.0 * RATE)
fade[a:b] = np.linspace(1, 0.25, b - a) ** 1.5
fade[b:] = 1
write("All", room(np.tanh(x * fade * 0.4), 2.4, 1800, 0.45, 60), 0.85, 0.1, 1.5)
