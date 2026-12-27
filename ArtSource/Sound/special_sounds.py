"""Mixes the shots of the guns that have to be earned.

blender --background --factory-startup --python special_sounds.py -- <download folder> <Audio folder>
The numbers are recordings by Joseph Sardin, CC0, https://bigsoundbank.com/search?q=<number>:
  0437 a shot of a Beretta M12, 0438 a shot of a .357 Magnum, 2853 2854 rifle shots, 0127 a sword that cuts, 0129 a sword, 2703 a bronze bell, 1984 a bolt, 0030 a fireplace
Guns that fire as long as one holds the trigger get short shots: ten of them a second must not become one roar.
"""
import os
import sys

import numpy as np

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from mixing import RATE, highpass, lowpass, read, room, write  # noqa: E402

rng = np.random.default_rng(1987)


def from_the_hit(x, before=0.002):
    first = int(np.argmax(np.abs(x) > 0.3 * np.abs(x).max()))
    return x[max(0, first - int(before * RATE)):]


def fades(x, seconds):
    return x * np.exp(-np.arange(len(x)) / RATE / seconds)


def on(length, *layers):
    y = np.zeros(int(length * RATE))
    for x, loud, later in layers:
        a = int(later * RATE)
        n = min(len(x), len(y) - a)
        y[a:a + n] += x[:n] / np.abs(x).max() * loud
    return y


# Two old guns that fire pistol rounds: a dry bark, and the bolt behind it.
for i, share in enumerate((0.96, 1.0, 1.05)):
    bark = fades(from_the_hit(read("0437", share=share)), 0.075)
    x = on(0.42, (bark, 1.0, 0.0), (highpass(fades(from_the_hit(read("1984", share=1.5)), 0.03), 900), 0.16, 0.045))
    write("Weapons", "BurstShot%d" % (i + 1), np.tanh(x * 1.7), 0.8, 0.0, 0.08)

# The assault rifle: sharper in front, with more weight under it.
for i, (which, share) in enumerate((("2853", 0.94), ("2854", 0.98), ("2853", 1.03))):
    crack = fades(from_the_hit(read(which, share=share)), 0.12)
    weight = lowpass(fades(from_the_hit(read("0437", share=0.62)), 0.09), 420)
    write("Weapons", "AssaultShot%d" % (i + 1), room(np.tanh(on(0.4, (crack, 1.0, 0.0), (weight, 0.75, 0.0)) * 1.8), 0.25, 2600, 0.12, i)[:int(0.55 * RATE)], 0.86, 0.0, 0.12)

for i, share in enumerate((0.98, 1.06)):
    write("Weapons", "WarShot%d" % (i + 1), np.tanh(from_the_hit(read("0438", share=share))[:int(1.3 * RATE)] * 1.5), 0.86, 0.0, 0.3)

# A flare: a thump, and then it hisses away.
n = int(1.7 * RATE)
t = np.arange(n) / RATE
hiss = highpass(rng.standard_normal(n), 1500) * np.minimum(1, t / 0.05) * np.exp(-t / 0.5) * (0.8 + 0.2 * np.sin(t * 90 + 3 * np.sin(t * 13)))
crackle = np.zeros(n)
at = np.sort((rng.random(60) * n * 0.8).astype(int))
crackle[at] = rng.normal(size=60) * np.exp(-at / RATE / 0.6)
crackle = highpass(np.convolve(crackle, np.exp(-np.arange(200) / 40.0))[:n], 700)
thump = lowpass(fades(from_the_hit(read("0438", share=0.55)), 0.07), 900)
for i, (h, c) in enumerate(((0.34, 0.30), (0.40, 0.22))):
    write("Weapons", "FlareShot%d" % (i + 1), room(np.tanh(on(1.7, (thump, 1.0, 0.0), (np.roll(hiss, i * 3000), h, 0.02), (crackle, c, 0.1)) * 1.4), 0.4, 3000, 0.1, 5 + i)[:n], 0.84, 0.0, 0.3)

# The bell gun: a heavy shot, and the bell of the chapel goes on in it.
for i, share in enumerate((0.50, 0.53)):
    shot = fades(from_the_hit(read("0437", share=0.70)), 0.16)
    bell = from_the_hit(read("2703", share=share))[:int(3.2 * RATE)]
    x = on(3.3, (shot, 1.0, 0.0), (bell, 0.62, 0.015), (from_the_hit(read("2703", share=share * 1.5))[:int(1.5 * RATE)], 0.16, 0.015))
    write("Weapons", "BellShot%d" % (i + 1), room(np.tanh(x * 1.4), 0.7, 2600, 0.12, 8 + i)[:int(3.4 * RATE)], 0.88, 0.0, 0.8)

# A long blade, going in.
for i, (which, a, share) in enumerate((("0127", 0.12, 0.92), ("0129", 0.18, 1.0), ("0127", 0.12, 1.06))):
    write("Weapons", "SwordHit%d" % (i + 1), read(which, a, share=share)[:int(0.6 * RATE)], 0.75, 0.002, 0.1)

# The fires in the drums round which the guards stand: fourteen seconds whose end runs into their beginning.
burns, over = highpass(read("0030")[int(6 * RATE):int(22 * RATE)], 60), int(2 * RATE)
ease = np.linspace(0, 1, over)
loop = burns[:int(14 * RATE)].copy()
loop[:over] = loop[:over] * np.sqrt(ease) + burns[int(14 * RATE):int(14 * RATE) + over] * np.sqrt(1 - ease)
write("Nature", "Fire", loop, 0.6, 0.0, 0.0)
