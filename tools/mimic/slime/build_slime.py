"""The slime fight's own sprites (2026-12-15, third person): cut and clean the gpt-image drafts into game sprites.

    python tools/mimic/slime/build_slime.py            # build every piece into Assets/_Mimic/Art/Slime/
    python tools/mimic/slime/build_slime.py --preview  # also write a sheet of the results to GPTImage/fight_slime/

The drafts come from the gpt-image skill, preset `fight_slime` (.claude/gpt-image/presets/fight_slime.json, refs =
the approved concept GPTImage/ui_concept/img_sl2_fight.png); DRAFTS below names the one each piece is cut from. The
model paints "jelly" half see-through, so a board's middle is rebuilt here: the draft keeps its outline, rim and
highlight down to RIM_DEPTH from the outer edge, and everything deeper is one flat colour (a 9-slice's middle must be
flat, or it smears when stretched), all made fully opaque.

Every sprite is drawn at 2x its logical size (PPU 200, as the bake's) and gets its .meta from here: a GUID derived
from its name (a rebuild keeps every reference), its pivot and its 9-slice border. MimicArtPostprocessor leaves
Art/Slime/ alone (no art_pivots.json entry), and TextureOverrides ships it as drawn.
"""
import hashlib
import os
import re
import sys

import numpy as np
from PIL import Image
import cv2

REPO = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", "..", ".."))
DRAFTS = os.path.join(REPO, "GPTImage", "fight_slime")
OUT = os.path.join(REPO, "Assets", "_Mimic", "Art", "Slime")
META_TEMPLATE = os.path.join(REPO, "Assets", "_Mimic", "Art", "Mimic", "socket.png.meta")
HERO = os.path.join(REPO, "Assets", "_Mimic", "Art", "Menu", "hero_slime_back.png")

# One belly cell, baked (ItemView.BakedCell 88 logical px) at 2x.
CELL = 176
# The empty slots and the closed ones are this much of the cell, so a gap of the board shows between them (concept).
SLOT = 160

# Flat colours (the concept's, GPTImage/ui_concept/img_sl2_fight.png).
BOARD_FILL = (170, 229, 253)
CLOSED_FILL = (61, 118, 157)
WELL_FILL = (14, 84, 86)


def draft(name):
    return Image.open(os.path.join(DRAFTS, name)).convert("RGBA")


def shape_mask(a, cut=40):
    """Inside the piece: everything not reachable from the image's border through near-empty pixels."""
    empty = (a < cut).astype(np.uint8)
    _, lab = cv2.connectedComponents(empty, connectivity=4)
    border = set(np.unique(np.concatenate([lab[0], lab[-1], lab[:, 0], lab[:, -1]]))) - {0}
    outside = np.isin(lab, list(border))
    return ~outside


def flatten(img, rim_depth, fill, blend=None):
    """Keep the draft down to rim_depth px from the shape's edge, a flat fill deeper; the shape fully opaque. The
    draft is padded first: a trimmed piece touches the image's edge, and the distance must still be measured to it."""
    pad = 4
    padded = Image.new("RGBA", (img.width + 2 * pad, img.height + 2 * pad), (0, 0, 0, 0))
    padded.paste(img, (pad, pad))
    a = np.asarray(padded).astype(np.float32) / 255.0
    inside = shape_mask((a[..., 3] * 255).astype(np.uint8))
    dist = cv2.distanceTransform(inside.astype(np.uint8), cv2.DIST_L2, 5)
    blend = blend or max(2.0, rim_depth * 0.25)
    t = np.clip((dist - (rim_depth - blend)) / blend, 0.0, 1.0)[..., None]
    t = t * t * (3 - 2 * t)
    rgb, al = a[..., :3], a[..., 3:]
    f = np.array(fill, np.float32)[None, None, :] / 255.0
    over = rgb * al + f * (1 - al)            # the draft composited over the fill: no see-through middle
    out_rgb = over * (1 - t) + f * t
    # the outer edge keeps the draft's own soft alpha; the inside is opaque
    edge = np.clip(dist / 3.0, 0.0, 1.0)[..., None]
    out_a = np.where(inside[..., None], np.maximum(al, edge), al * 0)
    out = np.concatenate([out_rgb, out_a], axis=2)
    out = Image.fromarray((np.clip(out, 0, 1) * 255 + 0.5).astype(np.uint8), "RGBA")
    return out.crop((pad, pad, out.width - pad, out.height - pad))


def trim(img):
    return img.crop(img.getbbox())


def fit(img, w, h):
    return img.resize((w, h), Image.LANCZOS)


def on_canvas(img, side):
    c = Image.new("RGBA", (side, side), (0, 0, 0, 0))
    c.alpha_composite(img, ((side - img.width) // 2, (side - img.height) // 2))
    return c


def write(img, name, border=(0, 0, 0, 0), pivot=(0.5, 0.5)):
    os.makedirs(OUT, exist_ok=True)
    dst = os.path.join(OUT, name + ".png")
    img.save(dst)
    with open(META_TEMPLATE, encoding="utf-8") as fh:
        t = fh.read()
    guid = hashlib.md5(("mimic-slime-fight/" + name).encode()).hexdigest()
    t = re.sub(r"^guid: [0-9a-f]+", "guid: " + guid, t, flags=re.M)
    t = re.sub(r"spriteBorder: \{[^}]*\}", "spriteBorder: {x: %d, y: %d, z: %d, w: %d}" % border, t)
    t = re.sub(r"spritePixelsToUnits: [\d.]+", "spritePixelsToUnits: 200", t)
    t = re.sub(r"spriteMeshType: \d", "spriteMeshType: 0", t)
    t = re.sub(r"alignment: \d+", "alignment: 9", t)
    t = re.sub(r"spritePivot: \{[^}]*\}", "spritePivot: {x: %g, y: %g}" % pivot, t)
    t = re.sub(r"spriteID: [0-9a-f]+", "spriteID: " + guid[:16] + "0800000000000000", t)
    with open(dst + ".meta", "w", encoding="utf-8", newline="\n") as fh:
        fh.write(t)
    print("wrote", os.path.relpath(dst, REPO), img.size, "border", border, "pivot", pivot, "guid", guid)
    return img


def hero():
    """The menu's slime (hero_slime_back.png, cut from the concept) split into its body and its floor shadow: the
    body squashes about its feet in a fight while the shadow stays on the floor."""
    a = np.asarray(Image.open(HERO).convert("RGBA")).copy()
    h = a.shape[0]
    # The shadow is a soft dark ellipse (alpha <= ~125) under the body (opaque); it only lies below row 355.
    rows = np.arange(h)[:, None]
    soft = (a[..., 3] < 150) & (rows > 355)
    body = a.copy()
    body[soft] = 0
    shadow = np.zeros_like(a)
    shadow[soft] = a[soft]
    shadow[..., :3] = 0                       # tinted in the prefab
    b = trim(Image.fromarray(body, "RGBA"))
    write(b, "slime_back", pivot=(0.5, 0.0))
    # the shadow: the ellipse as drawn, with the body's footprint filled so it reads as one ellipse under it
    s = Image.fromarray(shadow, "RGBA")
    bbox = s.getbbox()
    s = s.crop(bbox)
    sa = np.asarray(s).copy()
    w, hh = s.size
    yy, xx = np.mgrid[0:hh, 0:w]
    ell = ((xx - w / 2) / (w / 2)) ** 2 + ((yy - hh / 2) / (hh / 2)) ** 2
    peak = sa[..., 3].max()
    filled = np.clip((1 - ell) * 2.2, 0, 1) * peak
    sa[..., 3] = np.maximum(sa[..., 3], filled.astype(np.uint8))
    write(Image.fromarray(sa, "RGBA"), "slime_shadow")


def board():
    """The jelly board round the belly's grid: 9-sliced; ChestView sizes it to the grid plus BellyFrame.BoardRim."""
    img = trim(draft("fs_belly_panel.png"))
    # the draft's corner radius is ~200 px of its 1536 width; at 2x the concept's corner is ~56 px
    k = 0.3
    img = fit(img, int(img.width * k), int(img.height * k))
    img = flatten(img, rim_depth=34, fill=BOARD_FILL, blend=10)
    write(img, "board", border=(72, 72, 72, 72))


def cells():
    slot = flatten(trim(draft("fs_cell_open.png")), rim_depth=300, fill=(97, 181, 226), blend=120)
    slot = fit(slot, SLOT, SLOT)
    # cells are pivoted on their top-left corner, as the bake's socket / cell_locked / cell_plank were
    write(on_canvas(slot, CELL), "cell_open", pivot=(0.0, 1.0))
    closed = flatten(trim(draft("fs_cell_closed.png")), rim_depth=150, fill=CLOSED_FILL, blend=60)
    closed = fit(closed, SLOT, SLOT)
    plank = write(on_canvas(closed, CELL), "cell_closed", pivot=(0.0, 1.0))
    # The lock (CellUnlockFx redraws cell_locked from these two parts: the shackle pivoted on the foot of its right
    # leg, the body on its centre; LOCK_* below are those points in a cell, logical px from its top-left).
    lock = trim(draft("fs_lock.png"))
    a = np.asarray(lock)
    # the body's top: the first row (from the bottom half up) where the opaque run is wider than 80% of the lock
    wide = (a[..., 3] > 128).sum(axis=1) > 0.8 * lock.width
    body_top = int(np.argmax(wide))
    lw = 64                                    # the lock's width at 2x (32 logical px)
    s = lw / lock.width
    lock = fit(lock, lw, int(lock.height * s))
    body_top = int(body_top * s)
    shackle = lock.crop((0, 0, lw, body_top + 4))
    body = lock.crop((0, body_top, lw, lock.height))
    # in a cell: the body centred at x 44, its centre at y 56 (logical); the shackle stands on it
    bx, by = 44.0, 56.0
    body_h = body.height / 2.0
    body_top_y = by - body_h / 2.0
    # shackle pivot: the foot of its right leg (82% across), FOOT px over its bottom row (it overlaps the body by 4)
    leg, foot = 0.82, 4
    write(shackle, "lock_shackle", pivot=(leg, foot / shackle.height))
    write(body, "lock_body")
    locked = plank.copy()
    cx, cy = int(round(bx * 2 - lw / 2)), int(round(body_top_y * 2))
    sy = cy - shackle.height + 4
    locked.alpha_composite(body, (cx, cy))
    locked.alpha_composite(shackle, (cx, sy))
    write(locked, "cell_locked", pivot=(0.0, 1.0))
    hinge = ((cx + leg * lw) / 2.0, (sy + shackle.height - foot) / 2.0)
    centre = ((cx + body.width / 2.0) / 2.0, (cy + body.height / 2.0) / 2.0)
    print("CellUnlockFx: _hingeAt = (%.2f, %.2f), _bodyAt = (%.2f, %.2f)" % (hinge + centre))


def tray():
    """The tray, the shelf and the stats strip: a teal frame round a dark well, the frame the whole sprite, pivoted on
    its top centre (SpriteFit.Board). BellyFrame insets the tray's cells 14 logical from the frame's edge on every
    side (TrayWellSide / Top / Bottom): at 2x a 28 px frame, which the border covers."""
    img = trim(draft("fs_tray_panel_2.png"))
    k = 0.42
    img = fit(img, int(img.width * k), int(img.height * k))
    img = flatten(img, rim_depth=28, fill=WELL_FILL, blend=8)
    write(img, "tray_panel", border=(60, 60, 60, 60), pivot=(0.5, 1.0))


def ground():
    """A white square the prefab tints: the flat ground behind the belly and the tray."""
    write(Image.new("RGBA", (8, 8), (255, 255, 255, 255)), "ground")


def preview():
    names = ["slime_back", "slime_shadow", "board", "cell_open", "cell_closed", "cell_locked", "lock_shackle",
             "lock_body", "tray_panel"]
    ims = [Image.open(os.path.join(OUT, n + ".png")) for n in names]
    W = 1400
    x = y = row = 0
    pos = []
    for im in ims:
        if x + im.width > W:
            x, y, row = 0, y + row + 10, 0
        pos.append((x, y))
        x += im.width + 10
        row = max(row, im.height)
    sheet = Image.new("RGBA", (W, y + row), (36, 29, 58, 255))
    for im, p in zip(ims, pos):
        sheet.alpha_composite(im, p)
    dst = os.path.join(DRAFTS, "_built.png")
    sheet.save(dst)
    print("preview", dst)


if __name__ == "__main__":
    hero()
    board()
    cells()
    tray()
    ground()
    if "--preview" in sys.argv:
        preview()
