"""Makes the recorder's sounds from nothing, so there is no licence to worry about.

/Applications/Blender.app/Contents/Resources/5.3/python/bin/python3.13 make_sounds.py <Audio folder>
(Any Python with numpy will do.)
"""
import os
import sys
import wave

import numpy as np

RATE = 44100


def save(path, x, peak=0.89):
    x = x / max(1e-9, np.abs(x).max()) * peak
    with wave.open(path, "wb") as f:
        f.setnchannels(1)
        f.setsampwidth(2)
        f.setframerate(RATE)
        f.writeframes((x * 32767).astype("<i2").tobytes())
    print("[Drawdown] %s: %.2f s" % (os.path.basename(path), len(x) / RATE))


def curve(points, n):
    """A line through (seconds, value) points, smoothed so nothing jumps."""
    t = np.arange(n) / RATE
    y = np.interp(t, *zip(*points))
    k = np.hanning(int(0.008 * RATE))
    return np.convolve(np.pad(y, len(k), mode="edge"), k / k.sum(), "same")[len(k):-len(k)]


def resonate(x, freq, width):
    """A mouth shape: one ringing filter whose pitch can move while it runs."""
    freq = np.broadcast_to(freq, x.shape)
    r = np.exp(-np.pi * width / RATE)
    a1, gain = 2 * r * np.cos(2 * np.pi * freq / RATE), 1 - r
    y, y1, y2 = np.zeros_like(x), 0.0, 0.0
    for i in range(len(x)):
        y[i] = gain * x[i] + a1[i] * y1 - r * r * y2
        y1, y2 = y[i], y1
    return y


def lowpass(x, hz):
    spec = np.fft.rfft(x)
    f = np.fft.rfftfreq(len(x), 1 / RATE)
    return np.fft.irfft(spec / np.sqrt(1 + (f / hz) ** 4), len(x))


def highpass(x, hz):
    spec = np.fft.rfft(x)
    f = np.fft.rfftfreq(len(x), 1 / RATE)
    return np.fft.irfft(spec * (f / hz) ** 2 / np.sqrt(1 + (f / hz) ** 4), len(x))


def bark(seed, low, high, length, open_mouth):
    """A rough voice (pulses that never quite repeat) pushed through a throat that opens and snaps shut."""
    rng = np.random.default_rng(seed)
    n = int((length + 0.06) * RATE)
    pitch = curve([(0, low), (0.028, high * 0.93), (0.055, high), (length * 0.6, high * 0.80), (length, low * 0.72)], n)
    wander = lowpass(rng.standard_normal(n), 90)
    pitch = pitch * (1 + 0.035 * wander / wander.std())
    phase = np.cumsum(pitch / RATE)
    beat = phase % 1.0

    # Glottal pulses: a slow opening and a fast slap shut. The slap is what makes it bark instead of hoot.
    pulse = np.where(beat < 0.62, 0.5 - 0.5 * np.cos(np.pi * beat / 0.62), np.maximum(0, 1 - (beat - 0.62) / 0.13))
    voice = np.diff(pulse, prepend=0)
    # Every other pulse is weaker, which is the growl inside the bark.
    rough = curve([(0, 0.15), (0.05, 0.3), (length * 0.55, 0.62), (length, 0.75)], n)
    voice *= 1 - rough * (np.floor(phase) % 2) * (0.75 + 0.25 * rng.random(n))
    strength = 1 + 0.35 * rng.standard_normal(int(phase[-1]) + 2)
    voice *= strength[np.floor(phase).astype(int)]

    breath = rng.standard_normal(n) * (0.25 + 0.75 * pulse)
    source = voice / np.abs(voice).max() + breath * curve([(0, 0.10), (0.02, 0.045), (length * 0.6, 0.05), (length, 0.12)], n)

    f1 = curve([(0, 420), (0.03, open_mouth), (length * 0.5, open_mouth * 0.92), (length, 430)], n)
    f2 = curve([(0, 1150), (0.035, open_mouth * 1.85), (length * 0.55, open_mouth * 1.7), (length, 1000)], n)
    mouth = (resonate(source, f1, 130) * 1.0 + resonate(source, f2, 190) * 0.75
             + resonate(source, f2 * 1.65, 300) * 1.15 + resonate(source, 4300.0, 700) * 0.95)
    chest = resonate(source, 260.0, 90) * 0.35
    shape = curve([(0, 0), (0.006, 0.55), (0.022, 1), (length * 0.45, 0.85), (length * 0.75, 0.30), (length, 0.0), (length + 0.05, 0)], n)
    dry = np.tanh((mouth + chest) / np.abs(mouth + chest).max() * 2.6) * shape

    # Outdoors, between houses: a few hard echoes and a short grey tail.
    out = np.concatenate([dry, np.zeros(int(0.55 * RATE))])
    dull = lowpass(out, 1500)
    for delay, amount in ((0.083, 0.07), (0.149, 0.055), (0.231, 0.035), (0.322, 0.02)):
        k = int(delay * RATE)
        out[k:] += dull[:-k] * amount
    tail_n = int(0.5 * RATE)
    tail = rng.standard_normal(tail_n) * np.exp(-np.arange(tail_n) / (0.13 * RATE))
    size = len(out) + tail_n
    wash = np.fft.irfft(np.fft.rfft(dull, size) * np.fft.rfft(tail, size), size)[:len(out)]
    out += wash / np.abs(wash).max() * 0.06
    out *= np.minimum(1, (len(out) - np.arange(len(out))) / (0.05 * RATE))
    return highpass(out, 110)


def hiss(seconds=4.0):
    """Tape hiss with a little motor in it, joined end to end so it loops."""
    rng = np.random.default_rng(7)
    n, join = int(seconds * RATE), int(0.4 * RATE)
    x = highpass(rng.standard_normal(n + join), 1500) + 0.5 * lowpass(rng.standard_normal(n + join), 900)
    t = np.arange(n + join) / RATE
    motor = sum(a * np.sin(2 * np.pi * f * t + a * 9) for f, a in ((60, 0.25), (120, 0.18), (237, 0.05)))
    x = x / x.std() * (1 + 0.10 * np.sin(2 * np.pi * t * 0.5)) + motor
    fade = np.sqrt(np.linspace(0, 1, join))
    x[:join] = x[:join] * fade + x[n:] * fade[::-1]
    return x[:n]


def key(seed, strikes, thump):
    """A chunky plastic key: the spring, the latch, and the case underneath."""
    rng = np.random.default_rng(seed)
    n = int(0.22 * RATE)
    out = np.zeros(n)
    for at, loud, pitch in strikes:
        k, m = int(at * RATE), n - int(at * RATE)
        burst = rng.standard_normal(m) * np.exp(-np.arange(m) / (0.0022 * RATE))
        ring = sum(resonate(burst, f * pitch, w) * g for f, w, g in ((1350.0, 160, 1.0), (2700.0, 260, 0.8), (4800.0, 500, 0.5)))
        out[k:] += ring / np.abs(ring).max() * loud
        t = np.arange(m) / RATE
        out[k:] += np.sin(2 * np.pi * thump * t) * np.exp(-t / 0.018) * loud * 0.6
    return out * np.minimum(1, (n - np.arange(n)) / (0.02 * RATE))


if __name__ == "__main__":
    root = sys.argv[1]
    for i, take in enumerate(((11, 330, 640, 0.185, 980), (23, 300, 560, 0.215, 900), (37, 350, 700, 0.160, 1060)), 1):
        save(os.path.join(root, "Recordings", "DogBark%d.wav" % i), bark(*take))
    save(os.path.join(root, "SFX", "TapeHiss.wav"), hiss(), 0.5)
    save(os.path.join(root, "SFX", "TapeKeyDown.wav"), key(3, ((0.0, 0.5, 1.15), (0.034, 1.0, 0.92)), 150), 0.8)
    save(os.path.join(root, "SFX", "TapeKeyUp.wav"), key(4, ((0.0, 1.0, 1.2), (0.021, 0.4, 1.4)), 190), 0.7)
