"""The chapters' maps in the SIMPLE flat style (2026-12-16, the user's call: the painted road maps were too complex;
style from .claude/gpt-image/refs/map_simple/). Chapter 1 was drawn first (an edit of a game screenshot, then "a little
more detail"; the user picked GPTImage/map_simple/simple_ch1_detail_2.png); every other chapter is an edit of that
pick that only changes the theme, so the camera, the path, the fence line and the style stay the same across chapters.
  python tools/mimic/road/simple.py [theme ...]   -> GPTImage/map_simple/simple_<theme>[_2].png, 2 variants each,
                                                     6 calls at a time; prints each raw answer's size
Run from the project root."""
import glob, os, subprocess, sys, time
from concurrent.futures import ThreadPoolExecutor
from PIL import Image

G = "C:/Users/PC0129/.claude/plugins/cache/imba/imba-art-2d/0.6.1/skills/gpt-image/scripts/gpt_image.py"
BASE_IMAGE = "GPTImage/map_simple/simple_ch1_detail_2.png"

PROMPT = ("Keep this picture's exact layout, camera and art style: the same simple flat cartoon look with thin outlines, "
          "flat fills and the same small amount of detail; the path running from the bottom middle to the horizon at "
          "the same place and width, the fence line along both sides of it, the tall things on both sides, the small "
          "things and rocks at the same places, the clouds. Change only the THEME, to chapter {n}, {title}: "
          "{land} replaces the dungeon entrance at the path's end, about as small, its dark doorway right where the path "
          "ends; the path becomes {path}; the grass becomes {ground}; the trees become {tall}; the bushes, rocks, "
          "flowers and mushrooms become {small}; the fence becomes {fence}; the sky becomes {sky}; the distant hills "
          "become {far}. Keep it simple and easy to read, with gentle mid-value colours even at night, so small "
          "characters stand out on the path; the middle of the path stays clear and calm.")

SPEC = {
    "mine": dict(n=2, title="Crystal Mine",
        land="a timber-framed mine tunnel mouth in a small rocky orange mountain, a wooden headframe with a wheel on top",
        path="dusty orange-brown packed dirt with a few pebbles", ground="dry orange-brown ground with sparse tufts of yellow grass",
        tall="tall orange rock spires, a few dry dead pine trees and big clusters of glowing blue crystals",
        small="orange rocks, small glowing blue crystals and little piles of gold ore",
        fence="a rough wooden fence of crooked posts and planks", sky="a warm sunset sky, orange to soft violet",
        far="rocky orange-brown mountains"),
    "tomb": dict(n=3, title="Necropolis",
        land="a small stepped stone temple-tomb with a skull carved over its door and green-glowing windows",
        path="old teal-grey flagstones (big simple slabs)", ground="dark teal-green grass with patches of moss",
        tall="dead trees with grey-teal bark and small stone mausoleums",
        small="crooked rounded tombstones, little piles of bones, cracked stone urns and green-flame candles",
        fence="a low crumbling stone wall with mossy stone posts", sky="a teal-green twilight sky with a pale moon",
        far="rows of small mausoleum silhouettes"),
    "lair": dict(n=4, title="Sleeping Dragon's Lair",
        land="a volcano mountain carved like a horned dragon head, its open mouth the doorway",
        path="cracked dark-red rock with a few thin glowing orange cracks at its edges",
        ground="dark grey volcanic ash with a few thin glowing lava cracks",
        tall="tall black lava rock spires with glowing cracks, burnt black dead trees and giant curved dragon rib bones",
        small="black rocks with glowing cracks, small piles of gold coins and dragon bones",
        fence="a fence of big bones stuck in the ground", sky="an orange-red sky with dark smoke clouds and a few embers",
        far="smoking volcano peaks and dark jagged mountains"),
    "glacier": dict(n=5, title="Frostfang Caverns",
        land="an ice cave mouth ringed with giant fang-shaped icicles, a slender ice palace spire rising above it",
        path="pale blue ice with a little snow along its edges", ground="a soft white snow field with gentle blue shadows",
        tall="snowy pine trees and tall glowing blue ice crystal spires",
        small="small snowdrifts, snow-capped stones, little glowing ice crystals and frosty bushes",
        fence="a wooden fence with snow on top of its posts and rails", sky="a cold clear pale blue sky with a few snowflakes",
        far="snowy mountains"),
    "swamp": dict(n=6, title="Sunken Swamp",
        land="a carved wooden totem gate with lizard skulls, a few small stilt huts beside it",
        path="wet brown mud with a few old wooden planks laid across it",
        ground="dark green swamp grass with small muddy puddles and lily pads",
        tall="twisted mangrove trees with hanging moss and tall clusters of cattail reeds",
        small="small glowing green mushrooms, short mossy logs, reed tufts and mossy rocks",
        fence="crooked wooden posts joined by sagging ropes", sky="a murky green dusk sky with a few fireflies",
        far="mangrove silhouettes in thin mist"),
    "forest": dict(n=7, title="Elderwood",
        land="a colossal ancient tree with a huge golden-green crown, its roots arching over a carved elven stone gate",
        path="big grey stone slabs with grass in the joints", ground="a lush bright green meadow with small pink and white flowers",
        tall="tall leafy oaks and slender trees with golden-green leaves",
        small="small glowing blue mushrooms, orange mushrooms, ferns and pink flowers",
        fence="an elegant carved wooden fence with a small stone lantern on some posts",
        sky="a sunlit blue sky with soft clouds and gentle sun rays", far="rolling green forest"),
    "graveyard": dict(n=8, title="Gravemoor",
        land="a tall open wrought-iron cemetery gate between two stone pillars, an old mausoleum on a hill behind it",
        path="old purple-grey flagstones (big simple slabs)", ground="dark blue-green night grass with a little low fog",
        tall="twisted dead trees with blue-black bark and crooked posts with hanging glowing lanterns",
        small="crooked tombstones, glowing jack-o'-lanterns and a few bones",
        fence="a black wrought-iron cemetery fence with pointed tips", sky="a blue-violet night sky with a huge full moon",
        far="dark hills with small dead trees"),
    "castle": dict(n=9, title="Castle Nocturne",
        land="a vampire castle with tall pointed spires and red windows on a hill, its open gate at the path's end",
        path="old dark-grey stone paving", ground="dark green grass with a plum tint",
        tall="dead trees with dark twisted branches",
        small="thorny bushes with red roses, grass tufts and rocks with fallen rose petals",
        fence="a black iron fence with spiked tips and stone posts", sky="a deep purple night sky with a big red moon",
        far="dark purple hills"),
}


def run(theme):
    t0 = time.time()
    cmd = ["python", G, "edit", "--preset", "map_simple", "--image", BASE_IMAGE, "--name", theme, "--n", "2",
           "--prompt", PROMPT.format(**SPEC[theme])]
    r = subprocess.run(cmd, capture_output=True, text=True)
    raws = [Image.open(f).size for f in sorted(glob.glob(f"Temp/gpt_image_raw/simple_{theme}_*.png"))
            if os.path.getmtime(f) >= t0 - 1]
    return theme, (r.stdout + r.stderr).strip().splitlines()[-2:], raws


if __name__ == "__main__":
    themes = sys.argv[1:] or list(SPEC)
    with ThreadPoolExecutor(3) as ex:  # 2 calls each: 6 at a time
        for theme, tail, raws in ex.map(run, themes):
            print(theme, raws, *tail, sep="\n  ")
