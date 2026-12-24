"""Mixes Low Town: the chapel bell, the crossing and the air down there.

blender --background --factory-startup --python low_town_sounds.py -- <download folder> <Audio folder>
Everything used is CC0:

- bell3446.wav   Bell 1 O'clock, by Joseph Sardin       https://bigsoundbank.com/bell-1-o-clock-s3446.html
- pad.wav        Underwater Ambient Pad, by isaiah658   https://opengameart.org/content/underwater-ambient-pad
"""
import os
import sys

import aud
import numpy as np

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from make_sounds import RATE, curve, highpass, lowpass, save  # noqa: E402

FROM, TO = sys.argv[sys.argv.index("--") + 1:]


def take(name, pitch):
    sound = aud.Sound(os.path.join(FROM, name))
    rate, x = sound.specs[0], sound.data().mean(axis=1).astype(float)
    n = int(len(x) / rate / pitch * RATE)
    x = highpass(np.interp(np.linspace(0, len(x) - 1, n), np.arange(len(x)), x), 40)
    return x / np.abs(x).max()


def write(name, x, peak):
    path = os.path.join(TO, "LowTown", name + ".wav")
    os.makedirs(os.path.dirname(path), exist_ok=True)
    save(path, x, peak)


def fit(x, seconds, fade=0.4):
    n, k = int(seconds * RATE), int(fade * RATE)
    x = np.concatenate([x, np.zeros(max(0, n - len(x)))])[:n].copy()
    x[-k:] *= np.linspace(1, 0, k) ** 2
    return x


def loop(x, over):
    """Runs the end into the beginning, so it can go round for ever."""
    k = int(over * RATE)
    up = np.sqrt(np.linspace(0, 1, k))
    return np.concatenate([x[:k] * up + x[-k:] * up[::-1], x[k:-k]])


# A tower clock slowed to half: about the weight of the bell in the chapel. A second copy a shade lower makes it beat.
start = int(0.09 * RATE)
low, lower = take("bell3446.wav", 0.5)[start:], take("bell3446.wav", 0.4965)[start:]
n = min(len(low), len(lower))
toll = low[:n] + 0.55 * lower[:n]
toll = lowpass(toll, 3400) + 0.25 * lowpass(take("bell3446.wav", 0.25)[start:][:n], 400)
write("Bell", fit(toll, 6.5, 2.0), 0.89)

# The crossing: the toll backwards, swelling like something breathing in, then the water, then the toll the right way round.
rng = np.random.default_rng(1954)
SWELL, LONG = 1.15, 6.4
size = int(LONG * RATE)
back = fit(toll, SWELL * 1.6)[::-1][-int(SWELL * RATE):] * np.linspace(0, 1, int(SWELL * RATE)) ** 1.6
noise = rng.standard_normal(size)
rush = lowpass(noise, 520) / lowpass(noise, 520).std() + 0.5 * highpass(lowpass(noise, 2600), 500) / highpass(lowpass(noise, 2600), 500).std()
slow = lowpass(rng.standard_normal(size), 7)
rush *= curve([(0, 0), (0.9, 0.12), (SWELL, 0.75), (SWELL + 1.1, 1.0), (SWELL + 2.6, 0.42), (LONG, 0)], size) * (1 + 0.55 * slow / slow.std() * 0.5)
t = np.arange(size) / RATE
floor = np.sin(2 * np.pi * np.cumsum(62 - 30 * np.clip((t - SWELL) / 2.4, 0, 1)) / RATE) * curve([(0, 0), (SWELL - 0.02, 0.1), (SWELL + 0.03, 1), (SWELL + 2.6, 0), (LONG, 0)], size)
out = 0.24 * rush + 0.8 * floor
out[:len(back)] += back * 0.7
hit = toll[:size - len(back)]
out[len(back):len(back) + len(hit)] += hit * 0.75
write("Crossing", fit(out, LONG, 1.6), 0.92)

# The air: a pad four times slower than it was made, the sound of being a long way under, and something large settling now and then.
pad = lowpass(take("pad.wav", 0.42), 950)
pad = pad[int(0.4 * RATE):int(0.4 * RATE) + int(27 * RATE)]
t = np.arange(len(pad)) / RATE
noise = rng.standard_normal(len(pad))
under = lowpass(noise, 170)
breath = 0.75 + 0.25 * np.sin(2 * np.pi * t / 9.0)
drone = np.sin(2 * np.pi * 49.0 * t) + 0.7 * np.sin(2 * np.pi * 49.31 * t) + 0.25 * np.sin(2 * np.pi * 73.6 * t)
air = 0.55 * pad / pad.std() + 0.5 * under / under.std() * breath + 0.32 * drone
write("Air", loop(air, 3.0), 0.5)
