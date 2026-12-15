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
    def __init__(self, w, h, scale):
        self.w, self.h, self.scale = w, h, scale
        self.k = scale * SS
        self.W, self.H = w * self.k, h * self.k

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
          lipc=None, hlc=None, open_bottom=False):
    """Coloured jelly piece: outline band, face, darker lip along the bottom, lighter band along the top."""
    a = arr(shape_mask)
    inside = a > 127
    d = dist_in(a)
    k = cv.k
    out = np.zeros((cv.H, cv.W, 4), np.uint8)
    out[inside, :3] = outline
    out[..., 3] = a
    inner = inside & (d > ow * k)
    out[inner, :3] = face
    if lip > 0 and not open_bottom:
        lipm = inner & ~shifted(inner, -int(lip * k))
        out[lipm, :3] = lipc or darker(face)
    if hl > 0:
        inset = (hl_inset if hl_inset is not None else ow + hl_gap) * k
        core = inside & (d > inset)
        band = core & ~shifted(core, int(hl * k))
        out[band, :3] = hlc or lighter(face)
    return finish(cv, out, outline)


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
    out = jelly(cv, tails, darker(face, 0.25), ow=3, hl=0)
    out.alpha_composite(jelly(cv, band, face, ow=3, lip=6, hl=5))
    return out


# ---- the table: pack sprite -> how to draw its replacement ----
J = JELLY


def btn(colour, lip=None, r=None):
    def draw(cv):
        rr = r if r is not None else cv.w / 2 - 1.5   # as round as the 9-slice corners allow (the concept's pill buttons)
        lp = lip if lip is not None else max(5, cv.h * 0.075)
        return jelly(cv, full_rrect(cv, rr, inset=1), J[colour], ow=3, lip=lp, hl=max(4, cv.h * 0.06))
    return draw


def tab(colour, hl=4):
    def draw(cv):
        return jelly(cv, full_rrect(cv, 13, inset=1, extend_bottom=True), J[colour], ow=3, hl=hl, open_bottom=True)
    return draw


def w_rrect(r, inset=0.5):
    return lambda cv: white(cv, full_rrect(cv, r, inset))


def w_ring(r, t, inset=0.5):
    return lambda cv: white(cv, ring_of(cv, full_rrect(cv, r, inset), t))


def w_pill(inset=0.5):
    return lambda cv: white(cv, full_pill(cv, inset))


def w_pill_ring(t, inset=0.5):
    return lambda cv: white(cv, ring_of(cv, full_pill(cv, inset), t))


def w_circle(inset=0.5):
    return lambda cv: white(cv, full_circle(cv, inset))


def w_circle_ring(t, inset=0.5):
    return lambda cv: white(cv, ring_of(cv, full_circle(cv, inset), t))


def j_circle(colour, lip=6, hl=6):
    return lambda cv: jelly(cv, full_circle(cv, 1), J[colour], ow=3, lip=lip, hl=hl)


def j_ring(colour, r, t):
    """A coloured frame (thick ring with an outline on both edges)."""
    def draw(cv):
        band = ring_of(cv, full_rrect(cv, r, 1), t)
        return jelly(cv, band, J[colour], ow=2.5, hl=0)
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
    return jelly(cv, full_rrect(cv, 14, 0.5), J["white"], ow=3, hl=0)


def bubble_arrow(cv):
    m = cv.poly([(1, -4), (cv.w - 1, -4), (cv.w * 0.30, cv.h - 1)])
    return jelly(cv, m, J["white"], ow=3, hl=0)


def bar_fill(colour):
    def draw(cv):
        r = cv.h / 2 - 0.5
        m = cv.rrect(-r - 2, 0.5, cv.w - 0.5, cv.h - 0.5, r)
        return jelly(cv, m, J[colour], ow=0.01, lip=cv.h * 0.16, hl=cv.h * 0.14, hl_inset=cv.h * 0.12)
    return draw


def switch_track(cv):
    return jelly(cv, full_pill(cv, 1), J["track"], ow=4, hl=0)


def knob(cv):
    return jelly(cv, full_circle(cv, 2), J["white"], ow=4, lip=8, lipc=hx("CFE3E6"), hl=0)


def badge(colour):
    return lambda cv: jelly(cv, full_circle(cv, 4), J[colour], ow=4, lip=6, hl=7)


def gem_bg(cv):
    return jelly(cv, diamond(cv, 2), hx("7E8C92"), ow=3, hl=0)


def gem(cv):
    img = jelly(cv, diamond(cv, 2), J["purple"], ow=3, lip=7, hl=0)
    facet = cv.poly([(cv.w / 2, 6), (cv.w / 2, cv.h / 2), (8, cv.h / 2)])  # the upper-left quarter, lighter
    img.alpha_composite(jelly(cv, facet, lighter(J["purple"], 0.45), ow=0.01, hl=0))
    return img


def star_piece(cv):
    return jelly(cv, star(cv, 2), J["yellow"], ow=3.5, lip=6, lipc=hx("F0A020"), hl=6, hlc=hx("FFE68A"))


def flag(colour):
    return lambda cv: jelly(cv, banner_v(cv, 22, 34), J[colour], ow=4, lip=10, hl=8)


def title_flag(cv):
    return jelly(cv, banner_v(cv, 26, 30), J["teal"], ow=4, lip=10, hl=8)


def medal(colour):
    return lambda cv: jelly(cv, full_circle(cv, 2), J[colour], ow=4, lip=8, hl=8)


def rib(colour):
    def draw(cv):
        h = cv.h
        return ribbon(cv, J[colour], band_top=h * 0.10, band_bot=h * 0.66, tail_drop=h * 0.2, notch=h * 0.14)
    return draw


def single_card(cv):
    return jelly(cv, full_rrect(cv, 24, 1), J["yellow"], ow=4, lip=12, lipc=hx("F0A020"), hl=10, hlc=hx("FFE68A"))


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
    "Button/Button_Border_Circle_H67_White_Border.png": w_circle_ring(4),
    "Button/Button_Border_Rectangle_H35_White_Bg.png": w_rrect(12),
    "Button/Button_Border_Rectangle_H35_White_Border.png": w_ring(12, 3),
    "Button/Button_Convex_Circle_02_Red.png": j_circle("red", lip=7, hl=8),
    "Button/Button_Convex_Rectangle_01_Gray.png": btn("teal", lip=6, r=14),
    "Button/Tab_BottomFlush_01_Single_Nomal.png": tab("teal"),
    "Button/Tab_BottomFlush_01_Single_Select.png": tab("mint", hl=5),
    "Button/Tab_Middle_02_Bg.png": w_rrect(10),
    "Button/Tab_Middle_02_Border.png": w_ring(10, 3),
    # frames
    "Frame/BaseFrame_Basic_Rectangle_H40_Bg.png": w_rrect(12),
    "Frame/BaseFrame_Basic_Rectangle_H50.png": w_rrect(14),
    "Frame/BaseFrame_Border_Circle_H106.png": w_circle_ring(6),
    "Frame/BaseFrame_Border_Rectangle_H50_Bg.png": w_rrect(14),
    "Frame/BaseFrame_Border_Rectangle_H50_Border.png": w_ring(14, 5),
    "Frame/BubbleFrame_01_ArrowBg.png": bubble_arrow,
    "Frame/BubbleFrame_01_ArrowShadow.png": empty,
    "Frame/BubbleFrame_01_Bg.png": bubble_bg,
    "Frame/BubbleFrame_01_BgShadow.png": w_pill(),
    "Frame/CardFrame_Rectangle_02_Bg.png": w_rrect(18),
    "Frame/CardFrame_Rectangle_02_Border.png": w_ring(18, 5),
    "Frame/CardFrame_Rectangle_02_InnerBorder.png": w_ring(16, 2),
    "Frame/FlagFrame_01_Bg_Blue.png": flag("blue"),
    "Frame/FlagFrame_01_Bg_Green.png": flag("green"),
    "Frame/FlagFrame_01_Bg_Purple.png": flag("purple"),
    "Frame/FlagFrame_01_Bg_Yellow.png": flag("yellow"),
    "Frame/FlagFrame_01_InnerDeco.png": empty,
    "Frame/ItemFrame_Square_02_Single_Bg_Yellow.png": single_card,
    "Frame/ItemFrame_Square_02_White_Bg.png": w_rrect(14),
    "Frame/ItemFrame_Square_02_White_Border.png": w_ring(16, 5),
    "Frame/ItemFrame_Square_02_White_InnerDeco.png": empty,
    "Frame/ListFrame_01_Bg.png": w_rrect(18),
    "Frame/ListFrame_01_Border.png": w_ring(18, 5),
    "Frame/ListFrame_01_InnerBorder.png": w_ring(15, 2),
    "Frame/RewardFrame_01_Advanced_Border.png": j_ring("purple", 12, 7),
    "Frame/RewardFrame_01_Advanced_BorderDeco.png": empty,
    "Frame/RewardFrame_01_Bg.png": w_rrect(12),
    "Frame/RewardFrame_01_Default_Border.png": j_ring("tealdark", 12, 7),
    "Frame/RewardFrame_01_Default_BorderDeco.png": empty,
    "Frame/RewardFrame_01_Dim.png": w_rrect(4),
    "Frame/RewardFrame_01_Focus_Border.png": focus_ring,
    "Frame/RewardFrame_01_Focus_BorderDeco.png": empty,
    "Frame/RewardFrame_01_InnerBg.png": w_rrect(16),
    "Frame/RewardFrame_01_InnerBorder.png": w_ring(16, 2),
    "Frame/RewardFrame_01_InnerDeco_s.png": empty,
    "Frame/SkillFrame_01_Bg.png": w_rrect(16),
    "Frame/SkillFrame_01_Border_Blue.png": j_ring("blue", 16, 7),
    "Frame/StageFrame_01_BorderGlow.png": glow_ring,
    "Frame/StageFrame_02_Bg.png": w_rrect(14),
    "Frame/StageFrame_02_Border.png": w_ring(14, 4),
    # labels
    "Label/Label_Grade_Rectangle_01.png": w_rrect(10),
    "Label/Label_Grade_TaperedRight_01_Bg.png": lambda cv: white(cv, tag_right(cv)),
    "Label/Label_Grade_TaperedRight_01_Border.png": lambda cv: white(cv, ring_of(cv, tag_right(cv), 4)),
    "Label/Label_Grade_TaperedRight_01_InnerBorder.png": lambda cv: white(cv, ring_of(cv, tag_right(cv, 4), 2)),
    "Label/Label_Grade_Tapered_01_Bg.png": w_pill(),
    "Label/Label_Grade_Tapered_01_Border.png": w_pill_ring(4),
    "Label/Label_Grade_Tapered_01_InnerBorder.png": w_pill_ring(2),
    "Label/Label_Grade_Tapered_02_Bg.png": w_pill(),
    "Label/Label_Grade_Tapered_02_Border.png": w_pill_ring(4),
    # popup
    "Popup/Popup_Box_Bg.png": w_rrect(30),
    "Popup/Popup_Box_Bg_Bottom.png": lambda cv: white(cv, full_rrect(cv, 30, 0.5, extend_top=True)),
    "Popup/Popup_Box_Border.png": w_ring(30, 6),
    "Popup/Popup_Box_Deco1.png": empty,
    "Popup/Popup_Box_DecoLine1.png": empty,
    "Popup/Popup_Box_DecoLine2.png": empty,
    "Popup/Popup_Box_Deco_Bg.png": empty,
    "Popup/Popup_Box_Deco_Border.png": empty,
    "Popup/Popup_Box_InnerBorder1.png": w_ring(26, 2),
    # bars
    "Slider/Slider_Border_Tapered_01_Bg.png": w_pill(),
    "Slider/Slider_Border_Tapered_01_Border.png": w_pill_ring(4),
    "Slider/Slider_Border_Tapered_01_Fill_Green.png": bar_fill("lime"),
    "Slider/Slider_Border_Tapered_01_Fill_Red.png": bar_fill("red"),
    "Slider/Slider_Border_Tapered_01_Fill_Yellow.png": bar_fill("yellow"),
    "Slider/Slider_Wave_01_Point1_Bg.png": w_circle(2),
    "Slider/Slider_Wave_01_Point1_Border.png": w_circle_ring(4, 2),
    "Slider/Slider_Wave_01_bg.png": w_pill(),
    "Slider/Slider_Wave_01_border.png": w_pill_ring(2),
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
    "UI_Etc/Switch_01_Fill_On_Green.png": lambda cv: jelly(cv, full_pill(cv, 1), J["lime"], ow=3, lip=6, hl=6),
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


def build(names=None, preview=None, out_dir=OUT_DIR):
    os.chdir(REPO)
    os.makedirs(out_dir, exist_ok=True)
    done = []
    for rel, draw in SPEC.items():
        if names and not any(n in rel for n in names):
            continue
        src = PACK + rel
        w, h = Image.open(src).size
        scale = scale_for(w, h)
        cv = Canvas(w, h, scale)
        img = draw(cv)
        assert img.size == (w * scale, h * scale), (rel, img.size)
        dst = os.path.join(out_dir, out_name(rel)).replace("\\", "/")
        img.save(dst)
        write_meta(read_meta(src), guid_for(rel), scale, dst)
        done.append((rel, dst, scale))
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
    a = ap.parse_args()
    if a.install or a.recolor:
        for pair in a.install:
            rel, draft = pair.split("=", 1)
            assert rel in PAINTED, rel
            install(rel, draft, a.out)
        if a.recolor:
            for rel in RECOLOR:
                recolor_icon(rel, a.out)
    else:
        build(a.only.split(",") if a.only else None, a.preview, a.out)
