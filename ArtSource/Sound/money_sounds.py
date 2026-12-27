"""Coins that are picked up, coins that go into a machine, and what falls into its tray.

blender --background --factory-startup --python money_sounds.py -- <download folder> <Audio folder>
The numbers are recordings by Joseph Sardin, CC0, https://bigsoundbank.com/search?q=<number>:
  0193 coins falling, 1526 a car door
"""
import os
import sys

import numpy as np

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from mixing import RATE, highpass, lowpass, read, write  # noqa: E402


def fades(x, seconds):
    return x * np.exp(-np.arange(len(x)) / RATE / seconds)


def on(length, *layers):
    """Lays (sound, how loud, seconds later) over each other."""
    y = np.zeros(int(length * RATE))
    for x, loud, later in layers:
        a = int(later * RATE)
        n = min(len(x), len(y) - a)
        y[a:a + n] += x[:n] / np.abs(x).max() * loud
    return y


# A handful that is picked up: three pieces of it, none longer than half a second.
for i, (start, end, share) in enumerate(((1.95, 2.75, 1.12), (14.74, 15.35, 1.18), (22.83, 23.6, 1.08))):
    write("Money", "Coins%d" % (i + 1), fades(highpass(read("0193", start, end, share), 500), 0.30), peak=0.7)
# One goes through the slot, rolls down inside, and tips a switch.
rolls = lowpass(highpass(read("0193", 10.28, 11.0, 0.9), 700), 5200)
click = highpass(fades(read("1526", share=3.4), 0.012), 900)
write("Money", "Slot", on(0.75, (fades(rolls, 0.25), 0.8, 0.0), (click, 0.5, 0.36)), peak=0.7)
# Something heavy falls into a tray of sheet steel.
door = read("1526", share=1.55)
loud = np.sqrt(lowpass(door * door, 30).clip(0))
hit = len(loud) - 1 - int(np.argmax(loud[::-1] > 0.5 * loud.max()))
door = door[max(0, hit - int(0.03 * RATE)):]
write("Money", "Tray", on(0.9, (np.zeros(10) + 1e-6, 1e-6, 0.0), (fades(door, 0.12), 0.9, 0.42), (fades(door[::1], 0.05), 0.35, 0.56)), peak=0.75)
