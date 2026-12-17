"""Installs the foes' pictures (tools/mimic/foes/source/, gpt-image preset foes_jelly) into the game.

    python tools/mimic/foes/install_foes.py [ids...] [--sheet]

For every foe with a source picture it rewrites, under the same names (the .meta and every reference stay):
  Art/Enemies/{id}/enemy_{id}.png          idle, pivot at the feet
  ..._stepA / _stepB                       walk legs, as the old bake's soldier_art.js made them: the bottom 0.3r of
                                           the picture (the leg band) is cut at the gap between the feet and each
                                           half stretched / shrunk by 0.15r at the feet (only foes that had them)
  ..._flash                                hit flash: every pixel lighter than the ink turns white
  enraged / broken forms (and their steps / flash), the bone piles / coffin, the wings
  Art/Icons/enemy_{id}.png                 the Encyclopedia's 256 portrait (wings on, a soft shadow)
and their art_pivots.json entries (pivot, ppu). Burrow mounds are left as they are.

Sizes: each sprite keeps the logical size its old one had (content height; a bone pile's / wing's width), read
from the PNG on disk and its ppu, so the script can run again. A flyer keeps the hover gap baked under its body.
New sprites are drawn at DENSITY texture px a logical px (the foes are drawn x2.25 and up to K 1.43 at the mouth:
~4.8 screen px a logical px on a 1080-wide phone); TextureOverrides ships Enemies/ above 2x as drawn.
"""
import argparse
import json
import os
import re

import numpy as np
from PIL import Image, ImageDraw, ImageFilter

HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.abspath(os.path.join(HERE, "..", "..", ".."))
ART = os.path.join(REPO, "Assets", "_Mimic", "Art")
PIVOTS = os.path.join(ART, "art_pivots.json")
SOURCE = os.path.join(HERE, "source")
SHEET = os.path.join(REPO, "GPTImage", "foes_jelly", "_install_sheet.png")

DENSITY = 4          # texture px a logical px
LEG, STEP = 0.3, 0.15  # walk: leg band and foot travel, in r (soldier_art.js SOLDIER_LEG / SOLDIER_STEP)
ENEMY_DRAW = 1.4     # Rules.Layout.EnemyDraw: r = Def.R * EnemyDraw
ALPHA = 8            # opaque enough to count
# variant picture -> (foe, kind)
VARIANTS = {
    "golem_broken": ("golem", "body"), "berserker_enraged": ("berserker", "body"),
    "kingcroc_enraged": ("kingcroc", "body"), "horseman_enraged": ("horseman", "body"),
    "skeleton_bones": ("skeleton", "flat"), "zombie_bones": ("zombie", "flat"),
    "vampirelord_bones": ("vampirelord", "flat"), "rider_wing": ("rider", "wing"), "bat_wing": ("bat", "wing"),
}
WINGED = {"rider": "rider_wing", "bat": "bat_wing"}


# ---------------------------------------------------------------- pixels
def resize(im, w, h):
    return im.convert("RGBa").resize((max(1, round(w)), max(1, round(h))), Image.LANCZOS).convert("RGBA")


def alpha(im):
    return np.asarray(im)[:, :, 3]


def bbox(im):
    a = alpha(im) > ALPHA
    ys, xs = np.nonzero(a)
    return xs.min(), ys.min(), xs.max() + 1, ys.max() + 1


def trim(im):
    return im.crop(bbox(im))


def feet(im):
    """soldier_art.js soldierFeet: the middle of the opaque pixels in the bottom 6 %, and the last opaque row."""
    a = alpha(im) > 20
    ys, xs = np.nonzero(a)
    foot_y = ys.max() + 1
    low = ys >= int(im.height * 0.94)
    return (xs[low].mean() if low.any() else im.width / 2), foot_y


def root(im):
    """soldierRoot: a wing's root, the middle of the opaque pixels in its leftmost 4 % of columns."""
    a = alpha(im) > 20
    x1 = max(1, int(np.ceil(im.width * 0.04)))
    ys, xs = np.nonzero(a[:, :x1])
    return (xs.min() if len(xs) else 0), (ys.mean() if len(ys) else im.height / 2)


def flash(im):
    """soldierFlash: whiten everything lighter than the ink, keep the alpha."""
    d = np.asarray(im).astype(np.float32)
    lum = 0.3 * d[:, :, 0] + 0.59 * d[:, :, 1] + 0.11 * d[:, :, 2]
    t = np.clip((lum - 45) / 30, 0, 1)[:, :, None]
    d[:, :, :3] += (255 - d[:, :, :3]) * t
    return Image.fromarray(d.round().astype(np.uint8), "RGBA")


def split_x(im, top, foot_x, foot_y):
    """soldierSplit: the emptiest column near the feet's middle, judged on the leg band's lower half."""
    a = alpha(im) > 40
    ya = int(round((top + foot_y) / 2))
    h = max(1, foot_y - ya)
    reach = int(round(im.width * 0.18))
    best, best_n = int(round(foot_x)), 1e18
    for x in range(max(0, best - reach), min(im.width - 1, best + reach) + 1):
        n = a[ya:foot_y, x].sum() + abs(x - foot_x) * 0.02 * h / reach
        if n < best_n:
            best_n, best = n, x
    return best


def step(im, foot_x, foot_y, r_px, sign):
    """The walk frame: body as is, the two halves of the leg band stretched (foot down) / shrunk. The picture's feet
    stay on row foot_y; the canvas grows by dy below it for the foot that goes down."""
    band = max(2, int(round(LEG * r_px)))
    top = foot_y - band
    dy = int(round(STEP * r_px))
    cut = split_x(im, top, foot_x, foot_y)
    out = Image.new("RGBA", (im.width, im.height + dy), (0, 0, 0, 0))
    out.alpha_composite(im.crop((0, 0, im.width, top + 1)), (0, 0))
    for x0, x1, k in ((0, cut, sign), (cut, im.width, -sign)):
        if x1 <= x0:
            continue
        part = im.crop((x0, top, x1, foot_y))
        part = part.convert("RGBa").resize((x1 - x0, max(1, band + k * dy)), Image.LANCZOS).convert("RGBA")
        out.alpha_composite(part, (x0, top))
    return out, dy


# ---------------------------------------------------------------- the game's files
def load_pivots():
    return json.load(open(PIVOTS, encoding="utf-8"))


def entry(piv, rel):
    for e in piv["entries"]:
        if e["file"] == rel:
            return e
    e = {"file": rel, "pivot": [0.5, 0.5], "ppu": 200, "border": [0, 0, 0, 0]}
    piv["entries"].append(e)
    return e


def old_geometry(piv, rel):
    """The sprite on disk in logical px: its content box and its pivot point (x right, y down from the top)."""
    im = Image.open(os.path.join(ART, rel)).convert("RGBA")
    e = entry(piv, rel)
    k = e["ppu"] / 100.0
    l, t, r, b = bbox(im)
    px, py = e["pivot"][0] * im.width, (1 - e["pivot"][1]) * im.height
    return dict(l=l / k, t=t / k, r=r / k, b=b / k, px=px / k, py=py / k, w=(r - l) / k, h=(b - t) / k)


def num(v):
    v = round(float(v), 4)
    return int(v) if v == int(v) else v


def save(piv, rel, im, pivot):
    im.save(os.path.join(ART, rel))
    e = entry(piv, rel)
    e["pivot"] = [num(pivot[0]), num(pivot[1])]
    e["ppu"] = 100 * DENSITY


def radii():
    t = open(os.path.join(REPO, "Assets", "_Mimic", "Data", "Enemies.asset"), encoding="utf-8").read()
    return {m.group(1): float(m.group(2)) * ENEMY_DRAW
            for m in re.finditer(r"^  - Id: (\w+)\r?\n(?:    .*\r?\n)*?    R: ([\d.]+)", t, re.M)}


def body(piv, foe, name, pic, r_logical, written):
    """idle (+ steps, flash) of one look of a foe: name = enemy_{foe}[_enraged|_broken]."""
    rel = "Enemies/%s/%s.png" % (foe, name)
    g = old_geometry(piv, rel)
    s = g["h"] * DENSITY / pic.height
    im = resize(pic, pic.width * s, pic.height * s)
    gap = max(0.0, g["py"] - g["b"])  # a flyer's hover, baked under its body
    gap_px = int(round(gap * DENSITY)) if gap >= 3 else 0
    fx, fy = feet(im)
    if gap_px:
        canvas = Image.new("RGBA", (im.width, im.height + gap_px), (0, 0, 0, 0))
        canvas.alpha_composite(im, (0, 0))
        idle, pivot = canvas, (fx / im.width, 0.0)
    else:
        idle, pivot = im, (fx / im.width, (im.height - fy) / im.height)
    save(piv, rel, idle, pivot)
    save(piv, rel.replace(".png", "_flash.png"), flash(idle), pivot)
    written += [rel, rel.replace(".png", "_flash.png")]
    if os.path.exists(os.path.join(ART, rel.replace(".png", "_stepA.png"))):
        r_px = r_logical * DENSITY
        for k, sign in (("A", 1), ("B", -1)):
            fr, dy = step(im, fx, fy, r_px, sign)
            if gap_px:
                c = Image.new("RGBA", (fr.width, im.height + gap_px), (0, 0, 0, 0))
                c.alpha_composite(fr, (0, 0))
                fr, p = c, (fx / fr.width, 0.0)
            else:
                p = (fx / fr.width, (fr.height - fy) / fr.height)
            srel = rel.replace(".png", "_step%s.png" % k)
            save(piv, srel, fr, p)
            written.append(srel)
    return im


def flat(piv, foe, name, pic, written):
    """A bone pile / coffin: the old one's width, its pivot at the same place in the content box."""
    rel = "Enemies/%s/enemy_%s.png" % (foe, name)
    g = old_geometry(piv, rel)
    s = g["w"] * DENSITY / pic.width
    im = resize(pic, pic.width * s, pic.height * s)
    rx, ry = (g["px"] - g["l"]) / g["w"], (g["py"] - g["t"]) / g["h"]
    save(piv, rel, im, (rx, 1 - ry))
    written.append(rel)


def wing(piv, foe, name, pic, written):
    rel = "Enemies/%s/enemy_%s.png" % (foe, name)
    g = old_geometry(piv, rel)
    s = g["w"] * DENSITY / pic.width
    im = resize(pic, pic.width * s, pic.height * s)
    x, y = root(im)
    p = (x / im.width, 1 - y / im.height)
    save(piv, rel, im, p)
    fl = rel.replace(".png", "_flash.png")
    save(piv, fl, flash(im), p)
    written += [rel, fl]


def icon(foe, pic, wing_pic, r_logical, written):
    """The Encyclopedia's portrait: the figure (its wings on) fitted into the old portrait's content box, on its
    bottom, centred, with a soft shadow under it."""
    rel = "Icons/enemy_%s.png" % foe
    path = os.path.join(ART, rel)
    old = Image.open(path).convert("RGBA")
    l, t, r, b = bbox(old)
    fig = pic
    if wing_pic is not None:
        # wings behind the body, roots on its shoulders, tilted up a little (FoeView's rest angle)
        k = fig.height / (2.7 * r_logical)  # source px an r
        wing_w = 1.6 * r_logical * k
        w = resize(wing_pic, wing_w, wing_pic.height * wing_w / wing_pic.width).rotate(17, expand=True, resample=Image.BICUBIC)
        pad = w.width
        c = Image.new("RGBA", (fig.width + 2 * pad, fig.height + pad), (0, 0, 0, 0))
        fx = pad + fig.width / 2
        ry = pad + fig.height * 0.42
        c.alpha_composite(w, (int(fx + 0.15 * fig.width), int(ry - w.height * 0.6)))
        c.alpha_composite(w.transpose(Image.FLIP_LEFT_RIGHT), (int(fx - 0.15 * fig.width - w.width), int(ry - w.height * 0.6)))
        c.alpha_composite(fig, (pad, pad))
        fig = trim(c)
    bw, bh = r - l, b - t
    s = min(bw / fig.width, bh / fig.height, 248 / fig.width, 248 / fig.height)
    fig = resize(fig, fig.width * s, fig.height * s)
    out = Image.new("RGBA", (256, 256), (0, 0, 0, 0))
    x = int(round(128 - fig.width / 2))
    y = int(min(b, 254) - fig.height)
    sh = Image.new("RGBA", (256, 256), (0, 0, 0, 0))
    sw = fig.width * 0.62
    ImageDraw.Draw(sh).ellipse((128 - sw / 2, y + fig.height - 9, 128 + sw / 2, y + fig.height + 7), fill=(18, 48, 58, 70))
    out.alpha_composite(sh.filter(ImageFilter.GaussianBlur(4)))
    out.alpha_composite(fig, (x, max(0, y)))
    out.save(path)
    written.append(rel)


def sheet(written):
    cells = [w for w in written if w.startswith("Enemies/")]
    if not cells:
        return
    H = 190
    ims = []
    for rel in cells:
        im = Image.open(os.path.join(ART, rel)).convert("RGBA")
        im = trim(im)
        s = min(H / im.height, 1.0 * H / im.width * 1.4)
        ims.append(resize(im, im.width * s, im.height * s))
    cols = 12
    cw = max(i.width for i in ims) + 12
    rows = (len(ims) + cols - 1) // cols
    out = Image.new("RGBA", (cols * cw, rows * (H + 12)), (122, 196, 86, 255))
    for k, im in enumerate(ims):
        x, y = (k % cols) * cw, (k // cols) * (H + 12)
        out.alpha_composite(im, (x + (cw - im.width) // 2, y + H - im.height + 6))
    os.makedirs(os.path.dirname(SHEET), exist_ok=True)
    out.convert("RGB").save(SHEET)


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("ids", nargs="*")
    ap.add_argument("--sheet", action="store_true", help="a contact sheet of what was written (GPTImage/foes_jelly)")
    a = ap.parse_args()
    piv = load_pivots()
    rad = radii()
    have = {f[:-4] for f in os.listdir(SOURCE) if f.endswith(".png")}
    foes = a.ids or sorted(n for n in have if n in rad)
    written = []
    for foe in foes:
        pic = trim(Image.open(os.path.join(SOURCE, foe + ".png")).convert("RGBA"))
        body(piv, foe, "enemy_" + foe, pic, rad[foe], written)
        for v, (base, kind) in VARIANTS.items():
            if base != foe or v not in have:
                continue
            vp = trim(Image.open(os.path.join(SOURCE, v + ".png")).convert("RGBA"))
            if kind == "body":
                body(piv, foe, "enemy_" + v, vp, rad[foe], written)
            elif kind == "flat":
                flat(piv, foe, v, vp, written)
            else:
                wing(piv, foe, v, vp, written)
        wp = None
        if foe in WINGED and WINGED[foe] in have:
            wp = trim(Image.open(os.path.join(SOURCE, WINGED[foe] + ".png")).convert("RGBA"))
        icon(foe, pic, wp, rad[foe], written)
    with open(PIVOTS, "w", encoding="utf-8", newline="\n") as f:
        json.dump(piv, f, indent=1)
    print("wrote %d files for %d foes" % (len(written), len(foes)))
    if a.sheet:
        sheet(written)
        print("sheet:", SHEET)


if __name__ == "__main__":
    main()
