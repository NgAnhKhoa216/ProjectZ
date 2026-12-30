"""Makes the open book of SurvivalBook.cs, worn paper on a dark cover, and the drawings on it and on the map.

Usage: python3 tools/art/generate_book.py
Needs numpy and Pillow.
"""
import os

import numpy as np
from PIL import Image, ImageDraw, ImageFilter

OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "Assets", "_Project", "Textures", "Book")
WIDTH, HEIGHT, EDGE = 1600, 900, 26
rng = np.random.default_rng(4)


def cloud(size, rows, columns):
    """Soft spots from 0 to 1."""
    small = Image.fromarray((rng.random((rows, columns)) * 255).astype("uint8"))
    return np.asarray(small.resize(size, Image.BICUBIC)).astype(float) / 255


def arrow(name, fill):
    """The place and direction of somebody on the map."""
    size = 256
    picture = Image.new("RGBA", (size, size))
    pen = ImageDraw.Draw(picture)
    points = [(128, 14), (218, 232), (128, 178), (38, 232)]
    pen.polygon(points, fill=fill)
    pen.line(points + points[:2], fill=(18, 16, 14, 255), width=17, joint="curve")
    picture.resize((64, 64), Image.LANCZOS).save(os.path.join(OUT, name))


def bear_trap():
    size, flat = 720, 0.55
    picture = Image.new("RGBA", (size, size))
    pen = ImageDraw.Draw(picture)

    def spot(angle, radius, up=0.0):
        return size / 2 + np.cos(angle) * radius, size * 0.56 + np.sin(angle) * radius * flat - up

    def tooth(angle):
        pen.polygon([spot(angle - 0.09, 250), spot(angle + 0.09, 250), spot(angle, 222, 74)], fill=(150, 142, 130), outline=(40, 34, 30))

    pen.ellipse([size / 2 - 285, size * 0.6 - 285 * flat, size / 2 + 285, size * 0.6 + 285 * flat], fill=(0, 0, 0, 60))
    pen.rectangle([30, size * 0.56 - 18, size - 30, size * 0.56 + 18], fill=(70, 60, 52), outline=(35, 30, 26))
    angles = np.linspace(0, 2 * np.pi, 19)[:-1] + 0.17
    for angle in angles[np.sin(angles) < 0]:
        tooth(angle)
    ring = [spot(a, 252) for a in np.linspace(0, 2 * np.pi, 90)]
    pen.line(ring, fill=(35, 30, 26), width=42, joint="curve")
    pen.line(ring, fill=(92, 80, 70), width=30, joint="curve")
    pen.ellipse([size / 2 - 78, size * 0.55 - 78 * flat, size / 2 + 78, size * 0.55 + 78 * flat], fill=(120, 110, 98), outline=(40, 34, 30), width=5)
    for angle in angles[np.sin(angles) >= 0]:
        tooth(angle)
    picture.resize((360, 360), Image.LANCZOS).save(os.path.join(OUT, "BearTrap.png"), optimize=True)


def main():
    os.makedirs(OUT, exist_ok=True)
    arrow("Arrow.png", (240, 236, 224, 255))
    arrow("ArrowFriend.png", (110, 160, 205, 255))
    bear_trap()
    y, x = np.mgrid[0:HEIGHT, 0:WIDTH].astype(float)
    paper = np.ones((HEIGHT, WIDTH, 3)) * (214, 200, 166)
    size = (WIDTH, HEIGHT)
    tone = 0.5 * cloud(size, 5, 9) + 0.3 * cloud(size, 18, 32) + 0.2 * cloud(size, 90, 160)
    paper *= (0.86 + 0.2 * tone)[..., None]
    paper += rng.normal(0, 3.2, (HEIGHT, WIDTH, 1))
    # Darker towards the edges, and in the fold.
    edge = np.minimum(np.minimum(x, WIDTH - x), np.minimum(y, HEIGHT - y)) - EDGE
    paper *= (0.72 + 0.28 * np.clip(edge / 90, 0, 1) ** 0.5)[..., None]
    fold = np.abs(x - WIDTH / 2)
    paper *= (1 - 0.55 * np.exp(-fold / 16) - 0.16 * np.exp(-fold / 85))[..., None]
    # Coffee, water and something worse.
    for cx, cy, radius, ring, color, depth in ((1290, 700, 92, 7, (120, 82, 40), 0.42), (210, 160, 130, 60, (150, 120, 70), 0.16), (1490, 120, 70, 45, (110, 26, 16), 0.45), (640, 800, 55, 34, (110, 26, 16), 0.35)):
        away = np.hypot(x - cx, (y - cy) * 1.05) + 22 * (cloud(size, 12, 20) - 0.5)
        mark = np.exp(-((away - radius) / ring) ** 2) if ring < 20 else 1 / (1 + np.exp((away - radius * 0.7) / 5))
        paper += (np.array(color) - paper) * (mark * depth * (0.5 + 0.5 * tone))[..., None]
    # Creases.
    for k in range(5):
        slope, at = rng.uniform(-0.25, 0.25), rng.uniform(80, HEIGHT - 80)
        line = np.abs(y - at - slope * (x - WIDTH / 2) - 6 * np.sin(x / 130 + k))
        paper *= (1 - 0.07 * np.exp(-line / 1.2) + 0.03 * np.exp(-np.abs(line - 3)))[..., None]
    uneven = 5 * cloud(size, 40, 70)
    cover = np.ones_like(paper) * (44, 38, 32) * (0.8 + 0.35 * cloud(size, 60, 100))[..., None]
    inside = np.clip(edge - uneven + 3, 0, 1)[..., None]
    picture = cover + (paper - cover) * inside
    Image.fromarray(np.clip(picture, 0, 255).astype("uint8")).filter(ImageFilter.GaussianBlur(0.4)).save(os.path.join(OUT, "Paper.jpg"), quality=86)


if __name__ == "__main__":
    main()
