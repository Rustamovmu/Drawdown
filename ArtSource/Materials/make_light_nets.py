"""The nets of light that waves throw on the bottom of shallow water.

Light falls through a small patch of waves, and every ray is followed to the bottom; where many of them meet it is bright.
The waves fit together at the edges of the patch and after the last picture, so it can be laid out for ever and never ends.

    python3 make_light_nets.py <folder for the picture>

Writes LightNets.png: 64 pictures under each other, 256 dots wide. Middle light is 64 of 255, so four times as bright still fits.
"""
import sys
from concurrent.futures import ThreadPoolExecutor

import numpy as np
from PIL import Image

SIZE, FRAMES, RAYS, DEPTH = 256, 64, 1280, 0.030
rng = np.random.default_rng(1987)

# Every wave runs a whole number of times across the patch and a whole number of times through the loop.
waves = []
while len(waves) < 34:
    kx, ky = rng.integers(-7, 8, 2)
    long = np.hypot(kx, ky)
    if not 1.8 < long < 7.5:
        continue
    turns = max(1, round(0.62 * np.sqrt(long))) * (1 if rng.random() < 0.5 else -1)
    waves.append((kx, ky, turns, rng.uniform(0, 2 * np.pi), rng.uniform(0.5, 1.0) / long ** 1.55))

at = (np.arange(RAYS) + 0.5) / RAYS
x, y = np.meshgrid(at, at)


def picture(t):
    sx, sy = np.zeros_like(x), np.zeros_like(y)
    for kx, ky, turns, start, high in waves:
        slope = high * np.cos(2 * np.pi * (kx * x + ky * y + turns * t) + start)
        sx += kx * slope
        sy += ky * slope
    # Where the water leans, the light leans with it.
    u, v = (x - DEPTH * sx) % 1.0 * SIZE, (y - DEPTH * sy) % 1.0 * SIZE
    i, k = np.floor(u).astype(int), np.floor(v).astype(int)
    fu, fv = u - i, v - k
    light = np.zeros(SIZE * SIZE)
    for di, dk, share in ((0, 0, (1 - fu) * (1 - fv)), (1, 0, fu * (1 - fv)), (0, 1, (1 - fu) * fv), (1, 1, fu * fv)):
        light += np.bincount((((k + dk) % SIZE) * SIZE + (i + di) % SIZE).ravel(), share.ravel(), SIZE * SIZE)
    return light.reshape(SIZE, SIZE) * (SIZE / RAYS) ** 2


with ThreadPoolExecutor() as many:
    strip = np.concatenate(list(many.map(lambda f: picture(f / FRAMES), range(FRAMES))))
for _ in range(8):  # what is cut off at the top is given back to the rest, so that it stays as bright as no nets at all
    strip *= 1.0 / np.minimum(strip, 255 / 64).mean()
print("middle %.3f, brightest %.1f, darkest %.2f" % (strip.mean(), strip.max(), strip.min()))
Image.fromarray(np.clip(strip * 64 + 0.5, 0, 255).astype(np.uint8), "L").save(sys.argv[1] + "/LightNets.png", optimize=True)
