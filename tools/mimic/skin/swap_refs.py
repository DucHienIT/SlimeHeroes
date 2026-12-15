"""Point the game at the "Slime jelly" skin: every reference to a pack chrome sprite that build_skin.py redraws is
switched to the redrawn sprite (same fileID, the skin's GUID), in the game's own YAML (prefabs, scenes, sprite
atlases, assets under Assets/_Mimic). The pack itself and the Equipment module are not touched.

    python tools/mimic/skin/swap_refs.py [--dry-run] [--revert]

--revert switches the skin's GUIDs back to the pack's.
"""
import argparse, os, re, sys

sys.path.insert(0, os.path.dirname(__file__))
import build_skin  # noqa: E402

REPO = build_skin.REPO
ROOTS = ["Assets/_Mimic"]
EXTS = (".prefab", ".unity", ".asset", ".spriteatlasv2", ".spriteatlas", ".mat", ".controller", ".anim")


def pack_guid(rel):
    with open(os.path.join(REPO, build_skin.PACK + rel + ".meta"), encoding="utf-8") as fh:
        return re.search(r"^guid: ([0-9a-f]{32})", fh.read(), re.M).group(1)


def mapping(revert=False):
    m = {}
    for rel in build_skin.skin_rels():
        a, b = pack_guid(rel), build_skin.guid_for(rel)
        if revert:
            a, b = b, a
        m[a] = b
    return m


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--dry-run", action="store_true")
    ap.add_argument("--revert", action="store_true")
    a = ap.parse_args()
    m = mapping(a.revert)
    pat = re.compile(r"guid: (" + "|".join(m) + r")")
    total = 0
    for root in ROOTS:
        for d, _, files in os.walk(os.path.join(REPO, root)):
            for f in files:
                if not f.endswith(EXTS):
                    continue
                p = os.path.join(d, f)
                with open(p, encoding="utf-8", newline="") as fh:
                    t = fh.read()
                n = len(pat.findall(t))
                if not n:
                    continue
                total += n
                print(f"{n:5d}  {os.path.relpath(p, REPO)}")
                if not a.dry_run:
                    t = pat.sub(lambda mm: "guid: " + m[mm.group(1)], t)
                    with open(p, "w", encoding="utf-8", newline="") as fh:
                        fh.write(t)
    print("references", "found" if a.dry_run else "switched", total)


if __name__ == "__main__":
    main()
