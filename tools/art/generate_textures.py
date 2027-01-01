"""Makes the surface textures of the town in Assets/_Project/Textures.

Usage: python3 tools/art/generate_textures.py
Needs numpy and Pillow. The same seed gives the same files. The textures are nearly grey, because the
material adds the colour, so one brick texture serves every brick wall. All of them repeat.
"""
import os

import numpy as np
from PIL import Image, ImageDraw, ImageFont

OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "Assets", "_Project", "Textures")
SIZE = 256
# The same rows, from the top, as TownModel.SignNames.
SIGNS = [("MARKET", "#7a2b20", "#f0e2c0"), ("CLINIC", "#e6e6df", "#a03028"), ("POLICE", "#24344f", "#e8e4d4"),
         ("SCHOOL", "#3c4a34", "#ece4c8"), ("FUEL", "#b5432c", "#f4ecd8"), ("STORAGE", "#4a4d50", "#e8c65a"),
         ("APARTMENTS", "#3a2f28", "#dcc48c"), ("MOTEL", "#2d4a52", "#f0d890"),
         ("HOSPITAL", "#e6e6df", "#2f5f8f"), ("FACTORY", "#5a4632", "#e8d8a8"), ("GARAGE", "#2f3336", "#e89a3a"),
         ("DINER", "#8f2f3a", "#f2e6cc"), ("PHARMACY", "#2f6b4a", "#f0ecd8"), ("MALL", "#3a3a5e", "#f2dfae"),
         ("PRISON", "#3d3f42", "#d8d4c4"), ("POWER PLANT", "#c79a2e", "#26221c"), ("AUTO SHOP", "#23405c", "#f0c860"),
         ("CAR WASH", "#2b7390", "#f0f0e6"), ("ARMY BASE", "#454f30", "#e6dfb8")]
rng = np.random.default_rng(11)


def smooth(cells, size=SIZE):
    """Soft random spots from 0 to 1 that repeat at the edges."""
    grid = rng.random((cells, cells))
    at = np.arange(size) * cells / size
    low = at.astype(int)
    part = at - low
    part = part * part * (3 - 2 * part)
    high = (low + 1) % cells
    rows = grid[low][:, low] * (1 - part) + grid[low][:, high] * part
    below = grid[high][:, low] * (1 - part) + grid[high][:, high] * part
    return rows * (1 - part)[:, None] + below * part[:, None]


def cloud(*cells):
    layers = [smooth(c) * 0.6 ** i for i, c in enumerate(cells)]
    total = sum(layers)
    return (total - total.min()) / (total.max() - total.min())


def grain(strength):
    return (rng.random((SIZE, SIZE)) - 0.5) * strength


def dirt(amount):
    return 1 - amount * np.clip(cloud(3, 7, 17) * 1.7 - 0.7, 0, 1)


def grid(rows, columns, gap, offset=0.5, spread=0.2):
    """Bricks or tiles: a brightness for each, and a mask of the gaps between them."""
    y, x = np.mgrid[0:SIZE, 0:SIZE]
    row = y * rows // SIZE
    shifted = (x + (row % 2) * offset * SIZE / columns) % SIZE
    column = (shifted * columns // SIZE).astype(int)
    tone = 1 - spread * rng.random((rows, columns))[row, column]
    in_y = (y * rows / SIZE) % 1 * SIZE / rows
    in_x = (shifted * columns / SIZE) % 1 * SIZE / columns
    return tone, (in_y < gap) | (in_x < gap), in_x, in_y


def save(name, value, tint=(1, 1, 1)):
    picture = np.clip(value[..., None] * np.array(tint) if value.ndim == 2 else value, 0, 1)
    Image.fromarray((picture * 255).astype(np.uint8)).save(os.path.join(OUT, name + ".png"))


def brick():
    tone, gap, _, _ = grid(16, 6, 2, spread=0.35)
    wall = tone * dirt(0.18) + grain(0.1)
    picture = np.repeat(wall[..., None], 3, 2)
    picture[gap] = (np.array([1.25, 1.35, 1.4]) * 0.9 * dirt(0.3)[..., None])[gap]
    return picture


def siding():
    y = np.mgrid[0:SIZE, 0:SIZE][0]
    place = (y * 10 / SIZE) % 1
    boards = 0.94 - 0.1 * place
    boards[place > 0.9] = 0.5
    streaks = 1 - 0.14 * np.tile(smooth(29)[:1], (SIZE, 1)) * cloud(4, 9)
    return boards * dirt(0.12) * streaks + grain(0.04)


def shingles():
    tone, gap, _, in_y = grid(12, 10, 1.6, spread=0.42)
    return np.where(gap, 0.38, tone * (0.72 + 0.28 * in_y * 12 / SIZE)) * dirt(0.3) + grain(0.12)


def planks():
    y, x = np.mgrid[0:SIZE, 0:SIZE]
    column = x * 6 // SIZE
    tone = 1 - 0.28 * rng.random(6)[column]
    lines = 1 - 0.2 * np.tile(rng.random(SIZE)[None], (SIZE, 1)) * cloud(3, 11)
    gap = (x * 6 / SIZE) % 1 < 0.06
    return np.where(gap, 0.3, tone * lines) * dirt(0.3) + grain(0.05)


def floor_wood():
    tone, gap, _, _ = grid(10, 2, 1.4, offset=0.37, spread=0.3)
    lines = 1 - 0.16 * np.tile(rng.random(SIZE)[:, None], (1, SIZE))
    return np.where(gap, 0.35, tone * lines) * dirt(0.35) + grain(0.04)


def floor_tile():
    y, x = np.mgrid[0:SIZE, 0:SIZE]
    checker = ((x * 6 // SIZE) + (y * 6 // SIZE)) % 2
    gap = ((x * 6 / SIZE) % 1 < 0.04) | ((y * 6 / SIZE) % 1 < 0.04)
    return np.where(gap, 0.45, 0.95 - 0.22 * checker) * dirt(0.45) + grain(0.04)


def crack(picture, count, strength):
    """Thin dark lines that wander and leave at one edge where they come in at the other."""
    for _ in range(count):
        x, y = rng.random(2) * SIZE
        angle = rng.random() * 6.28
        for _ in range(rng.integers(60, 190)):
            angle += (rng.random() - 0.5) * 0.9
            x, y = x + np.cos(angle), y + np.sin(angle)
            picture[int(y) % SIZE, int(x) % SIZE] *= strength
    return picture


def grass():
    spots = cloud(4, 9, 23)
    value = 0.62 + 0.3 * cloud(5, 13, 41) + grain(0.22)
    green = np.array([0.93, 1.0, 0.8])
    dry = np.array([1.12, 1.02, 0.8])
    mix = np.clip(spots * 1.5 - 0.55, 0, 1)[..., None]
    return value[..., None] * (green * (1 - mix) + dry * mix)


def concrete():
    return crack(0.86 + 0.12 * cloud(4, 11, 31) + grain(0.09), 4, 0.72) * dirt(0.25)


def sidewalk():
    y, x = np.mgrid[0:SIZE, 0:SIZE]
    picture = crack(0.86 + 0.1 * cloud(5, 13) + grain(0.1), 5, 0.65) * dirt(0.25)
    picture[((x * 2 / SIZE) % 1 < 0.022) | ((y * 2 / SIZE) % 1 < 0.022)] *= 0.55
    return picture


def asphalt():
    return crack(0.78 + 0.16 * cloud(3, 8, 21) + grain(0.2), 7, 0.6)


def metal():
    x = np.mgrid[0:SIZE, 0:SIZE][1]
    waves = 0.8 + 0.16 * np.sin(x * 2 * np.pi * 12 / SIZE)
    rust = np.clip(cloud(2, 5, 19) * 2 - 1.3, 0, 1)[..., None]
    base = (waves * dirt(0.25) + grain(0.04))[..., None] * np.ones(3)
    return base * (1 - rust) + base * np.array([0.95, 0.55, 0.36]) * rust


def plaster():
    return crack(0.88 + 0.1 * cloud(3, 9) + grain(0.05), 2, 0.75) * dirt(0.22)


def signs():
    row = 64
    picture = Image.new("RGB", (384, row * len(SIGNS)))
    draw = ImageDraw.Draw(picture)
    for i, (text, back, front) in enumerate(SIGNS):
        top = i * row
        draw.rectangle((0, top, 383, top + row - 1), fill=back)
        draw.rectangle((5, top + 5, 378, top + row - 6), outline=front, width=2)
        size = 44
        font = ImageFont.load_default(size)
        while draw.textlength(text, font=font) > 340:
            size -= 2
            font = ImageFont.load_default(size)
        draw.text((192, top + row / 2), text, fill=front, font=font, anchor="mm", stroke_width=1, stroke_fill=front)
    worn = np.asarray(picture) / 255 * (0.78 + 0.22 * rng.random((row * len(SIGNS), 384, 1)))
    Image.fromarray((worn * 255).astype(np.uint8)).save(os.path.join(OUT, "Signs.png"))


def main():
    os.makedirs(OUT, exist_ok=True)
    for name, make in [("Brick", brick), ("Siding", siding), ("Shingles", shingles), ("Planks", planks),
                       ("FloorWood", floor_wood), ("FloorTile", floor_tile), ("Grass", grass),
                       ("Concrete", concrete), ("Sidewalk", sidewalk), ("Asphalt", asphalt), ("Metal", metal),
                       ("Plaster", plaster)]:
        save(name, make())
    signs()


if __name__ == "__main__":
    main()
