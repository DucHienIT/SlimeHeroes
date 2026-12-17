"""Everything the road maps need, in the SIMPLE flat style (2026-12-16), from each chapter's picked map
(GPTImage/map_simple/<PICKS[theme]>.png, see simple.py):
  python tools/mimic/road/simple_art.py gen [far|tile|prop|post|stage ...] [-- theme ...]
    far    the far picture: the pick with everything near removed (sky, landmark, far hills and trees)
    tile   the path's and the ground's top-down tiles (preset tile_simple; seam them with ground_art.py seam)
    prop   the tall things (lane 1) and the small things (lane 0) by the path (preset props_simple)
    post   the fence post (preset props_simple)
    stage  the menu's stage picture: the pick moved down so its door is at (0.5, 0.42), the sky painted above
All calls run 6 at a time; each raw answer's size is printed (the proxy may answer in another orientation).
Run from the project root."""
import glob, os, subprocess, sys, time
from concurrent.futures import ThreadPoolExecutor
from PIL import Image

G = "C:/Users/PC0129/.claude/plugins/cache/imba/imba-art-2d/0.6.1/skills/gpt-image/scripts/gpt_image.py"
D = "GPTImage/map_simple"

PICKS = {"dungeon": "simple_ch1_detail_2", "mine": "simple_mine_2", "tomb": "simple_tomb_2", "lair": "simple_lair",
         "glacier": "simple_glacier_2", "swamp": "simple_swamp_2", "forest": "simple_forest_2",
         "graveyard": "simple_graveyard", "castle": "simple_castle"}

# Per chapter: the landmark (for the far picture), the two tiles, the tall and small things (name, prompt, height:
# logical px where the sim's s = 1[, weight: how many of the lane's picks it gets, 1 if left out]), the fence post (prompt, height) and the fence between posts (simple_install.py).
SPEC = {
    "dungeon": dict(land="the old stone dungeon entrance", ground="green grass",
        road="plain light-brown dirt, one flat colour, with a few small grey pebbles scattered sparsely",
        side="flat fresh green grass with a few small simple grass tufts and two or three tiny white and yellow flowers, sparse",
        tall=[("tree", "a big round puffy green tree on a short brown trunk", 300, 4),
              ("treeorange", "a round puffy orange autumn tree on a short brown trunk", 260),
              ("treeyellow", "a round puffy yellow tree on a short brown trunk", 240)],
        small=[("bush", "a small round green bush", 45), ("rock", "a grey rounded rock with green moss on top and a smaller one beside it", 45),
               ("flowers", "a small cluster of white and yellow flowers with a few leaves", 24),
               ("mushrooms", "two small red mushrooms with white dots", 22), ("stump", "a small tree stump", 30)],
        post=("a chunky round wooden log fence post with a flat light top, seen from the front", 38)),
    "mine": dict(land="the mine entrance with its wooden headframe", ground="dry orange ground",
        road="dusty orange-brown packed dirt, one flat colour, a few small pebbles and two faint cart ruts",
        side="dry orange-brown ground, one flat colour, a few small tufts of yellow dry grass and small pebbles, sparse",
        tall=[("spire", "a tall orange rock spire", 280, 2), ("deadpine", "a dry dead pine tree with a few bare branches", 260, 2),
              ("crystal", "a big cluster of tall glowing blue crystals", 170)],
        small=[("rocks", "a small cluster of orange-brown rocks", 40), ("gems", "a few small glowing blue crystals", 35),
               ("ore", "a small pile of gold ore nuggets", 30), ("drygrass", "a tuft of dry yellow grass", 30)],
        post=("a rough square wooden fence post, a little crooked, seen from the front", 40)),
    "tomb": dict(land="the stepped stone temple-tomb with the skull over its door", ground="dark teal-green grass",
        road="old teal-grey flagstones, big simple slabs about three across the square, thin darker joints, a little moss in a few joints",
        side="dark teal-green grass, one flat colour, a few small grass tufts and small moss patches, sparse",
        tall=[("deadtree", "a dead tree with twisted grey-purple branches", 300, 2),
              ("mausoleum", "a small stone mausoleum house with a dark door and a skull carved over it", 200)],
        small=[("tombstone", "a rounded grey tombstone with a carved skull", 55), ("bones", "a few bones lying on the ground", 20),
               ("skull", "a skull", 22), ("candles", "three green-flame candles on a mossy rock", 40)],
        post=("a square grey stone fence post with a stone cap and a little moss, seen from the front", 34)),
    "lair": dict(land="the dragon-head volcano mountain", ground="dark volcanic ash",
        road="cracked dark-red rock, one flat colour, a few thin dark cracks and two or three thin glowing orange lava cracks",
        side="dark grey volcanic ash, one flat colour, a few small black rocks and one or two thin glowing lava cracks, sparse",
        tall=[("spire", "a tall black lava rock spire with glowing orange cracks", 280), ("burnt", "a burnt black dead tree", 260),
              ("rib", "a giant curved dragon rib bone standing up from the ground", 240)],
        small=[("lavarock", "black rocks with glowing orange cracks", 40), ("gold", "a small pile of gold coins", 30),
               ("dragonskull", "a horned dragon skull lying on the ground", 60), ("bone", "a single bone", 20)],
        post=("a big pale bone stuck upright in the ground like a fence post, seen from the front", 46)),
    "glacier": dict(land="the ice cave with its fang icicles and the ice palace spire", ground="snow",
        road="light blue ice, one flat colour, a few thin white cracks and soft white snow patches, sparse",
        side="soft white snow with gentle pale blue shadows and a few small snow bumps, sparse",
        tall=[("pine", "a snowy pine tree", 300, 2), ("crystal", "a tall glowing blue ice crystal spire", 220)],
        small=[("drift", "a small snowdrift with a snow-capped stone", 40), ("shards", "a few small glowing ice crystals", 35),
               ("frostbush", "a small frosty blue-white bush", 40)],
        post=("a round wooden fence post with a cap of snow on top, seen from the front", 38)),
    "swamp": dict(land="the totem gate and the stilt huts", ground="dark green swamp grass",
        road="wet brown mud, one flat colour, with a few old wooden planks laid across it and two small puddles",
        side="dark green swamp grass, one flat colour, a few small muddy puddles with lily pads and a few grass tufts, sparse",
        tall=[("mangrove", "a twisted mangrove tree with hanging moss", 300, 2), ("reeds", "a tall cluster of cattail reeds", 150)],
        small=[("mushrooms", "a cluster of small glowing green mushrooms", 30), ("log", "a short mossy log", 35),
               ("mossrock", "a small mossy rock", 35), ("reedtuft", "a small tuft of reeds", 40)],
        post=("a crooked wooden fence post with a rope knotted around its top, seen from the front", 40)),
    "forest": dict(land="the giant ancient tree over its stone gate", ground="bright green grass",
        road="big grey stone slabs about three across the square with green grass in the joints",
        side="bright green meadow grass, one flat colour, small grass tufts and a few tiny pink and white flowers, sparse",
        tall=[("oak", "a big round leafy green oak tree", 300, 2), ("goldtree", "a slender tree with golden-green leaves", 280)],
        small=[("bluemush", "a few small glowing blue mushrooms", 28), ("orangemush", "a few small orange mushrooms", 28),
               ("fern", "a small green fern", 35), ("flowers", "a small cluster of pink and white flowers", 25)],
        post=("a carved wooden fence post with a rounded top, seen from the front", 40)),
    "graveyard": dict(land="the iron cemetery gate and the mausoleum", ground="dark blue-green grass",
        road="old purple-grey flagstones, big simple slabs about three across the square, thin darker joints",
        side="dark blue-green night grass, one flat colour, a few small grass tufts, sparse",
        tall=[("deadtree", "a twisted dead tree with blue-black bark", 300, 2),
              ("lanternpost", "a crooked wooden post with a hanging glowing lantern", 200)],
        small=[("tombstone", "a rounded grey tombstone carved with a crescent moon", 55), ("pumpkin", "a glowing jack-o'-lantern", 30),
               ("bones", "a few bones lying on the ground", 20)],
        post=("a black wrought-iron fence post with a spear tip on top, seen from the front", 50)),
    "castle": dict(land="the vampire castle", ground="dark plum-green grass",
        road="old dark-grey stone paving, big simple stones about four across the square, thin darker joints",
        side="dark green grass with a plum tint, one flat colour, a few grass tufts and a few red rose petals, sparse",
        tall=[("deadtree", "a dead tree with dark twisted branches", 300)],
        small=[("rosebush", "a thorny bush with red roses", 45), ("rock", "a grey rock with a few red rose petals", 35),
               ("grass", "a tuft of dark green grass", 25)],
        post=("a square dark stone pillar with a pointed stone cap, seen from the front", 52)),
}

FAR = ("Keep only what is FAR away, exactly as it is in this picture (the same style, colours, positions and sizes): the "
       "sky and its clouds and moon, the distant hills, the small far trees right on the horizon, and {land} at the "
       "path's far end. Remove everything nearer: every big tree, bush, rock, flower, mushroom, the whole fence and "
       "every object beside the path; paint the sky, the far hills and the small far trees on where the removed things "
       "were. Below the horizon only plain flat ground: the path and the {ground} as calm flat colour, nothing on them.")
STAGE = ("The grey band at the top is unfinished: paint it as more of the same sky with a few soft clouds, and where the "
         "tall things at the sides reach up into it, their tops, continuing the picture seamlessly in the same simple flat "
         "style. Keep everything else exactly as it is.")
DOOR_Y, STAGE_DOOR_Y = 240, 645  # the landmark's door in the pick (1024 x 1536), and where the stage wants it


def stage_input(theme):
    """The pick moved down so its door is at (512, 645) on a 1024 x 1536 canvas, grey above; and the mask."""
    os.makedirs(f"{D}/inputs", exist_ok=True)
    pick = Image.open(f"{D}/{PICKS[theme]}.png").convert("RGB")
    shift = STAGE_DOOR_Y - DOOR_Y
    canvas = Image.new("RGB", (1024, 1536), (128, 128, 128))
    canvas.paste(pick.crop((0, 0, 1024, 1536 - shift)), (0, shift))
    canvas.save(f"{D}/inputs/stage_{theme}.png")
    mask = Image.new("RGBA", (1024, 1536), (255, 255, 255, 255))
    mask.paste((0, 0, 0, 0), (0, 0, 1024, shift + 24))
    mask.save(f"{D}/inputs/stage_{theme}_mask.png")
    return f"{D}/inputs/stage_{theme}.png", f"{D}/inputs/stage_{theme}_mask.png"


def jobs(kind, theme):
    s, pick = SPEC[theme], f"{D}/{PICKS[theme]}.png"
    if kind == "far":
        yield ["edit", "--preset", "map_simple", "--image", pick, "--name", f"far_{theme}", "--prompt", FAR.format(**s)], f"simple_far_{theme}"
    elif kind == "tile":
        for k in ("road", "side"):
            yield ["gen", "--preset", "tile_simple", "--ref", pick, "--name", f"{theme}_{k}", "--prompt", s[k] + "."], f"tile_{theme}_{k}"
    elif kind == "prop":
        for lane, key in ((1, "tall"), (0, "small")):
            for name, desc, *_ in s[key]:
                yield (["gen", "--preset", "props_simple", "--ref", pick, "--size", "1024x1536" if lane else "1536x1024",
                        "--name", f"{theme}_{name}", "--prompt", f"{desc}. It belongs beside the path of the reference "
                        "picture (same world, same palette, same simple flat style)."], f"prop_{theme}_{name}")
    elif kind == "post":
        yield (["gen", "--preset", "props_simple", "--ref", pick, "--name", f"{theme}_post", "--prompt",
                f"{s['post'][0]}: a single fence post on its own, no rails, no wire, no rope beyond the post. It belongs to "
                "the fence along the path of the reference picture (same world, same palette, same simple flat style)."],
               f"prop_{theme}_post")
    elif kind == "stage":
        img, mask = stage_input(theme)
        yield ["edit", "--preset", "map_simple", "--image", img, "--mask", mask, "--feather", "16", "--name",
               f"stage_{theme}", "--prompt", STAGE], f"simple_stage_{theme}"


def run(job):
    args, stem = job
    t0 = time.time()
    r = subprocess.run(["python", G, *args], capture_output=True, text=True)
    raws = [Image.open(f).size for f in sorted(glob.glob(f"Temp/gpt_image_raw/{stem}_*.png")) if os.path.getmtime(f) >= t0 - 1]
    return stem, raws, (r.stdout + r.stderr).strip().splitlines()[-1:]


if __name__ == "__main__":
    argv = sys.argv[2:]
    kinds = argv[:argv.index("--")] if "--" in argv else argv
    themes = argv[argv.index("--") + 1:] if "--" in argv else list(SPEC)
    kinds = kinds or ["far", "tile", "prop", "post", "stage"]
    all_jobs = [j for k in kinds for t in themes for j in jobs(k, t)]
    print(len(all_jobs), "calls", flush=True)
    with ThreadPoolExecutor(6) as ex:
        for stem, raws, tail in ex.map(run, all_jobs):
            print(stem, raws, *tail, flush=True)
