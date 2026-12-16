"""The road maps of the other eight chapters, the castle's recipe (2026-12-16): per chapter a far base picture (the
landmark small on the horizon), the path and side ground tiles, four tall things for the tree line (lane 1) and four
small things by the path (lane 0).
  python chapters.py gen [theme ...]   -> every draft, 6 calls at a time; prints each raw size (orientation check)
Run from the project root."""
import glob, os, subprocess, sys, time
from concurrent.futures import ThreadPoolExecutor
from PIL import Image

G = "C:/Users/PC0129/.claude/plugins/cache/imba/imba-art-2d/0.6.1/skills/gpt-image/scripts/gpt_image.py"

BASE = ("Re-compose this as an open landscape seen from a narrow path, like walking out in the countryside: move {land} "
        "FAR away, much smaller, on the distant horizon in the middle of the picture, its base on the horizon line about "
        "39% down from the top. {far}. Below the horizon: an open {meadow} all the way to the bottom, with a narrow {path} "
        "running from the bottom middle to the horizon under it. {sky}. Nothing tall near the viewer, no walls, no props, "
        "no characters.")

SPEC = {
    "dungeon": dict(
        land="the ancient dungeon ruin (the grey stone arch entrance with a torch on each side, mossy pillars)",
        far="Soft green hills along the horizon to both sides with small far trees on them",
        meadow="green grass meadow", path="worn grey cobblestone path",
        sky="Bright blue sky with soft white clouds",
        road="the path's surface: worn grey cobblestones, big rounded stones, only about three or four across the "
             "square, thin dark joints with a little grass, fine painted detail on each stone",
        side="a lush green grass meadow, dense short grass painted as big soft clumps with a few darker blades and a "
             "few tiny white flowers, fine painted detail",
        tall=[("pine", "a tall green pine tree"), ("oak", "a tall round leafy green oak tree"),
              ("pine2", "a tall slim dark green fir tree"), ("birch", "a tall leafy tree with a pale trunk")],
        small=[("bush", "a small round green bush"), ("flowers", "a tuft of green grass with small white and yellow flowers"),
               ("rocks", "a small cluster of grey rocks with a little moss"), ("fern", "a small green fern")]),
    "mine": dict(
        land="the mine entrance (a timber-framed tunnel mouth in a rocky orange mountain, its wooden headframe on top)",
        far="Rocky orange-brown mountains along the horizon to both sides",
        meadow="dry orange-brown rocky plain with sparse yellow grass", path="dusty packed-dirt path",
        sky="Warm sunset sky, orange and violet, with a few clouds",
        road="the path's surface: dusty orange-brown packed dirt with a few embedded pebbles and cart ruts, big soft "
             "shapes, about three or four patches across the square, fine painted detail",
        side="dry orange-brown rocky ground with sparse tufts of yellow dry grass and small pebbles, big soft shapes, "
             "fine painted detail",
        tall=[("spire", "a tall orange-brown rock spire"), ("crystal", "a big cluster of tall glowing blue crystals"),
              ("deadpine", "a tall dry dead pine tree"), ("rock", "a big round orange boulder with a few blue crystals")],
        small=[("rocks", "a small cluster of orange-brown rocks"), ("gems", "a few small glowing blue crystals"),
               ("drygrass", "a tuft of dry yellow grass"), ("ore", "a small pile of gold ore nuggets")]),
    "tomb": dict(
        land="the necropolis temple-tomb (a stepped stone building with a skull carving and green-glowing windows)",
        far="Far rows of small mausoleum silhouettes and dead trees along the horizon to both sides, a pale moon",
        meadow="dark teal-green grass field with moss", path="old teal-grey flagstone path",
        sky="Sickly teal-green twilight sky with a thin green haze",
        road="the path's surface: old teal-grey flagstones, big slabs, about three across the square, mossy joints, "
             "fine painted detail",
        side="dark teal-green grass with patches of moss, big soft clumps, fine painted detail",
        tall=[("mausoleum", "a small stone mausoleum house with a skull carved over its dark door"),
              ("pillar", "a tall stone pillar with a skull niche holding a green-flame candle"),
              ("deadtree", "a tall dead tree with grey-teal bark and moss"),
              ("obelisk", "a tall cracked stone obelisk with a skull carving")],
        small=[("tombstone", "a crooked rounded tombstone carved with a skull"),
               ("bones", "a small pile of bones and a skull"), ("urn", "a cracked stone urn with moss"),
               ("candles", "three green-flame candles on a mossy rock")]),
    "lair": dict(
        land="the dragon-head volcano (a mountain carved like a horned dragon head with an open mouth)",
        far="Smoking volcano peaks and dark jagged mountains along the horizon to both sides",
        meadow="dark volcanic ash plain with a few glowing lava cracks", path="cracked dark-red rock path",
        sky="Orange-red sky with dark smoke clouds and floating embers",
        road="the path's surface: cracked dark-red rock slabs, big slabs, about three across the square, a few thin "
             "glowing orange lava cracks, fine painted detail",
        side="dark grey-brown volcanic ash ground with small black rocks and a few tiny glowing ember specks, big soft "
             "shapes, fine painted detail",
        tall=[("rib", "a giant curved dragon rib bone standing up from the ground"),
              ("spire", "a tall black lava rock spire with glowing orange cracks"),
              ("skull", "a huge horned dragon skull lying on the ground"),
              ("burnt", "a tall burnt black dead tree with glowing embers")],
        small=[("gold", "a small pile of gold coins with a goblet"), ("shield", "a broken round shield and a spear on the ground"),
               ("lavarock", "a few small black rocks with glowing lava cracks"), ("bone", "a small dragon bone")]),
    "glacier": dict(
        land="the glacier ice cave (a cave mouth ringed with giant fang-shaped icicles) with a slender ice palace spire above it",
        far="Snowy mountains along the horizon to both sides",
        meadow="snow field", path="path of pale blue ice slabs",
        sky="Cold clear pale blue sky with a little falling snow",
        road="the path's surface: pale blue ice slabs with a little snow in the joints, big slabs, about three across the "
             "square, fine painted detail",
        side="a soft white snow field with gentle blue shadows and a few small icy bumps, big soft shapes, fine painted detail",
        tall=[("pine", "a tall snowy pine tree"), ("pine2", "a tall slim fir tree heavy with snow"),
              ("crystal", "a tall glowing blue ice crystal spire"), ("icerock", "a tall icy rock pillar with icicles")],
        small=[("drift", "a small snowdrift with a rock"), ("shards", "a few small glowing ice crystals"),
               ("frozenbush", "a small frozen bush covered in frost"), ("stone", "a small snow-capped stone")]),
    "swamp": dict(
        land="the lizardfolk village gate (a carved wooden totem gate with lizard skulls) with a few stilt huts",
        far="Mangrove trees and hanging moss silhouettes along the horizon to both sides, thin mist",
        meadow="dark green swamp grass with muddy puddles", path="wet brown mud path with sunken wooden planks",
        sky="Murky green dusk sky with a few fireflies",
        road="the path's surface: wet brown mud with old wooden planks laid across it, big shapes, about three planks "
             "across the square, fine painted detail",
        side="dark green swamp grass with small muddy puddles and moss, big soft clumps, fine painted detail",
        tall=[("mangrove", "a twisted mangrove tree with hanging moss"), ("swamptree", "a tall mossy swamp tree"),
              ("totem", "a tall carved wooden lizard totem pole"), ("reeds", "a tall cluster of cattail reeds")],
        small=[("mushrooms", "a cluster of small glowing green mushrooms"), ("log", "a short mossy fallen log"),
               ("reedtuft", "a small tuft of reeds and cattails"), ("mossrock", "a small mossy rock")]),
    "forest": dict(
        land="the colossal Elder Tree (its huge crown, its roots arching over a carved elven stone gate)",
        far="Rolling green forest along the horizon to both sides, soft sun rays",
        meadow="lush green grass meadow with small flowers", path="path of big grey stone slabs",
        sky="Sunlit blue sky with soft white clouds",
        road="the path's surface: big grey stone slabs with grass in the joints, about three across the square, fine "
             "painted detail",
        side="a lush bright green grass meadow, dense short grass painted as big soft clumps with a few tiny flowers, "
             "fine painted detail",
        tall=[("oak", "a tall green leafy oak tree"), ("elftree", "a tall slender tree with golden-green leaves"),
              ("pine", "a tall green pine tree"), ("lantern", "a tall carved elven stone lantern with a warm light")],
        small=[("bluemush", "a cluster of small glowing blue mushrooms"), ("orangemush", "a cluster of small orange mushrooms"),
               ("fern", "a small green fern"), ("flowers", "a tuft of grass with small pink and white flowers")]),
    "graveyard": dict(
        land="the graveyard (its tall open wrought-iron gate between stone pillars and an old mausoleum on a hill)",
        far="Dark hills with small far dead trees and an iron fence along the horizon to both sides, a huge full moon",
        meadow="dark blue-green grass field with low fog", path="old purple-grey flagstone path",
        sky="Dark blue-violet night sky with soft clouds",
        road="the path's surface: old purple-grey flagstones, big slabs, about three across the square, grass tufts in "
             "the joints, fine painted detail",
        side="dark blue-green night grass with a little low fog, big soft clumps, fine painted detail",
        tall=[("deadtree", "a tall twisted dead tree with blue-black bark"),
              ("lanternpost", "a tall crooked wooden post with a hanging glowing lantern"),
              ("deadtree2", "a tall bare dead tree with long crooked branches"),
              ("fence", "a tall section of wrought-iron cemetery fence between two stone pillars")],
        small=[("tombstone", "a crooked rounded tombstone carved with a moon and rings"),
               ("pumpkin", "a glowing jack-o'-lantern"), ("grave", "a freshly dug grave mound with a shovel"),
               ("bones", "a few bones on the grass")]),
}

PIC = "Assets/_Mimic/Art/Corridor/corridor_{}.png"


def run(cmd, stem, t0):
    r = subprocess.run(cmd, capture_output=True, text=True)
    raws = [Image.open(f).size for f in sorted(glob.glob(f"Temp/gpt_image_raw/{stem}_*.png")) if os.path.getmtime(f) >= t0 - 1]
    return stem, (r.stdout + r.stderr).strip().splitlines()[-1:], raws


def jobs(theme):
    s = SPEC[theme]
    out = [(["python", G, "edit", "--preset", "road_map", "--no-preset-refs", "--image", PIC.format(theme),
             "--name", f"{theme}_far_base", "--n", "2", "--prompt", BASE.format(**s)], f"road_{theme}_far_base")]
    for kind in ("road", "side"):
        out.append((["python", G, "gen", "--preset", "ground_tile", "--ref", PIC.format(theme), "--n", "2",
                     "--name", f"{theme}_{kind}", "--prompt", s[kind] + "."], f"tile_{theme}_{kind}"))
    for lane, key in ((1, "tall"), (0, "small")):
        for name, desc in s[key]:
            size = "1024x1536" if lane == 1 else "1536x1024"
            out.append((["python", G, "gen", "--preset", "road_props", "--ref", PIC.format(theme), "--size", size,
                         "--name", f"{theme}_{name}", "--prompt", f"{desc}. It belongs beside the path of the reference "
                         f"picture (same world, same palette)."], f"prop_{theme}_{name}"))
    return out


if __name__ == "__main__":
    themes = sys.argv[2:] or list(SPEC)
    work = [j for t in themes for j in jobs(t)]
    t0 = time.time()
    with ThreadPoolExecutor(6) as ex:
        for stem, out, raws in ex.map(lambda j: run(j[0], j[1], t0), work):
            print(stem, *out, raws, flush=True)
