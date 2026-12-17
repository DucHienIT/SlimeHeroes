"""Draws the foes' pictures with gpt-image (preset foes_jelly) from tools/mimic/foes/foes.json.

    python tools/mimic/foes/gen_foes.py [names...] [--all] [--jobs 8] [--tag v3]

Without names: every entry of foes.json that has no picture in source/ yet (an entry that edits or refers to
another one waits until that one is in source/). Drafts land in GPTImage/foes_jelly/foe_<tag>_<name>.png; look at
them, then copy the keepers into source/ (trimmed) with  --keep name...  before install_foes.py.
"""
import argparse
import json
import os
import subprocess
import sys
from concurrent.futures import ThreadPoolExecutor

from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.abspath(os.path.join(HERE, "..", "..", ".."))
SOURCE = os.path.join(HERE, "source")
DRAFTS = os.path.join(REPO, "GPTImage", "foes_jelly")
GPT = os.environ.get("GPT_IMAGE_SCRIPT", os.path.expanduser(
    "~/.claude/plugins/cache/imba/imba-art-2d/0.6.1/skills/gpt-image/scripts/gpt_image.py"))


def src(name):
    return os.path.join(SOURCE, name + ".png")


def draft(tag, name):
    return os.path.join(DRAFTS, "foe_%s_%s.png" % (tag, name))


def command(name, e, tag):
    rel = lambda p: os.path.relpath(p, REPO).replace("\\", "/")
    if "edit" in e:
        cmd = ["edit", "--image", rel(src(e["edit"]))]
    else:
        cmd = ["gen"]
    cmd += ["--preset", "foes_jelly", "--name", "%s_%s" % (tag, name), "--prompt", e["prompt"]]
    for r in e.get("ref", []):
        cmd += ["--ref", rel(src(r))]
    if "size" in e:
        cmd += ["--size", e["size"]]
    return [sys.executable, GPT] + cmd


def ready(e):
    need = ([e["edit"]] if "edit" in e else []) + e.get("ref", [])
    return all(os.path.exists(src(n)) for n in need)


def run(name, e, tag):
    out = subprocess.run(command(name, e, tag), cwd=REPO, capture_output=True, text=True)
    lines = [l for l in (out.stdout + out.stderr).splitlines() if "saved" in l or "rror" in l]
    return name, out.returncode, " | ".join(lines)[-300:]


def keep(names, tag):
    for n in names:
        im = Image.open(draft(tag, n)).convert("RGBA")
        im = im.crop(im.getbbox())
        im.save(src(n))
        print("kept", n, im.size)


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("names", nargs="*")
    ap.add_argument("--jobs", type=int, default=8)
    ap.add_argument("--tag", default="v3")
    ap.add_argument("--keep", action="store_true", help="copy the named drafts into source/ (trimmed)")
    a = ap.parse_args()
    foes = json.load(open(os.path.join(HERE, "foes.json"), encoding="utf-8"))["foes"]
    if a.keep:
        keep(a.names, a.tag)
        return
    names = a.names or [n for n, e in foes.items() if not os.path.exists(src(n))]
    todo = [n for n in names if ready(foes[n])]
    waiting = [n for n in names if n not in todo]
    if waiting:
        print("waiting for their base picture:", ", ".join(waiting))
    with ThreadPoolExecutor(a.jobs) as pool:
        for name, code, msg in pool.map(lambda n: run(n, foes[n], a.tag), todo):
            print("%-18s %s %s" % (name, "ok " if code == 0 else "ERR", msg))


if __name__ == "__main__":
    main()
