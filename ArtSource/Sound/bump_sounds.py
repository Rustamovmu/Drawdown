"""Mixes what a car sounds like when it runs into something, when it knocks a parking meter over, and when it scrapes along a wall.

blender --background --factory-startup --python bump_sounds.py -- <download folder> <Audio folder>
The numbers are recordings by Joseph Sardin, CC0, https://bigsoundbank.com/search?q=<number>:
  2750 a falling tree, 1526 a car door, 1771 1772 1773 1774 1775 a falling sheet of steel, 1776 1777 1778 two of them, 2221 2224 ice being scraped off a windscreen
The door, played slowly, is the weight of the car; the steel is its wing, and played quickly it is a post; the ice scraper, much slower, is paint on a wall.
"""
import os
import sys

import numpy as np

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from mixing import RATE, even, highpass, lowpass, read, ring, room, write  # noqa: E402

rng = np.random.default_rng(1987)


def fades(x, seconds):
    """Dies away: after so many seconds a third is left."""
    return x * np.exp(-np.arange(len(x)) / RATE / seconds)


def from_the_hit(x, before=0.004):
    """Without the silence in front."""
    first = int(np.argmax(np.abs(x) > 0.3 * np.abs(x).max()))
    return x[max(0, first - int(before * RATE)):]


def on(length, *layers):
    """Lays (sound, how loud, seconds later) over each other."""
    y = np.zeros(int(length * RATE))
    for x, loud, later in layers:
        a = int(later * RATE)
        n = min(len(x), len(y) - a)
        y[a:a + n] += x[:n] / np.abs(x).max() * loud
    return y


def crumples(length, seed):
    """Sheet metal does not bend at once but in a hundred small steps."""
    own = np.random.default_rng(seed)
    n = int(length * RATE)
    steps = np.zeros(n)
    at = np.sort((own.random(140) ** 2.2 * n * 0.9).astype(int))
    steps[at] = own.normal(size=len(at)) * np.exp(-at / RATE / (length * 0.3))
    grain = own.normal(size=int(0.012 * RATE)) * np.exp(-np.arange(int(0.012 * RATE)) / RATE / 0.003)
    return lowpass(highpass(np.convolve(steps, grain)[:n], 350), 3800)


slam = read("1526")
loud = np.sqrt(lowpass(slam * slam, 30).clip(0))
last = len(loud) - 1 - int(np.argmax(loud[::-1] > 0.5 * loud.max()))
slam = "1526", max(0.0, last / RATE - 0.12), last / RATE + 0.75
for i, (sheet, other, two, slow, high) in enumerate((("1772", "1774", "1776", 0.74, 0.60), ("1773", "1771", "1777", 0.66, 0.68), ("1775", "1773", "1778", 0.80, 0.56))):
    weight = highpass(lowpass(fades(from_the_hit(read(*slam, share=slow)), 0.2), 1400), 95) # most of it has to be heard from the small speaker of a phone
    # One sheet alone rings like a bell. Two of different sizes that are choked at once do not.
    tin = highpass(on(0.6, (fades(from_the_hit(read(sheet, share=high * 0.72)), 0.075), 1.0, 0.0), (fades(from_the_hit(read(other, share=high * 1.03)), 0.09), 0.8, 0.013)), 220)
    rest = highpass(fades(from_the_hit(read(two, share=high * 1.25)), 0.26), 1300)
    x = on(1.45, (weight, 0.75, 0.0), (crumples(0.55, 60 + i), 0.95, 0.004), (tin, 0.55, 0.012), (rest, 0.30, 0.07 + 0.02 * i))
    write("Vehicles", "CrashTake%d" % (i + 1), room(np.tanh(x * 1.6), 0.45, 3200, 0.16, i)[:int(1.6 * RATE)], 0.9, 0.001, 0.25)

# Something thin: hardly any weight, one clank, and it rattles away over the road.
for i, (sheet, two, high) in enumerate((("1771", "1777", 1.5), ("1775", "1776", 1.32))):
    weight = highpass(lowpass(fades(from_the_hit(read(*slam, share=1.05)), 0.09), 1500), 140)
    clank = highpass(fades(from_the_hit(read(sheet, share=high)), 0.055), 420)
    away = highpass(from_the_hit(read(two, share=high * 1.1)), 900)
    away *= np.interp(np.arange(len(away)) / RATE, [0.0, 0.10, 0.18, 0.5, 0.75], [0.0, 0.25, 1.0, 0.45, 0.0])
    x = on(0.85, (weight, 0.6, 0.0), (clank, 0.9, 0.003), (away, 0.28, 0.05))
    write("Vehicles", "KnockTake%d" % (i + 1), room(np.tanh(x * 1.3), 0.35, 3600, 0.14, 9 + i)[:int(0.95 * RATE)], 0.85, 0.001, 0.2)

# A thin tree: the trunk splits at once, the car goes on, and what is left of the crown comes down a moment later.
for i, (start, crown, high) in enumerate(((20.5, 25.0, 1.35), (22.6, 25.9, 1.18))):
    split = highpass(fades(from_the_hit(read("2750", start, start + 1.6, share=high)), 0.17), 260)
    weight = highpass(lowpass(fades(from_the_hit(read(*slam, share=0.95)), 0.1), 1300), 110)
    leaves = highpass(read("2750", crown, crown + 1.5, share=high * 0.95), 700)
    leaves *= np.interp(np.arange(len(leaves)) / RATE, [0.0, 0.25, 0.6, 1.2], [0.0, 0.5, 1.0, 0.0])
    x = on(1.7, (weight, 0.7, 0.0), (split, 1.0, 0.004), (leaves, 0.32, 0.3))
    write("Vehicles", "Splinter%d" % (i + 1), room(np.tanh(x * 1.4), 0.4, 3600, 0.14, 21 + i)[:int(1.75 * RATE)], 0.88, 0.001, 0.3)

# Short pieces of the scraper, thrown over each other until no stroke of the hand is left in it.
strokes = []
for name in ("2221", "2224"):
    x = read(name, share=0.52)
    level = np.sqrt(lowpass(x * x, 12).clip(0))
    piece = int(0.16 * RATE)
    strokes += [x[a:a + piece] / (level[a:a + piece].mean() + 1e-6) for a in range(0, len(x) - piece, piece // 3) if level[a:a + piece].mean() > 0.5 * np.percentile(level, 95)]
length, over = 2.6, 0.4
scrape = np.zeros(int((length + over + 1.0) * RATE))
window = np.hanning(len(strokes[0]))
for a in range(0, len(scrape) - len(window), len(window) // 5):
    scrape[a:a + len(window)] += strokes[rng.integers(len(strokes))] * window * rng.uniform(0.7, 1.2)
rough = 1 + 0.5 * lowpass(rng.normal(size=len(scrape)), 14) * 60
scrape = (lowpass(highpass(scrape, 160), 5200) * rough.clip(0.5, 1.6))[int(0.3 * RATE):] # the first few lie on their own
scrape = even(np.concatenate([scrape, scrape[:RATE]]), 0.6)
write("Vehicles", "Scrape", ring(scrape, length, over), 0.6, 0.0)
print("[sound] %d pieces of scraping" % len(strokes))
