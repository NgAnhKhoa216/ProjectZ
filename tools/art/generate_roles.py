"""Draws the pictures of the roles in Assets/_Project/Textures/Roles, like small engravings in black and white.

Usage: python3 tools/art/generate_roles.py
Needs numpy and Pillow. Everything is drawn here from circles, lines and polygons.
"""
import math
import os

import numpy as np
from PIL import Image, ImageDraw, ImageFilter

OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "Assets", "_Project", "Textures", "Roles")
SIZE, BIG = 128, 1024
INK, PALE = (16, 17, 16), (232, 230, 220)


class Picture:
    def __init__(self):
        self.image = Image.new("RGBA", (BIG, BIG), (0, 0, 0, 0))

    def part(self, draw, light=0.72, slope=0.5, angle=35):
        """One solid piece: a shape with an ink edge, shaded from the upper left and hatched on the dark side."""
        mask = Image.new("L", (BIG, BIG), 0)
        draw(ImageDraw.Draw(mask))
        box = mask.getbbox()
        if box is None:
            return
        y, x = np.mgrid[0:BIG, 0:BIG].astype(float)
        across = ((x - box[0]) / max(1, box[2] - box[0]) * math.cos(math.radians(angle)) + (y - box[1]) / max(1, box[3] - box[1]) * math.sin(math.radians(angle)))
        shade = np.clip(light + slope * (0.5 - across / 1.3), 0.05, 1)
        # Lines instead of grey, thicker where it is darker.
        line = np.abs(((x + y) / 26) % 1 - 0.5) * 2
        dark = line < np.clip((0.62 - shade) * 2.2, 0, 0.9)
        tone = np.where(dark, 0.12, np.clip(shade * 1.15, 0, 1))[..., None]
        color = np.array(INK) * (1 - tone) + np.array(PALE) * tone
        fill = Image.fromarray(np.dstack([color, np.full((BIG, BIG), 255)]).astype(np.uint8), "RGBA")
        edge = mask.filter(ImageFilter.MaxFilter(15))
        self.image.paste(Image.new("RGBA", (BIG, BIG), (*INK, 255)), (0, 0), edge)
        self.image.paste(fill, (0, 0), mask)

    def ink(self, draw):
        mask = Image.new("L", (BIG, BIG), 0)
        draw(ImageDraw.Draw(mask))
        self.image.paste(Image.new("RGBA", (BIG, BIG), (*INK, 255)), (0, 0), mask)

    def save(self, name):
        small = self.image.resize((SIZE, SIZE), Image.LANCZOS)
        halo = Image.new("RGBA", small.size, (*INK, 0))
        halo.putalpha(small.getchannel("A").filter(ImageFilter.MaxFilter(3)))
        Image.alpha_composite(halo, small).save(os.path.join(OUT, name + ".png"), optimize=True)


def turned(points, angle, at=(512, 512)):
    c, s = math.cos(math.radians(angle)), math.sin(math.radians(angle))
    return [(at[0] + x * c - y * s, at[1] + x * s + y * c) for x, y in points]


def star(radius, inner, count, at, start=-90):
    return [(at[0] + math.cos(math.radians(start + i * 180 / count)) * (radius if i % 2 == 0 else inner),
             at[1] + math.sin(math.radians(start + i * 180 / count)) * (radius if i % 2 == 0 else inner)) for i in range(count * 2)]


def police(p):
    left = [(512, 96), (420, 150), (300, 165), (215, 140), (180, 250), (205, 330), (190, 470), (230, 640), (340, 790), (512, 915)]
    shield = left + [(1024 - x, y) for x, y in reversed(left)]
    p.part(lambda d: d.polygon(shield, 255), 0.8)
    p.part(lambda d: d.polygon([(512 + (x - 512) * 0.83, 505 + (y - 505) * 0.83) for x, y in shield], 255), 0.62)
    p.part(lambda d: d.polygon(star(240, 100, 5, (512, 500)), 255), 0.95, 0.35)
    p.part(lambda d: d.ellipse((440, 428, 584, 572), 255), 0.6)
    p.part(lambda d: d.rounded_rectangle((330, 735, 694, 800), 20, 255), 0.9)


def doctor(p):
    arm = 150
    p.part(lambda d: (d.rectangle((512 - arm, 110, 512 + arm, 914), 255), d.rectangle((110, 512 - arm, 914, 512 + arm), 255)), 0.95, 0.3)
    p.part(lambda d: d.rounded_rectangle((494, 190, 530, 860), 14, 255), 0.55)
    p.part(lambda d: d.ellipse((470, 140, 554, 224), 255), 0.7)
    snake = [(512 + math.sin(i / 100 * math.pi * 3.4) * (105 - i * 0.55), 290 + i * 5.1) for i in range(101)]
    p.ink(lambda d: d.line(snake, 255, 66, "curve"))
    p.part(lambda d: d.line(snake, 255, 38, "curve"), 0.78, 0.5)
    p.part(lambda d: d.ellipse((490, 236, 600, 310), 255), 0.85)
    p.ink(lambda d: d.ellipse((560, 258, 576, 274), 255))


def mechanic(p):
    for angle, light in ((45, 0.62), (-45, 0.85)):
        shaft = turned([(-52, -250), (52, -250), (52, 270), (-52, 270)], angle)
        p.part(lambda d: d.polygon(shaft, 255), light)
        p.ink(lambda d: d.polygon(turned([(-16, -170), (16, -170), (16, 190), (-16, 190)], angle), 255))
        for end, turn in ((-1, 180), (1, 0)):
            x, y = turned([(0, end * 330)], angle)[0]

            def head(d, x=x, y=y, end=end):
                d.ellipse((x - 135, y - 135, x + 135, y + 135), 255)
                d.polygon(turned([(-62, end * 330), (62, end * 330), (74, end * 520), (-74, end * 520)], angle), 0)
                d.polygon(star(74, 74, 6, (x, y), angle), 0)

            p.part(head, light + 0.05)


def scavenger(p):
    p.part(lambda d: d.arc((390, 70, 634, 330), 180, 360, 255, 44), 0.6)
    for x in (215, 709):
        p.part(lambda d, x=x: d.rounded_rectangle((x - 20, 470, x + 120, 800), 40, 255), 0.6)
    p.part(lambda d: d.rounded_rectangle((260, 190, 764, 890), 110, 255), 0.75)
    p.part(lambda d: d.rounded_rectangle((250, 180, 774, 470), 110, 255), 0.88)
    p.part(lambda d: d.rounded_rectangle((330, 560, 694, 830), 46, 255), 0.82)
    p.ink(lambda d: d.line((330, 640, 694, 640), 255, 14))
    for x in (400, 594):
        p.part(lambda d, x=x: d.rectangle((x, 200, x + 34, 600), 255), 0.45, 0.2)
        p.part(lambda d, x=x: d.rounded_rectangle((x - 14, 440, x + 48, 500), 8, 255), 1.0, 0.1)


def firefighter(p):
    flame = [(512, 80), (560, 210), (690, 320), (700, 250), (800, 430), (812, 620), (720, 830), (512, 930), (304, 830), (212, 620), (240, 460), (330, 360), (350, 470), (420, 330), (440, 200)]
    p.part(lambda d: d.polygon(flame, 255), 0.72)
    p.part(lambda d: d.polygon([(512 + (x - 512) * 0.55, 860 + (y - 900) * 0.55) for x, y in flame], 255), 1.0, 0.25)
    p.part(lambda d: d.polygon(turned([(-26, -390), (26, -390), (34, 420), (-34, 420)], 38), 255), 0.55)
    blade = [(-30, -400), (-190, -430), (-215, -290), (-180, -170), (-30, -215)]
    p.part(lambda d: d.polygon(turned(blade, 38), 255), 0.95)
    p.part(lambda d: d.polygon(turned([(30, -375), (150, -330), (30, -250)], 38), 255), 0.75)


def hunter(p):
    p.part(lambda d: d.ellipse((250, 380, 774, 904), 255), 0.55)
    for s in (-1, 1):
        def antler(d, s=s):
            d.line([(512 + s * 60, 420), (512 + s * 190, 330), (512 + s * 300, 210), (512 + s * 310, 90)], 255, 42, "curve")
            for a, b in (((190, 330), (180, 170)), ((262, 255), (400, 230)), ((120, 375), (70, 230))):
                d.line([(512 + s * a[0], a[1]), (512 + s * b[0], b[1])], 255, 34)

        p.part(antler, 0.92)
        p.part(lambda d, s=s: d.polygon([(512 + s * 95, 430), (512 + s * 270, 400), (512 + s * 235, 500), (512 + s * 100, 520)], 255), 0.75)
    p.part(lambda d: d.polygon([(400, 400), (624, 400), (640, 560), (590, 760), (560, 850), (464, 850), (434, 760), (384, 560)], 255), 0.86)
    p.ink(lambda d: d.ellipse((470, 790, 554, 850), 255))
    for s in (-1, 1):
        p.ink(lambda d, s=s: d.ellipse((512 + s * 72 - 24, 540, 512 + s * 72 + 24, 588), 255))


def main():
    os.makedirs(OUT, exist_ok=True)
    for draw in (police, doctor, mechanic, scavenger, firefighter, hunter):
        picture = Picture()
        draw(picture)
        picture.save(draw.__name__.capitalize())
        print(draw.__name__)


if __name__ == "__main__":
    main()
