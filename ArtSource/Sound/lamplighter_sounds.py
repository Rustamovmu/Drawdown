"""Mixes the Lamplighter, the footsteps and the thrown recorder out of free recordings.

blender --background --factory-startup --python lamplighter_sounds.py -- <download folder> <Audio folder>
(Blender, because it can read .ogg files.) Everything used is CC0:

- steps/  Different steps on wood, stone, leaves, gravel and mud, by TinyWorlds
          https://opengameart.org/content/different-steps-on-wood-stone-leaves-gravel-and-mud
- odds/   Various Sound Effects, by laleksic     https://opengameart.org/node/143670
- rope0554.wav   Rope, by Joseph Sardin          https://bigsoundbank.com/rope_s0554.html
"""
import os
import sys

import aud
import numpy as np

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from make_sounds import RATE, curve, highpass, lowpass, save  # noqa: E402

FROM, TO = sys.argv[sys.argv.index("--") + 1:]


def take(name, pitch=1.0, start=0.0, length=None):
    """A piece of a recording, at the speed that gives this pitch, as loud as every other piece."""
    sound = aud.Sound(os.path.join(FROM, name))
    rate, x = sound.specs[0], sound.data().mean(axis=1).astype(float)
    x = x[int(start * rate):int((start + length) * rate) if length else None]
    n = int(len(x) / rate / pitch * RATE)
    x = np.interp(np.linspace(0, len(x) - 1, n), np.arange(len(x)), x)
    x = highpass(x - x.mean(), 40)
    edge = min(len(x) // 4, int(0.006 * RATE))
    x[:edge] *= np.linspace(0, 1, edge)
    x[-edge * 4:] *= np.linspace(1, 0, edge * 4)
    return x / max(1e-9, np.abs(x).max())


def prompt(x):
    """Cuts the silence off the front, so a step is heard when the shoe lands and not after."""
    loud = np.argmax(np.abs(x) > 0.08)
    x = x[max(0, loud - int(0.004 * RATE)):].copy()
    rise = int(0.002 * RATE)
    x[:rise] *= np.linspace(0, 1, rise)
    return x


def mix(seconds, *parts):
    """Each part is (sound, when, how loud)."""
    out = np.zeros(int(seconds * RATE))
    for x, at, loud in parts:
        a = int(at * RATE)
        x = x[:len(out) - a]
        out[a:a + len(x)] += x * loud
    fade = int(0.05 * RATE)
    out[-fade:] *= np.linspace(1, 0, fade)
    return out


def outdoors(x, tail=0.8, amount=0.35, seed=1):
    """The empty lakebed answers, late and dull."""
    rng = np.random.default_rng(seed)
    out = np.concatenate([x, np.zeros(int(tail * RATE))])
    n = int(tail * RATE)
    room = lowpass(rng.standard_normal(n) * np.exp(-np.arange(n) / RATE * 5.5), 900)
    size = len(out) + n
    wet = np.fft.irfft(np.fft.rfft(out, size) * np.fft.rfft(room, size), size)[:len(out)]
    return out + wet / max(1e-9, np.abs(wet).max()) * np.abs(x).max() * amount


def write(name, x, peak=0.89):
    path = os.path.join(TO, name + ".wav")
    os.makedirs(os.path.dirname(path), exist_ok=True)
    save(path, x, peak)


def loop(x, over=0.5):
    """Runs the end into the beginning, so it can go round for ever."""
    k = int(over * RATE)
    up = np.sqrt(np.linspace(0, 1, k))
    head = x[:k] * up + x[-k:] * up[::-1]
    return np.concatenate([head, x[k:-k]])


# ---- Wren's shoes ----
for name, source, pitches in (("Road", "steps/stone01.ogg", (0.82, 0.88, 0.94)), ("Gravel", "steps/gravel.ogg", (0.95, 1.05, 1.15)), ("Mud", "steps/mud02.ogg", (0.8, 0.9, 1.0))):
    for i, p in enumerate(pitches):
        write("Steps/%s%d" % (name, i + 1), prompt(lowpass(take(source, p), 5200)))
for i, source in enumerate(("wood01", "wood02", "wood03")):
    write("Steps/Wood%d" % (i + 1), prompt(take("steps/%s.ogg" % source, 0.9)))
for i, (source, p) in enumerate((("leaves01", 0.9), ("leaves01", 1.1), ("leaves02", 1.0))):
    write("Steps/Grass%d" % (i + 1), prompt(lowpass(take("steps/%s.ogg" % source, p), 4200)))

# ---- the Lamplighter ----
for i, (wood, p, creak, at) in enumerate((("wood03", 0.42, "floor_creak1", 0.5), ("wood01", 0.38, "floor_creak2", 0.7), ("wood03", 0.36, "floor_creak3", 0.8))):
    # A post coming down on dried mud: the knock, the weight behind it, and the joint above giving a little.
    thud = lowpass(take("odds/door_close.wav", 0.42, 0.28, 0.25), 240)
    write("Lamplighter/Step%d" % (i + 1), outdoors(mix(1.5, (take("steps/%s.ogg" % wood, p), 0, 0.75), (thud, 0.0, 1.0), (take("steps/mud02.ogg", 0.5), 0.04, 0.22),
                                                      (take("odds/%s.wav" % creak, 0.55, at, 0.6), 0.16, 0.30)), seed=i))
for i, (rope, creak, p) in enumerate(((0.9, "door_creak_open", 0.42), (5.5, "door_creak_close", 0.36), (1.9, "floor_creak3", 0.45))):
    write("Lamplighter/Creak%d" % (i + 1), outdoors(mix(3.0, (take("rope0554.wav", 0.5, rope, 1.2), 0, 0.5), (take("odds/%s.wav" % creak, p), 0.25, 0.8)), seed=7 + i), 0.7)
# It heard something: the lantern stops swinging and rings once.
write("Lamplighter/Notice", outdoors(mix(2.4, (take("odds/clang_glass.wav", 0.55), 0, 0.8), (take("odds/door_creak_open.wav", 0.6, 0.1, 0.8), 0.1, 0.6), (take("odds/bell.wav", 0.35, 0, 0.9), 0.02, 0.25)), 1.4, 0.5))
# It is coming: stone dragged over stone, slowed until it is nearly a voice.
voice = take("odds/grind_stone.wav", 0.33)
growl = lowpass(np.tanh(voice * 2.2), 1100) * curve([(0, 0.2), (0.5, 1), (2.6, 0.9), (len(voice) / RATE, 0)], len(voice))
write("Lamplighter/Hunt", outdoors(mix(4.2, (growl, 0, 1.0), (take("odds/grind_metal.wav", 0.4), 0.3, 0.35), (lowpass(take("odds/door_close.wav", 0.3), 200), 0, 0.9)), 1.6, 0.5))
# It found her: a match struck backwards, and the light goes out.
strike = take("odds/match.wav", 0.7)[::-1]
write("Lamplighter/Take", outdoors(mix(3.0, (strike, 0, 0.8), (take("odds/clang_glass.wav", 0.4), len(strike) / RATE - 0.02, 0.9), (lowpass(take("odds/door_close.wav", 0.3), 220), len(strike) / RATE, 1.0)), 1.8, 0.6))
# The lamp itself: gas under pressure, with a slow beat in it.
n = int(6.5 * RATE)
t, rng = np.arange(n) / RATE, np.random.default_rng(3)
gas = highpass(lowpass(rng.standard_normal(n), 2600), 700)
hum = sum(np.sin(2 * np.pi * f * t + k) * a for k, (f, a) in enumerate(((98, 1.0), (98.67, 0.9), (196.3, 0.35), (294, 0.12))))
write("Lamplighter/LampHum", loop(gas / gas.std() * 0.18 * (1 + 0.3 * np.sin(2 * np.pi * t / 3)) + hum * 0.5), 0.6)

# ---- the recorder landing ----
for i, (p, at) in enumerate(((1.0, 0.10), (0.92, 0.13))):
    write("SFX/RecorderLand%d" % (i + 1), mix(0.9, (take("odds/drawer_close.wav", 0.95 * p, 0.33, 0.3), 0, 1.0), (take("odds/switch_off.wav", 0.8 * p, 0.05, 0.3), at, 0.55),
                                              (take("odds/lock.wav", 1.1 * p, 0.4, 0.3), at * 2.1, 0.35), (take("steps/mud02.ogg", 0.8), 0, 0.5)))
