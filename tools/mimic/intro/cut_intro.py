"""Cut the first-launch intro comic (intro_comic.png, one 6-panel page) into the sprites the intro plays.

    python tools/mimic/intro/cut_intro.py [--out dir] [--sheet out.png]

Writes Assets/_Mimic/Art/Intro/:
  intro_p{N}.png       panel N, the white page around its rounded black border made transparent
  intro_p{N}_blur.png  a small blurred copy, stretched behind the panel to fill a tall screen
  intro_p{N}_{bit}.png a piece of the panel's own art (a speech bubble, alert strokes, a mark) cut out
                       on its ink outline, laid exactly over itself in the prefab so it can punch / breathe
and prints where each panel sits on the page and each bit in its panel (top-left, y down, source px):
the prefab's slots and bit positions use these numbers.

A bit is never removed from its panel: it only ever grows over its own copy, so no hole is painted.
If the comic is redrawn, fix PANELS (the gutters move) and the BITS boxes, re-run, and re-place the
bits in UIRoot.prefab (Intro/.../Panels).
"""
import json
import sys
from pathlib import Path

import numpy as np
from PIL import Image, ImageFilter

ROOT = Path(__file__).resolve().parents[3]
SRC = Path(__file__).with_name("intro_comic.png")
OUT = ROOT / "Assets/_Mimic/Art/Intro"

# Panel boxes on the page, inclusive (x0, y0, x1, y1): the dark border's outer edge.
PANELS = {
    1: (9, 8, 592, 329),
    2: (605, 8, 1189, 329),
    3: (9, 339, 532, 639),
    4: (9, 650, 532, 863),
    5: (544, 339, 1189, 863),
    6: (10, 873, 1189, 1304),
}

# Bits per panel: name -> (box in panel px (x0, y0, x1, y1), fill). "white" / "yellow": the bit is every
# pixel the box's edge cannot reach without crossing ink, kept where it touches its fill colour (a bubble with
# its letters). "pale" (light yellow) / "bright" (white): the fill colour itself grown by 2 px, for strokes
# whose thin outline has gaps.
BITS = {
    1: {"zz": ((380, 30, 482, 122), "white")},
    2: {"alert": ((218, 118, 308, 204), "white"), "alert2": ((326, 56, 392, 114), "pale")},
    3: {"crown": ((64, 16, 162, 92), "pale"), "huh": ((368, 0, 512, 136), "white")},
    4: {"anger": ((30, 4, 146, 112), "white")},
    5: {"alertL": ((48, 14, 144, 112), "pale"), "alertR": ((504, 26, 596, 112), "pale")},
    6: {"shout": ((624, 2, 844, 172), "white"), "sweat1": ((834, 54, 896, 116), "bright"),
        "sweat2": ((1090, 96, 1156, 156), "bright")},
}

INK = 50           # luminance under this is outline ink (the walls' mortar sits at 60-90)
BORDER = np.array([20, 20, 24], np.float32)
OUTLINE = 6        # px of ink kept around a bubble's fill
BLUR_WIDTH = 96    # px wide; drawn many times larger, so it only has to carry colour


def grow(seed, allowed):
    """Pixels of `allowed` connected (4-way) to `seed`."""
    out = seed & allowed
    while True:
        g = out.copy()
        g[1:, :] |= out[:-1, :]
        g[:-1, :] |= out[1:, :]
        g[:, 1:] |= out[:, :-1]
        g[:, :-1] |= out[:, 1:]
        g &= allowed
        if (g == out).all():
            return out
        out = g


def edge(shape):
    e = np.zeros(shape, bool)
    e[0, :] = e[-1, :] = e[:, 0] = e[:, -1] = True
    return e


def dilate(m, n=1):
    for _ in range(n):
        g = m.copy()
        g[1:, :] |= m[:-1, :]
        g[:-1, :] |= m[1:, :]
        g[:, 1:] |= m[:, :-1]
        g[:, :-1] |= m[:, 1:]
        m = g
    return m


def cut_panel(page, box):
    """The panel with the page white outside its border made transparent (edge pixels un-blended)."""
    x0, y0, x1, y1 = box
    a = np.asarray(page.crop((x0 - 2, y0 - 2, x1 + 3, y1 + 3)), np.float32)
    lum = a.mean(axis=2)
    outside = grow(edge(lum.shape), lum > 200)
    band = dilate(outside) & ~outside
    alpha = np.ones(lum.shape, np.float32)
    alpha[outside] = 0
    alpha[band] = np.clip((255 - lum[band]) / (255 - BORDER.mean()), 0, 1)
    rgb = a.copy()
    rgb[band | outside] = BORDER
    img = Image.fromarray(np.dstack([rgb, alpha * 255]).round().clip(0, 255).astype(np.uint8), "RGBA")
    bb = img.getbbox()
    return img.crop(bb), (x0 - 2 + bb[0], y0 - 2 + bb[1])


def fill_test(a, kind):
    r, g, b = a[..., 0], a[..., 1], a[..., 2]
    if kind == "white":
        return (a.min(axis=2) > 215)
    if kind == "yellow":
        return (r > 215) & (g > 180) & (b < 140)
    if kind == "pale":
        return (r > 200) & (g > 170) & (b < 190) & (r - b > 60)
    if kind == "bright":
        return a.min(axis=2) > 200
    raise ValueError(kind)


def cut_bit(panel, box, kind):
    """The bit inside `box` of the panel, transparent elsewhere, and its top-left in panel px."""
    x0, y0, x1, y1 = box
    rgba = np.asarray(panel.crop((x0, y0, x1, y1)), np.float32)
    a = rgba[..., :3]
    lum = a.mean(axis=2)
    ink = lum < INK
    reached = grow(edge(lum.shape) & ~ink, ~ink)
    inside = ~reached
    if kind in ("pale", "bright"):
        keep = dilate(fill_test(a, kind), 2)
    else:
        # the pieces of `inside` that hold the fill, then only the ink near it: the outline and the letters
        # stay, a line of something else running off the outline (a lid, the panel border) is cut short
        fill = fill_test(a, kind) & inside
        keep = grow(fill, inside)
        body = grow(fill, keep & ~ink)
        solid = ~grow(edge(lum.shape) & ~body, ~body)
        keep &= dilate(solid, OUTLINE)
    # the outline's soft outer edge: one ring, half covered
    ring = dilate(keep) & ~keep
    alpha = np.where(keep, 1.0, np.where(ring, 0.5, 0.0)) * (rgba[..., 3] / 255)
    img = Image.fromarray(np.dstack([a, alpha * 255]).round().clip(0, 255).astype(np.uint8), "RGBA")
    bb = img.getbbox()
    if bb is None:
        raise SystemExit(f"bit in {box} found nothing")
    return img.crop(bb), (x0 + bb[0], y0 + bb[1])


def main():
    out_dir = Path(sys.argv[sys.argv.index("--out") + 1]) if "--out" in sys.argv else OUT
    page = Image.open(SRC).convert("RGB")
    out_dir.mkdir(parents=True, exist_ok=True)
    layout = {"page": list(page.size), "panels": {}}
    sheet_parts = []
    for n, box in PANELS.items():
        img, at = cut_panel(page, box)
        img.save(out_dir / f"intro_p{n}.png")
        h = round(BLUR_WIDTH * img.height / img.width)
        img.convert("RGB").resize((BLUR_WIDTH, h), Image.LANCZOS).filter(ImageFilter.GaussianBlur(3)) \
            .save(out_dir / f"intro_p{n}_blur.png")
        entry = {"at": list(at), "size": list(img.size), "bits": {}}
        for name, (bbox, kind) in BITS.get(n, {}).items():
            bit, bat = cut_bit(img, bbox, kind)
            bit.save(out_dir / f"intro_p{n}_{name}.png")
            entry["bits"][name] = {"at": list(bat), "size": list(bit.size)}
            sheet_parts.append((f"p{n}_{name}", bit))
        layout["panels"][str(n)] = entry
    print(json.dumps(layout, indent=1))
    if "--sheet" in sys.argv:
        out = Path(sys.argv[sys.argv.index("--sheet") + 1])
        w = sum(b.width + 12 for _, b in sheet_parts)
        hgt = max(b.height for _, b in sheet_parts)
        sheet = Image.new("RGBA", (w, hgt), (255, 0, 255, 255))
        x = 0
        for _, b in sheet_parts:
            sheet.alpha_composite(b, (x, 0))
            x += b.width + 12
        sheet.save(out)


if __name__ == "__main__":
    main()
