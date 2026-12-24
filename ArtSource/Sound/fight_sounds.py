"""Mixes what one hears when Wren fights: fists, boots, cloth, her breath, and what the others sound like when they are hurt.

blender --background --factory-startup --python fight_sounds.py -- <download folder> <Audio folder>
All of it is free of rights. The numbers are recordings by Joseph Sardin, CC0, https://bigsoundbank.com/search?q=<number>:

- 1345 breathless woman, 1404 sigh, 1104 a synthetic coat rubbed
- 2459, 2462, 2465, 2466 and 2468 punches, 2452, 2453 and 2455 falling bodies
- 2068 and 2069 cutting a courgette
- kit/clang_glass.wav is the pane of the Lamplighter's lamp, from the same folder as in lamplighter_sounds.py

The voices of the monsters are their own, from Audio/Monsters, slower and lower.
"""
import glob
import os
import sys

import aud
import numpy as np

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from make_sounds import RATE, highpass, lowpass  # noqa: E402

FROM, TO = sys.argv[sys.argv.index("--") + 1:]
rng = np.random.default_rng(45)


def load(path):
    sound = aud.Sound(path)
    rate, x = int(sound.specs[0]), sound.data().astype(float).mean(axis=1)
    return x if rate == RATE else np.interp(np.arange(0, len(x) - 1, rate / RATE), np.arange(len(x)), x)


def take(name, start=0.0, end=None):
    x = load(glob.glob(os.path.join(FROM, name + ".*"))[0])
    return x[int(start * RATE):int(end * RATE) if end else None].copy()


def theirs(name):
    return load(os.path.join(TO, "Monsters", name + ".ogg"))


def slower(x, share):
    """Lower and longer, the way a tape runs down."""
    return np.interp(np.arange(0, len(x) - 1, share), np.arange(len(x)), x)


def running_down(x, from_, to):
    at = np.cumsum(np.linspace(from_, to, int(len(x) * 2 / (from_ + to))))
    return np.interp(at[at < len(x) - 1], np.arange(len(x)), x)


def even(x):
    return x / np.abs(x).max()


def mix(seconds, *parts):
    out = np.zeros(int(seconds * RATE))
    for x, at, loud in parts:
        i = int(at * RATE)
        n = min(len(x), len(out) - i)
        out[i:i + n] += even(x)[:n] * loud
    return out


def fades(x, seconds):
    k = int(seconds * RATE)
    x = x.copy()
    x[-k:] *= np.linspace(1, 0, k) ** 1.5
    return x


def write(name, x, peak=0.85, quiet_ends=0.004):
    path = os.path.join(TO, "Fighting", name + ".ogg")
    os.makedirs(os.path.dirname(path), exist_ok=True)
    x = even(x) * peak
    k = int(quiet_ends * RATE)
    x[:k] *= np.linspace(0, 1, k)
    x[-k:] *= np.linspace(1, 0, k)
    aud.Sound.buffer(np.ascontiguousarray(x.astype(np.float32).reshape(-1, 1)), RATE).write(path, RATE, 1, aud.FORMAT_FLOAT32, aud.CONTAINER_OGG, aud.CODEC_VORBIS, 88000)
    print("[sound] Fighting/%-12s %5.2f s" % (name, len(x) / RATE))


def valleys(x, first, count, apart):
    """Where one breath ends and the next has not begun."""
    loud = lowpass(x * x, 5)
    cuts, at = [], first
    for _ in range(count + 1):
        a, b = int((at - apart * 0.3) * RATE), int((at + apart * 0.3) * RATE)
        cut = a + int(np.argmin(loud[max(a, 0):b]))
        cuts.append(cut)
        at = cut / RATE + apart
    return cuts


# ---- fists and boots ----
wet = lowpass(highpass(even(take("2069", 0.0, 0.5)), 300), 5200)
for i, name in enumerate(("2459", "2462", "2465", "2466")):
    hit = take(name)
    # Whatever she hits here has lain in a lake: under the smack there is water.
    write("Punch%d" % (i + 1), fades(mix(0.55, (highpass(hit, 70), 0, 1.0), (lowpass(slower(hit, 0.62), 420), 0, 0.55), (wet, 0.004, 0.16)), 0.25))
for i, (name, fall) in enumerate((("2468", "2455"), ("2465", "2452"))):
    write("Kick%d" % (i + 1), fades(mix(0.75, (lowpass(slower(take(name), 0.72), 2600), 0, 1.0), (lowpass(take(fall), 900), 0.01, 0.7)), 0.3))
for i, name in enumerate(("2452", "2453", "2455")):
    write("BodyFall%d" % (i + 1), fades(mix(1.2, (take(name), 0, 1.0)), 0.3))

coat = highpass(take("1104"), 120)
for i, (a, b) in enumerate(((0.10, 0.95), (1.05, 1.75), (4.55, 5.35))):
    write("Cloth%d" % (i + 1), fades(coat[int(a * RATE):int(b * RATE)], 0.2), 0.6, 0.02)
fall = lowpass(take("2453"), 1500)
write("Roll", fades(mix(1.0, (even(coat[int(2.05 * RATE):int(2.85 * RATE)]), 0, 0.55), (fall, 0.12, 0.8), (coat[int(4.55 * RATE):int(5.1 * RATE)], 0.42, 0.4)), 0.25), 0.8)

# ---- the knife ----
for i, (name, a, b) in enumerate((("2068", 1.90, 2.45), ("2068", 4.42, 4.95), ("2069", 1.02, 1.5))):
    cut = take(name, a, b)
    write("Stab%d" % (i + 1), fades(mix(0.6, (lowpass(slower(cut, 0.7), 3600), 0, 1.0), (lowpass(slower(take("2466"), 0.6), 300), 0, 0.5), (theirs("DrownedStep1"), 0.03, 0.3)), 0.25))

# ---- her breath ----
panting = highpass(take("1345"), 110)
for i, a in enumerate((8.0, 15.0, 22.0, 30.0)):
    cuts = valleys(panting, a, 1, 1.0)
    write("Pant%d" % (i + 1), fades(panting[cuts[0]:cuts[1]], 0.08), 0.7, 0.03)
gasp = panting[valleys(panting, 3.0, 1, 0.9)[0]:][:int(0.75 * RATE)]
write("Gasp1", fades(running_down(gasp, 1.16, 1.0), 0.2), 0.85, 0.012)
gasp = panting[valleys(panting, 5.0, 1, 0.9)[0]:][:int(0.7 * RATE)]
write("Gasp2", fades(running_down(gasp, 1.22, 1.02), 0.2), 0.85, 0.012)
write("Relief", fades(highpass(take("1404", 3.4, 5.4), 90), 0.5), 0.5, 0.05)
write("Bandage", fades(mix(2.2, (coat[int(1.05 * RATE):int(1.75 * RATE)], 0.0, 0.5), (highpass(coat[int(3.0 * RATE):int(3.8 * RATE)], 900), 0.65, 0.7), (highpass(coat[int(5.5 * RATE):int(6.3 * RATE)], 900), 1.35, 0.6)), 0.2), 0.6, 0.03)

# ---- the others ----
drip, step = theirs("Drip1"), theirs("DrownedStep2")
write("DrownedDie1", fades(mix(3.4, (running_down(theirs("DrownedTake"), 0.85, 0.32), 0, 1.0), (lowpass(take("2452"), 1200), 0.95, 0.7), (slower(step, 0.55), 1.0, 0.8), (drip, 2.1, 0.25)), 1.2))
write("DrownedDie2", fades(mix(3.4, (running_down(theirs("Drowned3"), 0.8, 0.3), 0, 1.0), (lowpass(take("2453"), 1200), 0.95, 0.7), (slower(step, 0.5), 1.05, 0.8), (drip, 2.3, 0.25)), 1.2))
write("StagDazed", fades(mix(2.6, (slower(theirs("Snort1"), 0.6), 0.15, 0.9), (slower(theirs("Snort2"), 0.5), 1.2, 0.7)), 0.6))
write("StagDie", fades(mix(4.6, (running_down(theirs("StagCall"), 0.9, 0.38), 0, 1.0), (lowpass(slower(take("2452"), 0.6), 700), 0.85, 0.9), (slower(theirs("Snort2"), 0.42), 2.6, 0.45)), 1.6))
call, crash = theirs("GiantCall"), theirs("GiantSmash")
write("GiantHurt", fades(mix(3.2, (running_down(call, 1.25, 0.8), 0, 1.0), (theirs("GiantStir2"), 0.1, 0.6)), 0.9))
write("GiantDie", fades(mix(8.0, (running_down(call, 0.8, 0.34), 0, 1.0), (theirs("GiantRise"), 0.4, 0.6), (slower(crash, 0.7), 2.5, 1.0), (slower(theirs("GiantStir1"), 0.6), 3.6, 0.5)), 3.0))

pane = take("kit/clang_glass")
splinters = np.zeros(int(1.5 * RATE))
for _ in range(26):  # what falls out of the frame afterwards
    at, pitch = rng.uniform(0.02, 0.9) ** 1.6, rng.uniform(1.8, 3.6)
    bit = even(slower(pane, pitch))[:int(0.22 * RATE)] * np.exp(-np.linspace(0, 6, int(0.22 * RATE)))[:len(even(slower(pane, pitch))[:int(0.22 * RATE)])]
    i = int(at * RATE)
    n = min(len(bit), len(splinters) - i)
    splinters[i:i + n] += bit[:n] * rng.uniform(0.15, 0.5) * (1 - at * 0.6)
write("LampBreaks", fades(mix(1.6, (pane, 0, 0.9), (highpass(splinters, 1800), 0.01, 0.9), (highpass(rng.standard_normal(int(0.09 * RATE)) * np.exp(-np.linspace(0, 7, int(0.09 * RATE))), 2500), 0, 0.5)), 0.5))
