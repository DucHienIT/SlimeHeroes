"""The menu's stage pictures for the road maps (2026-12-16): each chapter's far base (Art/Corridor/corridor_<theme>.png)
1024 wide on a 1024 x 1536 grey canvas with its landmark's door at (512, 645) = DiveCurtain._gate (0.5, 0.42); the
model paints the sky above, the path below, and the chapter's tree line and small things along the path as in the
field. Run from the project root: python stages.py [theme ...]"""
import glob, os, subprocess, sys, time
from concurrent.futures import ThreadPoolExecutor
from PIL import Image

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from chapters import SPEC  # noqa: E402

G = "C:/Users/PC0129/.claude/plugins/cache/imba/imba-art-2d/0.6.1/skills/gpt-image/scripts/gpt_image.py"
CASTLE = dict(tall=[("", "tall bare dead trees with dark purple-brown bark")],
              small=[("", "dark thorny rose bushes, grass tufts and rocks")])
DOOR = (800, 410)  # the landmark's door in the 1600 x 1096 base (the horizon's middle)
os.makedirs("GPTImage/road_extend/inputs", exist_ok=True)


def job(theme):
    pic = Image.open(f"Assets/_Mimic/Art/Corridor/corridor_{theme}.png").convert("RGB")
    k = 1024 / 1600
    canvas = Image.new("RGB", (1024, 1536), (128, 128, 128))
    canvas.paste(pic.resize((1024, round(1096 * k)), Image.LANCZOS), (round(512 - DOOR[0] * k), round(645 - DOOR[1] * k)))
    src = f"GPTImage/road_extend/inputs/stage2_{theme}.png"
    canvas.save(src)
    s = SPEC.get(theme, CASTLE)
    tall = ", ".join(d for _, d in s["tall"])
    small = ", ".join(d for _, d in s["small"])
    prompt = ("image1 is a landscape picture in the middle of a tall canvas, grey above and below it. Make it one tall "
              "picture of a walk down a path toward the far landmark on the horizon: ABOVE, paint the sky going on up "
              "(calm, simple, a little darker toward the top); BELOW, paint the same path and ground coming on toward "
              "the viewer, the path widening, plain in the middle. Along both sides of the path, in the picture and "
              f"below it, add a row of tall things standing back from the path like the walls of an avenue ({tall}), "
              f"bigger toward the viewer and leaving the middle open so the landmark shows, and a few small things "
              f"by the path ({small}). Keep the landmark, the horizon and the sky exactly where they are.")
    t0 = time.time()
    r = subprocess.run(["python", G, "edit", "--preset", "road_extend", "--image", src, "--name", f"stage2_{theme}",
                        "--prompt", prompt], capture_output=True, text=True)
    raws = [Image.open(f).size for f in glob.glob(f"Temp/gpt_image_raw/ext_stage2_{theme}_*.png") if os.path.getmtime(f) >= t0 - 1]
    return theme, (r.stdout + r.stderr).strip().splitlines()[-1:], raws


themes = sys.argv[1:] or ["dungeon", "mine", "tomb", "lair", "glacier", "swamp", "forest", "graveyard", "castle"]
with ThreadPoolExecutor(5) as ex:
    for theme, out, raws in ex.map(job, themes):
        print(theme, *out, raws, flush=True)
