"""Cuts Wren's footsteps, the sounds of the forest, the cars, the weapons and the monsters, and the music out of free recordings.

blender --background --factory-startup --python country_sounds.py -- <download folder> <Audio folder> [steps] [nature] [music] [vehicles] [weapons] [monsters]
(Blender, because it can read .flac and .mp3 and write .ogg.) Everything used is CC0:

- steps/, nature/, cars/, guns/, monsters/   the BigSoundBank, by Joseph Sardin; the number of each file is in its address, for example
                    https://bigsoundbank.com/search?q=1318
- music/            80s Mysterywave (five separate tracks)   https://opengameart.org/content/80s-mysterywave-music
                    Echoes of the Past                       https://opengameart.org/node/179959
"""
import glob
import os
import sys

import aud
import numpy as np

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from make_sounds import RATE, highpass, lowpass, save  # noqa: E402

FROM, TO, *PARTS = sys.argv[sys.argv.index("--") + 1:]
PARTS = PARTS or ["steps", "nature", "music", "vehicles", "weapons", "monsters"]


def read(folder, name, mono=True, start=0.0, length=None):
    path = next(p for p in sorted(glob.glob(os.path.join(FROM, folder, name + ".*"))) if os.path.getsize(p) > 1000)
    sound = aud.Sound(path)
    rate, x = int(sound.specs[0]), sound.data().astype(float)
    x = x[int(start * rate):int((start + length) * rate) if length else None]
    if mono:
        x = x.mean(axis=1, keepdims=True)
    if rate != RATE:
        n = int(len(x) / rate * RATE)
        t = np.linspace(0, len(x) - 1, n)
        x = np.stack([np.interp(t, np.arange(len(x)), c) for c in x.T], axis=1)
    return x[:, 0] if mono else x


def out(name):
    path = os.path.join(TO, name)
    os.makedirs(os.path.dirname(path), exist_ok=True)
    return path


# ---- shoes ----

def level(x, hop=220):
    n = len(x) // hop
    return np.sqrt((x[:n * hop].reshape(n, hop) ** 2).mean(axis=1)), hop


def footfalls(x, apart, longest):
    """Every step in a recording: where the shoe lands, cut free of the one after it."""
    e, hop = level(x)
    k = np.hanning(13)
    s = np.convolve(e, k / k.sum(), "same")
    reach = int(apart * RATE / hop)
    peaks = []
    for i in range(3, len(s) - 3):
        if s[i] > s.mean() and s[i] == s[max(0, i - reach):i + reach + 1].max() and (not peaks or i - peaks[-1] > reach):
            peaks.append(i)
    starts = []
    for p in peaks:
        i = p
        while i > 0 and p - i < int(0.14 * RATE / hop) and e[i] > e[p - 3:p + 4].max() * 0.16:
            i -= 1
        starts.append(max(0, i * hop - int(0.006 * RATE)))
    cut = []
    quiet = np.percentile(e, 8) + 1e-6
    for i, a in enumerate(starts):
        b = min(a + int(longest * RATE), starts[i + 1] - int(0.01 * RATE) if i + 1 < len(starts) else len(x))
        if b - a < 0.27 * RATE:
            continue
        piece = x[a:b].copy()
        before = np.sqrt((x[max(0, a - 1500):a] ** 2).mean()) if a > 100 else quiet
        loud = level(piece)[0].max()
        cut.append((loud, loud / (before + quiet), piece))
    return cut


def choose(cut, count):
    """The cleanest ones that are about as loud as most of the others."""
    middle = np.median([c[0] for c in cut])
    fair = [c for c in cut if 0.5 * middle < c[0] < 2.2 * middle] or cut
    return [c[2] for c in sorted(fair, key=lambda c: -c[1])[:count]]


def shoe(piece, loud):
    rise, fall = int(0.003 * RATE), int(min(0.09 * RATE, len(piece) * 0.4))
    piece[:rise] *= np.linspace(0, 1, rise)
    piece[-fall:] *= np.linspace(1, 0, fall) ** 1.5
    strong = np.sort(level(piece)[0])[-12:].mean()
    return np.tanh(piece / strong * loud * 1.0)  # rounds off the odd sharp click


WALKING, RUNNING = 6, 4
if "steps" in PARTS:
    for old in glob.glob(os.path.join(TO, "Steps", "*.wav")):
        os.remove(old)
    for ground, walk, run, dull, loud in (
            ("Road", ["1318"], ["0514"], 9000, 0.30), ("Grass", ["1253", "0854"], ["1254"], 9000, 0.22), ("Gravel", ["3216", "3202"], ["3202"], 14000, 0.30),
            ("Wood", ["1515", "1516", "1517"], ["1516"], 9000, 0.30), ("Mud", ["0495"], ["0495"], 9000, 0.27), ("Leaves", ["2889"], ["0137"], 12000, 0.26)):
        taken = 0
        for sources, count, apart, longest in ((walk, WALKING, 0.17, 0.52), (run, RUNNING, 0.13, 0.36)):
            cut = [c for name in sources for c in footfalls(highpass(read("steps", name), 45), apart, longest)]
            pieces = choose(cut, count + (WALKING if walk == run else 0))
            if walk == run:
                pieces = pieces[:count] if count == WALKING else pieces[WALKING:]
            assert len(pieces) == count, (ground, len(pieces))
            for piece in pieces:
                taken += 1
                x = shoe(lowpass(piece, dull), loud * (1.0 if count == WALKING else 1.15))
                save(out("Steps/%s%d.wav" % (ground, taken)), x, min(0.95, np.abs(x).max()))
            print("[sound] %-6s %s: %3d steps found, %d kept, %s s long, best %.0f times louder than the quiet before them" % (
                ground, "walk" if count == WALKING else "run ", len(cut), count, "/".join("%.2f" % (len(p) / RATE) for p in pieces), np.median([c[1] for c in cut])))


# ---- things that go round for ever ----

def write_ogg(name, x):
    x = np.atleast_2d(x.T).T.astype(np.float32)
    path = out(name + ".ogg")
    aud.Sound.buffer(np.ascontiguousarray(x), RATE).write(path, RATE, x.shape[1], aud.FORMAT_FLOAT32, aud.CONTAINER_OGG, aud.CODEC_VORBIS, 144000 if x.shape[1] > 1 else 88000)
    back = aud.Sound(path).data()
    print("[sound] %-22s %.1f s, %d channel(s), %.2f MB, %d samples wanted, %d written" % (name, len(x) / RATE, x.shape[1], os.path.getsize(path) / 1e6, len(x), len(back)))


def ring(x, length, over):
    """`length` seconds that end where they began: what comes after the end is laid over the beginning."""
    n, k = int(round(length * RATE)), int(over * RATE)
    y = x[:n].copy()
    up = np.sqrt(np.linspace(0, 1, k)).reshape((-1,) + (1,) * (x.ndim - 1))
    y[:k] = y[:k] * up + x[n:n + k] * up[::-1]
    return y


def calm(x, length):
    """The stretch in which the least happens: no single bird, car or bump that would be noticed the second time."""
    e, hop = level(x, RATE // 10)
    n = int(length * 10)
    db = 20 * np.log10(e + 1e-6)
    return min(range(0, max(1, len(db) - n), 5), key=lambda i: np.percentile(db[i:i + n], 97) - np.percentile(db[i:i + n], 20)) * hop


def even(x, loud):
    return np.tanh(x / np.sqrt((x ** 2).mean()) * loud)


if "nature" in PARTS:
    # Beds: always there, never noticed.
    for name, source, length, low, high, loud in (("Wind", "0904", 48, 60, 7000, 0.10), ("Crickets", "1020", 30, 1800, 16000, 0.07), ("ForestNight", "0555", 24, 120, 12000, 0.08), ("Boughs", "1051", 60, 80, 7000, 0.10)):
        x = lowpass(highpass(read("nature", source), low), high)
        at = calm(x, length + 3)
        write_ogg("Nature/" + name, even(ring(x[at:], length, 2.5), loud))
    # Things that happen once in a while, somewhere between the trees.
    for name, source, start, length, low in (("Owl1", "1764", 0, 8, 250), ("Owl2", "1763", 0, 9, 250), ("Owl3", "0936", 0, 12, 250), ("Owl4", "0429", 0, 12, 250), ("Twig1", "1299", 0, 2.2, 90), ("Twig2", "1299", 2.4, 2.4, 90), ("Twig3", "1300", 0, 2, 90)):
        if not glob.glob(os.path.join(FROM, "nature", source + ".*")):
            continue
        x = highpass(read("nature", source, start=start, length=length), low)
        k = int(0.15 * RATE)
        x[:k // 10] *= np.linspace(0, 1, k // 10)
        x[-k:] *= np.linspace(1, 0, k)
        write_ogg("Nature/" + name, x / np.abs(x).max() * 0.8)

if "music" in PARTS:
    # Eighty beats a minute, so a bar is three seconds. All five begin together and are cut at the same bars.
    BAR, FIRST, BARS = 3.0, 16, 32
    for part, source in (("Piano", "background_piano"), ("Bass", "base_1"), ("Drums", "drum_machine"), ("Lead", "lead_wobbling"), ("Guitar", "melody_guitar")):
        x = read("music", source, mono=False, start=FIRST * BAR, length=BARS * BAR + 1)
        a, b = read("music", source, start=FIRST * BAR, length=6), read("music", source, start=(FIRST + BARS) * BAR, length=6)
        ea, eb = level(a, 2205)[0], level(b, 2205)[0]
        print("[sound] %s: the bars after the end are %.2f like the first ones" % (part, np.corrcoef(ea, eb)[0, 1]))
        write_ogg("Music/" + part, np.clip(ring(x, BARS * BAR, 0.05), -0.99, 0.99))
    x = read("music", "echoes_of_the_past", mono=False)
    write_ogg("Music/Echoes", np.clip(ring(x, len(x) / RATE - 3.2, 3.0) * 0.9, -0.99, 0.99))

if "vehicles" in PARTS:
    def steady(source, start, length, name, low, high, loud, over=0.5):
        x = lowpass(highpass(read("cars", source, start=start, length=length + over + 0.1), low), high)
        write_ogg("Vehicles/" + name, even(ring(x, length, over), loud))

    def once(source, start, length, name, low=60, loud=0.8):
        x = highpass(read("cars", source, start=start, length=length), low)
        rise, fall = int(0.004 * RATE), int(min(0.25, length * 0.3) * RATE)
        x[:rise] *= np.linspace(0, 1, rise)
        x[-fall:] *= np.linspace(1, 0, fall)
        write_ogg("Vehicles/" + name, x / np.abs(x).max() * loud)
    steady("0534", 13.0, 6.0, "Engine", 40, 9000, 0.22)         # a big V8, ticking over; played faster when it works
    steady("3099", 14.0, 10.0, "Road", 70, 6000, 0.12, 2.0)     # what one hears of the road from inside
    steady("2369", 0.25, 1.1, "Skid", 300, 9000, 0.16, 0.3)
    steady("1282", 18.0, 9.0, "BicycleRoad", 120, 9000, 0.10, 1.5)
    steady("0140", 6.0, 8.0, "Freewheel", 500, 12000, 0.08, 1.0)
    once("0557", 3.2, 2.4, "Start", 40)
    x = read("cars", "1526")
    e, hop = level(x, 441)
    bangs = [i for i in range(len(e)) if e[i] == e[max(0, i - 60):i + 61].max() and e[i] > 0.25 * e.max()]
    print("[sound] car door bangs at", ["%.2f s" % (i * hop / RATE) for i in bangs])
    first, last = bangs[0] * hop / RATE, bangs[-1] * hop / RATE
    once("1526", max(0, first - 0.15), 0.9, "DoorOpen")
    once("1526", max(0, last - 0.12), 0.9, "DoorClose")
    once("0558", 1.9, 0.9, "Horn", 100)
    once("0028", 0.0, 1.6, "Bell", 400)
    once("1088", 0.2, 1.2, "BicycleBrake", 300, 0.5)
    # Short takes, for the ears of others and for the tape.
    for i, start in enumerate((13.4, 15.1, 9.0)):
        once("0534", start, 0.8, "EngineTake%d" % (i + 1), 40, 0.6)
    for i, start in enumerate((8.0, 11.0)):
        once("0140", start, 0.8, "FreewheelTake%d" % (i + 1), 500, 0.35)

if "weapons" in PARTS:
    def piece(source, start, length, name, low=60, loud=0.8, high=None, fall=0.3):
        x = highpass(read("guns", source, start=start, length=length), low)
        if high:
            x = lowpass(x, high)
        rise, away = int(0.002 * RATE), int(length * fall * RATE)
        x[:rise] *= np.linspace(0, 1, rise)
        x[-away:] *= np.linspace(1, 0, away)
        x = x / np.abs(x).max() * loud
        write_ogg("Weapons/" + name, x)
        return x

    def over_the_lake(x, seed, seconds=3.6, loud=0.34):
        """The shot goes out over the water and comes back off the hills, duller each time."""
        rng = np.random.default_rng(seed)
        n = int(seconds * RATE)
        t = np.arange(n) / RATE
        air = rng.normal(size=n) * np.exp(-t * 2.3)
        air = lowpass(highpass(air, 90), 1500)
        air /= np.sqrt((air ** 2).sum())
        body = x[:int(0.35 * RATE)]
        size = 1 << int(np.ceil(np.log2(n + len(body))))
        tail = np.fft.irfft(np.fft.rfft(air, size) * np.fft.rfft(body, size), size)[:n]
        tail /= np.abs(tail).max()
        y = np.zeros(n)
        y[:min(n, len(x))] += x[:n]
        y += tail * loud * np.minimum(1, t / 0.05)
        for wait, share, dull in ((0.62, 0.30, 900), (1.27, 0.16, 550), (2.05, 0.08, 350)):
            back = lowpass(body, dull) * share
            k = int(wait * RATE)
            y[k:k + len(back)] += back[:n - k]
        y[-int(0.8 * RATE):] *= np.linspace(1, 0, int(0.8 * RATE))
        return np.tanh(y * 1.25) / np.tanh(1.25) * 0.97

    for name, takes in (("RifleShot", (("2853", 0, 1.1), ("2854", 0, 1.1), ("0397", 0.98, 1.6))), ("ShotgunShot", (("0532", 0.03, 1.1), ("0532", 1.28, 1.1), ("0532", 2.43, 1.05))), ("PistolShot", (("0438", 0, 1.3), ("2854", 0, 0.7)))):
        for i, (source, start, length) in enumerate(takes):
            x = read("guns", source, start=start, length=length)
            loudest = int(np.argmax(np.abs(x) > 0.3 * np.abs(x).max()))
            x = x[max(0, loudest - int(0.004 * RATE)):]
            if name == "PistolShot" and i == 1:
                x = highpass(x, 260)
            k = int(0.25 * RATE)
            x[-k:] *= np.linspace(1, 0, k)
            write_ogg("Weapons/%s%d" % (name, i + 1), over_the_lake(x / np.abs(x).max(), 30 + i, loud=0.26 if name == "PistolShot" else 0.36))
    piece("1984", 0.0, 1.6, "Bolt", 120, 0.6)
    piece("1986", 0.0, 0.5, "Slide", 120, 0.6)
    piece("1988", 0.0, 0.85, "Break", 90, 0.55)
    for i, (source, start, length) in enumerate((("1989", 0.0, 0.33), ("1989", 0.33, 0.4))):
        piece(source, start, length, "Load%d" % (i + 1), 150, 0.5)
    piece("1992", 0.0, 0.28, "Dry", 200, 0.5)
    for i, source in enumerate(("1362", "1367", "1368")):
        piece(source, 0.0, 0.8, "Shell%d" % (i + 1), 300, 0.35)
    for i, source in enumerate(("1795", "1797", "1799")):
        x = read("guns", source)
        peak = int(np.argmax(np.convolve(np.abs(x), np.ones(400) / 400, "same")))
        piece(source, max(0, peak / RATE - 0.22), 0.55, "Swing%d" % (i + 1), 90, 0.6, fall=0.4)
    for i, source in enumerate(("2452", "2454", "2456")):
        x = read("guns", source)
        peak = int(np.argmax(np.abs(x)))
        piece(source, max(0, peak / RATE - 0.03), 0.5, "Hit%d" % (i + 1), 45, 0.85, high=5000, fall=0.7)

if "monsters" in PARTS:
    def slower(x, times):
        """The same thing, bigger: lower and longer."""
        n = int(len(x) * times)
        return np.interp(np.linspace(0, len(x) - 1, n), np.arange(len(x)), x)

    def loudest(x, before, length, after=0.0):
        """The moment something lands, and what follows it."""
        k = int(after * RATE)
        at = k + int(np.argmax(np.abs(x[k:]) > 0.6 * np.abs(x[k:]).max()))
        a = max(0, at - int(before * RATE))
        return x[a:a + int(length * RATE)]

    def layers(length, *parts):
        """(sound, when it begins, how loud) laid over each other."""
        y = np.zeros(int(length * RATE))
        for x, start, loud in parts:
            k = int(start * RATE)
            x = x[:max(0, len(y) - k)] / np.abs(x).max() * loud
            y[k:k + len(x)] += x
        return y

    def sink(seconds, start, end, seed=0):
        """The part of a heavy step that is felt more than heard."""
        t = np.arange(int(seconds * RATE)) / RATE
        f = end + (start - end) * np.exp(-t * 9)
        return np.sin(2 * np.pi * np.cumsum(f) / RATE) * np.exp(-t * 4.5) * np.minimum(1, t / 0.006)

    def keep(name, x, loud=0.85, fall=0.35, low=28):
        x = highpass(x, low)
        rise, away = int(0.004 * RATE), int(len(x) * fall)
        x[:rise] *= np.linspace(0, 1, rise)
        x[-away:] *= np.linspace(1, 0, away) ** 1.5
        write_ogg("Monsters/" + name, x / np.abs(x).max() * loud)

    grab = lambda number, start=0.0, length=None: read("nature" if number in ("3617", "3618") else "monsters", number, start=start, length=length)  # noqa: E731

    # The Drowned: mud that lets go of a foot, and water where a voice should be.
    mud = grab("0495")
    for i, piece_ in enumerate(loudest(mud[int(a * RATE):int((a + 1.3) * RATE)], 0.07, 0.6) for a in (1.0, 3.6, 6.2)):
        keep("DrownedStep%d" % (i + 1), layers(0.9, (slower(lowpass(piece_, 5200), 1.25), 0, 1.0), (lowpass(slower(grab("1280", 0.05 + 0.5 * i, 0.5), 1.3), 1500), 0.12, 0.30)), 0.7)
    for i, (voice, start, length) in enumerate((("2106", 5.2, 2.0), ("2107", 6.6, 1.9), ("2108", 0.0, 1.5), ("2110", 0.0, 2.0))):
        dull = lowpass(slower(grab(voice, start, length), 1.45), 900)
        keep("Drowned%d" % (i + 1), layers(len(dull) / RATE + 0.3, (dull, 0, 0.8), (lowpass(slower(grab("3177", 0.2, 1.6), 1.2), 1700), 0.1, 0.55)), 0.7, 0.5)
    keep("DrownedTake", layers(3.4, (lowpass(slower(grab("2112"), 1.35), 1500), 0, 0.9), (lowpass(grab("1520", 0, 3.0), 3800), 0.35, 0.8), (slower(grab("1280"), 1.2), 0.8, 0.4)), 0.85, 0.4)
    for i, start in enumerate((0.0, 3.3, 7.0)):
        keep("Drip%d" % (i + 1), loudest(grab("1384", start, 2.4), 0.01, 0.7), 0.4, 0.6, 200)

    # The stag: a horse's breath and a stag's voice, both lower than they were.
    keep("Snort1", slower(grab("1543"), 1.35), 0.9, 0.3, 50)
    keep("Snort2", slower(grab("0286"), 1.5), 0.85, 0.3, 50)
    keep("StagCall", layers(5.2, (lowpass(slower(grab("3617", 0.2, 2.9), 1.7), 3500), 0, 1.0)), 0.8, 0.4, 45)
    x = lowpass(slower(grab("1850", 8.0, 9.0), 1.12), 6000)
    write_ogg("Monsters/Gallop", even(ring(x, 6.0, 0.4), 0.26))
    keep("StagHit", layers(1.8, (sink(0.9, 130, 38), 0, 1.0), (loudest(grab("1022"), 0.01, 0.9), 0.0, 0.8), (lowpass(slower(loudest(grab("2750", 24.5), 0.02, 0.9), 0.8), 3000), 0.02, 0.8)), 0.95, 0.5)

    # The hill: a falling tree, falling stones, and a breath too slow for anything that size to be asleep.
    fall_ = grab("2750", 25.0, 3.6)
    stones = grab("1022")
    for i, (deep, start) in enumerate(((1.7, 0.0), (1.55, 0.3), (1.85, 0.15))):
        keep("GiantStep%d" % (i + 1), layers(2.2, (sink(1.4, 78 + 6 * i, 27), 0, 1.0), (lowpass(slower(loudest(fall_, 0.03, 0.9), deep), 1500), 0, 0.75), (lowpass(slower(loudest(stones, 0.01, 0.7, 2 + 3 * i), 1.5), 2500), 0.05, 0.25)), 0.95, 0.5)
    crack = grab("2750", 20.5, 4.5)
    groan = lowpass(slower(grab("0486", 0.0, 1.6), 3.2), 700)
    for i, start in enumerate((4.0, 9.0, 15.0)):
        keep("GiantStir%d" % (i + 1), layers(3.6, (lowpass(slower(stones[int(start * RATE):int((start + 1.6) * RATE)], 1.7), 2600), 0, 0.6), (slower(groan, 1.0 + 0.12 * i), 0.2, 0.55), (lowpass(sink(2.2, 44, 30), 120), 0.0, 0.5)), 0.7, 0.5)
    roar = layers(5.6, (groan, 0.2, 0.9), (lowpass(slower(grab("3617", 0.2, 1.8), 2.9), 1100), 0.5, 0.8))
    keep("GiantRise", layers(7.0, (lowpass(slower(crack, 1.3), 3500), 0, 0.8), (lowpass(slower(stones[:int(4.2 * RATE)], 1.4), 2800), 0.3, 0.6), (roar, 1.6, 0.9), (sink(2.4, 60, 26), 1.0, 0.9)), 0.95, 0.3)
    keep("GiantSmash", layers(3.4, (sink(2.0, 96, 24), 0, 1.0), (lowpass(slower(loudest(fall_, 0.02, 1.4), 1.35), 2800), 0, 0.9), (slower(stones[int(6 * RATE):int(8 * RATE)], 1.2), 0.15, 0.45)), 0.98, 0.5)
    keep("GiantCall", roar, 0.85, 0.35)
    n = int(7.0 * RATE)
    t = np.arange(n + RATE) / RATE
    air = lowpass(np.random.default_rng(4).normal(size=n + RATE), 260)
    breath = air / np.abs(air).max() * (0.08 + 0.92 * np.clip(np.sin(2 * np.pi * t / 7.0), 0, 1) ** 1.5 + 0.45 * np.clip(-np.sin(2 * np.pi * t / 7.0), 0, 1) ** 2)
    write_ogg("Monsters/GiantBreath", ring(breath / np.abs(breath).max() * 0.8, 7.0, 0.5))
