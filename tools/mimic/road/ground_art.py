"""Ground tiles for the scrolling road floor.
  python ground_art.py gen <theme> [road|side ...]   -> GPTImage/ground_tile/tile_<theme>_<kind>[_k].png (2 each)
  python ground_art.py seam <draft.png> <out.png>    -> the draft made exactly seamless: rolled by half, the cross
                                                        repainted through a mask (kept pixel-exact elsewhere)
Run from the project root; prints raw sizes (the proxy may answer in another orientation)."""
import glob, os, subprocess, sys, time
from PIL import Image, ImageDraw

G = "C:/Users/PC0129/.claude/plugins/cache/imba/imba-art-2d/0.6.1/skills/gpt-image/scripts/gpt_image.py"
TILES = {
    "castle": {
        "road": "the castle road's surface: dark purple-grey cobblestones, big rounded irregular stones of mixed sizes, "
                "only about three or four stones across the square, thin dark joints between them, a little moss in a "
                "few joints, fine painted detail on each stone",
        "side": "the ground beside the castle road: dark purple-green grass meadow, dense short grass painted as big "
                "soft clumps with a few darker blades, a few tiny red rose petals, fine painted detail",
    },
}
REF = "GPTImage/road_map/road_{}.png"
REFS = {"castle": "Assets/_Mimic/Art/Corridor/corridor_castle.png"}


def gen(theme, kinds):
    procs = []
    t0 = time.time()
    for kind in kinds:
        procs.append(subprocess.Popen(["python", G, "gen", "--preset", "ground_tile", "--ref", REFS[theme], "--n", "2",
                                       "--name", f"{theme}_{kind}", "--prompt", TILES[theme][kind] + "."],
                                      stdout=subprocess.PIPE, stderr=subprocess.STDOUT, text=True))
    for p in procs:
        print(p.communicate()[0].strip().splitlines()[-2:])
    for f in sorted(glob.glob(f"Temp/gpt_image_raw/tile_{theme}_*.png")):
        if os.path.getmtime(f) >= t0 - 1:
            print(os.path.basename(f), Image.open(f).size)


def wrap_strip(tile, horizontal):
    """1.5 periods of the tile along one axis (1536 x 1024 or 1024 x 1536, the proxy's own sizes, so nothing is
    resized), shifted so the tile's edge seam lands once, in the middle (canvas 768 = tile 0)."""
    w, h = tile.size
    if horizontal:
        c = Image.new("RGB", (w * 3 // 2, h))
        for x0 in (-w + w * 3 // 4, w * 3 // 4):
            c.paste(tile, (x0, 0))
    else:
        c = Image.new("RGB", (w, h * 3 // 2))
        for y0 in (-h + h * 3 // 4, h * 3 // 4):
            c.paste(tile, (0, y0))
    return c


def fix_seam(tile, horizontal, tmp, band):
    """Repaint the tile's edge seam along one axis through a mask; returns the tile, now seamless that way."""
    w, h = tile.size
    strip = wrap_strip(tile, horizontal)
    strip.save(tmp + "_strip.png")
    mask = Image.new("RGBA", strip.size, (255, 255, 255, 255))
    d = ImageDraw.Draw(mask)
    if horizontal:
        d.rectangle([w * 3 // 4 - band // 2, 0, w * 3 // 4 + band // 2, h], fill=(0, 0, 0, 0))
    else:
        d.rectangle([0, h * 3 // 4 - band // 2, w, h * 3 // 4 + band // 2], fill=(0, 0, 0, 0))
    mask.save(tmp + "_mask.png")
    t0 = time.time()
    name = os.path.basename(tmp) + ("_h" if horizontal else "_v")
    r = subprocess.run(["python", G, "edit", "--image", tmp + "_strip.png", "--mask", tmp + "_mask.png", "--feather", "20",
                        "--out-dir", os.path.dirname(tmp) or ".", "--name", name,
                        "--prompt", "This top-down ground texture has one straight seam line through the middle where "
                        "its pattern does not line up. Repaint that line so the pattern flows on naturally across it "
                        "with no line: the same stones / ground, same scale, colours and style. Keep everything else "
                        "identical."], capture_output=True, text=True)
    print((r.stdout + r.stderr).strip().splitlines()[-1:])
    raw = [f for f in glob.glob(f"Temp/gpt_image_raw/img_{name}_*.png") if os.path.getmtime(f) >= t0 - 1]
    print("raw", [Image.open(f).size for f in raw], "strip", strip.size)
    fixed = Image.open(os.path.join(os.path.dirname(tmp) or ".", f"img_{name}.png")).convert("RGB")
    # A period from a quarter in: the tile rolled by half (still periodic), the repaired seam in its middle.
    return fixed.crop((w // 4, 0, w // 4 + w, h)) if horizontal else fixed.crop((0, h // 4, w, h // 4 + h))


def seam(src, out, band=140):
    tile = Image.open(src).convert("RGB")
    assert tile.size == (1024, 1024), tile.size
    tmp = os.path.splitext(out)[0]
    tile = fix_seam(tile, True, tmp, band)
    tile = fix_seam(tile, False, tmp, band)
    tile.save(out)
    prev = Image.new("RGB", (2048, 2048))
    for dx in (0, 1024):
        for dy in (0, 1024):
            prev.paste(tile, (dx, dy))
    prev.resize((1024, 1024)).save(tmp + "_2x2.png")
    print("seamless", out)


if __name__ == "__main__":
    if sys.argv[1] == "gen":
        gen(sys.argv[2], sys.argv[3:] or ["road", "side"])
    else:
        seam(sys.argv[2], sys.argv[3])
