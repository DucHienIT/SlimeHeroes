"""Art for the 'adventure walk' (2026-12-16): per chapter, the road picture with every roadside object removed (the base
that stays put) and the roadside props (transparent) that the walk moves past. Run from the project root:
  python walk_art.py base <theme> [n]      -> GPTImage/road_map/road_<theme>_base[_k].png
  python walk_art.py props <theme> [name..] -> GPTImage/road_props/prop_<theme>_<name>.png
Prints each output's raw size (the proxy may answer in the wrong orientation)."""
import glob, os, subprocess, sys, time
from concurrent.futures import ThreadPoolExecutor
from PIL import Image

G = "C:/Users/PC0129/.claude/plugins/cache/imba/imba-art-2d/0.6.1/skills/gpt-image/scripts/gpt_image.py"
PIC = "Assets/_Mimic/Art/Corridor/corridor_{}.png"

BASE = {
    "castle_far": ("Re-compose this as an open landscape seen from a narrow path, like walking out in the countryside: "
                   "move the vampire castle FAR away, much smaller, standing on a low hill on the distant horizon in the "
                   "middle of the picture, its base on the horizon line about 39% down from the top, the big moon behind "
                   "it, a few bats. Long dark rolling hills along the horizon to both sides, with rows of small far dead "
                   "trees silhouetted along them. Below the horizon: an open dark purple-green grass meadow all the way to "
                   "the bottom, with a narrow cobblestone path running from the bottom middle to the horizon under the "
                   "castle. Purple-crimson dusk sky with soft clouds above. Nothing tall near the viewer, no walls, no "
                   "props."),
    "castle": ("Remove EVERY roadside object on both sides of the road: the dead trees in the top corners, the iron "
               "lamp posts, the candelabras, the coffin, the rose bushes and thorny vines, the broken stone walls, the "
               "rocks and the rose petals. In their place paint plain open ground on both sides of the road: flat dark "
               "purple-grey earth with sparse short dark grass, running in the same perspective from the bottom corners "
               "to the castle, and the open purple-crimson dusk sky in the top corners with far low hills on the "
               "horizon. Keep EXACTLY as they are: the cobblestone road, the castle with its gate, gargoyles and "
               "banners, the moon, the sky and the bats."),
}
# (name, tall | wide | small, description)
PROPS = {
    "castle": [
        ("lamp", "tall", "a tall gothic wrought-iron lamp post with a red-glowing lantern with a red candle inside"),
        ("tree", "tall", "a dead twisted tree with dark purple-brown bark and bare crooked branches, a little moss"),
        ("coffin", "tall", "an old upright wooden coffin, dark red wood with gold trim and a carved red rose"),
        ("wall", "wide", "a broken low wall of dark purple-grey stone blocks with moss and thorny vines"),
        ("roses", "small", "a red rose bush with dark green leaves and thorny vines"),
        ("candles", "tall", "a tall black iron candelabra with three lit red candles"),
        ("gargoyle", "tall", "a grey stone gargoyle with bat wings crouching on a square stone pedestal"),
        ("fence", "wide", "a short wrought-iron fence segment with spiked tips between two square stone posts"),
        ("rocks", "small", "a small cluster of purple-grey rocks with a few red rose petals"),
        ("tree2", "tall", "a tall bare dead tree, dark purple-brown bark, a straight trunk and long crooked branches "
                          "spreading wide at the top"),
        ("tree3", "tall", "a big gnarled dead oak tree, thick twisted trunk, a dense crown of bare crooked branches, "
                          "dark purple-brown bark with a little moss"),
        ("tree4", "tall", "a thin leaning dead tree with a few long crooked branches and hanging thorny vines"),
        ("grass", "small", "a tuft of tall dark purple-green grass and weeds"),
        ("thorns", "small", "a low dark thorny bush with a few red roses"),
    ],
}
SIZE = {"tall": "1024x1536", "wide": "1536x1024", "small": "1536x1024"}


def raw_sizes(stem, t0):
    fs = [f for f in glob.glob(f"Temp/gpt_image_raw/{stem}_*.png") if os.path.getmtime(f) >= t0 - 1]
    return [Image.open(f).size for f in sorted(fs)]


def base(theme, n, src=None):
    t0 = time.time()
    r = subprocess.run(["python", G, "edit", "--preset", "road_map", "--no-preset-refs", "--image", src or PIC.format(theme),
                        "--name", f"{theme}_base", "--n", str(n), "--prompt", BASE[theme]], capture_output=True, text=True)
    print(*(r.stdout + r.stderr).strip().splitlines()[-n:], "raw", raw_sizes(f"road_{theme}_base", t0), sep="\n  ", flush=True)


def prop(theme, name, shape, desc):
    t0 = time.time()
    r = subprocess.run(["python", G, "gen", "--preset", "road_props", "--ref", PIC.format(theme), "--size", SIZE[shape],
                        "--name", f"{theme}_{name}", "--prompt", f"{desc}. It belongs beside the road of the reference "
                        f"picture (same world, same palette)."], capture_output=True, text=True)
    return name, (r.stdout + r.stderr).strip().splitlines()[-1:], raw_sizes(f"prop_{theme}_{name}", t0)


if __name__ == "__main__":
    kind, theme = sys.argv[1], sys.argv[2]
    if kind == "base":
        base(theme, int(sys.argv[3]) if len(sys.argv) > 3 else 2, sys.argv[4] if len(sys.argv) > 4 else None)
    else:
        only = set(sys.argv[3:])
        jobs = [p for p in PROPS[theme] if not only or p[0] in only]
        with ThreadPoolExecutor(4) as ex:
            for name, out, raws in ex.map(lambda p: prop(theme, *p), jobs):
                print(name, *out, raws, flush=True)
