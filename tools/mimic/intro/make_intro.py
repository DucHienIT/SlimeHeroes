"""Make the first-launch intro manga's sprites and lay its pages out (2026-12-16: the slime blessed by the goddess).

    python tools/mimic/intro/make_intro.py [--src dir] [--out dir] [--json layout.json] [--board storyboard.png]

The pictures were drawn with the gpt-image skill (presets intro_comic and intro_sticker, the slime held to
.claude/gpt-image/refs/intro_comic/slime_sheet.png) and the ones picked are kept in tools/mimic/intro/src/
(p1..p9 as the proxy returned them, and the stickers huh, sparkle, star, crown). The light rays and the glow are drawn
here.

The pages are built like the user's reference (a manga cutscene): panels butt against each other with thin dark
gutters and a thin black ink line, sharp corners; wide panels run past the screen's sides (bleed) with slanted cuts,
inset panels sit a little tilted like cards, two panels stand side by side, a tall panel runs off the bottom of the
first page (the camera scrolls down to it), and the story ends on a splash. Every page starts at the top of the same
720x1280 view: the first panel of a page clears the last. The effects are big and bold, as the reference's: bursts
many times a panel's size, POW!, impact frames, speed lines, a swirl, an electric ring, a white-out.

Writes into Assets/_Mimic/Art/Intro/ (or --out):
  intro_p{N}.png       panel N's picture, cropped round its focus to the panel's box (wider for a panel whose picture
                       slides along: its whole width)
  intro_p{N}_shape.png the panel's shape (a slanted quad or a rectangle), white: the Mask the picture is seen through
  intro_p{N}_line.png  the panel's ink line, inside its edge, transparent elsewhere: laid over the picture
  intro_p{N}_blur.png  a tiny blurred copy (32 px wide), stretched behind the comic: the beat's colour on the ground
  intro_{sticker}.png  a sticker that pops over a panel (IntroBit Pop): huh, sparkle, star, crown, rays
  intro_glow.png       the round soft light of every IntroLight
and the layout: every panel's slot (its box, and the tilt of a rectangle), the camera's shots and pans, every light
and bit (logical px of the 720x1280 view, x right, y DOWN; a light or bit is placed from its panel's centre). It prints
the slots and how big each panel is shown against its picture's pixels; --json writes it all, --board draws the pages
as a storyboard. The prefab (UIRoot/Intro/.../Content) uses these numbers: if a picture or the layout changes,
re-run and re-place the rects.

Every u, v is a share (0..1) of the SOURCE picture, before the crop, so a panel can be re-cut without moving its
lights and bits.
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
INK = (12, 8, 10)       # the panels' ink line
LINE = 4.0              # logical px
MAX_PX = 2048           # the widest a panel's picture is written (the importer's max size)
SUPER = 3               # supersampling of the shape masks
SHAPE_PX = 0.5          # px per logical px of a shape (a Mask: its edge hides under the line)
LINE_PX = 1.5           # px per logical px of a line (a 1080-wide screen's)
BLUR_WIDTH = 32         # a colour wash, not a picture: the blur shows round a page that has not filled yet
STICKER_MAX = 512       # px, the longest side of a sticker sprite
# the effects drawn with the intro_sticker preset, kept in src/ as fx_<name>.png
FX_STICKERS = ("impact", "pow", "smoke", "lightburst", "speedlines", "swirl", "crackle", "tear")

# The panels: their page, their shape, the point of the source picture the crop keeps centred (clamped), and how its
# picture moves inside the shape once it has landed: push (grows by this share over twice the hold) and slide "x" (the
# picture is the source's whole width at the box's height and slides from its left end to its right over the hold).
#   quad  four corners, top-left, top-right, bottom-right, bottom-left (page px, y down); a bleed edge runs 8 px past
#         the screen, so its ink line is off screen
#   rect  (centre x, centre y, w, h, tilt in degrees anticlockwise): an inset panel, a little turned like a card
# A rect's tilt runs the way of the slanted cut next to it, so the gutter keeps an even width.
PANELS = {
    # page 1, like the reference's first page: two panels side by side on top (alone in the dungeon; the kick, cut
    # close on the boot and the slime flying), the dream wide across the middle (inset), and the holy light, a tall
    # panel running off the bottom that the camera scrolls down to
    1: dict(page=0, quad=[(-8, 100), (326, 100), (314, 470), (-8, 470)], focus=(0.49, 0.6), push=0.05),
    2: dict(page=0, quad=[(338, 100), (728, 100), (728, 470), (326, 470)], focus=(0.62, 0.5), push=0.04),
    3: dict(page=0, rect=(360, 682, 690, 388, -1.5), focus=(0.5, 0.5), push=0.05),
    4: dict(page=0, quad=[(-8, 902), (728, 886), (728, 2110), (-8, 2110)], focus=(0.5, 0.5)),
    # page 2: the goddess and her touch (two portrait cards tilted opposite ways), the belly grid (inset), the road
    # (bleeds off the bottom; its picture slides from the slime to the castle)
    5: dict(page=1, rect=(184, 340, 320, 480, 2.0), focus=(0.5, 0.5), push=0.04),
    6: dict(page=1, rect=(536, 335, 320, 480, -2.0), focus=(0.5, 0.5), push=0.06),
    7: dict(page=1, rect=(360, 790, 690, 388, -1.5), focus=(0.5, 0.5), push=0.04),
    8: dict(page=1, quad=[(-8, 1004), (728, 992), (728, 1290), (-8, 1290)], focus=(0.5, 0.5), slide="x"),
    # page 3: the splash, the crown falls into it from the dark above
    9: dict(page=2, quad=[(-8, 300), (728, 260), (728, 1288), (-8, 1288)], focus=(0.5, 0.55)),
}
PAGE = (VIEW_W / 2, VIEW_H / 2, VIEW_W, VIEW_H)   # every page starts at the top of the view

# What the camera frames on each beat (one per panel), where it drifts over the hold (PANS) and its last look:
# ("page",), ("view", top: the view with its top edge there, scrolled down the page), ("panel", n, margin px) or
# ("close", n, u, v, width px: the view's shape round that point).
SHOTS = {
    1: ("close", 1, 0.49, 0.68, 460),
    2: ("page",), 3: ("page",),
    4: ("view", 878),
    5: ("page",), 6: ("page",), 7: ("page",), 8: ("page",),
    9: ("page",),
}
PANS = {
    1: ("page",),
}
END = ("close", 9, 0.5, 0.45, 655)

# Each beat (IntroPanel): how the panel comes in (Fade, Slide = from the right, SlideLeft, Drop, Rise, Pop, Slam), the
# extra degrees it comes in turned by, the seconds the camera holds on it, whether it starts a new page, its landing
# sound and screen flash (RGBA, a 0 = none). Nothing shakes (the user's rule): a strong moment is a flash, a sound,
# a burst, light.
BEATS = {
    1: dict(entrance="Fade", tilt=0, hold=2.0, newPage=False, sfx="", flash=(0, 0, 0, 0)),
    2: dict(entrance="Slam", tilt=6, hold=2.0, newPage=False, sfx="hurt", flash=(255, 190, 110, 70)),
    3: dict(entrance="SlideLeft", tilt=5, hold=2.0, newPage=False, sfx="", flash=(0, 0, 0, 0)),
    4: dict(entrance="Slam", tilt=0, hold=2.6, newPage=False, sfx="bell", flash=(255, 238, 170, 200)),
    5: dict(entrance="SlideLeft", tilt=8, hold=1.8, newPage=True, sfx="heal", flash=(0, 0, 0, 0)),
    6: dict(entrance="Slide", tilt=-8, hold=2.0, newPage=False, sfx="ui_upgrade", flash=(255, 250, 230, 150)),
    7: dict(entrance="Slam", tilt=-4, hold=2.2, newPage=False, sfx="card_revealed", flash=(140, 235, 255, 110)),
    8: dict(entrance="Rise", tilt=0, hold=2.4, newPage=False, sfx="wave", flash=(0, 0, 0, 0)),
    9: dict(entrance="Rise", tilt=0, hold=2.6, newPage=True, sfx="", flash=(255, 230, 150, 120)),
}

# The bits over a panel (IntroBit), drawn in this order: a dict each.
#   sprite  ours (Art/Intro/intro_<name>: the stickers huh, sparkle, star, crown; the effects impact, pow, smoke,
#           lightburst, speedlines, swirl, crackle, tear; rays and glow drawn here) or "fx/<name>" (Art/Fx/<name>)
#   u, v    its centre on the source picture (or the panel's centre); w its width in logical px (its height follows
#           the sprite, or the panel's for an impact)
#   kind    "Pop" (pops in, or falls from `drop` px and lands with a `bump`; then drifts by `move` over `move_t`,
#           breathes, turns, and fades out after `life`) or "Burst" (grows from `frm` to x1 as it fades out, once,
#           drifting by `move`)
#   delay, sfx, t (its in time), breathe (share, once every 1.2 s), spin (deg/s), rgba (its tint, 0..255)
#   clip    inside the panel's shape, on its picture (it moves with the picture), else it may stick out of the panel
#           (stickers, the big bursts); an impact (the panel going white) sits on the shape, not the picture
WHITE = (255, 255, 255, 255)
GOLD = (255, 236, 170, 230)


def pop(sprite, u, v, w, delay, sfx="", t=0.3, drop=0, bump=0.0, breathe=0.0, spin=0, rgba=WHITE, clip=False,
        move=(0, 0), move_t=0.0, life=0.0):
    return dict(sprite=sprite, u=u, v=v, w=w, kind="Pop", delay=delay, sfx=sfx, t=t, drop=drop, bump=bump,
                frm=0.0, breathe=breathe, spin=spin, rgba=rgba, clip=clip, move=move, move_t=move_t, life=life)


def burst(sprite, u, v, w, delay, sfx="", t=0.5, frm=0.3, rgba=WHITE, clip=False, move=(0, 0)):
    return dict(sprite=sprite, u=u, v=v, w=w, kind="Burst", delay=delay, sfx=sfx, t=t, drop=0, bump=0.0, frm=frm,
                breathe=0.0, spin=0, rgba=rgba, clip=clip, move=move, move_t=0.0, life=0.0)


def impact(rgba=(255, 255, 255, 220)):
    """The panel goes white as it lands and clears at once (a manga impact frame)."""
    return dict(burst("fx/square", None, None, None, 0.0, t=0.3, frm=1.0, rgba=rgba, clip=True), panel=True)


def falling(u, v, delay, w=16):
    """A twinkle that drifts down through a light and fades."""
    return pop("fx/twinkle", u, v, w, delay, t=0.2, rgba=GOLD, clip=True, move=(0, 260), move_t=1.6, life=1.4)


BITS = {
    1: [pop("tear", 0.515, 0.715, 18, 0.7, t=0.2, clip=True, move=(0, 26), move_t=0.9, life=0.9)],
    2: [impact(),
        pop("impact", 0.45, 0.63, 170, 0.0, t=0.12, clip=True, life=0.35),
        pop("smoke", 0.47, 0.74, 170, 0.05, t=0.2, move=(-30, -16), move_t=0.9, life=0.7, clip=True),
        pop("pow", 0.47, 0.25, 210, 0.08, t=0.25, breathe=0.05, life=1.5)],
    3: [pop("fx/twinkle", 0.20, 0.14, 16, 0.35, breathe=0.3, rgba=GOLD, clip=True),
        pop("fx/twinkle", 0.42, 0.11, 12, 0.6, breathe=0.3, rgba=GOLD, clip=True)],
    4: [impact((255, 246, 210, 230)),
        burst("lightburst", 0.48, 0.45, 1500, 0.0, t=1.0, frm=0.15),
        pop("speedlines", 0.49, 0.80, 1000, 0.15, t=0.2, spin=6, breathe=0.04, clip=True, life=1.6),
        pop("rays", 0.47, 0.03, 420, 0.0, t=0.5, spin=12, rgba=(255, 244, 200, 170), clip=True),
        falling(0.40, 0.10, 0.3), falling(0.55, 0.05, 0.6), falling(0.47, 0.20, 0.9), falling(0.52, 0.12, 1.3),
        pop("huh", 0.72, 0.71, 150, 0.45, sfx="ui_popup", breathe=0.06)],
    5: [pop("fx/twinkle", 0.80, 0.60, 16, 0.25, breathe=0.3, rgba=GOLD, clip=True),
        pop("fx/twinkle", 0.60, 0.70, 12, 0.45, breathe=0.3, rgba=GOLD, clip=True),
        pop("fx/twinkle", 0.90, 0.74, 14, 0.65, breathe=0.3, rgba=GOLD, clip=True)],
    6: [impact((255, 248, 220, 220)),
        burst("lightburst", 0.49, 0.565, 560, 0.0, t=0.7, frm=0.2),
        pop("swirl", 0.49, 0.74, 380, 0.15, t=0.35, spin=-120, breathe=0.05, clip=True, rgba=(255, 255, 255, 190)),
        burst("fx/ring_glow", 0.49, 0.565, 240, 0.05, t=0.6, frm=0.2, rgba=(255, 236, 170, 230)),
        pop("sparkle", 0.50, 0.555, 110, 0.1, breathe=0.08, spin=30)],
    7: [impact((210, 248, 255, 220)),
        burst("crackle", 0.51, 0.62, 900, 0.0, t=0.8, frm=0.3),
        pop("star", 0.33, 0.48, 56, 0.35, sfx="place", t=0.25, breathe=0.1),
        pop("star", 0.66, 0.47, 56, 0.6, sfx="place", t=0.25, breathe=0.1),
        pop("star", 0.60, 0.80, 56, 0.85, sfx="place", t=0.25, breathe=0.1),
        pop("crackle", 0.51, 0.62, 520, 0.9, t=0.3, spin=40, breathe=0.04, clip=True, rgba=(255, 255, 255, 170))],
    8: [pop("fx/twinkle", 0.868, 0.16, 18, 0.5, breathe=0.3, rgba=GOLD, clip=True)],
    9: [impact((255, 246, 210, 220)),
        pop("speedlines", 0.5, 0.52, 1600, 0.0, t=0.2, spin=6, breathe=0.04, clip=True, life=1.2),
        pop("rays", 0.5, 0.36, 560, 0.85, t=0.4, spin=18, rgba=(255, 255, 255, 220)),
        pop("crown", 0.5, 0.36, 260, 0.45, sfx="evolve", t=0.4, drop=420, bump=0.15, breathe=0.04),
        pop("impact", 0.5, 0.36, 260, 0.85, t=0.12, life=0.3),
        burst("lightburst", 0.5, 0.38, 1400, 0.85, t=0.9, frm=0.2),
        burst("fx/ring_glow", 0.5, 0.36, 420, 0.85, t=0.6, frm=0.3, rgba=(255, 244, 200, 230)),
        pop("fx/twinkle", 0.30, 0.30, 18, 1.2, breathe=0.3, rgba=GOLD),
        pop("fx/twinkle", 0.71, 0.26, 14, 1.4, breathe=0.3, rgba=GOLD)],
}

# Lights (IntroLight, the glow tinted): (u, v, size px, RGBA 0..255, low, period s, delay s, flicker). The art is flat:
# the glows are the panels' light, as in the reference. They sit on the picture (moving with it), inside the panel's
# shape, and are drawn with intro_glow (not Fx/glow_torch, whose square edge shows under a strong tint).
LIGHTS = {
    1: [(0.49, 0.76, 260, (190, 220, 255, 120), 0.6, 2.2, 0.3, False),
        (0.66, 0.07, 160, (200, 230, 255, 150), 0.6, 1.8, 0.1, False)],
    2: [(0.46, 0.15, 160, (255, 170, 80, 160), 0.6, 0.12, 0.0, True)],
    3: [(0.30, 0.30, 420, (255, 214, 110, 80), 0.5, 1.6, 0.2, False),
        (0.10, 0.12, 120, (255, 240, 170, 120), 0.6, 2.0, 0.1, False)],
    4: [(0.48, 0.45, 520, (255, 236, 160, 120), 0.55, 1.0, 0.1, False),
        (0.47, 0.03, 340, (255, 240, 180, 170), 0.6, 0.9, 0.0, False),
        (0.49, 0.86, 420, (255, 230, 150, 110), 0.6, 1.2, 0.2, False)],
    5: [(0.55, 0.40, 420, (255, 226, 150, 90), 0.6, 2.0, 0.1, False),
        (0.61, 0.15, 200, (255, 236, 160, 180), 0.5, 1.4, 0.2, False)],
    6: [(0.49, 0.76, 340, (255, 220, 130, 150), 0.5, 1.0, 0.25, False)],
    7: [(0.51, 0.64, 520, (110, 230, 255, 130), 0.5, 1.0, 0.2, False)],
    8: [(0.68, 0.19, 220, (255, 236, 160, 120), 0.6, 2.0, 0.2, False),
        (0.868, 0.21, 150, (255, 220, 110, 200), 0.45, 1.0, 0.3, False)],
    9: [(0.5, 0.34, 460, (255, 226, 140, 160), 0.55, 1.2, 0.85, False)],
}

# The last look ends in a glow to white (IntroComic._whiteOutColor, _whiteOut), as the reference's.
WHITE_OUT = ((255, 252, 240, 255), 0.8)


def shape(n):
    """Panel n: its slot (cx, cy, w, h, tilt) and its outline inside its box (logical px, y down)."""
    p = PANELS[n]
    if "quad" in p:
        xs, ys = [x for x, _ in p["quad"]], [y for _, y in p["quad"]]
        x0, y0, x1, y1 = min(xs), min(ys), max(xs), max(ys)
        return ((x0 + x1) / 2, (y0 + y1) / 2, x1 - x0, y1 - y0, 0.0), [(x - x0, y - y0) for x, y in p["quad"]]
    cx, cy, w, h, rot = p["rect"]
    return (cx, cy, w, h, rot), [(0, 0), (w, 0), (w, h), (0, h)]


def picture(n, size):
    """Panel n's picture: its size and where its centre starts from the panel's centre (logical px, y down), and how
    far it slides over the hold."""
    (_, _, w, h, _), _ = shape(n)
    if PANELS[n].get("slide") == "x" and size[0] / size[1] > w / h:
        pw = h * size[0] / size[1]
        extra = pw - w
        return (pw, h), (extra / 2, 0.0), (-extra, 0.0)
    return (w, h), (0.0, 0.0), (0.0, 0.0)


def crop_box(n, size):
    """Panel n's crop of its source (px): its picture's shape, centred on its focus as far as the picture allows."""
    (w, h), _, _ = picture(n, size)
    sw, sh = size
    fu, fv = PANELS[n]["focus"]
    if sw / sh > w / h:
        cw, ch = sh * w / h, sh
    else:
        cw, ch = sw, sw * h / w
    x0 = min(max(fu * sw - cw / 2, 0), sw - cw)
    y0 = min(max(fv * sh - ch / 2, 0), sh - ch)
    return x0, y0, x0 + cw, y0 + ch


def on_picture(n, size, u, v):
    """A source share (u, v) on panel n's picture: logical px from the picture's centre (y down)."""
    x0, y0, x1, y1 = crop_box(n, size)
    (w, h), _, _ = picture(n, size)
    return ((u * size[0] - x0) / (x1 - x0) - 0.5) * w, ((v * size[1] - y0) / (y1 - y0) - 0.5) * h


def picture_image(n, src):
    (w, h), _, _ = picture(n, src.size)
    x0, y0, x1, y1 = crop_box(n, src.size)
    k = min((x1 - x0) / w, MAX_PX / w)   # px per logical px
    return src.crop((round(x0), round(y0), round(x1), round(y1))).resize((round(w * k), round(h * k)), Image.LANCZOS)


def outline_images(n):
    """The panel's shape (white, inside) and its ink line (inside its edge)."""
    (_, _, w, h, _), outline = shape(n)

    def poly(scale):
        return [(x * scale * SUPER, y * scale * SUPER) for x, y in outline]

    sw, sh = round(w * SHAPE_PX), round(h * SHAPE_PX)
    mask = Image.new("L", (sw * SUPER, sh * SUPER), 0)
    ImageDraw.Draw(mask).polygon(poly(SHAPE_PX), fill=255)
    shape_im = Image.new("RGBA", (sw, sh), (255, 255, 255, 0))
    shape_im.putalpha(mask.resize((sw, sh), Image.LANCZOS))

    lw, lh = round(w * LINE_PX), round(h * LINE_PX)
    mask = Image.new("L", (lw * SUPER, lh * SUPER), 0)
    pts = poly(LINE_PX)
    ImageDraw.Draw(mask).polygon(pts, fill=255)
    edges = Image.new("L", mask.size, 0)
    d = ImageDraw.Draw(edges)
    for i in range(4):
        d.line([pts[i], pts[(i + 1) % 4]], fill=255, width=round(2 * LINE * LINE_PX * SUPER))
    ring = ImageChops.multiply(edges, mask).resize((lw, lh), Image.LANCZOS)
    line_im = Image.new("RGBA", (lw, lh), INK + (0,))
    line_im.putalpha(ring)
    return shape_im, line_im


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
    out = Image.new("RGBA", (size, size), (255, 255, 255, 0))
    out.putalpha(ImageChops.multiply(mask, fall))
    return out


def rect(spec, sizes):
    if spec[0] == "page":
        return PAGE
    if spec[0] == "view":
        return (VIEW_W / 2, spec[1] + VIEW_H / 2, VIEW_W, VIEW_H)
    (cx, cy, w, h, _), _ = shape(spec[1])
    if spec[0] == "panel":
        m = spec[2]
        return (cx, cy, w + 2 * m, h + 2 * m)
    _, n, u, v, sw = spec
    x, y = on_picture(n, sizes[n], u, v)
    _, start, _ = picture(n, sizes[n])
    return (cx + start[0] + x, cy + start[1] + y, sw, sw * VIEW_H / VIEW_W)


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

    sources = {n: Image.open(a.src / f"p{n}.png").convert("RGB") for n in PANELS}
    sizes = {n: im.size for n, im in sources.items()}
    pictures = {}
    for n, src in sources.items():
        pictures[n] = picture_image(n, src)
        pictures[n].save(a.out / f"intro_p{n}.png", optimize=True)
        shape_im, line_im = outline_images(n)
        shape_im.save(a.out / f"intro_p{n}_shape.png", optimize=True)
        line_im.save(a.out / f"intro_p{n}_line.png", optimize=True)
        blurred(pictures[n]).save(a.out / f"intro_p{n}_blur.png")
    # every sprite a bit or light can use, by its name in BITS
    sprites = {s: sticker(a.src, s) for s in ("huh", "sparkle", "star", "crown")}
    sprites.update({s: sticker(a.src, "fx_" + s) for s in FX_STICKERS})
    sprites["rays"] = rays()
    sprites["glow"] = soft_glow()
    for s, im in sprites.items():
        im.save(a.out / f"intro_{s}.png", optimize=True)
    for bits in BITS.values():
        for b in bits:
            if b["sprite"].startswith("fx/"):
                sprites[b["sprite"]] = Image.open(FX / f"{b['sprite'][3:]}.png").convert("RGBA")

    end = rect(END, sizes)
    data = {"page": PAGE, "panels": [], "end": end, "whiteOut": {"rgba": list(WHITE_OUT[0]), "time": WHITE_OUT[1]}}
    for n in PANELS:
        slot, outline = shape(n)
        cx, cy, w, h, rot = slot
        (pw, ph), start, scroll = picture(n, sizes[n])
        shot = rect(SHOTS[n], sizes)
        pan = rect(PANS[n], sizes) if n in PANS else None
        # the biggest this panel's picture is shown, in px of a 1080-wide screen, against its pixels
        push = 1 + PANELS[n].get("push", 0.0)
        shown = max(zoom(shot), zoom(pan) if pan else 0, zoom(end) if n == 9 else 0) * pw * push * SCREEN

        bits = []
        for b in BITS.get(n, []):
            im = sprites[b["sprite"]]
            path = f"Fx/{b['sprite'][3:]}" if b["sprite"].startswith("fx/") else f"Intro/intro_{b['sprite']}"
            if b.get("panel"):
                bits.append({**b, "path": path, "on": "shape", "x": 0.0, "y": 0.0, "w": w, "h": h})
                continue
            x, y = on_picture(n, sizes[n], b["u"], b["v"])
            if not b["clip"]:
                x, y = x + start[0], y + start[1]
            bits.append({**b, "path": path, "on": "picture" if b["clip"] else "panel", "x": x, "y": y,
                         "h": b["w"] * im.height / im.width})
        lights = []
        for u, v, size, c, low, period, delay, flicker in LIGHTS.get(n, []):
            x, y = on_picture(n, sizes[n], u, v)
            lights.append(dict(x=x, y=y, size=size, rgba=list(c), low=low, period=period, delay=delay, flicker=flicker))
        data["panels"].append({
            "n": n, "page": PANELS[n]["page"], "slot": [cx, cy, w, h, rot], "outline": outline, "shot": shot,
            "pan": pan, **BEATS[n], "sprite": f"intro_p{n}", "px": list(pictures[n].size), "shownPx": round(shown),
            "picture": [pw, ph], "start": list(start), "scroll": list(scroll), "push": PANELS[n].get("push", 0.0),
            "bits": bits, "lights": lights,
        })
    for p in data["panels"]:
        cx, cy, w, h, rot = p["slot"]
        print(f"p{p['n']} (page {p['page'] + 1}): box c({cx:.0f},{cy:.0f}) {w:.0f}x{h:.0f} tilt {rot}  "
              f"shown {p['shownPx']} px from {p['px'][0]} (x{p['shownPx'] / p['px'][0]:.2f})")
    if a.json:
        a.json.write_text(json.dumps(data, indent=1))
    if a.board:
        board(a.board, a.out, data, sprites)


def board(path, art, data, sprites):
    """The pages side by side as the camera frames them at rest: the dark ground, every panel (its picture at its start
    seen through its shape, its lights, its line) and its Pop bits."""
    s = 0.6
    pw, ph = round(VIEW_W * s), round(VIEW_H * s)
    pages = sorted({p["page"] for p in data["panels"]})
    glow = sprites["glow"]
    sheet = Image.new("RGBA", (len(pages) * (pw + 40) + 40, ph + 80), (40, 40, 44, 255))
    d = ImageDraw.Draw(sheet)
    font = ImageFont.load_default(size=22)

    def tinted(im, rgba, w, h):
        im = im.resize((max(1, round(w)), max(1, round(h))), Image.LANCZOS)
        return ImageChops.multiply(im, Image.new("RGBA", im.size, tuple(rgba)))

    def put(canvas, im, x, y):
        canvas.alpha_composite(im, (round(x - im.width / 2), round(y - im.height / 2)))

    for i in pages:
        ox = 40 + i * (pw + 40)
        d.text((ox, 20), f"page {i + 1}", fill="white", font=font)
        pad = pw   # a panel may run past the view: drawn on a wider canvas, then cut to the view
        page = Image.new("RGBA", (pw + 2 * pad, ph + 2 * pad), (24, 8, 9, 255))
        labels = []
        for p in data["panels"]:
            if p["page"] != i:
                continue
            cx, cy, w, h, rot = p["slot"]
            bw, bh = round(w * s), round(h * s)
            # the picture at its start, its lights and light bits on it, seen through the shape
            pic_w, pic_h = p["picture"]
            pic = Image.open(art / f"{p['sprite']}.png").convert("RGBA").resize((round(pic_w * s), round(pic_h * s)), Image.LANCZOS)
            for l in p["lights"]:
                put(pic, tinted(glow, l["rgba"], l["size"] * s, l["size"] * s), (pic_w / 2 + l["x"]) * s, (pic_h / 2 + l["y"]) * s)
            for b in p["bits"]:
                if b["kind"] == "Pop" and b["on"] == "picture":
                    put(pic, tinted(sprites[b["sprite"]], b["rgba"], b["w"] * s, b["h"] * s),
                        (pic_w / 2 + b["x"]) * s, (pic_h / 2 + b["y"]) * s)
            panel = Image.new("RGBA", (bw, bh), (0, 0, 0, 0))
            put(panel, pic, bw / 2 + p["start"][0] * s, bh / 2 + p["start"][1] * s)
            panel.putalpha(ImageChops.multiply(panel.getchannel("A"),
                                               Image.open(art / f"{p['sprite']}_shape.png").getchannel("A").resize((bw, bh))))
            panel.alpha_composite(Image.open(art / f"{p['sprite']}_line.png").convert("RGBA").resize((bw, bh), Image.LANCZOS))
            room = round(max([b["w"] for b in p["bits"]] + [0]) * s / 2)
            im = Image.new("RGBA", (bw + 2 * room, bh + 2 * room), (0, 0, 0, 0))
            im.alpha_composite(panel, (room, room))
            for b in p["bits"]:
                if b["kind"] == "Pop" and b["on"] == "panel":
                    put(im, tinted(sprites[b["sprite"]], b["rgba"], b["w"] * s, b["h"] * s),
                        room + (w / 2 + b["x"]) * s, room + (h / 2 + b["y"]) * s)
            im = im.rotate(rot, Image.BICUBIC, expand=True)
            page.alpha_composite(im, (pad + round(cx * s - im.width / 2), pad + round(cy * s - im.height / 2)))
            labels.append((p["n"], (cx - w / 2) * s, (cy - h / 2) * s))
        sheet.alpha_composite(page.crop((pad, pad, pad + pw, pad + ph)), (ox, 60))
        d.rectangle((ox, 60, ox + pw, 60 + ph), outline=(255, 255, 255, 90), width=1)
        for n, lx, ly in labels:
            d.text((ox + max(6, lx + 10), 60 + max(4, ly + 6)), str(n), fill=(255, 230, 80), font=font, stroke_width=3,
                   stroke_fill="black")
    sheet.convert("RGB").save(path)


if __name__ == "__main__":
    main()
