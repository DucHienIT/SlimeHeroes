"""The belly blocks of the item set of 2026-12-15: one per role (type) and footprint, in the role's colour.

    python tools/mimic/items_art/blocks.py             # a block for every item that lacks one
    python tools/mimic/items_art/blocks.py --recolour  # every role's blocks again in HEX, in place (GUIDs kept)

Art/Items/block_<role>_<footprint>.png, <role> the item's type (ItemTags) in lower case. The roles took colours blocks
already had (MimicCatalogBuilder.TypeHex), so a block already in that colour (OLD_TAG: its name before) is renamed in
place (its .meta and GUID kept); a footprint no block of that colour has is that footprint's block recoloured from
another colour (hue and shading moved onto the role's colour, a new .meta copied from the source's with a new GUID).
New blocks also need a row in Art/art_pivots.json (copy one of the same footprint). Then
Art/item_sprites.json points every item at its type's block. Run it after a type or a shape changes, then in Unity:
Tools > Mimic > Art Tables > Refresh Belly Art.
"""
import colorsys
import hashlib
import json
import os
import re

from PIL import Image

REPO = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", "..", ".."))
ART = os.path.join(REPO, "Assets", "_Mimic", "Art")
ITEMS = os.path.join(ART, "Items")
ITEMS_ASSET = os.path.join(REPO, "Assets", "_Mimic", "Data", "Items.asset")

TYPES = ["warrior", "ranger", "mage", "guardian", "healer", "treasure"]
# The names the blocks of each role's colour had before (tried in order), and the colour (MimicCatalogBuilder.TypeHex).
OLD_TAG = {"warrior": ["heal"], "ranger": ["toxic", "ranged"], "mage": ["storm", "magic"], "guardian": ["ice", "melee"],
           "healer": ["goo", "boost"], "treasure": ["gold", "resource"]}
# Redesigned on 2026-12-17 (the user's call, with the blocks brought back): one hue each round the wheel, none blue so
# no block sinks into the slime's light-blue jelly (guardian was #3d85c6), and treasure an amber, not a dull brown
# (#9c6438). Before: warrior #e06666, ranger #5cb848, mage #9b6ad8, healer #d0559e. Keep MimicPalette._itemTypes and
# MimicCatalogBuilder.TypeHex in step.
HEX = {"warrior": "#e5483f", "ranger": "#4cb944", "mage": "#9257de", "guardian": "#1fa597", "healer": "#ee6aa8",
       "treasure": "#f39a2b"}


def rgb(h):
    h = h.lstrip("#")
    return tuple(int(h[i:i + 2], 16) / 255 for i in (0, 2, 4))


def item_types():
    """id -> type name, from Items.asset (one type bit an item)."""
    out, cur = {}, None
    for line in open(ITEMS_ASSET, encoding="utf-8"):
        m = re.match(r"^  - Id: (\S+)", line)
        if m:
            cur = m.group(1)
            continue
        m = re.match(r"^    Tags: (\d+)", line)
        if m and cur:
            bits = int(m.group(1))
            out[cur] = TYPES[(bits & -bits).bit_length() - 1]
            cur = None
    return out


def base_colour(im):
    """The block's face colour: the most common opaque colour."""
    px = [p[:3] for p in im.getdata() if p[3] > 250]
    counts = {}
    for p in px:
        counts[p] = counts.get(p, 0) + 1
    return max(counts, key=counts.get)


def recolour(src, target):
    im = Image.open(src).convert("RGBA")
    sh, ss, sv = colorsys.rgb_to_hsv(*[c / 255 for c in base_colour(im)])
    th, ts, tv = colorsys.rgb_to_hsv(*rgb(target))
    out = Image.new("RGBA", im.size)
    data = []
    for r, g, b, a in im.getdata():
        if a == 0:
            data.append((0, 0, 0, 0))
            continue
        h, s, v = colorsys.rgb_to_hsv(r / 255, g / 255, b / 255)
        s2 = min(1.0, s * (ts / ss if ss > 0 else 1))
        v2 = min(1.0, v * (tv / sv if sv > 0 else 1))
        rr, gg, bb = colorsys.hsv_to_rgb(th, s2, v2)
        data.append((round(rr * 255), round(gg * 255), round(bb * 255), a))
    out.putdata(data)
    return out


def new_meta(src_meta, dst_meta, name):
    guid = hashlib.md5(("mimic-block-" + name).encode()).hexdigest()
    s = open(src_meta, encoding="utf-8").read()
    s = re.sub(r"^guid: [0-9a-f]{32}", "guid: " + guid, s, flags=re.M)
    open(dst_meta, "w", encoding="utf-8", newline="").write(s)


def recolour_all():
    """Every block_<role>_*.png recoloured to its role's HEX where it is in it, its .meta untouched."""
    n = 0
    for f in sorted(os.listdir(ITEMS)):
        m = re.match(r"block_([a-z]+)_.*\.png$", f)
        if not m or m.group(1) not in HEX:
            continue
        path = os.path.join(ITEMS, f)
        target = tuple(round(c * 255) for c in rgb(HEX[m.group(1)]))
        if base_colour(Image.open(path).convert("RGBA")) == target:
            continue
        recolour(path, HEX[m.group(1)]).save(path)
        n += 1
        print("recoloured", f, HEX[m.group(1)])
    print(n, "blocks recoloured")


def main():
    types = item_types()
    sprites_path = os.path.join(ART, "item_sprites.json")
    sprites = json.load(open(sprites_path, encoding="utf-8"))
    rows = {r["id"]: r for r in sprites["items"]}
    missing = [i for i in types if i not in rows]
    assert not missing, "no item_sprites.json row (its shape and turn) for " + ", ".join(missing)
    for id, t in types.items():
        row = rows[id]
        key = row["shape"][len("shape_"):]
        name = "block_%s_%s" % (t, key)
        dst = os.path.join(ITEMS, name + ".png")
        if not os.path.exists(dst):
            olds = [os.path.join(ITEMS, "block_%s_%s.png" % (o, key)) for o in OLD_TAG[t]]
            old = next((o for o in olds if os.path.exists(o)), "")
            if old:
                os.rename(old, dst)
                os.rename(old + ".meta", dst + ".meta")
                print("renamed", os.path.basename(old), "->", name)
            else:
                srcs = sorted(f for f in os.listdir(ITEMS) if re.match(r"block_[a-z]+_%s\.png$" % re.escape(key), f))
                assert srcs, "no block of footprint " + key + " to recolour"
                src = os.path.join(ITEMS, srcs[0])
                recolour(src, HEX[t]).save(dst)
                new_meta(src + ".meta", dst + ".meta", name)
                print("recoloured", srcs[0], "->", name)
        row["block"] = name
        row["art"] = "item_%s_art" % id
    sprites["items"] = [rows[i] for i in types]
    json.dump(sprites, open(sprites_path, "w", encoding="utf-8", newline="\n"), indent=1)
    print("item_sprites.json:", len(types), "items")


if __name__ == "__main__":
    import sys
    recolour_all() if "--recolour" in sys.argv else main()
