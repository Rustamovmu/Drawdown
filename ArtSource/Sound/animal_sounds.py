"""Mixes what the deer, the foxes and the crows sound like, and what rings on the shooting range.

blender --background --factory-startup --python animal_sounds.py -- <download folder> <Audio folder>
All of it is free of rights:

- fox_night.ogg  "Rufe nachts im Wald", a fox at night in a wood, 22 February 2014, Rabe19, free for any use
                 https://commons.wikimedia.org/wiki/File:Rufe_nachts_im_Wald.ogg
- the numbers are recordings by Joseph Sardin, CC0, https://bigsoundbank.com/search?q=<number>:
  3462, 3463, 3464 crows, 2891, 2892 wings
  0246, 0248, 0249 tin cans, 1485 a gong
"""
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from mixing import *  # noqa: E402,F401,F403


def animals():
    fox = highpass(read("fox_night", 8.95, 10.55), 350)
    write("Animals", "FoxScream", room(even(fox, 0.3), 1.4, 2600, 0.35, 5), 0.8, 0.02, 0.3)
    fox = highpass(read("fox_night", 8.95, 10.55, 1.12), 350)
    write("Animals", "FoxYelp", fox[:int(0.55 * RATE)], 0.75, 0.01, 0.12)
    for i, (name, a, b, share) in enumerate((("3463", 0.05, 0.50, 1.0), ("3463", 0.69, 1.14, 0.95), ("3462", 0.05, 0.50, 1.05), ("3464", 0.05, 0.45, 0.92), ("3464", 0.61, 1.02, 1.0), ("3463", 2.05, 2.50, 1.08))):
        write("Animals", "Crow%d" % (i + 1), room(highpass(read(name, a, b, share), 300), 0.9, 3200, 0.22, 40 + i), 0.75, 0.004, 0.1)
    caws = [highpass(read(n, a, b, s), 300) for n, a, b, s in (("3463", 0.05, 0.50, 1.0), ("3463", 0.69, 1.14, 0.94), ("3462", 0.05, 0.50, 1.07), ("3464", 0.05, 0.45, 0.9), ("3463", 2.05, 2.50, 1.1))]
    dice = np.random.default_rng(87)
    parts = [(0.05 + 0.16 * k + 0.10 * dice.random(), caws[int(dice.integers(len(caws)))], 0.45 + 0.55 * dice.random()) for k in range(15)]
    write("Animals", "CrowsAlarm", room(together(3.4, parts), 1.0, 3000, 0.25, 9), 0.85, 0.005, 0.4)
    beats = [read("2891", 0.45, 1.5), read("2892", 0.28, 1.05), read("2891", 0.45, 1.5, 1.15), read("2892", 0.28, 1.05, 0.9)]
    write("Animals", "CrowsRise", together(2.4, [(0.0, beats[0], 0.9), (0.10, beats[1], 0.8), (0.22, beats[2], 0.8), (0.42, beats[3], 0.7), (0.7, beats[0], 0.5), (1.0, beats[2], 0.35)]), 0.8, 0.004, 0.5)


def the_range():
    for i, (name, a, b) in enumerate((("0246", 0.0, 1.2), ("0248", 0.0, 1.0), ("0249", 0.0, 0.9))):
        write("Animals", "Can%d" % (i + 1), read(name, a, b), 0.8, 0.0, 0.0)
    for i, share in enumerate((2.9, 3.4, 2.5)):
        gong = highpass(read("1485", 0.06, 6.0, share), 320)
        n = len(gong)
        write("Animals", "Steel%d" % (i + 1), gong * np.exp(-np.linspace(0, 5.5, n)), 0.85, 0.0, 0.0)


animals()
the_range()
