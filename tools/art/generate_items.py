"""Makes the pictures of the items in Assets/_Project/Textures/Items.

Usage: python3 tools/art/generate_items.py
Needs numpy and Pillow. Every item is built of a few solid shapes and drawn from the same side with the same light.
The weapons, except guns, are read from BodyModel.cs, so they look like the ones in the hand. A picture has the name of its config.
"""
import os
import re

import numpy as np
from PIL import Image, ImageFilter

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..")
OUT = os.path.join(ROOT, "Assets", "_Project", "Textures", "Items")
BODY = os.path.join(ROOT, "Assets", "_Project", "Scripts", "Editor", "BodyModel.cs")
SIZE = 128
DETAIL = 5
LIGHT = np.array([-0.45, 0.8, 0.55]) / np.linalg.norm([-0.45, 0.8, 0.55])


def turn(x=0, y=0, z=0):
    """Rotation in degrees, first around z, then x, then y."""
    x, y, z = np.radians([x, y, z])
    rx = np.array([[1, 0, 0], [0, np.cos(x), -np.sin(x)], [0, np.sin(x), np.cos(x)]])
    ry = np.array([[np.cos(y), 0, np.sin(y)], [0, 1, 0], [-np.sin(y), 0, np.cos(y)]])
    rz = np.array([[np.cos(z), -np.sin(z), 0], [np.sin(z), np.cos(z), 0], [0, 0, 1]])
    return ry @ rx @ rz


class Model:
    """Flat faces with a colour each."""

    def __init__(self):
        self.faces = []

    def add(self, corners, color, at=(0, 0, 0), rot=None):
        corners = np.array(corners, float)
        if rot is not None:
            corners = corners @ rot.T
        self.faces.append((corners + np.array(at, float), np.array([int(color[i:i + 2], 16) for i in (1, 3, 5)]) / 255))

    def box(self, x, y, z, w, h, d, color, rot=None, taper=0.0):
        """Middle and size. The taper makes the upper side smaller."""
        a, b, c, t = w / 2, h / 2, d / 2, 1 - taper
        p = [(-a, -b, -c), (a, -b, -c), (a, -b, c), (-a, -b, c), (-a * t, b, -c * t), (a * t, b, -c * t), (a * t, b, c * t), (-a * t, b, c * t)]
        for side in ((0, 1, 2, 3), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)):
            self.add([p[i] for i in side], color, (x, y, z), rot)

    def tube(self, x, y, z, low, high, h, color, rot=None, sides=18, cap=None):
        """Standing on its lower end before it is turned around its middle."""
        ring = [(np.cos(a), np.sin(a)) for a in np.linspace(0, 2 * np.pi, sides, endpoint=False)]
        bottom = [(u * low, -h / 2, v * low) for u, v in ring]
        top = [(u * high, h / 2, v * high) for u, v in ring]
        for i in range(sides):
            j = (i + 1) % sides
            self.add([bottom[i], bottom[j], top[j], top[i]], color, (x, y, z), rot)
        self.add(top, cap or color, (x, y, z), rot)
        self.add(bottom, cap or color, (x, y, z), rot)


def draw(model, yaw=-32, pitch=26):
    view = turn(x=pitch) @ turn(y=yaw)
    faces = [(corners @ view.T, color) for corners, color in model.faces]
    every = np.concatenate([corners for corners, _ in faces])
    low, high = every.min(0), every.max(0)
    n = SIZE * DETAIL
    scale = n * 0.88 / max(high[0] - low[0], high[1] - low[1])
    middle = (low + high) / 2
    picture, depth = np.zeros((n, n, 4)), np.full((n, n), -np.inf)
    light = LIGHT
    for corners, color in faces:
        normal = np.cross(corners[1] - corners[0], corners[2] - corners[0])
        length = np.linalg.norm(normal)
        if length < 1e-12:
            continue
        normal /= length
        if normal[2] < 0:
            normal = -normal
        shade = 0.5 + 0.62 * max(0.0, normal @ light)
        points = np.column_stack([(corners[:, 0] - middle[0]) * scale + n / 2, n / 2 - (corners[:, 1] - middle[1]) * scale, corners[:, 2]])
        for i in range(1, len(points) - 1):
            triangle(picture, depth, points[0], points[i], points[i + 1], np.clip(color * shade, 0, 1))
    small = Image.fromarray((picture * 255).astype(np.uint8), "RGBA").resize((SIZE, SIZE), Image.LANCZOS)
    # A dark edge, to be seen on a dark slot as well as on a light one.
    edge = Image.new("RGBA", small.size, (12, 13, 13, 0))
    edge.putalpha(small.getchannel("A").filter(ImageFilter.MaxFilter(5)).filter(ImageFilter.GaussianBlur(0.8)))
    return Image.alpha_composite(edge, small)


def triangle(picture, depth, a, b, c, color):
    n = len(depth)
    x0, x1 = max(0, int(min(a[0], b[0], c[0]))), min(n - 1, int(max(a[0], b[0], c[0])) + 1)
    y0, y1 = max(0, int(min(a[1], b[1], c[1]))), min(n - 1, int(max(a[1], b[1], c[1])) + 1)
    area = (b[0] - a[0]) * (c[1] - a[1]) - (c[0] - a[0]) * (b[1] - a[1])
    if abs(area) < 1e-9 or x1 <= x0 or y1 <= y0:
        return
    xs, ys = np.meshgrid(np.arange(x0, x1) + 0.5, np.arange(y0, y1) + 0.5)
    v = ((xs - a[0]) * (c[1] - a[1]) - (c[0] - a[0]) * (ys - a[1])) / area
    w = ((b[0] - a[0]) * (ys - a[1]) - (xs - a[0]) * (b[1] - a[1])) / area
    z = a[2] + v * (b[2] - a[2]) + w * (c[2] - a[2])
    inside = (v >= -1e-6) & (w >= -1e-6) & (v + w <= 1 + 1e-6) & (z > depth[y0:y1, x0:x1])
    depth[y0:y1, x0:x1][inside] = z[inside]
    picture[y0:y1, x0:x1][inside] = [*color, 1]


def weapon(name):
    """The boxes of a weapon, with the colours of its outfit."""
    code = open(BODY, encoding="utf-8").read()
    dyes = re.search(r"enum Dye\s*{([^}]*)}", code).group(1).replace(" ", "").replace("\n", "").strip(",").split(",")
    colors = dict(zip(dyes, re.search(r'\("Weapon", "([^"]*)"\)', code).group(1).split()))
    part = code[code.index("MeshShape Weapon(string name)"):]
    part = part[part.index(f'case "{name}":'):]
    part = part[:part.index("break;")]
    model = Model()
    number = r"(-?[\d.]+)f"
    # In the game y is the lower side. x, height and length change places, so that the gun lies across the picture.
    for dye, y, z, w, h, d in re.findall(r"^\s*Part\(Dye\.(\w+), " + ", ".join([number] * 5) + r"\)", part, re.MULTILINE):
        y, z, w, h, d = map(float, (y, z, w, h, d))
        model.box(z, y + h / 2, 0, d, h, w * 1.3, "#" + colors[dye])
    return model


def lying(model, angle=24):
    result = Model()
    result.faces = [(corners @ turn(z=angle).T, color) for corners, color in model.faces]
    return result


def rounds(count, brass, tip, length, radius, tip_length):
    model = Model()
    for i in range(count):
        x, z = (i % 3) * radius * 2.5, (i // 3) * radius * 2.6 + (i % 3) * 0.02
        model.tube(x, 0, z, radius, radius, length, brass)
        model.tube(x, -length / 2 + 0.02, z, radius * 1.12, radius * 1.12, 0.04, brass)
        model.tube(x, length / 2 + tip_length / 2, z, radius * 0.92, radius * 0.25, tip_length, tip)
    return model


def make_items():
    items = {}

    def item(name, **view):
        items[name] = (Model(), view)
        return items[name][0]

    items["PistolAmmo"] = (rounds(6, "#c9a14a", "#b06a3c", 0.5, 0.16, 0.24), {})
    items["RifleAmmo"] = (rounds(5, "#c4983f", "#a8623a", 0.95, 0.13, 0.42), {})
    m = item("ShotgunShells")
    for i in range(5):
        x, z = (i % 3) * 0.44, (i // 3) * 0.46
        m.tube(x, 0.1, z, 0.19, 0.19, 0.62, "#a8322a")
        m.tube(x, -0.28, z, 0.205, 0.205, 0.18, "#c9a14a")
        m.tube(x, 0.42, z, 0.19, 0.12, 0.05, "#8a251f")

    m = item("Bandage")
    side = turn(z=90)
    m.tube(0, 0, 0, 0.5, 0.5, 0.62, "#e8e2d2", side, 24, "#cfc7b2")
    m.tube(0.312, 0, 0, 0.3, 0.3, 0.02, "#e8e2d2", side, 24, "#ddd5c2")
    m.tube(0.33, 0, 0, 0.12, 0.12, 0.02, "#8f8874", side)
    m.box(0, -0.48, 0.52, 0.62, 0.05, 0.75, "#ded7c4")
    m = item("FirstAidKit")
    m.box(0, 0, 0, 1.5, 1.0, 0.5, "#b8302a")
    m.box(0, 0, 0.26, 0.6, 0.2, 0.03, "#f1ece0")
    m.box(0, 0, 0.26, 0.2, 0.6, 0.03, "#f1ece0")
    m.box(0, 0.2, 0, 1.53, 0.05, 0.53, "#7e1f1b")
    m.box(0, 0.6, 0, 0.5, 0.07, 0.12, "#3a3d3f")
    for x in (-0.24, 0.24):
        m.box(x, 0.54, 0, 0.06, 0.12, 0.12, "#3a3d3f")
    m = item("Disinfectant")
    m.tube(0, 0, 0, 0.36, 0.36, 0.95, "#7a4a22", sides=20)
    m.tube(0, 0.57, 0, 0.36, 0.16, 0.2, "#7a4a22", sides=20)
    m.tube(0, 0.76, 0, 0.19, 0.19, 0.2, "#e6e2d6", sides=20)
    m.tube(0, -0.02, 0, 0.372, 0.372, 0.52, "#ece7da", sides=20)
    m.tube(0, 0.05, 0, 0.38, 0.38, 0.14, "#2f7f8c", sides=20)
    # What burns, and what is thrown.
    for name in ("Liquor", "Molotov"):
        m = item(name)
        body = "#8a4a1c" if name == "Liquor" else "#5f7a3a"
        m.tube(0, -0.12, 0, 0.33, 0.33, 0.85, body, sides=20)
        m.tube(0, 0.4, 0, 0.33, 0.12, 0.2, body, sides=20)
        m.tube(0, 0.62, 0, 0.12, 0.11, 0.3, body, sides=16)
        m.tube(0, -0.14, 0, 0.34, 0.34, 0.4, "#e8dcbc", sides=20)
        m.tube(0, -0.12, 0, 0.347, 0.347, 0.1, "#9c2f22" if name == "Liquor" else "#c9b98c", sides=20)
        if name == "Liquor":
            m.tube(0, 0.82, 0, 0.13, 0.13, 0.12, "#231d1a", sides=16)
            continue
        m.box(0.03, 0.86, 0, 0.16, 0.24, 0.14, "#d9cfb6", turn(z=-14))
        m.box(0.16, 0.72, 0.05, 0.12, 0.34, 0.1, "#c4b897", turn(z=22))
        for x, y, w, h, color in ((0.06, 1.1, 0.34, 0.42, "#f0661a"), (0.02, 1.08, 0.2, 0.3, "#ffb52e"), (0.04, 1.02, 0.1, 0.16, "#fff0b0")):
            m.tube(x, y, 0.02, w / 2, 0.01, h, color, turn(z=-6), 8)
    m = item("MedicalKit")
    m.box(0, 0, 0, 1.3, 0.8, 0.5, "#a8322a", taper=0.03)
    m.box(0, 0.12, 0, 1.33, 0.06, 0.53, "#6f1f1a")
    m.box(0, 0.5, 0, 0.5, 0.07, 0.12, "#2a2523")
    for x in (-0.22, 0.22):
        m.box(x, 0.44, 0, 0.07, 0.14, 0.12, "#2a2523")
    m.tube(0, -0.04, 0.26, 0.27, 0.27, 0.03, "#efe9dc", turn(x=90), 20)
    m.box(0, -0.04, 0.285, 0.34, 0.1, 0.02, "#b5372d")
    m.box(0, -0.04, 0.285, 0.1, 0.34, 0.02, "#b5372d")
    for x in (-0.45, 0.45):
        m.box(x, 0.12, 0.27, 0.12, 0.16, 0.04, "#c9c4b4")
    m = item("Grenade")
    m.tube(0, 0.21, 0, 0.42, 0.3, 0.42, "#4c5a34", sides=12)
    m.tube(0, -0.2, 0, 0.3, 0.42, 0.42, "#435030", sides=12)
    for y in (-0.22, 0.0, 0.22):
        m.tube(0, y, 0, 0.44 - abs(y) * 0.32, 0.44 - abs(y) * 0.32, 0.05, "#2f3a22", sides=12)
    m.tube(0, 0.5, 0, 0.17, 0.17, 0.18, "#8b8f86", sides=12)
    m.box(0.24, 0.42, 0, 0.1, 0.62, 0.17, "#9aa094", turn(z=16))
    m.box(0.1, 0.63, 0, 0.34, 0.08, 0.17, "#9aa094")
    for i in range(10):
        a = i * 36
        m.box(-0.36 + 0.17 * np.cos(np.radians(a)), 0.55 + 0.17 * np.sin(np.radians(a)), 0, 0.12, 0.04, 0.04, "#d8c25a", turn(z=a + 90))
    m = item("GasBomb")
    m.tube(0, -0.08, 0, 0.36, 0.36, 1.0, "#7d8468", sides=20)
    m.tube(0, 0.46, 0, 0.36, 0.2, 0.1, "#9aa088", sides=20)
    m.tube(0, 0.6, 0, 0.1, 0.1, 0.2, "#33373a", sides=12)
    m.tube(0, -0.05, 0, 0.37, 0.37, 0.42, "#b9c43a", sides=20)
    for a in (90, 210, 330):
        m.box(0.13 * np.cos(np.radians(a)), -0.05 + 0.13 * np.sin(np.radians(a)), 0.37, 0.15, 0.1, 0.02, "#1c1f14", turn(z=a))
    for y in (-0.42, 0.28):
        m.tube(0, y, 0, 0.375, 0.375, 0.07, "#4a4f3c", sides=20)
    m.box(0.2, 0.62, 0, 0.3, 0.05, 0.1, "#c0392b", turn(z=-20))
    m = item("Painkillers")
    m.tube(0, 0, 0, 0.36, 0.36, 0.72, "#d9792b", sides=20)
    m.tube(0, 0.46, 0, 0.41, 0.41, 0.24, "#f0ece2", sides=20)
    m.tube(0, -0.04, 0, 0.37, 0.37, 0.4, "#f3efe4", sides=20)
    for x, z, a in ((0.62, 0.3, 20), (0.45, 0.62, -30), (0.9, 0.05, 70)):
        m.tube(x, -0.3, z, 0.12, 0.12, 0.09, "#fbf8f0", turn(x=a / 6), 14)
    m = item("Splint")
    for z in (-0.17, 0.17):
        m.box(0, 0, z, 2.0, 0.09, 0.24, "#a5743f")
    for x in (-0.6, 0.0, 0.6):
        m.box(x, 0, 0, 0.26, 0.17, 0.68, "#e4dcc8")

    m = item("CannedFood")
    m.tube(0, 0, 0, 0.45, 0.45, 0.95, "#b9bdbd", sides=24, cap="#d3d6d6")
    m.tube(0, 0, 0, 0.46, 0.46, 0.68, "#b23a26", sides=24)
    m.tube(0, 0.02, 0, 0.47, 0.47, 0.24, "#e8c65a", sides=24)
    m.tube(0, 0.49, 0, 0.47, 0.47, 0.04, "#d8dbdb", sides=24, cap="#a9adad")
    m = item("WaterBottle")
    m.tube(0, 0, 0, 0.3, 0.3, 0.95, "#7fb4cf", sides=20)
    m.tube(0, 0.58, 0, 0.3, 0.12, 0.22, "#8fc1d9", sides=20)
    m.tube(0, 0.76, 0, 0.14, 0.14, 0.16, "#2d62a3", sides=20)
    m.tube(0, 0.02, 0, 0.31, 0.31, 0.32, "#2d62a3", sides=20)
    m.tube(0, 0.02, 0, 0.315, 0.315, 0.1, "#e9f1f5", sides=20)
    for name, meat, fat in (("RawMeat", "#b23b3b", "#e8b9a8"), ("CookedMeat", "#6e3d1f", "#a86a38")):
        m = item(name, pitch=48)
        m.tube(0, 0, 0, 0.66, 0.62, 0.24, fat, turn(y=10), 9)
        m.tube(0, 0.03, 0, 0.58, 0.55, 0.24, meat, turn(y=10), 9)
        m.tube(0.18, 0.16, -0.12, 0.17, 0.17, 0.05, "#efe6d2", sides=12)
        m.tube(0.18, 0.18, -0.12, 0.08, 0.08, 0.05, "#c98f7a", sides=12)
        if name == "CookedMeat":
            for x in (-0.3, -0.02):
                m.box(x, 0.16, 0.12, 0.05, 0.02, 0.62, "#3b2010", turn(y=24))

    m = item("Cloth")
    for i, color in enumerate(("#8f9aa3", "#7d8890", "#98a3ab")):
        m.box(0.02 * i, i * 0.17, 0, 1.2 - i * 0.05, 0.15, 0.85, color)
        m.box(0.02 * i, i * 0.17, 0.43, 1.2 - i * 0.05, 0.05, 0.03, "#5f6a72")
    m = item("Wood")
    for x, y, z, a in ((0, 0, -0.2, 4), (0, 0, 0.2, -5), (0.05, 0.2, 0, 9)):
        m.box(x, y, z, 1.9, 0.17, 0.34, "#9a6b3a" if y == 0 else "#ad7c47", turn(y=a))
        m.box(x + 0.955, y, z - np.sin(np.radians(a)) * 0.95, 0.02, 0.15, 0.3, "#d0a870", turn(y=a))
    m = item("FuelCan")
    m.box(0, 0, 0, 1.0, 1.15, 0.42, "#a5341f", taper=0.04)
    m.box(0, 0.0, 0.215, 0.62, 0.1, 0.02, "#7d2415", turn(z=48))
    m.box(0, 0.0, 0.215, 0.62, 0.1, 0.02, "#7d2415", turn(z=-48))
    for x in (-0.22, 0.12):
        m.box(x, 0.66, 0, 0.09, 0.2, 0.16, "#7d2415")
    m.box(-0.05, 0.77, 0, 0.44, 0.08, 0.16, "#8c2a19")
    m.tube(0.36, 0.68, 0, 0.11, 0.11, 0.24, "#2f3336", turn(z=-28), 14, "#4a4f53")
    m = item("Scrap")
    m.box(0, -0.1, 0, 1.0, 0.08, 0.8, "#7b8084", turn(x=8, y=20, z=-6))
    m.box(-0.1, 0.05, 0.1, 0.8, 0.07, 0.35, "#8a4f2c", turn(x=-14, y=-30, z=12))
    m.tube(0.25, 0.14, 0.2, 0.09, 0.09, 0.95, "#a0a6aa", turn(z=74, y=30))
    m.tube(-0.25, 0.18, -0.1, 0.26, 0.26, 0.09, "#5d6266", turn(x=20, z=16), 8)
    m.tube(-0.25, 0.23, -0.1, 0.12, 0.12, 0.05, "#2c2f31", turn(x=20, z=16), 12)

    m = item("SmallBag")
    m.box(0, 0, 0, 1.0, 0.72, 0.4, "#6d5a3c", taper=0.08)
    m.box(0, 0.16, 0.1, 1.02, 0.4, 0.32, "#7f6a48")
    m.box(0, -0.04, 0.27, 0.14, 0.14, 0.04, "#c9a14a")
    for x in (-0.46, 0.46):
        m.box(x * 0.72, 0.62, 0, 0.07, 0.66, 0.07, "#4e3f29", turn(z=x * 62))
    m = item("Backpack")
    m.box(0, 0, 0, 0.95, 1.15, 0.48, "#4f6340", taper=0.1)
    m.box(0, 0.5, 0.03, 0.94, 0.26, 0.54, "#5f754d")
    m.box(0, -0.2, 0.3, 0.68, 0.5, 0.2, "#5a6f49")
    m.box(0, -0.02, 0.41, 0.7, 0.06, 0.04, "#2f3a27")
    for x in (-0.24, 0.24):
        m.box(x, 0.3, 0.29, 0.08, 0.36, 0.05, "#2f3a27")
    m.box(0, 0.7, -0.1, 0.24, 0.12, 0.06, "#2f3a27")
    m = item("HikingPack")
    m.box(0, 0, 0, 0.95, 1.5, 0.5, "#a5482a", taper=0.06)
    m.box(0, 0.72, 0.03, 0.96, 0.28, 0.58, "#b9572f")
    m.box(0, -0.25, 0.32, 0.7, 0.62, 0.18, "#8c3c23")
    for x in (-0.57, 0.57):
        m.box(x, -0.2, 0, 0.2, 0.7, 0.36, "#8c3c23")
    m.tube(0, -0.88, 0.1, 0.19, 0.19, 1.25, "#4d6a78", turn(z=90), 16, "#39505b")
    m.tube(0, 0.98, 0, 0.17, 0.17, 1.15, "#c9b276", turn(z=90), 16, "#a8935d")
    for x in (-0.24, 0.24):
        m.box(x, 0.4, 0.29, 0.07, 0.6, 0.05, "#2a2523")

    m = item("ArmorVest")
    m.box(0, -0.1, 0, 1.0, 1.0, 0.42, "#2f3843", taper=-0.05)
    m.box(0, 0.02, 0.23, 0.72, 0.56, 0.1, "#46525f")
    for x in (-0.3, 0.3):
        m.box(x, 0.55, 0, 0.22, 0.4, 0.34, "#3a4552")
        m.box(x, -0.42, 0.25, 0.24, 0.26, 0.14, "#1d2228")
    m.box(0, -0.42, 0.25, 0.24, 0.26, 0.14, "#1d2228")
    m = item("ArmorHelmet")
    m.box(0, 0, 0, 1.05, 0.34, 1.15, "#596350")
    m.box(0, 0.34, 0, 1.02, 0.36, 1.1, "#677259", taper=0.4)
    m.box(0, -0.04, 0.63, 0.86, 0.1, 0.2, "#454e3d")
    for x in (-0.5, 0.5):
        m.box(x, -0.34, -0.05, 0.12, 0.42, 0.5, "#454e3d")

    m = item("Nails")
    m.box(0, -0.2, 0, 1.1, 0.5, 0.75, "#9a6b3a")
    m.box(0, -0.18, 0.385, 0.6, 0.28, 0.02, "#e4dcc8")
    for i in range(9):
        x, z = -0.42 + (i % 5) * 0.2, -0.15 + (i // 5) * 0.28
        m.tube(x, 0.26 + 0.06 * (i % 3), z, 0.03, 0.03, 0.5, "#b9bdbf", turn(z=(i * 37) % 30 - 15, x=(i * 23) % 24 - 12), 8)
        m.tube(x, 0.5 + 0.06 * (i % 3), z, 0.075, 0.075, 0.03, "#d3d6d6", turn(z=(i * 37) % 30 - 15), 10)
    m = item("DuctTape", pitch=38)
    for i in range(16):
        a = i * 22.5
        m.box(0.5 * np.cos(np.radians(a)), 0, 0.5 * np.sin(np.radians(a)), 0.24, 0.42, 0.24, "#a4abb0", turn(y=-a))
        m.box(0.36 * np.cos(np.radians(a)), 0, 0.36 * np.sin(np.radians(a)), 0.05, 0.43, 0.17, "#b08a52", turn(y=-a))
    m.box(0.62, 0, 0.42, 0.05, 0.4, 0.5, "#b9c0c4", turn(y=18))
    m = item("Gunpowder")
    m.tube(0, -0.05, 0, 0.42, 0.42, 1.0, "#33373a", sides=20)
    m.tube(0, -0.02, 0, 0.43, 0.43, 0.46, "#b8302a", sides=20)
    m.box(0, -0.02, 0.43, 0.3, 0.3, 0.03, "#f0c14a", turn(z=45))
    m.tube(0, 0.52, 0, 0.3, 0.3, 0.14, "#c9a14a", sides=20)
    m = item("EmptyBottle")
    m.tube(0, -0.12, 0, 0.33, 0.33, 0.85, "#5f8a5a", sides=20)
    m.tube(0, 0.4, 0, 0.33, 0.12, 0.2, "#6b9865", sides=20)
    m.tube(0, 0.64, 0, 0.12, 0.11, 0.34, "#6b9865", sides=16, cap="#2f4a2c")
    m.box(0.12, 0.0, 0.3, 0.06, 0.6, 0.02, "#a9cfa2")
    m = item("Leather", pitch=46)
    m.box(0, 0, 0, 1.3, 0.1, 1.0, "#7a4d2a", turn(y=12))
    m.box(0.05, 0.1, -0.03, 1.1, 0.1, 0.8, "#8f5d35", turn(y=6))
    m.box(0.02, 0.19, 0, 0.9, 0.08, 0.62, "#a26c40", turn(y=-4))
    for x, z in ((-0.62, 0.52), (0.66, -0.5), (0.58, 0.55)):
        m.box(x, 0, z, 0.3, 0.09, 0.24, "#7a4d2a", turn(y=40))
    m = item("Herbs")
    for i in range(11):
        a = -36 + i * 7.2
        m.tube(0.75 * np.sin(np.radians(a)), 0.25 + 0.12 * (i % 3), (i % 3 - 1) * 0.12, 0.05, 0.02, 1.1, "#5d7f3a", turn(z=-a), 8)
        m.tube(1.15 * np.sin(np.radians(a)), 0.72 + 0.14 * (i % 3), (i % 3 - 1) * 0.12, 0.15, 0.02, 0.36, "#7da04c" if i % 2 else "#93b45c", turn(z=-a), 8)
    m.tube(0, -0.2, 0, 0.2, 0.2, 0.16, "#b08a52", sides=14)
    m = item("Vegetables")
    m.tube(-0.25, -0.1, 0.1, 0.22, 0.04, 1.2, "#d9762b", turn(z=118, y=14), 14)
    for z in (-0.1, 0.05, 0.2):
        m.tube(-0.86, 0.28, z, 0.05, 0.02, 0.5, "#5d8a3a", turn(z=64, y=z * 90), 8)
    m.tube(0.42, 0.0, 0.1, 0.4, 0.4, 0.44, "#b8302a", sides=18)
    m.tube(0.42, 0.3, 0.1, 0.4, 0.2, 0.18, "#b8302a", sides=18)
    m.tube(0.42, 0.41, 0.1, 0.14, 0.04, 0.08, "#5d8a3a", sides=8)
    m = item("HerbalTea")
    m.tube(0, 0, 0, 0.44, 0.46, 0.85, "#8fa0a8", sides=24, cap="#5f7a2e")
    m.tube(0, 0.43, 0, 0.47, 0.47, 0.06, "#b4c2c8", sides=24, cap="#6f8a34")
    for y, x in ((0.18, 0.56), (0.0, 0.64), (-0.18, 0.56)):
        m.box(x, y, 0, 0.12, 0.22, 0.12, "#8fa0a8", turn(z=(0.18 - y) * -100 + 18 if y else 0))
    m.tube(0.05, 0.47, 0.1, 0.12, 0.02, 0.05, "#93b45c", sides=6)
    for x, y in ((-0.14, 0.78), (0.12, 0.9)):
        m.tube(x, y, 0, 0.03, 0.01, 0.4, "#e9eef0", turn(z=12), 6)
    m = item("Stew", pitch=40)
    m.tube(0, 0, 0, 0.6, 0.66, 0.6, "#3a3d40", sides=24, cap="#8a4a22")
    m.tube(0, 0.3, 0, 0.68, 0.68, 0.06, "#55595c", sides=24, cap="#9a5628")
    for x, z, color in ((0.2, 0.15, "#d9762b"), (-0.25, 0.1, "#6e3d1f"), (0.02, -0.28, "#7da04c"), (-0.1, 0.34, "#d9762b"), (0.34, -0.14, "#6e3d1f")):
        m.box(x, 0.35, z, 0.17, 0.08, 0.15, color, turn(y=x * 200))
    for x in (-0.76, 0.76):
        m.box(x, 0.14, 0, 0.2, 0.08, 0.26, "#26292b")

    # Guns, blades and the chainsaw are made of curved outlines, which are not read here. Their pictures were drawn once from the finished models.
    for name in ("SpikedBat", "Axe", "CrashAxe", "Crowbar", "Extinguisher", "Wrench", "Spear", "Sledgehammer"):
        model = weapon(name)
        if name == "SpikedBat":
            # In the game they are made in a loop, which is not read.
            for i in range(5):
                spike = (0.012, 0.19, 0.012) if i % 2 else (0.012, 0.012, 0.2)
                model.box(0.4 + i * 0.08, 0, 0, *spike, "#b4b8ba")
        # Dark metal would not show on a dark slot.
        model.faces = [(corners, np.clip(color * 1.35 + 0.1, 0, 1)) for corners, color in model.faces]
        items[name + "Item"] = (lying(model, 32), {"yaw": -14, "pitch": 14})
    model = weapon("PipeBomb")
    model.faces = [(corners, np.clip(color * 1.35 + 0.1, 0, 1)) for corners, color in model.faces]
    items["PipeBomb"] = (lying(model, 62), {})
    return items


def main():
    os.makedirs(OUT, exist_ok=True)
    for name, (model, view) in make_items().items():
        draw(model, **view).save(os.path.join(OUT, name + ".png"), optimize=True)
        print(name)


if __name__ == "__main__":
    main()
