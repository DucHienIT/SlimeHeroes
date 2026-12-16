"""Install one chapter's road map (the castle's recipe):
  python chapter_install.py <theme> <base draft stem> [side_dark]
- the far base -> Assets/_Mimic/Art/Corridor/corridor_<theme>.png (+ the bake's copy for the first four themes)
- props: cropped, <= 1024 px, .meta (PPU 100, pivot on the base's middle) -> Art/Corridor/Props/<theme>/
- ground tiles (GPTImage/ground_tile/seam/<theme>_<road|side>.png, already seamless) -> Art/Corridor/Ground/
- CorridorTheme_<theme>.asset: _props (lanes, heights, outs), _roadHalf, ground tiles, tint, haze (measured)
Run from the project root."""
import hashlib, re, shutil, subprocess, sys
from pathlib import Path
import numpy as np
from PIL import Image

sys.path.insert(0, str(Path(__file__).parent))
from chapters import SPEC  # noqa: E402

KX, MAXPX, PAD = 0.55, 1024, 4
TALL = {"crystal": 190, "rock": 160, "mausoleum": 220, "pillar": 240, "obelisk": 280, "rib": 260, "skull": 150,
        "icerock": 260, "totem": 280, "reeds": 200, "lantern": 200, "lanternpost": 260, "fence": 160}
SMALL = {"rocks": 45, "gems": 40, "ore": 40, "bones": 35, "urn": 50, "candles": 45, "gold": 40, "shield": 45,
         "lavarock": 40, "bone": 35, "drift": 50, "shards": 40, "stone": 40, "log": 45, "mossrock": 40, "mushrooms": 45,
         "pumpkin": 45, "grave": 50, "tombstone": 70, "bluemush": 45, "orangemush": 45}
TEMPLATE = Path("Assets/_Mimic/Art/Corridor/Near/near_castle.png.meta").read_text(encoding="utf-8")
GROUND = Path("Assets/_Mimic/Art/Corridor/Ground/castle_road.png.meta").read_text(encoding="utf-8")


def md5(s):
    return hashlib.md5(s.encode()).hexdigest()


def sprite_meta(guid, pivot_y, sprite_id):
    m = TEMPLATE.replace("guid: 49ed7059ee8bfd48607dc6f862d48866", f"guid: {guid}")
    for a, b in [("  spritePivot: {x: 0.5, y: 1}", f"  spritePivot: {{x: 0.5, y: {pivot_y:.4f}}}"),
                 ("  spritePixelsToUnits: 150", "  spritePixelsToUnits: 100"), ("  spriteMeshType: 1", "  spriteMeshType: 0"),
                 ("    spriteID: 5e97eb03825dee720800000000000000", f"    spriteID: {sprite_id}")]:
        assert m.count(a) == 1, a
        m = m.replace(a, b)
    return m


def props(theme):
    s = SPEC[theme]
    out = Path(f"Assets/_Mimic/Art/Corridor/Props/{theme}")
    out.mkdir(parents=True, exist_ok=True)
    rows = ["  _props:"]
    for lane, key in ((1, "tall"), (0, "small")):
        for name, _ in s[key]:
            im = Image.open(f"GPTImage/road_props/prop_{theme}_{name}.png").convert("RGBA")
            im = im.crop(im.getchannel("A").point(lambda a: 255 if a > 8 else 0).getbbox())
            k = min(1.0, (MAXPX - 2 * PAD) / max(im.size))
            im = im.resize((max(1, round(im.width * k)), max(1, round(im.height * k))), Image.LANCZOS)
            canvas = Image.new("RGBA", (im.width + 2 * PAD, im.height + 2 * PAD), (0, 0, 0, 0))
            canvas.alpha_composite(im, (PAD, PAD))
            rel = f"Art/Corridor/Props/{theme}/prop_{theme}_{name}"
            png = Path("Assets/_Mimic") / (rel + ".png")
            canvas.save(png, optimize=True)
            guid = md5(rel)
            (png.parent / (png.name + ".meta")).write_text(sprite_meta(guid, PAD / canvas.height, md5(rel + "#sprite")),
                                                           encoding="utf-8", newline="\n")
            aspect = canvas.width / canvas.height
            if lane == 1:
                height = TALL.get(name, 320)
                lo = max(320, round(0.5 * height * aspect * 0.6 / KX + 15))
                hi = lo + 480
            else:
                height, lo, hi = SMALL.get(name, 55), 30, 300
            rows += [f"  - Sprite: {{fileID: 21300000, guid: {guid}, type: 3}}", f"    Height: {height}",
                     f"    Out: {{x: {lo}, y: {hi}}}", f"    Lane: {lane}"]
            print(f"  {name:12} lane {lane} {canvas.size} h {height} out {lo}..{hi}")
    return rows


def tiles(theme, side_dark):
    guids = {}
    for kind in ("road", "side"):
        rel = f"Art/Corridor/Ground/{theme}_{kind}"
        im = Image.open(f"GPTImage/ground_tile/seam/{theme}_{kind}.png").convert("RGB")
        if kind == "side" and side_dark != 1.0:
            im = Image.fromarray(np.clip(np.asarray(im).astype(float) * side_dark, 0, 255).astype(np.uint8))
        im.save(f"Assets/_Mimic/{rel}.png", optimize=True)
        guids[kind] = md5(rel)
        Path(f"Assets/_Mimic/{rel}.png.meta").write_text(
            GROUND.replace("guid: 8f96e43f4d2eccc166120a799ba0b765", f"guid: {guids[kind]}"), encoding="utf-8", newline="\n")
    return guids


def haze(theme):
    pic = np.asarray(Image.open(f"Assets/_Mimic/Art/Corridor/corridor_{theme}.png").convert("RGB")).astype(float) / 255
    far = np.concatenate([pic[430:470, 0:600].reshape(-1, 3), pic[430:470, 1000:1600].reshape(-1, 3)]).mean(0)
    return far


def theme_asset(theme, rows, guids, far):
    p = Path(f"Assets/_Mimic/Prefabs/Battle/Data/CorridorTheme_{theme}.asset")
    s = p.read_text(encoding="utf-8")
    s = re.sub(r"  _props:\n(  [ -].*\n)*", "", s)
    s = re.sub(r"  _(roadHalf|groundRoad|groundSide|roadTile|sideTile|groundTint|groundHaze): .*\n", "", s)
    s = s.rstrip("\n") + "\n" + "\n".join(rows) + "\n" + "\n".join([
        "  _roadHalf: 130",
        f"  _groundRoad: {{fileID: 2800000, guid: {guids['road']}, type: 3}}",
        f"  _groundSide: {{fileID: 2800000, guid: {guids['side']}, type: 3}}",
        "  _roadTile: 270", "  _sideTile: 360", "  _groundTint: {r: 1, g: 1, b: 1, a: 1}",
        f"  _groundHaze: {{r: {far[0]:.3f}, g: {far[1]:.3f}, b: {far[2]:.3f}, a: 0.45}}"]) + "\n"
    p.write_text(s, encoding="utf-8", newline="\n")


if __name__ == "__main__":
    theme, base = sys.argv[1], sys.argv[2]
    side_dark = float(sys.argv[3]) if len(sys.argv) > 3 else 0.85
    im = Image.open(f"GPTImage/road_map/{base}.png").convert("RGBA")
    assert im.size == (1600, 1096), im.size
    im.save(f"Assets/_Mimic/Art/Corridor/corridor_{theme}.png", optimize=True)
    if theme in ("dungeon", "mine", "tomb", "lair"):
        shutil.copy(f"Assets/_Mimic/Art/Corridor/corridor_{theme}.png", f"tools/mimic/bake/source/corridor/corridor_{theme}.png")
    print(theme, "base", base)
    rows = props(theme)
    guids = tiles(theme, side_dark)
    theme_asset(theme, rows, guids, haze(theme))
    print(theme, "installed")
