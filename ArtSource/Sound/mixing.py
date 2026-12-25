"""What the scripts that mix recordings have in common: reading a piece of one, putting it in a room, laying several over each other."""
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
    sound = aud.Sound(next(f for kind in (".mp3", ".flac", ".ogg") for f in glob.glob(os.path.join(FROM, name + kind))))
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
