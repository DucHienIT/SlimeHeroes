"""Make chapters' ground tiles seamless (ground_art.py seam), 4 at a time: the first variant of each unless named.
Usage: python seam_all.py theme[:road_variant:side_variant] ...   (variant '' = tile_<t>_<k>.png, '2' = _2)"""
import os, subprocess, sys
from concurrent.futures import ThreadPoolExecutor

S = os.path.dirname(os.path.abspath(__file__))
jobs = []
for arg in sys.argv[1:]:
    theme, *pick = arg.split(":")
    pick = (pick + ["", ""])[:2]
    for kind, v in zip(("road", "side"), pick):
        src = f"GPTImage/ground_tile/tile_{theme}_{kind}{'_' + v if v else ''}.png"
        jobs.append((src, f"GPTImage/ground_tile/seam/{theme}_{kind}.png"))


def run(job):
    r = subprocess.run(["python", os.path.join(S, "ground_art.py"), "seam", *job], capture_output=True, text=True)
    return job[1], (r.stdout + r.stderr).strip().splitlines()[-1:]


with ThreadPoolExecutor(4) as ex:
    for out, msg in ex.map(run, jobs):
        print(out, *msg, flush=True)
