"""Slime skin, second pass (2026-12-15): what the approved concept does that the first pass did not.

    python tools/mimic/skin/restyle.py [--dry-run] FILE...

1. Fonts: the concept's rounded type is Nunito. AfacadFlux -> Nunito ExtraBold, Germania One (the titles) -> Nunito
   Black; the pack's per-style font assets map onto one font asset + an outline material each
   (Assets/_Mimic/Art/Fonts/). A text with a material of its own (not a pack font's) is left as it is.
2. Titles: every text is white in the concept; the titles' yellows (and the pale cream) turn white.
3. Outlines: a frame's Border layer is now the dark outline round it (build_skin.py draws it at the concept's width),
   so a Border layer tinted a teal is tinted OUTLINE. Other tints (a yellow selection ring, ...) stay.
A TextMeshPro text's m_fontColor32 is rewritten to match its m_fontColor.
"""
import argparse, os, re, sys
sys.path.insert(0, os.path.dirname(__file__))
import build_skin as B

NEB = "35a24d852d2c0d74f8c83eab341f676b"      # Nunito-ExtraBold SDF
NEB_MAT = "1760671314782406370"                # its own (plain) material
NEB_OUT = "c91ca32ba7ad7764385848fdc7d7d8ab"  # Nunito-ExtraBold SDF_OutlineDark.mat
NBL = "16b23e9509dfdf340be1c778a1297296"      # Nunito-Black SDF
NBL_OUT = "f7f56a8b45f35644494c964216ba15ae"  # Nunito-Black SDF_OutlineDark.mat
# pack font asset guid -> (its material fileID, new font guid, new material (fileID, guid))
FONTS = {
    "80b8d90dcb9f744a3b722e3f74ae6ed8": ("-3783615141150169689", NEB, (NEB_MAT, NEB)),         # AfacadFlux
    "f211043b972fe4f98b5c94e67819fdf3": ("-3783615141150169689", NEB, ("2100000", NEB_OUT)),   # AfacadFlux OutlineDark
    "6f9d253c918824659b9426046aca78cc": ("-8394420552937558723", NBL, ("2100000", NBL_OUT)),   # Germania OutlineDark
}
TITLE_GUIDS = {"6f9d253c918824659b9426046aca78cc", NBL}
YELLOWS = [(0.9843137, 0.85882354, 0.24705882), (0.9843137, 0.95686275, 0.7411765)]
OUTLINE = tuple(round(v / 255, 7) for v in B.OUTLINE)

DOC = re.compile(r"(^--- !u!(\d+) &(-?\d+)[^\n]*\n)(.*?)(?=^--- |\Z)", re.S | re.M)
COL = r"\{r: ([-\d.e]+), g: ([-\d.e]+), b: ([-\d.e]+), a: ([-\d.e]+)\}"


def fmt(x):
    s = ("%.7f" % x).rstrip("0").rstrip(".")
    return s if s not in ("-0", "") else "0"


def colour32(doc):
    fc = re.search(r"m_fontColor: " + COL, doc)
    if not fc or "m_fontColor32:" not in doc:
        return doc
    r, g, b, a = (max(0, min(255, round(float(v) * 255))) for v in fc.groups())
    rgba = (a << 24) | (b << 16) | (g << 8) | r
    return re.sub(r"(m_fontColor32:\s*\n\s*serializedVersion: 2\s*\n\s*rgba: )\d+", lambda m: m.group(1) + str(rgba), doc)


def border_guids():
    """The Border layers (rings): names ending in Border / border, and the one ring named otherwise. Not the
    Bg / Fill sprites whose names merely contain "Border" (Button_Border_Circle_H67_White_Bg...)."""
    def ring(rel):
        stem = os.path.basename(rel).rsplit(".", 1)[0]
        return stem.lower().endswith("border") and "InnerBorder" not in stem and "Deco" not in stem \
            or stem == "BaseFrame_Border_Circle_H106"
    return {B.guid_for(r) for r in B.SPEC if ring(r)}


def is_teal(r, g, b):
    """The skin's teal border tints (dark to mid); not white, cream, gold, red, brown..."""
    import colorsys
    h, s, v = colorsys.rgb_to_hsv(r, g, b)
    return v < 0.8 and 0.42 < h < 0.6 and s > 0.3


def process(text, stats):
    borders = border_guids()

    def doc_sub(m):
        head, cls, body = m.group(1), m.group(2), m.group(4)
        if cls != "114":
            return m.group(0)
        f = re.search(r"m_fontAsset: \{fileID: 11400000, guid: ([0-9a-f]+), type: 2\}", body)
        if f and f.group(1) in FONTS:
            mat_fid, new_font, (new_fid, new_guid) = FONTS[f.group(1)]
            old_mat = "m_sharedMaterial: {fileID: %s, guid: %s, type: 2}" % (mat_fid, f.group(1))
            if old_mat in body:
                title = f.group(1) in TITLE_GUIDS
                body = body.replace(f.group(0), "m_fontAsset: {fileID: 11400000, guid: %s, type: 2}" % new_font)
                body = body.replace(old_mat, "m_sharedMaterial: {fileID: %s, guid: %s, type: 2}" % (new_fid, new_guid))
                stats["fonts"] += 1
                if title:
                    c = re.search(r"m_fontColor: " + COL, body)
                    rgb = tuple(float(v) for v in c.groups()[:3])
                    if any(all(abs(x - y) < 1e-3 for x, y in zip(rgb, yl)) for yl in YELLOWS):
                        body = body.replace(c.group(0), "m_fontColor: {r: 1, g: 1, b: 1, a: %s}" % c.group(4))
                        stats["titles"] += 1
                body = colour32(body)
            else:
                stats["own_material"] += 1
        s = re.search(r"m_Sprite: \{fileID: -?\d+, guid: ([0-9a-f]+)", body)
        if s and s.group(1) in borders:
            c = re.search(r"m_Color: " + COL, body)
            if c:
                r, g, b, a = (float(v) for v in c.groups())
                if is_teal(r, g, b):
                    body = body.replace(c.group(0), "m_Color: {r: %s, g: %s, b: %s, a: %s}" % (
                        fmt(OUTLINE[0]), fmt(OUTLINE[1]), fmt(OUTLINE[2]), c.group(4)))
                    stats["outlines"] += 1
                else:
                    stats["borders_kept"] += 1
        return head + body

    return DOC.sub(doc_sub, text)


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("files", nargs="+")
    ap.add_argument("--dry-run", action="store_true")
    a = ap.parse_args()
    for path in a.files:
        stats = {"fonts": 0, "titles": 0, "own_material": 0, "outlines": 0, "borders_kept": 0}
        with open(path, encoding="utf-8", newline="") as fh:
            text = fh.read()
        new = process(text, stats)
        print(path, stats)
        if not a.dry_run and new != text:
            with open(path, "w", encoding="utf-8", newline="") as fh:
                fh.write(new)


if __name__ == "__main__":
    main()
