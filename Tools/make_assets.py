#!/usr/bin/env python3
"""Regenerate the original CC0 textures and sound effects. Needs Pillow, numpy and ffmpeg."""
from pathlib import Path
import math
import subprocess
import tempfile
import wave

import numpy as np
from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parents[1] / "Assets" / "Resources"
ART = ROOT / "Art"
AUDIO = ROOT / "Audio"
RNG = np.random.default_rng(1986)


def surface(name, base, grain, cloud, design=None):
    size = 256
    y, x = np.mgrid[:size, :size]
    texture = np.broadcast_to(np.array(base, dtype=float), (size, size, 3)).copy()
    blur = Image.fromarray(RNG.integers(0, 255, (16, 16), dtype=np.uint8)).resize((size, size), Image.Resampling.BICUBIC)
    noise = RNG.normal(0, grain, (size, size)) + (np.asarray(blur, dtype=float) - 127) * cloud / 50
    if design:
        texture += design(x, y)
    texture += noise[:, :, None]
    Image.fromarray(np.uint8(np.clip(texture, 0, 255))).save(ART / (name + ".png"), optimize=True)


def terrazzo(x, y):
    seam = ((x % 128 < 2) | (y % 128 < 2)) * -45
    checker = ((x // 128 + y // 128) % 2) * -42
    return (seam + checker + (RNG.random(x.shape) > .95) * 40)[:, :, None]


def carpet(x, y):
    stars = (np.hypot((x + 32) % 64 - 32, (y + 32) % 64 - 32) < 3 + 6 * (np.cos(x * .2) ** 8))
    return stars[:, :, None] * [27, 19, 12]


def fabric(x, y):
    return (np.cos(x / 256 * (math.tau * 4)) * 14 + (x % 3 == 0) * 5 + (y % 3 == 0) * 3)[:, :, None]


def steel(x, y):
    return (np.cos(x / 256 * (math.tau * 16)) * 10 + (y % 2 == 0) * 7)[:, :, None]


def wood(x, y):
    return (np.cos(x / 256 * (math.tau * 26) + np.sin(y * .02)) * 12 + (x % 64 <= 1) * -30)[:, :, None]


surface("Plaster", (166, 164, 145), 6, 23)
surface("Terrazzo", (158, 150, 133), 9, 13, terrazzo)
surface("Carpet", (89, 72, 68), 14, 11, carpet)
surface("Fabric", (154, 131, 125), 10, 14, fabric)
surface("Steel", (135, 138, 127), 7, 14, steel)
surface("Wood", (160, 129, 97), 8, 12, wood)
surface("Paper", (222, 208, 168), 4, 8)
surface("Rubber", (71, 69, 63), 7, 10)
surface("Noise", (117, 117, 117), 36, 14)


def artwork(name, background, draw_art):
    size = (384, 480)
    image = Image.new("RGB", size, background)
    draw_art(ImageDraw.Draw(image))
    array = np.asarray(image, dtype=float)
    grime = RNG.normal(0, 3.3, size[::-1]) + (RNG.random(size[::-1]) > .98) * -21
    array += grime[:, :, None]
    Image.fromarray(np.uint8(np.clip(array, 0, 255))).save(ART / (name + ".png"), optimize=True)


def rabbit(draw):
    draw.rectangle((14, 14, 369, 466), outline="#b88b4b", width=5)
    draw.rectangle((27, 27, 356, 453), outline="#897146", width=2)
    for x, y in [(77, 102), (310, 118), (307, 334), (83, 334), (95, 195)]:
        draw.line((x - 13, y, x + 13, y), "#dfad63", 4)
        draw.line((x, y - 13, x, y + 13), "#dfad63", 4)
    draw.ellipse((110, 299, 275, 410), "#746758")
    draw.ellipse((117, 54, 167, 236), "#a59a79")
    draw.ellipse((213, 40, 271, 238), "#a59a79")
    draw.ellipse((133, 71, 155, 177), "#875f5c")
    draw.ellipse((229, 61, 256, 169), "#875f5c")
    draw.ellipse((95, 171, 294, 344), "#a59a79")
    draw.ellipse((118, 241, 274, 329), "#e0bd89")
    draw.ellipse((127, 207, 170, 254), "#ebe0b0")
    draw.ellipse((220, 207, 263, 254), "#ebe0b0")
    draw.ellipse((143, 222, 164, 250), "#201f20")
    draw.ellipse((225, 222, 246, 250), "#201f20")
    draw.polygon([(172, 265), (212, 265), (193, 285)], fill="#372c26")
    draw.line((193, 282, 193, 292, 176, 300, 209, 300), "#49392c", 4)
    draw.polygon([(141, 345), (191, 363), (241, 343), (239, 383), (189, 368), (142, 383)], fill="#aa553d")


def drawing(draw):
    draw.rectangle((18, 18, 366, 461), outline="#ae9875", width=5)
    rng = np.random.default_rng(86)
    for _ in range(52):
        x = int(rng.integers(33, 350))
        y = int(rng.integers(376, 442))
        draw.line((x, y, x + 7, y - 14), "#8c9564", width=3)
    draw.arc((268, 50, 356, 148), 174, 356, "#c28a42", 5)
    draw.polygon([(43, 239), (172, 139), (296, 238)], outline="#8a4e41", width=6)
    draw.line((63, 228, 63, 359, 264, 359, 264, 228), "#8a4e41", 7)
    draw.line((122, 351, 122, 274, 171, 274, 171, 352), "#595c65", 6)
    draw.ellipse((283, 247, 322, 282), outline="#746267", width=5)
    draw.line((303, 282, 303, 333, 283, 361), "#746267", 5)
    draw.line((303, 333, 325, 356), "#746267", 5)
    draw.line((275, 300, 303, 308, 326, 294), "#746267", 5)
    draw.ellipse((99, 175, 113, 186), "#a17852")
    draw.ellipse((124, 159, 139, 172), "#a17852")


def tape_art(draw):
    draw.rectangle((0, 0, 384, 117), "#3b4140")
    draw.rectangle((0, 116, 384, 250), "#575954")
    draw.polygon([(0, 479), (152, 215), (259, 213), (384, 480)], "#6d6b58")
    for offset in range(0, 320, 50):
        draw.rectangle((offset - 15, 116, offset + 14, 309), "#333934")
        draw.rectangle((offset - 9, 128, offset + 9, 168), "#867e58")
    draw.rectangle((182, 148, 256, 269), "#252c2a")
    draw.rectangle((186, 152, 252, 182), "#9b8e66")
    draw.line((0, 258, 177, 197), "#9b9875", 4)
    draw.line((265, 250, 385, 317), "#9b9875", 4)
    for y in range(4, 480, 4):
        draw.line((0, y, 383, y), (54, 59, 55))


artwork("BarnabyPoster", (72, 76, 60), rabbit)
artwork("ChildDrawing", (218, 200, 162), drawing)
artwork("ArchiveFrame01", (78, 83, 76), tape_art)


RATE = 24000


def noise(seconds):
    return RNG.uniform(-1, 1, round(seconds * RATE))


def time(seconds):
    return np.arange(round(seconds * RATE)) / RATE


def sin(frequency, t):
    return np.sin(math.tau * frequency * t)


def soften(signal, width):
    return np.convolve(signal, np.ones(width) / width, mode="same")


def tail(t, rate, rise=.008):
    return np.exp(-t * rate) * np.minimum(1, t / rise)


def wav(name, samples):
    signal = np.int16(np.clip(samples, -1, 1) * 32767)
    with tempfile.TemporaryDirectory() as tmp:
        path = Path(tmp) / "sample.wav"
        with wave.open(str(path), "wb") as output:
            output.setnchannels(1)
            output.setsampwidth(2)
            output.setframerate(RATE)
            output.writeframes(signal.tobytes())
        subprocess.run(
            ["ffmpeg", "-nostdin", "-loglevel", "error", "-y", "-i", str(path),
             "-c:a", "libvorbis", "-q:a", "4", str(AUDIO / (name + ".ogg"))],
            check=True,
        )


for material, freq, decay, hiss in [
    ("Tile", 89, 21, .23), ("Carpet", 56, 31, .065), ("Steel", 136, 14, .17),
    ("Wood", 69, 18, .21), ("Glass", 231, 11, .32),
]:
    for foot in range(2):
        t = time(.41)
        wave_tail = .38 * sin(freq - foot * 6, t) + hiss * noise(.41)
        wav("foot_" + material + str(foot), wave_tail * tail(t, decay))


for name, duration, frequency, decay, grit in [
    ("drawer", .62, 89, 5, .5), ("door", .58, 81, 8, .25),
    ("bar", 1.05, 71, 8, .61), ("can", .65, 363, 9, .29),
    ("plate", .88, 635, 10, .23), ("pickup", .34, 440, 18, .13),
    ("switch", .44, 54, 15, .42), ("fabric", .64, 63, 9, .2),
    ("stinger", 1.36, 42, 3.7, .38), ("static", .55, 110, 9, .49),
]:
    t = time(duration)
    clang = .44 * sin(frequency, t) + .18 * sin(frequency * 2.23, t)
    if name == "stinger":
        clang += .25 * sin(311 - 160 * t, t)
    texture = soften(noise(duration), 5 if name in ("fabric", "drawer") else 2)
    wav(name, (clang + texture * grit) * tail(t, decay))


for name, duration, frequency, lilt in [
    ("Barnaby", .67, 64, 11), ("Pip", .61, 287, 4),
    ("Hollow", .96, 43, 2.1), ("Milo", .86, 317, 6),
]:
    t = time(duration)
    gear = sin(frequency + 15 * np.sin(t * 8), t) * (.48 + .36 * sin(lilt, t))
    grit = .29 * soften(noise(duration), 4)
    wav("tell_" + name, (gear * .52 + grit) * tail(t, 4.2, .035))

t = time(12)
wav("roomtone", (.11 * sin(30, t) + .042 * sin(43.5, t)) * (.65 + .31 * sin(.25, t)))

t = time(9.6)
loop = np.zeros(t.shape)
for index, note in enumerate([293.66, 369.99, 440, 392, 329.63, 261.63, 246.94, 293.66]):
    start = round(index * 1.2 * RATE)
    n = time(1.2)
    loop[start:start + len(n)] += (
        .23 * sin(note + 2.1 * np.sin(n * 13), n) + .10 * sin(note * 2, n)
    ) * tail(n, 5, .022)
wav("showloop", (loop + .045 * sin(50, t)) * (.83 + .13 * sin(1.25, t)))
