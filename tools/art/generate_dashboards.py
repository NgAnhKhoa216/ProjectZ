"""Draws the dashboards of the vehicles and their warning lamps in Assets/_Project/Textures/Dashboard.

Usage: python3 tools/art/generate_dashboards.py
Needs Pillow. The places and angles of the dials are the same as in UI/DashboardView.cs.
"""
import math
import os

from PIL import Image, ImageChops, ImageDraw, ImageFilter, ImageFont

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "Assets", "_Project")
OUT = os.path.join(ROOT, "Textures", "Dashboard")
FONT = os.path.join(ROOT, "Fonts", "BarlowCondensed-SemiBold.ttf")
W, H, S = 1024, 256, 3
SWEEP, SMALL = 120, 55
PALE, RED, AMBER = (226, 224, 210), (204, 58, 40), (226, 160, 54)

# Middle and radius of the revs, the speed, the fuel and the engine.
STYLES = {
    "Standard": ((270, 146, 92), (560, 146, 92), (415, 100, 46), (710, 150, 46)),
    "Heavy": ((233, 133, 86), (439, 133, 86), (619, 83, 47), (619, 184, 47)),
    "Sports": ((262, 134, 96), (478, 134, 96), (656, 78, 46), (656, 186, 46)),
}


def font(size):
    return ImageFont.truetype(FONT, int(size * S))


class Board:
    def __init__(self):
        self.image = Image.new("RGBA", (W * S, H * S), (0, 0, 0, 0))

    def paint(self, draw_mask, top, bottom, light=0.0):
        """Fills a shape with a gradient from top to bottom, and with fine noise, so that it looks like plastic."""
        mask = Image.new("L", self.image.size, 0)
        draw_mask(ImageDraw.Draw(mask))
        x0, y0, x1, y1 = mask.getbbox()
        fill = Image.linear_gradient("L").resize((x1 - x0, y1 - y0))
        color = Image.composite(Image.new("RGB", fill.size, bottom), Image.new("RGB", fill.size, top), fill)
        grain = Image.effect_noise(fill.size, 9).convert("RGB")
        color = ImageChops.add(color, grain, 1, -128)
        layer = Image.new("RGBA", self.image.size)
        layer.paste(color, (x0, y0))
        layer.putalpha(mask)
        self.image.alpha_composite(layer)
        if light > 0:
            edge = ImageChops.subtract(mask, ImageChops.offset(mask, 0, 2 * S))
            shine = Image.new("RGBA", self.image.size, (255, 255, 255, 0))
            shine.putalpha(edge.point(lambda v: int(v * light)))
            self.image.alpha_composite(shine)

    def draw(self):
        return ImageDraw.Draw(self.image)

    def panel(self, box, radius, top=(50, 51, 50), bottom=(26, 27, 27), light=0.3):
        scaled = [v * S for v in box]
        self.paint(lambda d: d.rounded_rectangle([scaled[0] - 2 * S, scaled[1] - 2 * S, scaled[2] + 2 * S, scaled[3] + 2 * S], (radius + 2) * S, fill=255), (12, 12, 12), (8, 8, 8))
        self.paint(lambda d: d.rounded_rectangle(scaled, radius * S, fill=255), top, bottom, light)

    def text(self, x, y, words, size, color=PALE):
        self.draw().text((x * S, y * S), words, font=font(size), fill=color, anchor="mm")

    def circle(self, x, y, r, fill, outline=None, width=0):
        self.draw().ellipse([(x - r) * S, (y - r) * S, (x + r) * S, (y + r) * S], fill=fill, outline=outline, width=int(width * S))

    def tick(self, x, y, angle, inner, outer, width, color=PALE):
        a = math.radians(angle)
        dx, dy = math.sin(a), -math.cos(a)
        self.draw().line([((x + dx * inner) * S, (y + dy * inner) * S), ((x + dx * outer) * S, (y + dy * outer) * S)], fill=color, width=max(1, int(width * S)))

    def arc(self, x, y, r, start, end, width, color):
        self.draw().arc([(x - r) * S, (y - r) * S, (x + r) * S, (y + r) * S], start - 90, end - 90, fill=color, width=int(width * S))

    def dial(self, place, style):
        x, y, r = place
        if style == "Sports":
            self.paint(lambda d: d.ellipse([(x - r - 7) * S, (y - r - 7) * S, (x + r + 7) * S, (y + r + 7) * S], fill=255), (196, 192, 182), (70, 68, 64), 0.5)
        elif style == "Heavy":
            self.circle(x, y, r + 4, (70, 72, 72))
        if style != "Standard":
            self.circle(x, y, r + 1, (10, 10, 10))
            self.circle(x, y, r, (17, 18, 19))
        # A soft light in the middle.
        glow = Image.new("RGBA", self.image.size, (0, 0, 0, 0))
        ImageDraw.Draw(glow).ellipse([(x - r * 0.8) * S, (y - r * 0.8) * S, (x + r * 0.8) * S, (y + r * 0.8) * S], fill=(120, 126, 118, 42))
        self.image.alpha_composite(glow.filter(ImageFilter.GaussianBlur(r * S * 0.25)))

    def big(self, place, style, count, step, label, red=None, parts=5):
        x, y, r = place
        self.dial(place, style)
        edge = r - 5
        if red is not None:
            self.arc(x, y, edge, -SWEEP + 2 * SWEEP * red / count, SWEEP, 5, RED)
        for i in range(count * parts + 1):
            angle = -SWEEP + 2 * SWEEP * i / (count * parts)
            is_red = red is not None and i >= red * parts
            if i % parts:
                self.tick(x, y, angle, edge - 7, edge, 1.3, RED if is_red else (170, 168, 156))
                continue
            self.tick(x, y, angle, edge - 13, edge, 2.6, RED if is_red else PALE)
            a = math.radians(angle)
            self.text(x + math.sin(a) * (edge - 25), y - math.cos(a) * (edge - 25), str(i // parts * step), 17, RED if is_red else PALE)
        self.text(x, y - r * 0.33, label, 12, (170, 168, 156))

    def small(self, place, style, left, right, label):
        x, y, r = place
        self.dial(place, style)
        edge = r - 5
        self.arc(x, y, edge, -SMALL, -SMALL * 0.55, 4, RED)
        for i in range(9):
            self.tick(x, y, -SMALL + 2 * SMALL * i / 8, edge - (10 if i % 4 == 0 else 6), edge, 2.2 if i % 4 == 0 else 1.2)
        self.text(x - r * 0.62, y - r * 0.12, left, 14, RED)
        self.text(x + r * 0.62, y - r * 0.12, right, 14)
        self.text(x, y + r * 0.42, label, 11, (170, 168, 156))


def screw(board, x, y):
    board.circle(x, y, 4, (20, 20, 20))
    board.circle(x, y, 3.2, (96, 96, 92))
    board.tick(x, y, 40, -2.6, 2.6, 1, (30, 30, 30))


def draw_style(name):
    board = Board()
    revs, speed, fuel, engine = STYLES[name]
    wood = name == "Sports"
    if name == "Standard":
        # One wide hood that is round on top.
        def hood(grow):
            return lambda d: (d.rounded_rectangle([(130 - grow) * S, (24 - grow) * S, (794 + grow) * S, (400 + grow) * S], (84 + grow) * S, fill=255))
        board.paint(hood(4), (14, 14, 14), (8, 8, 8))
        board.paint(hood(0), (64, 65, 63), (30, 31, 31), 0.35)
        board.paint(lambda d: d.rounded_rectangle([146 * S, 40 * S, 778 * S, 246 * S], 70 * S, fill=255), (13, 14, 15), (22, 23, 24))
    elif name == "Heavy":
        board.panel((118, 14, 704, 250), 10, (72, 73, 70), (38, 39, 38))
        for box in ((136, 30, 330, 236), (342, 30, 536, 236), (548, 30, 690, 236)):
            board.panel(box, 8, (24, 25, 26), (16, 17, 18), 0.1)
        for x in (126, 696):
            for y in (24, 240):
                screw(board, x, y)
    else:
        board.panel((118, 10, 730, 252), 26, (110, 58, 30), (58, 28, 14), 0.35)
        grain = board.draw()
        for i in range(26):
            y = 16 + i * 9
            points = [(124 + k * 12, y + 3 * math.sin(k * 0.35 + i * 1.7) + 2 * math.sin(k * 0.11 * (i % 4 + 1))) for k in range(51)]
            grain.line([(px * S, py * S) for px, py in points if py < 248], fill=(44, 20, 9, 255) if i % 3 else (134, 76, 42, 255), width=S)
    board.big(revs, name, 7, 1, "x1000 rpm", red=6)
    board.big(speed, name, 8, 10, "km/h", parts=2)
    board.small(fuel, name, "E", "F", "FUEL")
    board.small(engine, name, "0", "100", "ENGINE")
    # A dark window for the number below the needle of the speed.
    x, y, r = speed
    board.panel((x - 26, y + r * 0.42, x + 26, y + r * 0.42 + 26), 3, (30, 36, 26), (44, 52, 36), 0.0)
    x, y, r = revs
    board.panel((x - 15, y + r * 0.42, x + 15, y + r * 0.42 + 26), 3, (30, 36, 26), (44, 52, 36), 0.0)
    controls(board, name)
    board.image.resize((W, H), Image.LANCZOS).save(os.path.join(OUT, name + ".png"), optimize=True)


def controls(board, name):
    """Lamps on the left, and the radio with the heater on the right."""
    frame = ((84, 44, 24), (48, 24, 12)) if name == "Sports" else ((58, 59, 57), (32, 33, 32))
    left = 12 if name != "Standard" else 20
    board.panel((left, 76, left + 96, 248), 8, *frame)
    for row in range(3):
        for column in range(2):
            x, y = left + 9 + column * 41, 86 + row * 53
            board.panel((x, y, x + 36, y + 46), 5, (48, 49, 49), (28, 29, 29), 0.35)
            icon = ("light", "battery", "engine", "fuel", "window", "snow")[row * 2 + column]
            board.image.alpha_composite(ICONS[icon].resize((24 * S, 24 * S), Image.LANCZOS).point(lambda v: int(v * 0.3)), ((x + 6) * S, (y + 11) * S))
    x0 = 810 if name == "Standard" else 720 if name == "Heavy" else 746
    x1 = x0 + (202 if name == "Standard" else 268)
    board.panel((x0, 66, x1, 248), 8, *frame)
    board.panel((x0 + 10, 78, x1 - 10, 166), 5, (34, 35, 36), (22, 23, 24), 0.2)
    board.panel((x0 + 46, 88, x1 - 46, 128), 3, (36, 46, 24), (62, 78, 38), 0.0)
    for x in (x0 + 28, x1 - 28):
        board.circle(x, 108, 13, (12, 12, 12))
        board.circle(x, 108, 11, (82, 83, 82))
        board.circle(x, 108, 7, (40, 41, 41))
        board.tick(x, 108, -40, 5, 11, 2)
    for i in range(6):
        w = (x1 - x0 - 44) / 6
        x = x0 + 22 + i * w
        board.panel((x + 2, 138, x + w - 2, 154), 2, (66, 67, 66), (42, 43, 43), 0.35)
    # The heater: three sliders and a fan.
    for i in range(3):
        y = 184 + i * 20
        board.draw().line([((x0 + 20) * S, y * S), ((x1 - 76) * S, y * S)], fill=(10, 10, 10), width=4 * S)
        board.draw().line([((x0 + 20) * S, (y + 2) * S), ((x1 - 76) * S, (y + 2) * S)], fill=(88, 88, 84), width=S)
        x = x0 + 30 + (x1 - x0 - 120) * (0.25, 0.7, 0.45)[i]
        board.panel((x, y - 7, x + 10, y + 8), 2, (120, 120, 114), (70, 70, 68), 0.4)
    x = x1 - 40
    board.circle(x, 206, 23, (12, 12, 12))
    board.circle(x, 206, 21, (70, 71, 70))
    board.circle(x, 206, 14, (42, 43, 43))
    board.tick(x, 206, 30, 4, 19, 3)


def icon(name):
    """White on nothing, 64 wide. The game gives it a colour."""
    n = 64 * 8
    image = Image.new("RGBA", (n, n), (255, 255, 255, 0))
    d = ImageDraw.Draw(image)
    white = (255, 255, 255, 255)

    def p(*points):
        return [(x * 8, y * 8) for x, y in points]

    def line(*points, width=4):
        d.line(p(*points), fill=white, width=width * 8, joint="curve")

    if name == "light":
        d.pieslice([6 * 8, 14 * 8, 46 * 8, 50 * 8], 270, 90, fill=white)
        d.pieslice([12 * 8, 14 * 8, 40 * 8, 50 * 8], 90, 270, fill=white)
        d.rectangle([24 * 8, 8 * 8, 27 * 8, 56 * 8], fill=(255, 255, 255, 0))
        d.rectangle([0, 8 * 8, 24 * 8, 56 * 8], fill=(255, 255, 255, 0))
        for i in range(4):
            line((4, 18 + i * 9), (21, 16 + i * 9))
    elif name == "engine":
        d.polygon(p((16, 24), (26, 24), (26, 18), (20, 18), (20, 13), (42, 13), (42, 18), (36, 18), (36, 24), (46, 24), (50, 30), (54, 30), (54, 26), (60, 26), (60, 46), (54, 46), (54, 42), (50, 42), (46, 50), (26, 50), (20, 43), (12, 43), (12, 48), (6, 48), (6, 28), (12, 28), (12, 34), (16, 34)), fill=white)
    elif name == "battery":
        d.rounded_rectangle([7 * 8, 20 * 8, 57 * 8, 52 * 8], 3 * 8, fill=white)
        d.rectangle([13 * 8, 13 * 8, 23 * 8, 20 * 8], fill=white)
        d.rectangle([41 * 8, 13 * 8, 51 * 8, 20 * 8], fill=white)
        d.rectangle([13 * 8, 34 * 8, 25 * 8, 38 * 8], fill=(255, 255, 255, 0))
        d.rectangle([39 * 8, 34 * 8, 51 * 8, 38 * 8], fill=(255, 255, 255, 0))
        d.rectangle([43 * 8, 30 * 8, 47 * 8, 42 * 8], fill=(255, 255, 255, 0))
    elif name == "fuel":
        d.rounded_rectangle([12 * 8, 8 * 8, 40 * 8, 56 * 8], 4 * 8, fill=white)
        d.rectangle([17 * 8, 14 * 8, 35 * 8, 27 * 8], fill=(255, 255, 255, 0))
        line((40, 32), (47, 32), (47, 48), (54, 48), (54, 24), (46, 14))
    elif name == "window":
        d.polygon(p((6, 50), (16, 14), (48, 14), (58, 50)), fill=white)
        d.polygon(p((13, 45), (20, 19), (44, 19), (51, 45)), fill=(255, 255, 255, 0))
        line((34, 19), (28, 30), (36, 34), (29, 45), width=3)
        line((28, 30), (18, 33), width=3)
        line((36, 34), (48, 31), width=3)
    elif name == "snow":
        for i in range(3):
            a = math.radians(60 * i)
            dx, dy = math.cos(a), math.sin(a)
            line((32 - 25 * dx, 32 - 25 * dy), (32 + 25 * dx, 32 + 25 * dy))
            for s in (-1, 1):
                for t in (-50, 50):
                    b = a + math.radians(t)
                    line((32 + s * 14 * dx, 32 + s * 14 * dy), (32 + s * (14 * dx + 10 * math.cos(b)), 32 + s * (14 * dy + 10 * math.sin(b))), width=3)
    return image.resize((64 * S, 64 * S), Image.LANCZOS)


ICONS = {name: icon(name) for name in ("light", "engine", "battery", "fuel", "window", "snow")}


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    for style in STYLES:
        draw_style(style)
    for lamp in ICONS:
        ICONS[lamp].resize((64, 64), Image.LANCZOS).save(os.path.join(OUT, f"Lamp{lamp.capitalize()}.png"), optimize=True)
