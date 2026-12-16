"""Make the first-launch intro comic's sprites and lay its strip out (2026-12-16: the slime blessed by the goddess).

    python tools/mimic/intro/make_intro.py [--src dir] [--out dir] [--json layout.json] [--board storyboard.png]

The pictures were drawn with the gpt-image skill (presets intro_comic and intro_sticker, the slime held to
.claude/gpt-image/refs/intro_comic/slime_sheet.png) and the ones picked are kept in tools/mimic/intro/src/
(p1..p9 as the proxy returned them, and the stickers huh, sparkle, star, crown). The light rays are drawn here.

Writes into Assets/_Mimic/Art/Intro/ (or --out):
  intro_p{N}.png       panel N, cropped, its corners rounded and a black ink outline drawn round it
  intro_p{N}_blur.png  a tiny blurred copy (32 px wide), stretched behind the comic: the beat's colour on the ground
  intro_{sticker}.png  a sticker that pops over a panel (IntroBit Pop): huh, sparkle, star, crown, rays
  intro_glow.png       the round soft light of every IntroLight
and the layout: every panel's slot on the strip, the camera's shots and pans, every sticker and light
(logical px of the 720x1280 view, x right, y DOWN from the strip's top-left; a sticker or light is placed
from its panel's centre). It prints the slots and how big each panel is shown against its picture's pixels;
--json writes it all, --board draws the strip as a storyboard to check by eye.
The prefab (UIRoot/Intro/.../Content) uses these numbers: if a picture or the layout changes, re-run and
re-place the rects.

Every u, v below is a share (0..1) of the SOURCE picture, before the crop, so a pick can be re-cropped without
moving its stickers.
"""
import argparse
import json
import math
from pathlib import Path

from PIL import Image, ImageChops, ImageDraw, ImageFilter, ImageFont

ROOT = Path(__file__).resolve().parents[3]
SRC = Path(__file__).with_name("src")
OUT = ROOT / "Assets/_Mimic/Art/Intro"
FX = ROOT / "Assets/_Mimic/Art/Fx"

VIEW_W, VIEW_H = 720, 1280
SCREEN = 1.5            # px of a 1080-wide screen per logical px
INK = (14, 16, 24)      # the comic's black ink
OUTLINE = 0.008         # of the panel's width
CORNER = 0.018          # of the panel's width
BLUR_WIDTH = 32     # a colour wash, not a picture: the blur shows round a page that has not filled yet
STICKER_MAX = 512       # px, the longest side of a sticker sprite

# Panel -> crop (x0, y0, x1, y1) of the source picture in shares; a panel not listed keeps its whole picture.
CROPS = {
    9: (0.0, 0.12, 1.0, 0.95),     # less empty sky over the crown's room, the shadow kept
}

# The strip: three pages one under the other. Per panel: (n, centre x, width, rotation in degrees, anticlockwise);
# its height comes from its picture. A page's rows are stacked top to bottom, the panels of a row side by side.
# A page shorter than the view is centred in it; a taller one is framed whole (the camera pulls back).
PAGES = [
    [[(1, 360, 680, 0.0)], [(2, 340, 640, 1.5)], [(3, 385, 650, -1.5)]],
    [[(4, 360, 680, 0.0)], [(5, 186, 332, 0.0), (6, 534, 332, 0.0)], [(7, 360, 680, 1.2)]],
    [[(8, 560, 1080, 0.0)], [(9, 360, 600, 0.0)]],
]
GAP = 16        # between rows
TOP = 90        # a tall page's top: the SKIP button's band
MARGIN = 40     # a tall page's bottom
PAGE_GAP = 80   # between pages

# What the camera frames on each beat (one per panel), where it drifts over the hold (PANS) and its last look:
# ("page", i), ("panel", n, margin px) or ("close", n, u, v, width px: the view's shape round that point).
SHOTS = {
    1: ("close", 1, 0.49, 0.70, 470),
    2: ("page", 0), 3: ("page", 0),
    4: ("page", 1), 5: ("page", 1), 6: ("page", 1), 7: ("page", 1),
    8: ("close", 8, 0.25, 0.5, 600),
    9: ("panel", 9, 20),
}
PANS = {
    1: ("panel", 1, 20),
    8: ("close", 8, 0.76, 0.5, 600),
}
END = ("close", 9, 0.5, 0.45, 600)

# Each beat (IntroPanel): how the panel comes in (Fade, Slide = from the right, SlideLeft, Drop, Pop, Slam), the extra
# degrees it comes in turned by, the seconds the camera holds on it, its landing sound and screen flash (RGBA, a 0 =
# none). Nothing shakes (the user's rule): a strong moment is a flash, a sound, a pop, light.
BEATS = {
    1: dict(entrance="Fade", tilt=0, hold=2.0, sfx="", flash=(0, 0, 0, 0)),
    2: dict(entrance="Slide", tilt=-4, hold=1.8, sfx="hurt", flash=(255, 170, 90, 50)),
    3: dict(entrance="SlideLeft", tilt=4, hold=1.8, sfx="", flash=(0, 0, 0, 0)),
    4: dict(entrance="Slam", tilt=0, hold=2.0, sfx="bell", flash=(255, 232, 150, 140)),
    5: dict(entrance="Drop", tilt=0, hold=2.0, sfx="heal", flash=(0, 0, 0, 0)),
    6: dict(entrance="Pop", tilt=0, hold=1.8, sfx="ui_upgrade", flash=(255, 250, 230, 115)),
    7: dict(entrance="Slam", tilt=-3, hold=2.0, sfx="card_revealed", flash=(120, 230, 255, 75)),
    8: dict(entrance="Slide", tilt=0, hold=2.6, sfx="wave", flash=(0, 0, 0, 0)),
    9: dict(entrance="Pop", tilt=0, hold=2.4, sfx="", flash=(255, 226, 140, 90)),
}

# The bits over a panel (IntroBit), drawn in this order over its lights: a dict each.
#   sprite  ours (huh, sparkle, star, crown, rays: Art/Intro/intro_<name>) or "fx/<name>" (Art/Fx/<name>)
#   u, v    its centre on the source picture; w its width in logical px (its height follows the sprite)
#   kind    "Pop" (a sticker: pops in, or falls from `drop` px and lands with a `bump`; then breathes / spins) or
#           "Burst" (a flash: grows from `from` to x1 as it fades out, once)
#   delay, sfx, t (its in time), breathe (share, once every 1.2 s), spin (deg/s), rgba (its tint, 0..255)
#   clip    kept inside the panel with its lights (a light effect), else it may stick out (a sticker, a burst)
WHITE = (255, 255, 255, 255)


def pop(sprite, u, v, w, delay, sfx="", t=0.3, drop=0, bump=0.0, breathe=0.0, spin=0, rgba=WHITE, clip=False):
    return dict(sprite=sprite, u=u, v=v, w=w, kind="Pop", delay=delay, sfx=sfx, t=t, drop=drop, bump=bump,
                frm=0.0, breathe=breathe, spin=spin, rgba=rgba, clip=clip)


def burst(sprite, u, v, w, delay, sfx="", t=0.5, frm=0.3, rgba=WHITE, clip=False):
    return dict(sprite=sprite, u=u, v=v, w=w, kind="Burst", delay=delay, sfx=sfx, t=t, drop=0, bump=0.0, frm=frm,
                breathe=0.0, spin=0, rgba=rgba, clip=clip)


GOLD = (255, 236, 170, 230)
BITS = {
    2: [burst("fx/ring_glow", 0.466, 0.635, 170, 0.0, t=0.4, rgba=(255, 240, 190, 230))],
    3: [pop("fx/twinkle", 0.20, 0.14, 16, 0.35, breathe=0.3, rgba=GOLD),
        pop("fx/twinkle", 0.42, 0.11, 12, 0.6, breathe=0.3, rgba=GOLD)],
    4: [pop("rays", 0.49, 0.07, 340, 0.0, t=0.5, spin=12, rgba=(255, 240, 190, 140), clip=True),
        pop("huh", 0.62, 0.60, 110, 0.35, sfx="ui_popup", breathe=0.06)],
    5: [pop("fx/twinkle", 0.80, 0.60, 16, 0.25, breathe=0.3, rgba=GOLD),
        pop("fx/twinkle", 0.60, 0.70, 12, 0.45, breathe=0.3, rgba=GOLD),
        pop("fx/twinkle", 0.90, 0.74, 14, 0.65, breathe=0.3, rgba=GOLD)],
    6: [burst("fx/ring_glow", 0.49, 0.565, 220, 0.05, t=0.6, frm=0.2, rgba=(255, 236, 170, 230)),
        pop("sparkle", 0.50, 0.555, 110, 0.1, breathe=0.08, spin=30)],
    7: [pop("star", 0.20, 0.10, 50, 0.25, breathe=0.1),
        pop("star", 0.70, 0.11, 58, 0.45, breathe=0.1),
        pop("star", 0.93, 0.60, 42, 0.65, breathe=0.1)],
    8: [pop("fx/twinkle", 0.868, 0.16, 16, 0.5, breathe=0.3, rgba=GOLD)],
    9: [pop("rays", 0.5, 0.36, 520, 0.8, t=0.4, spin=18, rgba=(255, 255, 255, 210)),
        pop("crown", 0.5, 0.36, 260, 0.45, sfx="evolve", t=0.35, drop=300, bump=0.15, breathe=0.04),
        burst("fx/ring_glow", 0.5, 0.36, 380, 0.8, t=0.6, frm=0.3, rgba=(255, 244, 200, 230)),
        burst("glow", 0.5, 0.40, 760, 0.8, t=0.7, frm=0.5, rgba=(255, 250, 235, 200)),
        pop("fx/twinkle", 0.30, 0.30, 18, 1.1, breathe=0.3, rgba=GOLD),
        pop("fx/twinkle", 0.71, 0.26, 14, 1.3, breathe=0.3, rgba=GOLD)],
}

# Lights (IntroLight, the white glow tinted): (u, v, size px, RGBA 0..255, low, period s, delay s, flicker). The art is
# flat: the glows are the panels' light, as in the reference. They are kept inside their panel (a RectMask2D) and
# drawn with intro_glow (not Fx/glow_torch, whose square edge shows under a strong tint).
LIGHTS = {
    1: [(0.49, 0.76, 300, (190, 220, 255, 110), 0.6, 2.2, 0.3, False),
        (0.66, 0.07, 160, (200, 230, 255, 150), 0.6, 1.8, 0.1, False)],
    2: [(0.464, 0.135, 150, (255, 170, 80, 150), 0.6, 0.12, 0.0, True)],
    3: [(0.30, 0.30, 420, (255, 214, 110, 70), 0.5, 1.6, 0.2, False),
        (0.10, 0.12, 120, (255, 240, 170, 120), 0.6, 2.0, 0.1, False)],
    4: [(0.49, 0.45, 300, (255, 232, 150, 110), 0.55, 1.2, 0.1, False),
        (0.49, 0.07, 260, (255, 236, 160, 150), 0.6, 1.0, 0.0, False)],
    5: [(0.55, 0.40, 420, (255, 226, 150, 90), 0.6, 2.0, 0.1, False),
        (0.61, 0.15, 200, (255, 236, 160, 180), 0.5, 1.4, 0.2, False)],
    6: [(0.49, 0.76, 340, (255, 220, 130, 140), 0.5, 1.0, 0.25, False)],
    7: [(0.47, 0.62, 480, (110, 230, 255, 120), 0.5, 1.3, 0.2, False)],
    8: [(0.68, 0.19, 220, (255, 236, 160, 120), 0.6, 2.0, 0.2, False),
        (0.868, 0.21, 150, (255, 220, 110, 200), 0.45, 1.0, 0.3, False)],
    9: [(0.5, 0.34, 420, (255, 226, 140, 150), 0.55, 1.2, 0.8, False)],
}


def box(n, size):
    """Panel n's crop in source px."""
    w, h = size
    x0, y0, x1, y1 = CROPS.get(n, (0, 0, 1, 1))
    return round(x0 * w), round(y0 * h), round(x1 * w), round(y1 * h)


def in_panel(n, size, u, v):
    """A source share (u, v) as a share of the cropped panel."""
    x0, y0, x1, y1 = box(n, size)
    return (u * size[0] - x0) / (x1 - x0), (v * size[1] - y0) / (y1 - y0)


def framed(im):
    """Rounded corners (transparent outside) and the ink outline drawn inside the edge."""
    w, h = im.size
    r, t = round(w * CORNER), max(2, round(w * OUTLINE))
    k = 4  # supersampled masks for smooth corners
    mask = Image.new("L", (w * k, h * k), 0)
    ImageDraw.Draw(mask).rounded_rectangle((0, 0, w * k - 1, h * k - 1), r * k, fill=255)
    ring = mask.copy()
    ImageDraw.Draw(ring).rounded_rectangle((t * k, t * k, (w - t) * k - 1, (h - t) * k - 1), max(0, r - t) * k, fill=0)
    mask, ring = mask.resize((w, h), Image.LANCZOS), ring.resize((w, h), Image.LANCZOS)
    out = im.convert("RGBA")
    out.paste(Image.new("RGBA", (w, h), INK + (255,)), (0, 0), ring)
    out.putalpha(mask)
    return out


def blurred(im):
    w = BLUR_WIDTH
    h = max(1, round(im.height * w / im.width))
    return im.convert("RGB").resize((w, h), Image.LANCZOS).filter(ImageFilter.GaussianBlur(3))


def sticker(src, name):
    im = Image.open(src / f"{name}.png").convert("RGBA")
    im = im.crop(im.getbbox())
    im.thumbnail((STICKER_MAX, STICKER_MAX), Image.LANCZOS)
    return im


def soft_glow(size=256):
    """A round soft light, white, fading to nothing well inside its square (the lights' sprite; tinted per light)."""
    out = Image.new("RGBA", (size, size), (255, 255, 255, 0))
    px = out.load()
    for y in range(size):
        for x in range(size):
            r = math.hypot(x + 0.5 - size / 2, y + 0.5 - size / 2) / (size / 2 * 0.96)
            a = max(0.0, 1.0 - r)
            px[x, y] = (255, 255, 255, round(255 * a * a * (3 - 2 * a)))
    return out


def rays(size=512, count=14):
    """Soft white light rays round a centre, fading outward: spun slowly behind a holy light or the crown."""
    k = 3
    big = Image.new("L", (size * k, size * k), 0)
    d = ImageDraw.Draw(big)
    c = size * k / 2
    for i in range(count):
        a = 2 * math.pi * i / count
        half = math.pi / count * 0.45 * (1.0 if i % 2 == 0 else 0.6)
        d.polygon([(c, c), (c + c * math.cos(a - half), c + c * math.sin(a - half)),
                   (c + c * math.cos(a + half), c + c * math.sin(a + half))], fill=255)
    mask = big.resize((size, size), Image.LANCZOS).filter(ImageFilter.GaussianBlur(size / 160))
    fall = Image.new("L", (size, size), 0)
    px = fall.load()
    for y in range(size):
        for x in range(size):
            r = math.hypot(x - size / 2, y - size / 2) / (size / 2)
            px[x, y] = round(255 * max(0.0, 1.0 - r) ** 1.4 * min(1.0, r / 0.08))
    alpha = ImageChops.multiply(mask, fall)
    out = Image.new("RGBA", (size, size), (255, 255, 255, 0))
    out.putalpha(alpha)
    return out


def layout(ratio):
    """Slots: n -> (cx, cy, w, h, rot); pages: (cx, cy, w, h) each, the rect the camera frames."""
    slots, pages = {}, []
    top = 0.0
    for rows in PAGES:
        heights = [max(w / ratio[n] for n, _, w, _ in row) for row in rows]
        used = sum(heights) + GAP * (len(rows) - 1)
        page_h = max(VIEW_H, used + TOP + MARGIN)
        y = top + TOP + (page_h - TOP - MARGIN - used) / 2
        for row, h in zip(rows, heights):
            for n, cx, w, rot in row:
                slots[n] = (cx, y + h / 2, w, w / ratio[n], rot)
            y += h + GAP
        pages.append((VIEW_W / 2, top + page_h / 2, VIEW_W, page_h))
        top += page_h + PAGE_GAP
    return slots, pages


def rect(spec, slots, pages, sizes):
    kind = spec[0]
    if kind == "page":
        return pages[spec[1]]
    cx, cy, w, h, _ = slots[spec[1]]
    if kind == "panel":
        m = spec[2]
        return (cx, cy, w + 2 * m, h + 2 * m)
    _, n, u, v, sw = spec
    pu, pv = in_panel(n, sizes[n], u, v)
    return (cx + (pu - 0.5) * w, cy + (pv - 0.5) * h, sw, sw * VIEW_H / VIEW_W)


def zoom(r):
    return min(VIEW_W / r[2], VIEW_H / r[3])


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--src", type=Path, default=SRC)
    ap.add_argument("--out", type=Path, default=OUT)
    ap.add_argument("--json", type=Path)
    ap.add_argument("--board", type=Path)
    a = ap.parse_args()
    a.out.mkdir(parents=True, exist_ok=True)

    sources = {n: Image.open(a.src / f"p{n}.png").convert("RGB") for n in range(1, 10)}
    sizes = {n: im.size for n, im in sources.items()}
    panels = {n: im.crop(box(n, im.size)) for n, im in sources.items()}
    for n, im in panels.items():
        framed(im).save(a.out / f"intro_p{n}.png", optimize=True)
        blurred(im).save(a.out / f"intro_p{n}_blur.png")
    # every sprite a bit can use, by its name in BITS
    sprites = {s: sticker(a.src, s) for s in ("huh", "sparkle", "star", "crown")}
    sprites["rays"] = rays()
    sprites["glow"] = soft_glow()
    for s, im in sprites.items():
        im.save(a.out / f"intro_{s}.png", optimize=True)
    for bits in BITS.values():
        for b in bits:
            if b["sprite"].startswith("fx/"):
                sprites[b["sprite"]] = Image.open(FX / f"{b['sprite'][3:]}.png").convert("RGBA")

    ratio = {n: im.width / im.height for n, im in panels.items()}
    slots, pages = layout(ratio)
    end = rect(END, slots, pages, sizes)
    data = {"pages": pages, "panels": [], "end": end}
    for n in range(1, 10):
        cx, cy, w, h, rot = slots[n]
        shot = rect(SHOTS[n], slots, pages, sizes)
        pan = rect(PANS[n], slots, pages, sizes) if n in PANS else None
        # the biggest this panel is shown, in px of a 1080-wide screen, against its picture's width
        shown = max(zoom(shot), zoom(pan) if pan else 0, zoom(end) if n == 9 else 0) * w * SCREEN

        def at(u, v):
            pu, pv = in_panel(n, sizes[n], u, v)
            return (pu - 0.5) * w, (pv - 0.5) * h

        bits = []
        for b in BITS.get(n, []):
            im = sprites[b["sprite"]]
            path = f"Fx/{b['sprite'][3:]}" if b["sprite"].startswith("fx/") else f"Intro/intro_{b['sprite']}"
            x, y = at(b["u"], b["v"])
            bits.append({**b, "path": path, "x": x, "y": y, "h": b["w"] * im.height / im.width})
        data["panels"].append({
            "n": n, "slot": [cx, cy, w, h, rot], "shot": shot, "pan": pan, **BEATS[n],
            "sprite": f"intro_p{n}", "px": list(panels[n].size), "shownPx": round(shown), "bits": bits,
            "lights": [dict(x=at(u, v)[0], y=at(u, v)[1], size=size, rgba=list(c), low=low, period=period, delay=delay,
                            flicker=flicker)
                       for u, v, size, c, low, period, delay, flicker in LIGHTS.get(n, [])],
        })
    for i, p in enumerate(pages):
        print(f"page {i + 1}: {p[3]:.0f} tall, framed at x{zoom(p):.2f}")
    for p in data["panels"]:
        cx, cy, w, h, rot = p["slot"]
        print(f"p{p['n']}: slot c({cx:.0f},{cy:.0f}) {w:.0f}x{h:.0f} rot {rot}  "
              f"shown {p['shownPx']} px from {p['px'][0]} (x{p['shownPx'] / p['px'][0]:.2f})")
    if a.json:
        a.json.write_text(json.dumps(data, indent=1))
    if a.board:
        board(a.board, a.out, data, sprites)


def board(path, art, data, sprites):
    """The pages side by side as the camera frames them, every panel, light and Pop bit in place (as they rest)."""
    s = 0.6
    pw, ph = round(VIEW_W * s), round(VIEW_H * s)
    pages = data["pages"]
    glow = sprites["glow"]
    sheet = Image.new("RGBA", (len(pages) * (pw + 40) + 40, ph + 80), (11, 41, 44, 255))
    d = ImageDraw.Draw(sheet)
    font = ImageFont.load_default(size=22)

    def tinted(im, rgba, w, h):
        im = im.resize((max(1, round(w)), max(1, round(h))), Image.LANCZOS)
        return ImageChops.multiply(im, Image.new("RGBA", im.size, tuple(rgba)))

    for i, (pcx, pcy, pgw, pgh) in enumerate(pages):
        z = zoom((pcx, pcy, pgw, pgh)) * s
        ox = 40 + i * (pw + 40)
        d.rectangle((ox, 60, ox + pw, 60 + ph), outline=(255, 255, 255, 90), width=2)
        d.text((ox, 20), f"page {i + 1}", fill="white", font=font)
        # drawn on a wider canvas (a panel may break out of the page), then cut to the view
        pad = pw
        page = Image.new("RGBA", (pw + 2 * pad, ph + 2 * pad), (0, 0, 0, 0))
        labels = []
        for p in data["panels"]:
            cx, cy, w, h, rot = p["slot"]
            if abs(cy - pcy) > pgh / 2:
                continue
            panel = Image.open(art / f"{p['sprite']}.png").convert("RGBA").resize((round(w * z), round(h * z)), Image.LANCZOS)
            # room round the panel for what sticks out; the panel stays in the middle, so it turns about its centre
            room = round(max([b["w"] for b in p["bits"]] + [l["size"] for l in p["lights"]] + [0]) * z / 2)
            im = Image.new("RGBA", (panel.width + 2 * room, panel.height + 2 * room), (0, 0, 0, 0))
            im.alpha_composite(panel, (room, room))
            layers = [(glow, l["rgba"], l["size"], l["size"], l["x"], l["y"]) for l in p["lights"]]
            layers += [(sprites[b["sprite"]], b["rgba"], b["w"], b["h"], b["x"], b["y"]) for b in p["bits"]
                       if b["kind"] == "Pop"]
            for sp, rgba, lw, lh, lx, ly in layers:
                t = tinted(sp, rgba, lw * z, lh * z)
                im.alpha_composite(t, (round(room + (w / 2 + lx) * z - t.width / 2),
                                       round(room + (h / 2 + ly) * z - t.height / 2)))
            im = im.rotate(rot, Image.BICUBIC, expand=True)
            px = pw / 2 + (cx - pcx) * z
            py = ph / 2 + (cy - pcy) * z
            page.alpha_composite(im, (pad + round(px - im.width / 2), pad + round(py - im.height / 2)))
            labels.append((p["n"], px - w * z / 2, py - h * z / 2))
        sheet.alpha_composite(page.crop((pad, pad, pad + pw, pad + ph)), (ox, 60))
        for n, lx, ly in labels:
            d.text((ox + max(4, lx + 8), 60 + ly + 4), str(n), fill=(255, 230, 80), font=font, stroke_width=3,
                   stroke_fill="black")
    sheet.convert("RGB").save(path)


if __name__ == "__main__":
    main()
