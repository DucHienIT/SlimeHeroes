"""Install a chapter's roadside props (GPTImage/road_props/prop_<theme>_<name>.png) into
Assets/_Mimic/Art/Corridor/Props/<theme>/ and write their CorridorTheme _props YAML.
Each is cropped to the object (+4 px), scaled to at most 512 px, written with a hand-made .meta (PPU 100, pivot on the
base's middle, tight mesh, GUID = md5 of its Art path like the near floors).
Height (logical px at perspective 1) and the base's share of the width (how much of it touches the ground) are per
prop below; Out (sim units outside the floor's edge) starts where the base clears the road: base half-width / Kx.
Usage: python props_install.py <theme>   (run from the project root)"""
import hashlib, sys
from pathlib import Path
from PIL import Image

KX = 0.55  # Rules.Fpv.Kx
MAXPX = 1024
PAD = 4
# name: (height px at s = 1, base share of the width, extra out range in sim units, lane: 0 by the road / 1 tree line)
SPEC = {
    "castle": {
        "tree": (320, 0.3, 480, 1), "tree2": (360, 0.25, 480, 1), "tree3": (320, 0.35, 480, 1),
        "tree4": (290, 0.25, 480, 1),
        "grass": (60, 0.8, 270, 0), "thorns": (55, 0.85, 270, 0), "roses": (60, 0.85, 270, 0),
        "rocks": (40, 0.9, 270, 0),
    },
}
TEMPLATE = Path("Assets/_Mimic/Art/Corridor/Near/near_castle.png.meta").read_text(encoding="utf-8")


def md5(s):
    return hashlib.md5(s.encode("utf-8")).hexdigest()


def meta(guid, pivot_y, sprite_id):
    m = TEMPLATE.replace("guid: 49ed7059ee8bfd48607dc6f862d48866", f"guid: {guid}")
    m = m.replace("  spritePivot: {x: 0.5, y: 1}", f"  spritePivot: {{x: 0.5, y: {pivot_y:.4f}}}")
    m = m.replace("  spritePixelsToUnits: 150", "  spritePixelsToUnits: 100")
    m = m.replace("  spriteMeshType: 1", "  spriteMeshType: 0")
    m = m.replace("    spriteID: 5e97eb03825dee720800000000000000", f"    spriteID: {sprite_id}")
    assert m.count(guid) == 1 and "y: 1}" not in m.split("spritePivot")[1][:20]
    return m


theme = sys.argv[1]
out = Path(f"Assets/_Mimic/Art/Corridor/Props/{theme}")
out.mkdir(parents=True, exist_ok=True)
yaml = ["  _props:"]
for name, (height, base, extra, lane) in SPEC[theme].items():
    im = Image.open(f"GPTImage/road_props/prop_{theme}_{name}.png").convert("RGBA")
    im = im.crop(im.getchannel("A").point(lambda a: 255 if a > 8 else 0).getbbox())
    s = min(1.0, (MAXPX - 2 * PAD) / max(im.size))
    im = im.resize((max(1, round(im.width * s)), max(1, round(im.height * s))), Image.LANCZOS)
    canvas = Image.new("RGBA", (im.width + 2 * PAD, im.height + 2 * PAD), (0, 0, 0, 0))
    canvas.alpha_composite(im, (PAD, PAD))
    rel = f"Art/Corridor/Props/{theme}/prop_{theme}_{name}"
    png = Path("Assets/_Mimic") / (rel + ".png")
    canvas.save(png, optimize=True)
    guid = md5(rel)
    (png.parent / (png.name + ".meta")).write_text(meta(guid, PAD / canvas.height, md5(rel + "#sprite")), encoding="utf-8", newline="\n")
    aspect = canvas.width / canvas.height
    lo = round(0.5 * height * aspect * base / KX + 15)
    lo = max(lo, 320) if lane == 1 else 30
    yaml += [f"  - Sprite: {{fileID: 21300000, guid: {guid}, type: 3}}", f"    Height: {height}",
             f"    Out: {{x: {lo}, y: {lo + extra}}}", f"    Lane: {lane}"]
    print(f"{name:9} {canvas.size}  aspect {aspect:.2f}  Out {lo}..{lo + extra}")
Path(f"GPTImage/road_props/{theme}_props.yaml").write_text("\n".join(yaml) + "\n", encoding="utf-8")
print("\n".join(yaml))
