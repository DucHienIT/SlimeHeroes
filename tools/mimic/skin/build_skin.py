"""Mimic UI skin "Slime jelly" (2026-12-15): draws the replacement for every Layer Lab GUI Pro-FantasyHero chrome
sprite the UI uses, at the pack sprite's own size and 9-slice border (x2 pixels, imported at PPU 200, so it
draws at the same size), and writes the PNG + .meta into Assets/_Mimic/Art/Ui/Skin/.

    python tools/mimic/skin/build_skin.py [--only NAME,...] [--out DIR] [--preview out.png]

The look (docs/Mimic/ui.md "Look"): flat jelly shapes with a thin dark outline, one soft highlight along the top,
a darker lip along the bottom, rounded corners, no ornaments. Pieces the prefabs tint (Bg / Border / InnerBorder)
stay white so the tints keep working; coloured pieces (buttons, tabs, switch, badges, flags...) carry their colour.
The pack's ornaments (corner diamonds, side notches, deco lines) become empty sprites.

The .meta keeps a fixed GUID per sprite (derived from its name), so a re-run rewrites the same assets and the
prefab references (swapped by swap_refs.py) stay valid.
"""
import argparse, hashlib, os, re
import numpy as np
import cv2
from PIL import Image, ImageDraw, ImageFilter, ImageFont

REPO = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", "..", ".."))
PACK = "Assets/Layer Lab/GUI Pro-FantasyHero/ResourcesData/Sptites/Components/"
OUT_DIR = "Assets/_Mimic/Art/Ui/Skin/"
SS = 4  # supersampling


# ---- palette (sampled from the approved concept, GPTImage/ui_concept/img_sl2_stage.png) ----
def hx(s):
    s = s.lstrip("#")
    return tuple(int(s[i:i + 2], 16) for i in (0, 2, 4))


OUTLINE = hx("12303A")
JELLY = {  # face colours of the coloured pieces
    "lime": hx("A7E641"), "green": hx("35C98F"), "aqua": hx("3FD8D2"), "orange": hx("FF9B30"),
    "purple": hx("9C6BFF"), "grey": hx("A3AEB4"), "blue": hx("3FA0F2"), "red": hx("FF5B5B"),
    "teal": hx("1F8284"), "tealdark": hx("17636A"), "mint": hx("3BD4BB"), "yellow": hx("FFC93A"),
    "track": hx("0F464F"), "white": hx("FFFFFF"),
}


def mix(a, b, t):
    return tuple(round(a[i] + (b[i] - a[i]) * t) for i in range(3))


def darker(c, t=0.28):
    return mix(c, (0, 0, 0), t)


def lighter(c, t=0.38):
    return mix(c, (255, 255, 255), t)


# ---- shape masks (hi-res, uint8 0/255); geometry in pack px, k = hi-res px per pack px ----
class Canvas:
    """mul: how many sprite (pack) px make one canvas px where the prefabs show this sprite (its Images' median
    pixelsPerUnitMultiplier, or pack size / rect size for a Simple one), so d(px) turns canvas px into pack px and
    every outline shows at the concept's width whatever the multiplier. border: the 9-slice (l, b, r, t)."""

    def __init__(self, w, h, scale, mul=1.5, border=(0, 0, 0, 0)):
        self.w, self.h, self.scale = w, h, scale
        self.k = scale * SS
        self.W, self.H = w * self.k, h * self.k
        self.mul = mul
        self.border = border

    def d(self, px):
        return px * self.mul

    def mask(self):
        return Image.new("L", (self.W, self.H), 0)

    def rrect(self, x0, y0, x1, y1, r, m=None, fill=255):
        m = m or self.mask()
        k = self.k
        ImageDraw.Draw(m).rounded_rectangle([x0 * k, y0 * k, x1 * k - 1, y1 * k - 1], radius=max(0, r * k), fill=fill)
        return m

    def ellipse(self, x0, y0, x1, y1, m=None, fill=255):
        m = m or self.mask()
        k = self.k
        ImageDraw.Draw(m).ellipse([x0 * k, y0 * k, x1 * k - 1, y1 * k - 1], fill=fill)
        return m

    def poly(self, pts, m=None, fill=255):
        m = m or self.mask()
        k = self.k
        ImageDraw.Draw(m).polygon([(x * k, y * k) for x, y in pts], fill=fill)
        return m


def arr(m):
    return np.asarray(m, dtype=np.uint8)


def dist_in(a):
    """Distance (hi-res px) from each inside pixel to the shape's edge. Canvas borders are NOT edges."""
    pad = 2
    p = np.pad((a > 127).astype(np.uint8), pad, mode="edge")
    d = cv2.distanceTransform(p, cv2.DIST_L2, 5)
    return d[pad:-pad, pad:-pad]


def ring_mask(cv, shape, t):
    """The band of `shape` within t pack px of its edge."""
    a = arr(shape)
    d = dist_in(a)
    return ((a > 127) & (d <= t * cv.k)).astype(np.uint8) * 255


def shifted(a, dy):
    """a moved down by dy rows (up if negative), filled with the edge row."""
    out = np.roll(a, dy, axis=0)
    if dy > 0:
        out[:dy] = a[:1]
    elif dy < 0:
        out[dy:] = a[-1:]
    return out


def finish(cv, rgba_hi, edge_rgb):
    """Hi-res RGBA (numpy) -> final PIL image at w*scale x h*scale. Transparent pixels take edge_rgb so the
    downsample does not pull a dark fringe in."""
    a = rgba_hi.copy()
    a[a[..., 3] == 0, :3] = edge_rgb
    im = Image.fromarray(a, "RGBA")
    return im.resize((cv.w * cv.scale, cv.h * cv.scale), Image.LANCZOS)


# ---- painters ----
def white(cv, shape_mask):
    """A tinted layer: plain white, alpha = shape."""
    a = arr(shape_mask)
    out = np.zeros((cv.H, cv.W, 4), np.uint8)
    out[..., :3] = 255
    out[..., 3] = a
    return finish(cv, out, (255, 255, 255))


def jelly(cv, shape_mask, face, outline=OUTLINE, ow=3.0, lip=0.0, hl=0.0, hl_gap=1.5, hl_inset=None,
          lipc=None, hlc=None, open_bottom=False, gloss=None, glossc=None, gradient=0.0):
    """Coloured jelly piece: outline band, face, darker lip along the bottom, lighter band along the top.
    gloss: (x0, y0, x1, y1) in pack px, a pale capsule (the concept's buttons have one at the top left).
    gradient: the face darkens by this share toward the bottom (the concept's round buttons)."""
    a = arr(shape_mask)
    inside = a > 127
    d = dist_in(a)
    k = cv.k
    out = np.zeros((cv.H, cv.W, 4), np.uint8)
    out[inside, :3] = outline
    out[..., 3] = a
    inner = inside & (d > ow * k)
    if gradient > 0:
        t = np.linspace(0.0, 1.0, cv.H)[:, None, None]
        f = np.array(face, np.float32)[None, None, :]
        ramp = (f * (1 - gradient * t)).round().astype(np.uint8)
        out[..., :3] = np.where(inner[..., None], np.broadcast_to(ramp, out[..., :3].shape), out[..., :3])
    else:
        out[inner, :3] = face
    if lip > 0 and not open_bottom:
        lipm = inner & ~shifted(inner, -int(lip * k))
        out[lipm, :3] = lipc or darker(face)
    if hl > 0:
        inset = (hl_inset if hl_inset is not None else ow + hl_gap) * k
        core = inside & (d > inset)
        band = core & ~shifted(core, int(hl * k))
        out[band, :3] = hlc or lighter(face)
    if gloss:
        x0, y0, x1, y1 = gloss
        g = arr(cv.rrect(x0, y0, x1, y1, (y1 - y0) / 2)) > 127
        out[g & inner, :3] = glossc or lighter(face, 0.55)
    return finish(cv, out, outline)


def white_rim(cv, shape_mask, t, gap=0.8, fade_to=None):
    """A tinted top rim: white band t pack px wide, gap px inside the shape's edge, fading out down the sides
    (fully on along the top, gone at fade_to px from the top, default the 9-slice top border)."""
    a = arr(shape_mask)
    d = dist_in(a)
    k = cv.k
    band = (a > 127) & (d > gap * k) & (d <= (gap + t) * k)
    y = np.arange(cv.H)[:, None] / k
    end = fade_to if fade_to is not None else max(cv.border[3], t * 3)
    fade = np.clip((end - y) / max(1.0, end * 0.6), 0.0, 1.0)
    out = np.zeros((cv.H, cv.W, 4), np.uint8)
    out[..., :3] = 255
    out[..., 3] = (band * fade * 255).astype(np.uint8)
    return finish(cv, out, (255, 255, 255))


def empty(cv):
    return Image.new("RGBA", (cv.w * cv.scale, cv.h * cv.scale), (255, 255, 255, 0))


# ---- shapes used by many pieces ----
def full_rrect(cv, r, inset=0.0, extend_bottom=False, extend_top=False):
    y0 = -r - 2 if extend_top else inset
    y1 = cv.h + r + 2 if extend_bottom else cv.h - inset
    return cv.rrect(inset, y0, cv.w - inset, y1, r)


def full_pill(cv, inset=0.0):
    return cv.rrect(inset, inset, cv.w - inset, cv.h - inset, (cv.h - 2 * inset) / 2)


def full_circle(cv, inset=0.0):
    return cv.ellipse(inset, inset, cv.w - inset, cv.h - inset)


def ring_of(cv, shape, t):
    return Image.fromarray(ring_mask(cv, shape, t), "L")


def soften(cv, m, r):
    """Round a polygon's points: blur and re-threshold."""
    return m.filter(ImageFilter.GaussianBlur(r * cv.k / 2)).point(lambda v: 255 if v > 110 else 0)


def star(cv, inset=1.0, inner_ratio=0.5):
    cx, cy = cv.w / 2, cv.h / 2 + cv.h * 0.03
    R = min(cv.w, cv.h) / 2 - inset
    pts = []
    for i in range(10):
        ang = -np.pi / 2 + i * np.pi / 5
        rr = R if i % 2 == 0 else R * inner_ratio
        pts.append((cx + rr * np.cos(ang), cy + rr * np.sin(ang)))
    return soften(cv, cv.poly(pts), 2.0)


def diamond(cv, inset=1.0):
    w, h = cv.w, cv.h
    return soften(cv, cv.poly([(w / 2, inset), (w - inset, h / 2), (w / 2, h - inset), (inset, h / 2)]), 3.0)


def banner_v(cv, r, notch, inset=1.0):
    """Rounded top, a shallow V at the bottom centre (flags, the title flag)."""
    w, h = cv.w, cv.h
    m = cv.rrect(inset, inset, w - inset, h - notch, r)
    cv.poly([(inset + r * 0.3, h - notch - 1), (w - inset - r * 0.3, h - notch - 1), (w / 2, h - inset)], m)
    return soften(cv, m, 2.0)


def ribbon(cv, face, band_top, band_bot, tail_drop, notch):
    """A flat ribbon: a central band over two darker swallow-tailed ends (no folds: the skin keeps few details)."""
    w, h = cv.w, cv.h
    tail_w = w * 0.2
    tails = cv.mask()
    y0, y1 = band_top + tail_drop, band_bot + tail_drop
    for side in (0, 1):
        x_out = 1 if side == 0 else w - 1
        x_in = tail_w * 1.6 if side == 0 else w - tail_w * 1.6
        sgn = 1 if side == 0 else -1
        cv.poly([(x_in, y0), (x_out, y0), (x_out + sgn * notch, (y0 + y1) / 2), (x_out, y1), (x_in, y1)], tails)
    band = cv.rrect(tail_w * 0.6, band_top, w - tail_w * 0.6, band_bot, (band_bot - band_top) * 0.3)
    out = jelly(cv, tails, darker(face, 0.25), ow=cv.d(OW), hl=0)
    out.alpha_composite(jelly(cv, band, face, ow=cv.d(OW), lip=cv.d(5), hl=cv.d(RIM), hl_gap=0))
    return out


# ---- the table: pack sprite -> how to draw its replacement ----
J = JELLY


# Widths in canvas px (the concept, 1080 wide, measured: 5 px outlines and rims = 3.3 at 720), turned into pack px
# per sprite by cv.d().
OW = 3.3    # the dark outline round every piece
RIM = 3.3   # the light band along a piece's top, just inside the outline

# Buttons: face, top band, lip, gloss. Lime is sampled from the concept's CONTINUE button; the rest derived.
BTN = {"lime": (hx("A5E63E"), hx("D3FB72"), hx("74BC27"), hx("E5FC9D"))}


def btn_colours(colour):
    face = J[colour]
    return BTN.get(colour) or (face, lighter(face, 0.32), darker(face, 0.24), lighter(face, 0.55))


def btn_layers(cv, rr):
    """Outline, top band, lip and the top-left gloss of a button, kept inside its 9-slice corners."""
    l, b, r_, t = cv.border
    ow = cv.d(OW)
    hl = max(1.0, min(cv.d(6), t - ow - 2)) if t else cv.d(6)
    lip = max(1.0, min(cv.d(7), b - ow - 2)) if b else cv.d(7)
    gy0 = ow + hl + cv.d(1.5)
    gh = min(cv.d(7), (t or cv.h / 2) - gy0 - 1)
    gloss = None
    if gh > cv.d(2.5):
        gx0 = ow + cv.d(6)
        gx1 = min((l or cv.w / 2) - 1, gx0 + gh * 3.2)
        if gx1 - gx0 > gh * 1.6:
            gloss = (gx0, gy0, gx1, gy0 + gh)
    return dict(ow=ow, hl=hl, lip=lip, hl_gap=0, gloss=gloss)


def btn(colour, r=None):
    def draw(cv):
        rr = r if r is not None else cv.w / 2 - 1.0   # as round as the 9-slice corners allow (the concept's pills)
        face, band, lipc, glossc = btn_colours(colour)
        return jelly(cv, full_rrect(cv, rr, inset=0.5), face, hlc=band, lipc=lipc, glossc=glossc, **btn_layers(cv, rr))
    return draw


def tab(colour):
    def draw(cv):
        return jelly(cv, full_rrect(cv, 13, inset=1, extend_bottom=True), J[colour], ow=cv.d(OW), hl=cv.d(RIM),
                     hl_gap=0, open_bottom=True)
    return draw


def w_rrect(r, inset=0.5):
    return lambda cv: white(cv, full_rrect(cv, r, inset))


def w_ring(r, inset=0.5):
    """A Border layer: now the outline (the prefabs tint it OUTLINE)."""
    return lambda cv: white(cv, ring_of(cv, full_rrect(cv, r, inset), cv.d(OW)))


def w_rim(r, inset=0.5):
    """An InnerBorder layer: now the light rim along the top, inside the outline."""
    return lambda cv: white_rim(cv, full_rrect(cv, r, inset), cv.d(RIM))


def w_pill(inset=0.5):
    return lambda cv: white(cv, full_pill(cv, inset))


def w_pill_ring(inset=0.5):
    return lambda cv: white(cv, ring_of(cv, full_pill(cv, inset), cv.d(OW)))


def w_pill_rim(inset=0.5):
    return lambda cv: white_rim(cv, full_pill(cv, inset), cv.d(RIM))


def w_circle(inset=0.5):
    return lambda cv: white(cv, full_circle(cv, inset))


def w_circle_ring(inset=0.5):
    return lambda cv: white(cv, ring_of(cv, full_circle(cv, inset), cv.d(OW)))


def j_circle(colour):
    return lambda cv: jelly(cv, full_circle(cv, 1), J[colour], ow=cv.d(OW), lip=cv.d(4), hl=cv.d(RIM), hl_gap=0)


def j_ring(colour, r, t):
    """A coloured frame (a band t pack px wide with an outline on both edges)."""
    def draw(cv):
        band = ring_of(cv, full_rrect(cv, r, 1), max(t, cv.d(OW) * 2 + 2))
        return jelly(cv, band, J[colour], ow=cv.d(OW) * 0.75, hl=0)
    return draw


def tag_right(cv, inset=0.5):
    """Tag with a rounded right end (was the tapered-right grade label)."""
    m = cv.rrect(inset, inset, cv.w - inset, cv.h - inset, 8)
    r = (cv.h - 2 * inset) / 2
    cv.rrect(cv.w - inset - 2 * r, inset, cv.w - inset, cv.h - inset, r, m)
    return m


def line_dot(dot_right):
    def draw(cv):
        m = cv.mask()
        cy = cv.h / 2
        t = max(2.0, cv.h * 0.14)
        r = min(cv.h * 0.32, 7)
        if dot_right:
            cv.rrect(0, cy - t / 2, cv.w - 2 * r, cy + t / 2, t / 2, m)
            cv.ellipse(cv.w - 2 * r - 1, cy - r, cv.w - 1, cy + r, m)
        else:
            cv.rrect(2 * r, cy - t / 2, cv.w, cy + t / 2, t / 2, m)
            cv.ellipse(1, cy - r, 2 * r + 1, cy + r, m)
        return white(cv, m)
    return draw


def bubble_bg(cv):
    return jelly(cv, full_rrect(cv, 14, 0.5), J["white"], ow=cv.d(OW), hl=0)


def bubble_arrow(cv):
    m = cv.poly([(1, -4), (cv.w - 1, -4), (cv.w * 0.30, cv.h - 1)])
    return jelly(cv, m, J["white"], ow=cv.d(OW), hl=0)


def bar_fill(colour):
    def draw(cv):
        r = cv.h / 2 - 0.5
        m = cv.rrect(-r - 2, 0.5, cv.w - 0.5, cv.h - 0.5, r)
        return jelly(cv, m, J[colour], ow=0.01, lip=cv.h * 0.16, hl=cv.h * 0.14, hl_inset=cv.h * 0.12)
    return draw


def switch_track(cv):
    return jelly(cv, full_pill(cv, 1), J["track"], ow=cv.d(OW), hl=0)


def knob(cv):
    return jelly(cv, full_circle(cv, 2), J["white"], ow=cv.d(OW), lip=cv.d(4), lipc=hx("CFE3E6"), hl=0)


def badge(colour):
    return lambda cv: jelly(cv, full_circle(cv, 1.5), J[colour], ow=cv.d(OW * 0.8), lip=cv.d(3), hl=cv.d(2.5), hl_gap=0)


def gem_bg(cv):
    return jelly(cv, diamond(cv, 2), hx("7E8C92"), ow=cv.d(2.5), hl=0)


def gem(cv):
    img = jelly(cv, diamond(cv, 2), J["purple"], ow=cv.d(2.5), lip=cv.d(4), hl=0)
    facet = cv.poly([(cv.w / 2, 6), (cv.w / 2, cv.h / 2), (8, cv.h / 2)])  # the upper-left quarter, lighter
    img.alpha_composite(jelly(cv, facet, lighter(J["purple"], 0.45), ow=0.01, hl=0))
    return img


def star_piece(cv):
    return jelly(cv, star(cv, 2), J["yellow"], ow=cv.d(2.5), lip=cv.d(3.5), lipc=hx("F0A020"), hl=cv.d(3), hlc=hx("FFE68A"))


def flag(colour):
    return lambda cv: jelly(cv, banner_v(cv, 22, 34), J[colour], ow=cv.d(OW), lip=cv.d(5), hl=cv.d(RIM), hl_gap=0)


def title_flag(cv):
    return jelly(cv, banner_v(cv, 26, 30), J["teal"], ow=cv.d(OW), lip=cv.d(5), hl=cv.d(RIM), hl_gap=0)


def medal(colour):
    return lambda cv: jelly(cv, full_circle(cv, 2), J[colour], ow=cv.d(OW), lip=cv.d(5), hl=cv.d(RIM), hl_gap=0)


def rib(colour):
    def draw(cv):
        h = cv.h
        return ribbon(cv, J[colour], band_top=h * 0.10, band_bot=h * 0.66, tail_drop=h * 0.2, notch=h * 0.14)
    return draw


def single_card(cv):
    return jelly(cv, full_rrect(cv, 24, 1), J["yellow"], ow=cv.d(OW), lip=cv.d(6), lipc=hx("F0A020"), hl=cv.d(5), hl_gap=0, hlc=hx("FFE68A"))


def focus_ring(cv):
    band = ring_of(cv, full_rrect(cv, 26, 6), 9)
    img = jelly(cv, band, J["lime"], ow=2.5, hl=0)
    g = img.getchannel("A").filter(ImageFilter.GaussianBlur(5 * cv.scale)).point(lambda v: int(v * 0.6))
    out = Image.new("RGBA", img.size, J["lime"] + (0,))
    out.putalpha(g)
    out.alpha_composite(img)
    return out


def glow_ring(cv):
    img = white(cv, ring_of(cv, full_rrect(cv, 22, 8), 5))
    a = img.getchannel("A")
    g = a.filter(ImageFilter.GaussianBlur(6 * cv.scale))
    out = Image.new("RGBA", img.size, (255, 255, 255, 0))
    out.putalpha(Image.fromarray(np.maximum(np.asarray(g), np.asarray(a))))
    return out


SPEC = {
    # buttons
    "Button/Button_01_Mian_l_Bg_Gary.png": btn("grey"),
    "Button/Button_01_Mian_l_Bg_Green.png": btn("green"),
    "Button/Button_01_Mian_l_Bg_Mint.png": btn("aqua"),
    "Button/Button_01_Mian_l_Bg_Orange.png": btn("orange"),
    "Button/Button_01_Mian_l_Bg_Purple.png": btn("purple"),
    "Button/Button_01_Mian_l_Bg_Yellow.png": btn("lime"),
    "Button/Button_01_Mian_l_Deco.png": empty,
    "Button/Button_01_Mian_s_Bg_Blue.Png": btn("blue"),
    "Button/Button_01_Mian_s_Bg_Gray.Png": btn("grey"),
    "Button/Button_01_Mian_s_Bg_Green.Png": btn("green"),
    "Button/Button_01_Mian_s_Bg_Purple.Png": btn("purple"),
    "Button/Button_01_Mian_s_Bg_Red.Png": btn("red"),
    "Button/Button_01_Mian_s_Bg_Yellow.Png": btn("lime"),
    "Button/Button_01_Mian_s_Deco.png": empty,
    "Button/Button_Border_Circle_H53_White_Bg.png": w_circle(),
    "Button/Button_Border_Circle_H67_White_Bg.png": w_circle(),
    "Button/Button_Border_Circle_H67_White_Border.png": w_circle_ring(),
    "Button/Button_Border_Rectangle_H35_White_Bg.png": w_rrect(12),
    "Button/Button_Border_Rectangle_H35_White_Border.png": w_ring(12),
    "Button/Button_Convex_Circle_02_Red.png": j_circle("red"),
    "Button/Button_Convex_Rectangle_01_Gray.png": btn("teal", r=14),
    "Button/Tab_BottomFlush_01_Single_Nomal.png": tab("teal"),
    "Button/Tab_BottomFlush_01_Single_Select.png": tab("mint"),
    "Button/Tab_Middle_02_Bg.png": w_rrect(10),
    "Button/Tab_Middle_02_Border.png": w_ring(10),
    # frames
    "Frame/BaseFrame_Basic_Rectangle_H40_Bg.png": w_rrect(12),
    "Frame/BaseFrame_Basic_Rectangle_H50.png": w_rrect(14),
    "Frame/BaseFrame_Border_Circle_H106.png": w_circle_ring(),
    "Frame/BaseFrame_Border_Rectangle_H50_Bg.png": w_rrect(14),
    "Frame/BaseFrame_Border_Rectangle_H50_Border.png": w_ring(14),
    "Frame/BubbleFrame_01_ArrowBg.png": bubble_arrow,
    "Frame/BubbleFrame_01_ArrowShadow.png": empty,
    "Frame/BubbleFrame_01_Bg.png": bubble_bg,
    "Frame/BubbleFrame_01_BgShadow.png": w_pill(),
    "Frame/CardFrame_Rectangle_02_Bg.png": w_rrect(18),
    "Frame/CardFrame_Rectangle_02_Border.png": w_ring(18),
    "Frame/CardFrame_Rectangle_02_InnerBorder.png": w_rim(16),
    "Frame/FlagFrame_01_Bg_Blue.png": flag("blue"),
    "Frame/FlagFrame_01_Bg_Green.png": flag("green"),
    "Frame/FlagFrame_01_Bg_Purple.png": flag("purple"),
    "Frame/FlagFrame_01_Bg_Yellow.png": flag("yellow"),
    "Frame/FlagFrame_01_InnerDeco.png": empty,
    "Frame/ItemFrame_Square_02_Single_Bg_Yellow.png": single_card,
    "Frame/ItemFrame_Square_02_White_Bg.png": w_rrect(14),
    "Frame/ItemFrame_Square_02_White_Border.png": w_ring(16),
    "Frame/ItemFrame_Square_02_White_InnerDeco.png": empty,
    "Frame/ListFrame_01_Bg.png": w_rrect(18),
    "Frame/ListFrame_01_Border.png": w_ring(18),
    "Frame/ListFrame_01_InnerBorder.png": w_rim(15),
    "Frame/RewardFrame_01_Advanced_Border.png": j_ring("purple", 12, 7),
    "Frame/RewardFrame_01_Advanced_BorderDeco.png": empty,
    "Frame/RewardFrame_01_Bg.png": w_rrect(12),
    "Frame/RewardFrame_01_Default_Border.png": j_ring("tealdark", 12, 7),
    "Frame/RewardFrame_01_Default_BorderDeco.png": empty,
    "Frame/RewardFrame_01_Dim.png": w_rrect(4),
    "Frame/RewardFrame_01_Focus_Border.png": focus_ring,
    "Frame/RewardFrame_01_Focus_BorderDeco.png": empty,
    "Frame/RewardFrame_01_InnerBg.png": w_rrect(16),
    "Frame/RewardFrame_01_InnerBorder.png": w_rim(16),
    "Frame/RewardFrame_01_InnerDeco_s.png": empty,
    "Frame/SkillFrame_01_Bg.png": w_rrect(16),
    "Frame/SkillFrame_01_Border_Blue.png": j_ring("blue", 16, 7),
    "Frame/StageFrame_01_BorderGlow.png": glow_ring,
    "Frame/StageFrame_02_Bg.png": w_rrect(14),
    "Frame/StageFrame_02_Border.png": w_ring(14),
    # labels
    "Label/Label_Grade_Rectangle_01.png": w_rrect(10),
    "Label/Label_Grade_TaperedRight_01_Bg.png": lambda cv: white(cv, tag_right(cv)),
    "Label/Label_Grade_TaperedRight_01_Border.png": lambda cv: white(cv, ring_of(cv, tag_right(cv), cv.d(OW))),
    "Label/Label_Grade_TaperedRight_01_InnerBorder.png": lambda cv: white_rim(cv, tag_right(cv), cv.d(RIM)),
    "Label/Label_Grade_Tapered_01_Bg.png": w_pill(),
    "Label/Label_Grade_Tapered_01_Border.png": w_pill_ring(),
    "Label/Label_Grade_Tapered_01_InnerBorder.png": w_pill_rim(),
    "Label/Label_Grade_Tapered_02_Bg.png": w_pill(),
    "Label/Label_Grade_Tapered_02_Border.png": w_pill_ring(),
    # popup
    "Popup/Popup_Box_Bg.png": w_rrect(30),
    "Popup/Popup_Box_Bg_Bottom.png": lambda cv: white(cv, full_rrect(cv, 30, 0.5, extend_top=True)),
    "Popup/Popup_Box_Border.png": w_ring(30),
    "Popup/Popup_Box_Deco1.png": empty,
    "Popup/Popup_Box_DecoLine1.png": empty,
    "Popup/Popup_Box_DecoLine2.png": empty,
    "Popup/Popup_Box_Deco_Bg.png": empty,
    "Popup/Popup_Box_Deco_Border.png": empty,
    "Popup/Popup_Box_InnerBorder1.png": w_rim(26),
    # bars
    "Slider/Slider_Border_Tapered_01_Bg.png": w_pill(),
    "Slider/Slider_Border_Tapered_01_Border.png": w_pill_ring(),
    "Slider/Slider_Border_Tapered_01_Fill_Green.png": bar_fill("lime"),
    "Slider/Slider_Border_Tapered_01_Fill_Red.png": bar_fill("red"),
    "Slider/Slider_Border_Tapered_01_Fill_Yellow.png": bar_fill("yellow"),
    "Slider/Slider_Wave_01_Point1_Bg.png": w_circle(2),
    "Slider/Slider_Wave_01_Point1_Border.png": w_circle_ring(2),
    "Slider/Slider_Wave_01_bg.png": w_pill(),
    "Slider/Slider_Wave_01_border.png": w_pill_ring(),
    # titles
    "Title/Title_Flag_01_Purple.Png": title_flag,
    "Title/Title_LineDivider_02_Left.png": line_dot(True),
    "Title/Title_LineDivider_02_Right.png": line_dot(False),
    "Title/Title_LineDivider_03_Left.png": line_dot(True),
    "Title/Title_LineDivider_03_Right.png": line_dot(False),
    "Title/Title_LineTopBottom_03_Bg.png": w_rrect(8),
    "Title/Title_LineTopBottom_03_CenterBg_Navy.png": medal("teal"),
    "Title/Title_LineTopBottom_03_CenterBg_Red.png": medal("red"),
    "Title/Title_Ribbon_01_Purple.Png": rib("teal"),
    "Title/Title_Ribbon_02_Purple.Png": rib("teal"),
    "Title/Title_Ribbon_02_Red.Png": rib("red"),
    # misc
    "UI_Etc/Alert_Diamond_Single_Green.png": badge("green"),
    "UI_Etc/Alert_Diamond_Single_Red.png": badge("red"),
    "UI_Etc/Grade_Gem_Bg.png": gem_bg,
    "UI_Etc/Grade_Gem_Purple.png": gem,
    "UI_Etc/Grade_Star.png": star_piece,
    "UI_Etc/ResourceBar_01_White_Bg.png": w_pill(),
    "UI_Etc/Switch_01_Bg.png": switch_track,
    "UI_Etc/Switch_01_Fill_Off.png": w_pill(1),
    "UI_Etc/Switch_01_Fill_On_Green.png": lambda cv: jelly(cv, full_pill(cv, 1), J["lime"], ow=cv.d(OW), lip=cv.d(4), hl=cv.d(RIM), hl_gap=0),
    "UI_Etc/Switch_01_Handle.png": knob,
}
# Kept from the pack on purpose (white lines / glows that take any tint):
# Title_LineTopBottom_03_Line, ToastMessage_01_Line, ItemFrame_Square_02_White_Glow / _Gradient,
# BaseFrame_Border_Rectangle_H60_InnerGlow.

# Illustrated pieces, painted with gpt-image (preset ui_slime) from the pack sprite and approved by the user:
# the PNG in Skin/ is the source of truth, `--install REL=draft.png` copies a new approval in (resized to the pack
# sprite's size x2, or x1 for one over 200 px). A piece the pack ships in several sizes is painted once and
# installed into each.
PAINTED = [
    "Title/Title_Result_Victory.png",
    "Title/Title_Result_Defeat.png",
    "UI_Etc/Tutorial_Hand.png",
    # UI icons (2026-12-15)
    "Icon_Chest/128/Chest_Gold_Effect.png", "Icon_Chest/128/Chest_Wood.png", "Icon_Chest/128/Chest_Wood_Open.png",
    "Icon_ItemIcons/128/ItemIcon_Badge_Token_Crown.png", "Icon_ItemIcons/128/ItemIcon_Bag.png",
    "Icon_ItemIcons/128/ItemIcon_Battle.png", "Icon_ItemIcons/128/ItemIcon_Bomb.png",
    "Icon_ItemIcons/128/ItemIcon_Book_2_Brown.png", "Icon_ItemIcons/128/ItemIcon_Card_2_Purple.png",
    "Icon_ItemIcons/128/ItemIcon_Chest_Wood.png", "Icon_ItemIcons/128/ItemIcon_Coin_Gold.png",
    "Icon_ItemIcons/128/ItemIcon_Crown_1.png", "Icon_ItemIcons/128/ItemIcon_Crown_2.png",
    "Icon_ItemIcons/128/ItemIcon_Energy_Blue.png", "Icon_ItemIcons/256/ItemIcon_Energy_Blue.png",
    "Icon_ItemIcons/512/ItemIcon_Energy_Blue.png", "Icon_ItemIcons/128/ItemIcon_Gear_Helmet.png",
    "Icon_ItemIcons/128/ItemIcon_Gear_Shield_Metal.png", "Icon_ItemIcons/128/ItemIcon_Gear_Sword.png",
    "Icon_ItemIcons/128/ItemIcon_Gift_Yellow.png", "Icon_ItemIcons/256/ItemIcon_Gift_Yellow.png",
    "Icon_ItemIcons/128/ItemIcon_Map.png", "Icon_ItemIcons/128/ItemIcon_Meat.png",
    "Icon_ItemIcons/128/ItemIcon_Medal_Gold_2.png", "Icon_ItemIcons/128/ItemIcon_Scroll.png",
    "Icon_ItemIcons/128/ItemIcon_Skill_Critical.png", "Icon_ItemIcons/128/ItemIcon_Skill_Damage.png",
    "Icon_ItemIcons/128/ItemIcon_Skill_Defense.png", "Icon_ItemIcons/128/ItemIcon_Skill_Health.png",
    "Icon_ItemIcons/128/ItemIcon_Skull_Boss.png", "Icon_ItemIcons/128/ItemIcon_Skull_Boss_Red.png",
    "Icon_ItemIcons/128/ItemIcon_Star_Disable.png", "Icon_ItemIcons/128/ItemIcon_Ticket_Gold.png",
    "Icon_ItemIcons/256/ItemIcon_Ticket_Gold.png", "Icon_ItemIcons/128/ItemIcon_Timer_Gold.png",
    "Icon_ItemIcons/256/ItemIcon_Timer_Gold.png", "Icon_ItemIcons/128/ItemIcon_Trophy.png",
    "UI_Etc/StatusBar_Icon_Boss.png", "Title/Title_LineTopBottom_03_CenterIcon_2.png",
]

# The pack's lavender UI icons (white faces, purple-navy shading): the same pixels with the purple turned teal.
# The white pictograms (Pictoicon_*) are tinted by the prefabs and stay the pack's; so do the green check and the
# pale cross. Icons only the Equipment module uses stay the pack's too.
DEMO = "../Demo/Demo_IconMisc/"
RECOLOR = [DEMO + n for n in ("Icon_Arrow_03_Next.png", "Icon_Arrow_03_Prev.png", "Icon_Arrow_04.png", "Icon_Back.png",
                              "Icon_Home.png", "Icon_Lock_01.png", "Icon_Lock_02.png", "Icon_Setting.png",
                              "Icon_Trash.png", "Icon_help.png")]


# ---- the Play page of the approved layout (concept: GPTImage/ui_concept/img_sl2_stage.png, 1080 wide) ----
# Pieces with no pack twin, measured on the concept and drawn in canvas px (x2, PPU 200: a Sliced Image at multiplier
# 1 shows them at their size). name -> (w, h, 9-slice border (l, b, r, t), painter). Colours sampled from the concept.
C = {
    "bar": hx("1D7F81"), "bar_rim": hx("30A6A7"), "bar_low": hx("19978E"),
    "track": hx("176E71"), "track_rim": hx("33BCB6"), "track_low": hx("1BA095"),
    "on": hx("3DD5BE"), "on_rim": hx("AAFFFA"), "on_lip": hx("1A978E"),
    "round": hx("26A19B"), "round_rim": hx("3AC4BE"), "round_lip": hx("14696B"),
    "tabs": hx("177779"), "tabs_rim": hx("37CBC4"),
    "tab_on": hx("45D9C3"), "tab_on_rim": hx("ADF9F6"), "tab_on_lip": hx("26B1A1"),
    "xp_track": hx("10474F"), "xp_edge": hx("0B3038"), "xp": hx("FFC93A"), "xp_rim": hx("FFE68A"), "xp_lip": hx("E9A82A"),
}


def m_pill(cv):
    return jelly(cv, full_pill(cv, 0.5), C["bar"], ow=OW, hl=RIM, hl_gap=0, hlc=C["bar_rim"], lip=RIM, lipc=C["bar_low"])


def m_xp_track(cv):
    return jelly(cv, full_pill(cv, 0.5), C["xp_track"], outline=C["xp_edge"], ow=1.6, hl=0)


def m_xp_fill(cv):
    return jelly(cv, full_pill(cv, 0.5), C["xp"], ow=0.01, hl=cv.h * 0.22, hl_gap=0, hl_inset=cv.h * 0.12,
                 hlc=C["xp_rim"], lip=cv.h * 0.2, lipc=C["xp_lip"])


def m_toggle_track(cv):
    return jelly(cv, full_pill(cv, 0.5), C["track"], ow=OW, hl=RIM, hl_gap=0, hlc=C["track_rim"], lip=RIM * 1.4,
                 lipc=C["track_low"])


def m_toggle_on(cv):
    return jelly(cv, full_pill(cv, 0.5), C["on"], ow=OW, hl=RIM, hl_gap=0, hlc=C["on_rim"], lip=4.7, lipc=C["on_lip"])


def m_round(cv):
    return jelly(cv, full_circle(cv, 0.5), C["round"], ow=OW, hl=RIM * 1.2, hl_gap=0, hlc=C["round_rim"], lip=RIM,
                 lipc=C["round_lip"], gradient=0.14)


def m_chevron(cv):
    """The arrow buttons' white triangle (pointing right), rounded, with a thin dark outline."""
    m = soften(cv, cv.poly([(2.5, 2), (cv.w - 2, cv.h / 2), (2.5, cv.h - 2)]), 2.2)
    return jelly(cv, m, J["white"], ow=1.8, hl=0, lip=2.2, lipc=hx("D5E4E8"))


def m_tabbar(cv):
    return jelly(cv, full_rrect(cv, 20, 0.5), C["tabs"], ow=OW, hl=4, hl_gap=0, hlc=C["tabs_rim"])


def m_tab_on(cv):
    return jelly(cv, full_rrect(cv, 18, 0.5), C["tab_on"], ow=OW, hl=5, hl_gap=0, hlc=C["tab_on_rim"], lip=5,
                 lipc=C["tab_on_lip"])


def m_line(cv):
    return white(cv, cv.rrect(0.5, 0.5, cv.w - 0.5, cv.h - 0.5, (cv.w - 1) / 2))


def m_play(colour):
    """The big PLAY pill: the concept's CONTINUE button (151 px tall at 720); lime, purple for Nightmare, grey locked."""
    def draw(cv):
        face, band, lipc, glossc = btn_colours(colour)
        return jelly(cv, full_pill(cv, 0.5), face, ow=OW, hl=11, hl_gap=0, hlc=band, lip=12, lipc=lipc,
                     gloss=(14, 23, 70, 45), glossc=glossc)
    return draw


# ---- the basic popups (2026-12-15; concept GPTImage/ui_popup/img_pop_*.png): a darker header band holding the
# title, a round red close button, dark inset wells for rows, chunky pill buttons. Canvas px, multiplier 1. ----
P = {
    "head": hx("0F7276"), "head_rim": hx("2C9E9D"), "head_gloss": hx("3DB3B0"),
    "close": hx("FF5B5B"), "close_rim": hx("FF9C9C"), "close_lip": hx("D33A48"),
    "well": hx("0F6E72"), "well_shade": hx("0A585C"),
    "x": hx("FFFFFF"), "x_lip": hx("D5E4E8"),
}


def p_head(cv):
    """The title band across a popup's top: the panel's own top corners (r 20) and outline, flat bottom closed by an
    outline-coloured line, a light rim along the top and a gloss at the top left (the concept's header)."""
    m = cv.rrect(0.5, 0.5, cv.w - 0.5, cv.h + 24, 20)
    img = jelly(cv, m, P["head"], ow=OW, hl=RIM, hl_gap=0, hlc=P["head_rim"], gloss=(14, 10, 52, 21),
                glossc=P["head_gloss"])
    a = np.asarray(img).copy()
    line = int(round(OW * cv.scale))
    a[-line:, :, :3] = OUTLINE
    return Image.fromarray(a, "RGBA")


def p_close(cv):
    return jelly(cv, full_circle(cv, 0.5), P["close"], ow=OW, hl=RIM * 1.2, hl_gap=0, hlc=P["close_rim"], lip=RIM * 1.2,
                 lipc=P["close_lip"])


def p_x(cv):
    """A white X with rounded ends and the dark outline (the close button's cross)."""
    m = cv.mask()
    k, w = cv.k, cv.w
    t, e = 5.6, 8.2   # half the bar's thickness, the bars' inset from the corners
    dr = ImageDraw.Draw(m)
    for (x0, y0, x1, y1) in ((e, e, w - e, w - e), (w - e, e, e, w - e)):
        dr.line([(x0 * k, y0 * k), (x1 * k, y1 * k)], fill=255, width=int(2 * t * k))
        for (x, y) in ((x0, y0), (x1, y1)):
            dr.ellipse([(x - t) * k, (y - t) * k, (x + t) * k, (y + t) * k], fill=255)
    return jelly(cv, m, P["x"], ow=2.8, hl=0, lip=2.4, lipc=P["x_lip"])


def p_well(cv):
    """A dark inset card (Settings rows, the resume line, the level's unlock rows): outline, a shade along the top."""
    return jelly(cv, full_rrect(cv, 16, 0.5), P["well"], ow=2.8, hl=4.0, hl_gap=0, hlc=P["well_shade"])


def p_btn(colour):
    """A popup's chunky pill button (92 tall): the PLAY pill's look at this size."""
    def draw(cv):
        face, band, lipc, glossc = btn_colours(colour)
        return jelly(cv, full_pill(cv, 0.5), face, ow=OW, hl=7, hl_gap=0, hlc=band, lip=8, lipc=lipc,
                     gloss=(11, 14, 42, 27), glossc=glossc)
    return draw


# ---- the run's draft and pause (2026-12-16): a reward is a wide row card, dark inside so its words read, its rim in
# the card's kind colour (item green, mutation blue, merge orange); a jelly slot for the icon and a pill for the kind,
# both in that colour. Canvas px, multiplier 1. ----
D = {"face": hx("0E5A60"), "shade": hx("0A464C")}


def d_card(colour):
    """A reward row: outline, a 6-px rim in the kind colour (lighter along the top, darker lip along the bottom), the
    dark face inside with a shade under the rim's top (an inset look). The 9-slice centre is flat."""
    def draw(cv):
        face, band, lipc, _ = btn_colours(colour)
        a = arr(full_rrect(cv, 22, 0.5))
        inside = a > 127
        d = dist_in(a)
        k = cv.k
        out = np.zeros((cv.H, cv.W, 4), np.uint8)
        out[inside, :3] = OUTLINE
        out[..., 3] = a
        rim = inside & (d > OW * k)
        out[rim, :3] = face
        top = rim & ~shifted(rim, int(RIM * k))
        out[top, :3] = band
        inner = inside & (d > (OW + 6.5) * k)
        lip = rim & ~inner & ~shifted(inside, -int(5 * k))
        out[lip, :3] = lipc
        out[inner, :3] = D["face"]
        shade = inner & ~shifted(inner, int(5 * k))
        out[shade, :3] = D["shade"]
        edge = inner & ~(dist_in(inner.astype(np.uint8) * 255) > 1.4 * k)
        out[edge, :3] = OUTLINE
        return finish(cv, out, OUTLINE)
    return draw


def d_slot(colour):
    """The icon's jelly square on a reward row (or a pause tile), in the kind colour."""
    def draw(cv):
        face, band, lipc, glossc = btn_colours(colour)
        return jelly(cv, full_rrect(cv, 18, 0.5), face, ow=OW, hl=RIM, hl_gap=0, hlc=band, lip=5, lipc=lipc,
                     gloss=(9, 9, 24, 16), glossc=glossc)
    return draw


def d_tag(colour):
    """The kind's pill on a reward row (ITEM / MUTATION / MERGE)."""
    def draw(cv):
        face, band, lipc, _ = btn_colours(colour)
        return jelly(cv, full_pill(cv, 0.5), darker(face, 0.12), ow=2.6, hl=2.4, hl_gap=0, hlc=face, lip=2.4,
                     lipc=darker(face, 0.35))
    return draw


# ---- the Encyclopedia's collectible cards (2026-12-16): items and enemies are trading cards. The frame and the art
# window are drawn in greys so the prefab's tint gives each card its colour (an item's role, an enemy's kind); the name
# banner and the card back carry their own colours. Canvas px, multiplier 1. ----
C = {"banner": hx("173B45"), "banner_rim": hx("2E5E68"), "back": hx("1F8284"), "back_dark": hx("166A6E"),
     "back_line": hx("2A9A99"), "back_seal": hx("0F5F64"), "back_seal_rim": hx("3FB6B0")}


def c_frame(cv):
    """The card's rim, a ring tinted by the prefab: outline, a light grey band (white top, darker lip), a dark line round
    the hole; the middle is empty (the art window or the info plate shows through)."""
    a = arr(full_rrect(cv, 22, 0.5))
    inside = a > 127
    d = dist_in(a)
    k = cv.k
    band_w = 10.0
    out = np.zeros((cv.H, cv.W, 4), np.uint8)
    out[inside, :3] = OUTLINE
    out[..., 3] = a
    band = inside & (d > OW * k) & (d <= (OW + band_w) * k)
    out[band, :3] = (222, 222, 222)
    top = band & ~shifted(band, int(RIM * k))
    out[top, :3] = (255, 255, 255)
    lip = band & ~shifted(inside, -int(4.5 * k))
    out[lip, :3] = (168, 168, 168)
    edge = inside & (d > (OW + band_w) * k) & (d <= (OW + band_w + 1.8) * k)
    out[edge, :3] = OUTLINE
    hole = inside & (d > (OW + band_w + 1.8) * k)
    out[hole, 3] = 0
    return finish(cv, out, OUTLINE)


def c_window(cv):
    """The art window: a soft spotlight in greys (tinted by the card's colour), light in the middle, darker toward the
    rounded edges, a shade under its top edge."""
    a = arr(full_rrect(cv, 14, 0.0))
    inside = a > 127
    H, W = cv.H, cv.W
    yy, xx = np.mgrid[0:H, 0:W]
    r = np.sqrt(((xx - W / 2) / (W / 2)) ** 2 + ((yy - H * 0.46) / (H / 2)) ** 2)
    v = np.clip(1.0 - 0.55 * r ** 1.6, 0.42, 1.0)
    d = dist_in(a)
    shade = np.clip(1.0 - (d / (8 * cv.k)), 0, 1) * 0.18
    v = np.clip(v - shade, 0, 1)
    top = inside & ~shifted(inside, int(6 * cv.k))
    out = np.zeros((H, W, 4), np.uint8)
    g = (v * 255).astype(np.uint8)
    out[..., 0] = g
    out[..., 1] = g
    out[..., 2] = g
    out[top, :3] = (out[top, :3] * 0.78).astype(np.uint8)
    out[..., 3] = a
    return finish(cv, out, (128, 128, 128))


def c_banner(cv):
    """The name's dark pill on a card's foot (white words with the dark rim read on it whatever the card's colour)."""
    return jelly(cv, full_pill(cv, 0.5), C["banner"], ow=2.8, hl=3.0, hl_gap=0, hlc=C["banner_rim"])


def c_back(cv):
    """A card face down (not found / not met yet): the jelly card in the skin's teal, a lattice of diagonal lines
    inside a thin inner border, a round seal in the middle (the prefab puts a lock or a "?" on it)."""
    a = arr(full_rrect(cv, 22, 0.5))
    inside = a > 127
    d = dist_in(a)
    k = cv.k
    out = np.zeros((cv.H, cv.W, 4), np.uint8)
    out[inside, :3] = OUTLINE
    out[..., 3] = a
    face = inside & (d > OW * k)
    out[face, :3] = C["back"]
    top = face & ~shifted(face, int(RIM * k))
    out[top, :3] = lighter(C["back"], 0.3)
    lip = face & ~shifted(inside, -int(5 * k))
    out[lip, :3] = C["back_dark"]
    field = inside & (d > (OW + 12) * k)
    out[field, :3] = C["back_dark"]
    yy, xx = np.mgrid[0:cv.H, 0:cv.W]
    step = 26 * k
    lat = (((xx + yy) % step) < 2.2 * k) | (((xx - yy) % step) < 2.2 * k)
    out[field & lat, :3] = C["back"]
    border = inside & (d > (OW + 12) * k) & (d <= (OW + 14.5) * k)
    out[border, :3] = C["back_line"]
    cx, cy, R = cv.W / 2, cv.H / 2, min(cv.W, cv.H) * 0.27
    rr = np.sqrt((xx - cx) ** 2 + (yy - cy) ** 2)
    out[rr <= R + OW * k, :3] = OUTLINE
    out[rr <= R, :3] = C["back_seal_rim"]
    out[rr <= R - 5 * k, :3] = C["back_seal"]
    return finish(cv, out, OUTLINE)


def c_flip(cv):
    """The flip mark on a card's corner: two white arrows chasing round a circle, with the dark outline."""
    m = cv.mask()
    k, w = cv.k, cv.w
    dr = ImageDraw.Draw(m)
    c, R, t = w / 2, w * 0.28, w * 0.16
    for a0 in (200, 20):
        dr.arc([(c - R) * k, (c - R) * k, (c + R) * k, (c + R) * k], a0, a0 + 125, fill=255, width=int(t * k))
        ang = np.radians(a0 + 125)
        ex, ey = c + R * np.cos(ang), c + R * np.sin(ang)
        tx, ty = -np.sin(ang), np.cos(ang)        # along the arc, forward
        nx, ny = np.cos(ang), np.sin(ang)         # out from the centre
        s = w * 0.16
        pts = [(ex + nx * s, ey + ny * s), (ex - nx * s, ey - ny * s), (ex + tx * s * 1.2, ey + ty * s * 1.2)]
        dr.polygon([(x * k, y * k) for x, y in pts], fill=255)
    return jelly(cv, m, (255, 255, 255), ow=1.8, hl=0, lip=0)



# ---- the item info card (2026-12-17): the basic popup's teal face on the world-space card a held item shows; its slot
# and its role pill are light jelly the card tints in the item's role colour (MimicPalette.ItemType), so one sprite
# serves the six roles. Canvas px, multiplier 1. ----
I = {"face": hx("19ADA6"), "rim": hx("6ADCD4"), "lip": hx("12898A"), "tint": hx("DADADA")}


def i_panel(cv):
    """The card: the popup panel's teal, outline, a light rim along the top, a darker lip along the bottom."""
    return jelly(cv, full_rrect(cv, 22, 0.5), I["face"], ow=OW, hl=RIM, hl_gap=0, hlc=I["rim"], lip=5, lipc=I["lip"])


def i_head(cv):
    """The card's title band: the popup's band (p_head) on the card's own top corners (r 22), any height."""
    m = cv.rrect(0.5, 0.5, cv.w - 0.5, cv.h + 26, 22)
    img = jelly(cv, m, P["head"], ow=OW, hl=RIM, hl_gap=0, hlc=P["head_rim"], gloss=(9, 8, 27, 16),
                glossc=P["head_gloss"])
    a = np.asarray(img).copy()
    line = int(round(OW * cv.scale))
    a[-line:, :, :3] = OUTLINE
    return Image.fromarray(a, "RGBA")


def i_slot(cv):
    """The item's jelly square, light grey so a tint gives the role colour (white rim and gloss stay lighter)."""
    face = I["tint"]
    return jelly(cv, full_rrect(cv, 18, 0.5), face, ow=OW, hl=RIM, hl_gap=0, hlc=(255, 255, 255), lip=5,
                 lipc=darker(face, 0.22), gloss=(9, 9, 24, 16), glossc=(255, 255, 255))


def i_pill(cv):
    """The role's pill, light grey for the same tint."""
    face = I["tint"]
    return jelly(cv, full_pill(cv, 0.5), face, ow=2.6, hl=2.4, hl_gap=0, hlc=(255, 255, 255), lip=2.4,
                 lipc=darker(face, 0.2))

CUSTOM = {
    "card_frame": (64, 64, (28, 28, 28, 28), c_frame),          # a card's tinted rim (sliced)
    "card_window": (120, 120, (0, 0, 0, 0), c_window),          # its art window (simple, tinted)
    "card_banner": (48, 44, (22, 0, 22, 0), c_banner),          # the name's pill
    "card_back": (204, 280, (0, 0, 0, 0), c_back),              # a card face down (simple, 204 x 280)
    "card_flip": (48, 48, (0, 0, 0, 0), c_flip),                # the flip mark
    "draft_card_green": (64, 64, (28, 28, 28, 28), d_card("green")),     # a reward row: an item
    "draft_card_blue": (64, 64, (28, 28, 28, 28), d_card("blue")),       # a mutation
    "draft_card_orange": (64, 64, (28, 28, 28, 28), d_card("orange")),   # an item that merges
    "draft_slot_green": (56, 56, (24, 24, 24, 24), d_slot("green")),
    "draft_slot_blue": (56, 56, (24, 24, 24, 24), d_slot("blue")),
    "draft_slot_orange": (56, 56, (24, 24, 24, 24), d_slot("orange")),
    "draft_tag_green": (40, 34, (17, 0, 17, 0), d_tag("green")),
    "draft_tag_blue": (40, 34, (17, 0, 17, 0), d_tag("blue")),
    "draft_tag_orange": (40, 34, (17, 0, 17, 0), d_tag("orange")),
    "popup_head": (120, 96, (56, 0, 56, 0), p_head),           # a popup's title band (panel wide x 96)
    "popup_close": (72, 72, (0, 0, 0, 0), p_close),           # the round red close button
    "popup_x": (36, 36, (0, 0, 0, 0), p_x),                   # its cross
    "popup_well": (48, 48, (20, 20, 20, 20), p_well),         # the inset rows
    "popup_btn_red": (96, 92, (46, 0, 46, 0), p_btn("red")),  # Quit, Abandon
    "popup_btn_green": (96, 92, (46, 0, 46, 0), p_btn("green")),   # Cancel
    "popup_btn_lime": (96, 92, (46, 0, 46, 0), p_btn("lime")),     # Continue (the main action)
    "popup_btn_grey": (96, 92, (46, 0, 46, 0), p_btn("grey")),     # a main action that can't be taken yet (Open all)
    "info_panel": (64, 64, (28, 28, 28, 28), i_panel),         # the item info card (tinted nothing)
    "info_head": (64, 56, (28, 0, 28, 0), i_head),             # its title band (the name)
    "info_slot": (56, 56, (24, 24, 24, 24), i_slot),           # its item slot (tinted in the role colour)
    "info_pill": (40, 34, (17, 0, 17, 0), i_pill),             # its role pill (tinted)
    "menu_bar": (78, 74, (37, 37, 37, 37), m_pill),            # the top bar (650 x 74)
    "menu_xp_track": (24, 20, (10, 10, 10, 10), m_xp_track),
    "menu_xp_fill": (24, 20, (10, 10, 10, 10), m_xp_fill),
    "menu_toggle_track": (68, 63, (31, 31, 31, 31), m_toggle_track),   # Normal | Nightmare (431 x 63)
    "menu_toggle_on": (68, 63, (31, 31, 31, 31), m_toggle_on),
    "menu_round": (152, 152, (0, 0, 0, 0), m_round),          # the arrows (64) and the Chests button (152)
    "menu_chevron": (26, 30, (0, 0, 0, 0), m_chevron),
    "menu_tabbar": (52, 52, (24, 24, 24, 24), m_tabbar),      # the bottom panel (674 x 130)
    "menu_tab_on": (48, 48, (22, 22, 22, 22), m_tab_on),      # the selected tab (127 x 137)
    "menu_line": (4, 16, (0, 6, 0, 6), m_line),               # the tab separators, tinted
    "menu_play": (160, 151, (75, 0, 75, 0), m_play("lime")),  # PLAY (517 x 151)
    "menu_play_hard": (160, 151, (75, 0, 75, 0), m_play("purple")),
    "menu_play_locked": (160, 151, (75, 0, 75, 0), m_play("grey")),
}

# Icons taken from the concept (redrawn by gpt-image on transparent, GPTImage/ref_art/) or drawn in its style for tabs
# the concept does not have: name -> canvas size of the square they are drawn for (x2 on disk).
ICONS = {"icon_gear": 52, "icon_tab_rune": 96, "icon_tab_tree": 96}


def install_icon(name, draft, size, out_dir=OUT_DIR):
    """A square icon: the draft cut to its picture, padded square (4% margin), resized to size x2."""
    os.chdir(REPO)
    img = Image.open(draft).convert("RGBA")
    img = img.crop(img.getbbox())
    side = round(max(img.size) * 1.08)
    sq = Image.new("RGBA", (side, side), (0, 0, 0, 0))
    sq.alpha_composite(img, ((side - img.width) // 2, (side - img.height) // 2))
    sq = sq.resize((size * 2, size * 2), Image.LANCZOS)
    dst = os.path.join(out_dir, name + ".png").replace("\\", "/")
    sq.save(dst)
    write_custom_meta(name, (0, 0, 0, 0), dst)
    print("installed", dst, sq.size)


# Pictures for the popups (gpt-image, preset ui_slime, cut from the popup concept and redrawn on transparent;
# drafts in GPTImage/ui_popup/): name -> the canvas box (w, h) they are fitted into (x2 on disk).
PICTURES = {"popup_slime_worried": (240, 150), "popup_slime_happy": (240, 150)}


def install_picture(name, draft, out_dir=OUT_DIR):
    """A picture: the draft cut to its pixels, fitted (aspect kept, centred) into its PICTURES box at x2."""
    os.chdir(REPO)
    w, h = PICTURES[name]
    img = Image.open(draft).convert("RGBA")
    img = img.crop(img.getbbox())
    s = min(w * 2 / img.width, h * 2 / img.height)
    img = img.resize((round(img.width * s), round(img.height * s)), Image.LANCZOS)
    box = Image.new("RGBA", (w * 2, h * 2), (0, 0, 0, 0))
    box.alpha_composite(img, ((box.width - img.width) // 2, (box.height - img.height) // 2))
    dst = os.path.join(out_dir, name + ".png").replace("\\", "/")
    box.save(dst)
    write_custom_meta(name, (0, 0, 0, 0), dst)
    print("installed", dst, box.size)


def square(draft, out):
    """A draft cut to its picture and padded square (4% margin): what --install expects for a square pack icon."""
    img = Image.open(draft).convert("RGBA")
    img = img.crop(img.getbbox())
    side = round(max(img.size) * 1.08)
    sq = Image.new("RGBA", (side, side), (0, 0, 0, 0))
    sq.alpha_composite(img, ((side - img.width) // 2, (side - img.height) // 2))
    sq.save(out)
    return out


CUSTOM_META_FROM = PACK + "Frame/BaseFrame_Basic_Rectangle_H40_Bg.png"


def write_custom_meta(name, border, dst):
    """A sprite of our own: the pack's sprite meta as template, PPU 200, the given border (sprite px)."""
    t = read_meta(CUSTOM_META_FROM)
    guid = hashlib.md5(("mimic-skin-slime/custom/" + name).encode()).hexdigest()
    t = re.sub(r"^guid: [0-9a-f]+", "guid: " + guid, t, flags=re.M)
    t = re.sub(r"spriteBorder: \{[^}]*\}", "spriteBorder: {x: %d, y: %d, z: %d, w: %d}" % border, t)
    t = re.sub(r"spritePixelsToUnits: [\d.]+", "spritePixelsToUnits: 200", t)
    t = re.sub(r"spriteMeshType: \d", "spriteMeshType: 0", t)
    t = re.sub(r"spriteID: [0-9a-f]+", "spriteID: " + guid[:16] + "0800000000000000", t)
    with open(dst + ".meta", "w", encoding="utf-8", newline="\n") as fh:
        fh.write(t)


def scale_for(w, h):
    return 2 if max(w, h) <= 200 else 1


def install(rel, draft, out_dir=OUT_DIR):
    os.chdir(REPO)
    src = PACK + rel
    w, h = Image.open(src).size
    scale = scale_for(w, h)
    img = Image.open(draft).convert("RGBA")
    if img.size != (w * scale, h * scale):
        img = img.resize((w * scale, h * scale), Image.LANCZOS)
    os.makedirs(out_dir, exist_ok=True)
    dst = os.path.join(out_dir, out_name(rel)).replace("\\", "/")
    img.save(dst)
    write_meta(read_meta(src), guid_for(rel), scale, dst)
    print("installed", dst, img.size)


def recolor_icon(rel, out_dir=OUT_DIR):
    """Turn the purple band (hue 225-295) teal, keeping saturation and lightness."""
    os.chdir(REPO)
    src = PACK + rel
    im = Image.open(src).convert("RGBA")
    a = np.asarray(im).astype(np.float32) / 255.0
    hsv = cv2.cvtColor(a[..., :3], cv2.COLOR_RGB2HSV)   # float: H in degrees 0-360
    band = (hsv[..., 0] >= 225) & (hsv[..., 0] <= 295) & (hsv[..., 1] > 0.03)
    hsv[..., 0] = np.where(band, 186.0, hsv[..., 0])
    rgb = cv2.cvtColor(hsv, cv2.COLOR_HSV2RGB)
    out = np.dstack([rgb, a[..., 3:]])
    img = Image.fromarray((np.clip(out, 0, 1) * 255 + 0.5).astype(np.uint8), "RGBA")
    os.makedirs(out_dir, exist_ok=True)
    dst = os.path.join(out_dir, out_name(rel)).replace("\\", "/")
    img.save(dst)
    write_meta(read_meta(src), guid_for(rel), 1, dst)
    print("recoloured", dst, img.size)


def skin_rels():
    """Every pack sprite that has a skin twin on disk (what swap_refs.py switches)."""
    rels = list(SPEC) + PAINTED + RECOLOR
    return [r for r in rels if os.path.exists(os.path.join(REPO, OUT_DIR, out_name(r)))]


def out_name(rel):
    """skin_<pack name>.png; the pack ships some icons in several sizes (64 / 128 / 256 / 512 folders) under one
    name: the 128 one keeps the bare name, the others get _<size>. MimicCatalogBuilder.SkinOr mirrors this."""
    stem = os.path.basename(rel).rsplit(".", 1)[0]
    folder = os.path.basename(os.path.dirname(rel))
    suffix = "_" + folder if folder in ("64", "256", "512") else ""
    return "skin_" + stem + suffix + ".png"


def guid_for(rel):
    return hashlib.md5(("mimic-skin-slime/" + rel).encode()).hexdigest()


def read_meta(path):
    with open(path + ".meta", encoding="utf-8") as fh:
        return fh.read()


def write_meta(src_meta, guid, scale, dst):
    t = src_meta
    t = re.sub(r"^guid: [0-9a-f]+", "guid: " + guid, t, flags=re.M)
    m = re.search(r"spriteBorder: \{x: ([\d.]+), y: ([\d.]+), z: ([\d.]+), w: ([\d.]+)\}", t)
    if m:
        b = [int(round(float(v) * scale)) for v in m.groups()]
        t = t.replace(m.group(0), "spriteBorder: {x: %d, y: %d, z: %d, w: %d}" % tuple(b))
    t = re.sub(r"spritePixelsToUnits: [\d.]+", "spritePixelsToUnits: %d" % (100 * scale), t)
    t = re.sub(r"spriteMeshType: \d", "spriteMeshType: 0", t)  # full rect: empty sprites stay valid
    t = re.sub(r"spriteID: [0-9a-f]+", "spriteID: " + guid[:16] + "0800000000000000", t)
    with open(dst + ".meta", "w", encoding="utf-8", newline="\n") as fh:
        fh.write(t)


def pack_border(src):
    m = re.search(r"spriteBorder: \{x: ([\d.]+), y: ([\d.]+), z: ([\d.]+), w: ([\d.]+)\}", read_meta(src))
    return tuple(float(v) for v in m.groups()) if m else (0.0, 0.0, 0.0, 0.0)


def instance_muls():
    """rel -> the median pack px per canvas px where the Mimic prefabs show its skin twin: an Image's
    pixelsPerUnitMultiplier when Sliced, pack width / rect width when Simple with a fixed size. Unused: absent."""
    import glob, statistics
    g2rel = {guid_for(r): r for r in list(SPEC)}
    found = {}
    for pf in glob.glob("Assets/_Mimic/**/*.prefab", recursive=True):
        text = open(pf, encoding="utf-8").read()
        rts = {}
        for m in re.finditer(r"^--- !u!224 &-?\d+[^\n]*\n(.*?)(?=^--- |\Z)", text, re.S | re.M):
            g = re.search(r"m_GameObject: \{fileID: (-?\d+)\}", m.group(1))
            if g:
                rts[g.group(1)] = m.group(1)
        for m in re.finditer(r"^--- !u!114 &-?\d+[^\n]*\n(.*?)(?=^--- |\Z)", text, re.S | re.M):
            body = m.group(1)
            s = re.search(r"m_Sprite: \{fileID: -?\d+, guid: ([0-9a-f]+)", body)
            if not s or s.group(1) not in g2rel:
                continue
            rel = g2rel[s.group(1)]
            typ = int(re.search(r"m_Type: (\d)", body).group(1))
            mul = float(re.search(r"m_PixelsPerUnitMultiplier: ([\d.]+)", body).group(1))
            if typ == 0:
                rt = rts.get(re.search(r"m_GameObject: \{fileID: (-?\d+)\}", body).group(1), "")
                a0 = re.search(r"m_AnchorMin: \{x: ([-\d.e]+), y: ([-\d.e]+)\}", rt)
                a1 = re.search(r"m_AnchorMax: \{x: ([-\d.e]+), y: ([-\d.e]+)\}", rt)
                sd = re.search(r"m_SizeDelta: \{x: ([-\d.e]+), y: ([-\d.e]+)\}", rt)
                if not (a0 and a1 and sd and a0.groups() == a1.groups() and float(sd.group(1)) > 0):
                    continue
                mul = Image.open(PACK + rel).size[0] / float(sd.group(1))
            found.setdefault(rel, []).append(mul)
    out = {rel: min(3.0, max(0.6, statistics.median(v))) for rel, v in found.items()}
    for rel, mul in CODE_SET_MULS.items():   # sprites only code puts on an Image: the multiplier of that Image
        out.setdefault(rel, mul)
    return out


# Sprites no prefab Image starts with (code swaps them in), and the multiplier of the Image they go on.
CODE_SET_MULS = {"Button/Button_01_Mian_l_Bg_Gary.png": 2.119}   # PauseOverlay._plateOff (the Pause toggles)


def build(names=None, preview=None, out_dir=OUT_DIR):
    os.chdir(REPO)
    os.makedirs(out_dir, exist_ok=True)
    muls = instance_muls()
    done = []
    for rel, draw in SPEC.items():
        if names and not any(n in rel for n in names):
            continue
        src = PACK + rel
        w, h = Image.open(src).size
        scale = scale_for(w, h)
        cv = Canvas(w, h, scale, mul=muls.get(rel, 1.5), border=pack_border(src))
        img = draw(cv)
        assert img.size == (w * scale, h * scale), (rel, img.size)
        dst = os.path.join(out_dir, out_name(rel)).replace("\\", "/")
        img.save(dst)
        write_meta(read_meta(src), guid_for(rel), scale, dst)
        done.append((rel, dst, scale))
        print("drew", dst, img.size, "mul %.2f" % cv.mul)
    for name, (w, h, border, draw) in CUSTOM.items():
        if names and not any(n in name for n in names):
            continue
        cv = Canvas(w, h, 2, mul=1.0, border=border)
        img = draw(cv)
        dst = os.path.join(out_dir, name + ".png").replace("\\", "/")
        img.save(dst)
        write_custom_meta(name, tuple(int(round(v * 2)) for v in border), dst)
        done.append((name, dst, 2))
        print("drew", dst, img.size)
    if preview:
        make_preview(done, preview)
    return done


def make_preview(done, path):
    cell, cols = 190, 8
    font = ImageFont.truetype("arial.ttf", 11)
    rows = (len(done) + cols - 1) // cols
    sheet = Image.new("RGBA", (cols * cell, rows * (cell + 16)), (38, 52, 58, 255))
    d = ImageDraw.Draw(sheet)
    for i, (rel, dst, scale) in enumerate(done):
        x, y = (i % cols) * cell, (i // cols) * (cell + 16)
        im = Image.open(dst).convert("RGBA")
        s = min((cell - 12) / im.width, (cell - 12) / im.height, 2)
        im = im.resize((max(1, int(im.width * s)), max(1, int(im.height * s))), Image.LANCZOS)
        sheet.alpha_composite(im, (x + (cell - im.width) // 2, y + (cell - im.height) // 2))
        d.text((x + 3, y + cell), os.path.basename(dst)[5:-4][:30], fill="white", font=font)
    sheet.convert("RGB").save(path)


if __name__ == "__main__":
    ap = argparse.ArgumentParser()
    ap.add_argument("--only")
    ap.add_argument("--preview")
    ap.add_argument("--out", default=OUT_DIR, help="output folder (default the game's Art/Ui/Skin/)")
    ap.add_argument("--install", action="append", default=[], help="REL=draft.png: copy an approved painted piece in")
    ap.add_argument("--recolor", action="store_true", help="redo the RECOLOR icons")
    ap.add_argument("--icon", action="append", default=[], help="NAME=draft.png: install one of ICONS")
    ap.add_argument("--picture", action="append", default=[], help="NAME=draft.png: install one of PICTURES")
    a = ap.parse_args()
    if a.picture:
        for pair in a.picture:
            name, draft = pair.split("=", 1)
            install_picture(name, draft, a.out)
    elif a.icon:
        for pair in a.icon:
            name, draft = pair.split("=", 1)
            install_icon(name, draft, ICONS[name], a.out)
    elif a.install or a.recolor:
        for pair in a.install:
            rel, draft = pair.split("=", 1)
            assert rel in PAINTED, rel
            install(rel, draft, a.out)
        if a.recolor:
            for rel in RECOLOR:
                recolor_icon(rel, a.out)
    else:
        build(a.only.split(",") if a.only else None, a.preview, a.out)
