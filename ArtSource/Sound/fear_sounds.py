"""Mixes what is there to be afraid of: the last words of those who stayed in Old Pell, the frogs and the loon that fall silent, the static, and the chalk.

blender --background --factory-startup --python fear_sounds.py -- <download folder> <Audio folder> [lost] [nature] [fear]
All of it is free of rights:

- reading_*.mp3   Spoon River Anthology, by Edgar Lee Masters (1915), read by volunteers for LibriVox, public domain; the number is the part
                  https://librivox.org/spoon-river-anthology-by-edgar-lee-masters/
- loon.mp3        common loons on Yellowstone Lake, National Park Service and MSU Acoustic Atlas, Jennifer Jerrett, public domain
                  https://www.nps.gov/yell/learn/photosmultimedia/sounds-commonloon.htm
- the numbers are recordings by Joseph Sardin, CC0, https://bigsoundbank.com/search?q=<number>:
  0541 chalk on blackboard, 0997 and 0998 frogs, 3255 whisper, 0310 radio interference, 0312 crackling radio
"""
import glob
import os
import sys

import aud
import numpy as np

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from make_sounds import RATE, highpass, lowpass  # noqa: E402

FROM, TO, *PARTS = sys.argv[sys.argv.index("--") + 1:]
PARTS = PARTS or ["lost", "nature", "fear"]

# Who it was, whose reading it is (the part), and from where to where. The words are in Scripts/Fear/Lost.cs.
LOST = {
    "TomHadley": ("064", 51.0, 55.0), "RuthVance": ("202", 25.85, 30.1), "DrWrey": ("031", 13.7, 19.3), "EdithMarsh": ("017", 20.2, 26.6),
    "JonasKline": ("155", 17.3, 22.2), "NoraBrandt": ("185", 23.6, 29.5), "WaltDecker": ("132", 21.4, 25.9), "AgnesVoss": ("204", 41.8, 46.6),
    "LenaHollis": ("003", 9.2, 13.95), "Nobody": ("121", 11.55, 16.6), "PercyFarrow": ("029", 19.8, 25.9), "IrisPell": ("221", 55.2, 60.8),
    "HenryStoll": ("167", 16.1, 19.0), "DeliaCrane": ("210", 17.75, 21.95), "CalHollis": ("140", 9.2, 15.15), "AugustSiever": ("030", 30.4, 35.5),
}


def read(name, start=0.0, end=None, mono=True):
    sound = aud.Sound(glob.glob(os.path.join(FROM, name + ".*"))[0])
    rate, x = int(sound.specs[0]), sound.data().astype(float)
    x = x[int(start * rate):int(end * rate) if end else None].mean(axis=1)
    return x if rate == RATE else np.interp(np.arange(0, len(x) - 1, rate / RATE), np.arange(len(x)), x)


def write(name, x, peak=0.85, up=0.006, down=0.006):
    path = os.path.join(TO, name + ".ogg")
    os.makedirs(os.path.dirname(path), exist_ok=True)
    x = x / np.abs(x).max() * peak
    a, b = int(up * RATE), int(down * RATE)
    if a:
        x[:a] *= np.linspace(0, 1, a)
        x[-b:] *= np.linspace(1, 0, b)
    aud.Sound.buffer(np.ascontiguousarray(x.astype(np.float32).reshape(-1, 1)), RATE).write(path, RATE, 1, aud.FORMAT_FLOAT32, aud.CONTAINER_OGG, aud.CODEC_VORBIS, 88000)
    print("[sound] %-20s %5.2f s" % (name, len(x) / RATE))


def quiet_near(x, at, within=0.28):
    """The quietest moment around a time, to cut there."""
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
    """Every word comes out about as loud as the next."""
    loud = np.sqrt(lowpass(x * x, 5).clip(1e-8))
    return x / (loud + 0.02 * loud.max()) ** share


def room(x, tail, high, amount, seed):
    n = int(tail * RATE)
    wet = lowpass(np.random.default_rng(seed).standard_normal(n), high) * np.exp(-np.linspace(0, 6.5, n))
    wet /= np.sqrt((wet ** 2).sum())
    size = len(x) + n
    return np.concatenate([x, np.zeros(n)]) + amount * np.fft.irfft(np.fft.rfft(x, size) * np.fft.rfft(wet, size), size)


if "lost" in PARTS:
    for i, (name, (part, start, end, *close)) in enumerate(LOST.items()):
        x = read("reading_" + part)
        x = x[quiet_near(x, start, *close):quiet_near(x, end)]
        x = even(lowpass(highpass(x, 150), 5200))
        x /= np.abs(x).max()
        # They speak from under water, and the machine is the only one that hears past it.
        t = np.arange(len(x)) / RATE
        slow = np.cumsum(1 + 0.006 * np.sin(2 * np.pi * 0.7 * t + i) + 0.002 * np.sin(2 * np.pi * 5.3 * t))
        x = np.interp(slow / slow[-1] * (len(x) - 1), np.arange(len(x)), x)
        x = room(np.concatenate([np.zeros(int(0.12 * RATE)), x]), 0.7, 1400, 0.30, i)
        write("Lost/" + name, np.tanh(x / np.abs(x).max() * 1.6), 0.8, 0.02, 0.4)

if "nature" in PARTS:
    x = lowpass(highpass(read("0998"), 500), 9000)
    e = np.array([np.sqrt((x[i:i + RATE] ** 2).mean()) for i in range(0, len(x) - RATE, RATE)])
    at = min(range(len(e) - 36), key=lambda i: e[i:i + 36].std() / e[i:i + 36].mean()) * RATE
    x = ring(x[at:], 32, 2.5)
    write("Nature/Frogs", np.tanh(x / np.sqrt((x ** 2).mean()) * 0.12), 0.5, 0, 0)
    for i, (start, end) in enumerate(((44.5, 49.0), (68.0, 73.5), (100.5, 105.5))):
        x = read("loon")
        x = x[quiet_near(x, start, 0.8):quiet_near(x, end, 0.8)]
        write("Nature/Loon%d" % (i + 1), room(lowpass(highpass(x, 380), 5000), 2.6, 1800, 0.35, 50 + i), 0.75, 0.15, 1.2)

if "fear" in PARTS:
    hum, crackle = highpass(read("0310"), 250), highpass(read("0312"), 400)
    n = len(hum)
    crackle = np.concatenate([crackle, crackle[::-1], crackle])[:n]  # there and back, so that it has no seam
    x = lowpass(hum / hum.std() * 0.6 + crackle / crackle.std(), 4200)
    write("Fear/Static", ring(x, n / RATE - 1.2, 1.0), 0.8, 0, 0)
    x = lowpass(highpass(read("3255"), 700), 3200)
    x = even(x, 0.4)
    k = int(3.7 * RATE)
    y = x + 0.8 * np.roll(x, k)[::-1]  # one of them backwards, so that nobody can say what it is
    write("Fear/Whispers", ring(y, 24, 1.5), 0.7, 0, 0)
    x = highpass(read("0541"), 250)
    e = np.convolve(x * x, np.ones(RATE // 2), "same")
    first = int(np.clip(np.argmax(e) - 1.5 * RATE, 0, len(x) - 5 * RATE))
    for i, start in enumerate((first, max(0, first - int(6 * RATE)))):
        write("Fear/Chalk%d" % (i + 1), x[start:start + int(3.6 * RATE)], 0.6, 0.02, 0.2)
