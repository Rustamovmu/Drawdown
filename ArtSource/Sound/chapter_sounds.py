"""Mixes the first chapter: the voice on the valley station, Odell's walkie-talkie, paper, pencil and the lamps at the end.

blender --background --factory-startup --python chapter_sounds.py -- <download folder> <Audio folder>
All of it is free of rights:

- voice.mp3   Crossing the Bar, by Alfred Tennyson (1889), read by David Wales for LibriVox, public domain
              https://librivox.org/sea-poems-an-idiosyncratic-selection-by-various/ (part 17)
- the numbers are recordings by Joseph Sardin, CC0, https://bigsoundbank.com/search?q=<number>:
  0312 and 0313 crackling radio, 2618 radio, frequency sweep, 0591 walkie talkie, 3233 pencil, 3236 pencil, signature, 2796 road map, 0164 turned page, 0018 torn paper

The bell comes from LowTown/Bell.wav and Odell's tune from Music/, which are already in the Audio folder.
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


def write(name, x, peak=0.85, quiet_ends=0.006):
    path = os.path.join(TO, "Story", name + ".ogg")
    os.makedirs(os.path.dirname(path), exist_ok=True)
    x = x / np.abs(x).max() * peak
    k = int(quiet_ends * RATE)
    x[:k] *= np.linspace(0, 1, k)
    x[-k:] *= np.linspace(1, 0, k)
    aud.Sound.buffer(np.ascontiguousarray(x.astype(np.float32).reshape(-1, 1)), RATE).write(path, RATE, 1, aud.FORMAT_FLOAT32, aud.CONTAINER_OGG, aud.CODEC_VORBIS, 88000)
    print("[sound] Story/%-10s %5.2f s" % (name, len(x) / RATE))


def louder_when_quiet(x, share=0.55):
    """An old transmitter rides the level: every word comes out about as loud as the next."""
    loud = np.sqrt(lowpass(x * x, 6).clip(1e-7))
    return x / (loud + 0.012) ** share


def on_the_air(x):
    """Narrow, a little torn, and never quite at the right speed."""
    t = np.arange(len(x)) / RATE
    drift = np.cumsum(1 + 0.0035 * np.sin(2 * np.pi * 0.55 * t) + 0.0012 * np.sin(2 * np.pi * 6.1 * t))
    x = np.interp(drift / drift[-1] * (len(x) - 1), np.arange(len(x)), x)
    x = louder_when_quiet(lowpass(highpass(x, 260), 3600))
    x = np.tanh(x / np.abs(x).max() * 3.2)
    x = lowpass(highpass(x, 300), 3300)
    slow = lowpass(rng.standard_normal(len(x)), 1.2)
    return x / np.abs(x).max() * (1 + 0.16 * slow / slow.std()).clip(0.45, 1.3)


def hall(x, tail, amount):
    """Between the houses, at night."""
    n = int(tail * RATE)
    wet = lowpass(rng.standard_normal(n), 2600) * np.exp(-np.linspace(0, 6.5, n))
    wet /= np.sqrt((wet ** 2).sum())
    size = len(x) + n
    y = np.fft.irfft(np.fft.rfft(x, size) * np.fft.rfft(wet, size), size)
    return np.concatenate([x, np.zeros(n)]) + amount * y


def pause_near(x, at, within=0.35):
    """The quietest moment around a time, to cut there."""
    loud = lowpass(x * x, 18)
    a, b = int((at - within) * RATE), int((at + within) * RATE)
    return a + int(np.argmin(loud[a:b]))


# ---- the voice ----
voice = highpass(take("voice"), 60)
cuts = [pause_near(voice, t) for t in (13.35, 18.6, 22.65, 28.85, 34.0, 38.3)]
lines = [voice[a:b] for a, b in zip(cuts, cuts[1:])]
bell = load(os.path.join(TO, "LowTown", "Bell.wav"))
for i, x in enumerate(lines[:-1]):
    write("Voice%d" % (i + 1), on_the_air(x))
# "and after that the dark": one toll behind him, and then nothing, as if somebody had pulled a plug.
last = on_the_air(lines[-1])
n = len(last) + int(2.3 * RATE)
toll = on_the_air(bell[:int(3.1 * RATE)])
out = np.concatenate([last, np.zeros(n - len(last))])
from_ = len(last) - int(0.55 * RATE)
out[from_:from_ + len(toll)] += 0.42 * toll[:n - from_]
write("Voice5", np.concatenate([out, 0.5 * rng.standard_normal(90) * np.linspace(1, 0, 90)]))

# The verse he never got to. It begins on the radio and ends in the street.
a, b, c = pause_near(voice, 42.25), pause_near(voice, 47.95), pause_near(voice, 53.7)
rest = voice[a:c]
far, near = on_the_air(rest), louder_when_quiet(rest, 0.25)
near = near / np.abs(near).max()
step = curve([(0, 0), ((b - a) / RATE * 0.55, 0), ((b - a) / RATE + 0.6, 1), (len(rest) / RATE, 1)], len(rest))
both = hall(far * (1 - step) * 0.85, 1.0, 0.1)[:len(rest)] + near * step
both = hall(both, 3.2, 0.55)
write("VoiceLast", both, 0.92, 0.02)
print("[sound] the last verse: its second line starts at %.2f s" % ((b - a) / RATE))

# ---- the wireless between his lines ----
crackle = np.concatenate([highpass(take("0312"), 200), highpass(take("0313"), 200)])
hiss = lowpass(highpass(rng.standard_normal(len(crackle)), 500), 3800)
bed = lowpass(crackle, 4200) / crackle.std() * 0.55 + hiss / hiss.std() * 0.5
k = int(0.6 * RATE)
up = np.sqrt(np.linspace(0, 1, k))
write("Ether", np.concatenate([bed[:k] * up + bed[-k:] * up[::-1], bed[k:-k]]), 0.6, 0.0001)
write("Searching", take("2618", 1.0, 4.2) * curve([(0, 0), (0.1, 1), (2.6, 1), (3.2, 0)], int(3.2 * RATE))[:len(take("2618", 1.0, 4.2))], 0.7)

# ---- the walkie-talkie: the key goes down, and up again ----
click = highpass(take("0591", 0.04, 0.42), 250)
write("WalkieOn", np.concatenate([click, 0.10 * np.abs(click).max() * lowpass(highpass(rng.standard_normal(int(0.16 * RATE)), 700), 3000)]), 0.6)
tail = lowpass(highpass(rng.standard_normal(int(0.30 * RATE)), 600), 3200) * curve([(0, 1), (0.2, 0.9), (0.24, 0), (0.30, 0)], int(0.30 * RATE))
off = highpass(take("0591", 3.12, 3.42), 250)
write("WalkieOff", np.concatenate([tail / np.abs(tail).max() * 0.5, off / np.abs(off).max()]), 0.55)

# ---- paper and pencil ----
pencil = highpass(take("3233"), 180)
for i, (a, b) in enumerate(((0.3, 1.32), (1.38, 2.3), (4.95, 6.3))):
    write("Pencil%d" % (i + 1), pencil[int(a * RATE):int(b * RATE)], 0.5, 0.03)
write("Stroke", pencil[int(0.62 * RATE):int(0.80 * RATE)], 0.4, 0.02)
write("Signature", highpass(take("3236", 0.15, 3.2), 180), 0.6, 0.03)
write("Unfold", highpass(take("2796", 0.1, 2.0), 120), 0.7, 0.05)
write("Fold", highpass(take("0164"), 120), 0.7, 0.02)
write("Tear", highpass(take("0018", 0.06, 1.0), 120), 0.8, 0.02)

# ---- a gas lamp catches: a soft blow, a flutter, and under it the note of the bell ----
n = int(2.6 * RATE)
t = np.arange(n) / RATE
gust = lowpass(rng.standard_normal(n), 420)
breath = highpass(lowpass(rng.standard_normal(n), 5200), 1400)
flutter = 1 + 0.5 * np.sin(2 * np.pi * (23 - 6 * t) * t)
catch = 1.0 * gust / gust.std() * curve([(0, 0), (0.05, 1), (0.22, 0.5), (0.8, 0.12), (2.6, 0)], n) * flutter
catch += 0.12 * breath / breath.std() * curve([(0, 0), (0.03, 1), (0.5, 0.35), (2.6, 0)], n)
catch += 1.5 * np.sin(2 * np.pi * np.cumsum(74 - 22 * np.clip(t / 0.4, 0, 1)) / RATE) * curve([(0, 0), (0.03, 1), (0.45, 0), (2.6, 0)], n)
ring = bell[int(0.5 * RATE):int(0.5 * RATE) + n]
write("LampCatches", catch + 1.4 * ring / np.abs(ring).max() * curve([(0, 0), (0.3, 0.8), (2.6, 0)], n), 0.8, 0.01)

# ---- Odell's tune: two bars of the theme, announced by nobody ----
BAR = 2.4
parts = [load(os.path.join(TO, "Music", p + ".ogg")) for p in ("Drums", "Bass", "Lead", "Guitar", "Piano")]
size = min(len(p) for p in parts)
lead = parts[2][:size] ** 2 * 1.0 + parts[0][:size] ** 2 * 0.4
bars = int(size / RATE / BAR)
energy = [lead[int(i * BAR * RATE):int((i + 2) * BAR * RATE)].sum() for i in range(bars - 1)]
at = int(np.argmax(energy))
tune = sum(w * p[int(at * BAR * RATE):int((at + 2) * BAR * RATE)] for w, p in zip((0.9, 0.9, 1.2, 0.8, 0.8), parts))
tune = np.tanh(highpass(tune, 90) / np.abs(tune).max() * 1.7)
write("OdellsTune", hall(tune * curve([(0, 1), (2 * BAR - 0.5, 1), (2 * BAR, 0.3)], len(tune)), 1.1, 0.25), 0.8, 0.01)
print("[sound] Odell's tune: bars %d and %d of %d (%.1f s)" % (at + 1, at + 2, bars, size / RATE))
