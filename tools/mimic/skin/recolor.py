"""Shift the UI's tints from the FantasyHero navy / lavender to the "Slime jelly" teal (2026-12-15).

    python tools/mimic/skin/recolor.py [--dry-run] [--swatch out.png] FILE...

Every serialized colour {r, g, b, a} whose hue lies in the pack's navy-purple band (225-292 deg) and whose
saturation is at most 0.66 (the chrome and its lavender text) is turned to teal: dark and mid tones get brighter
and more saturated, as the concept's panels are; light tones (text) keep their lightness. Saturated purples
(rarity, Nightmare, talent grades: s > 0.66, or light with s > 0.4) are left alone. The dark text on the old yellow buttons becomes
dark green, for the lime buttons. A TextMeshPro text's m_fontColor32 is rewritten to match its m_fontColor.
"""
import argparse, colorsys, re, sys

COL = re.compile(r"\{r: ([\d.eE+-]+), g: ([\d.eE+-]+), b: ([\d.eE+-]+), a: ([\d.eE+-]+)\}")
EXPLICIT = {  # old hex -> new hex
    "8E464C": "2D5711",   # dark text on a yellow (now lime) button
}


def hexof(r, g, b):
    return "%02X%02X%02X" % (round(r * 255), round(g * 255), round(b * 255))


def remap(r, g, b):
    hx = hexof(r, g, b)
    if hx in EXPLICIT:
        e = EXPLICIT[hx]
        return tuple(int(e[i:i + 2], 16) / 255 for i in (0, 2, 4))
    h, s, v = colorsys.rgb_to_hsv(r, g, b)
    hd = h * 360
    if not (225 <= hd <= 292) or s < 0.04:
        return None
    if s > 0.66 and v >= 0.25:   # saturated purple: rarity, Nightmare (near-black ones are dims and grounds)
        return None
    if v < 0.7:   # chrome: panels, grounds, outlines
        return colorsys.hsv_to_rgb(186 / 360, min(0.8, s * 1.35 + 0.05), min(0.75, v * 1.6 + 0.03))
    if s > 0.4:   # a light saturated purple is a rarity / grade colour: keep it
        return None
    return colorsys.hsv_to_rgb(176 / 360, min(0.22, s * 0.7), v)   # light: text, light chips


def fmt(x):
    s = ("%.7f" % x).rstrip("0").rstrip(".")
    return s if s else "0"


def process(text, stats):
    def sub(m):
        r, g, b, a = (float(m.group(i)) for i in range(1, 5))
        n = remap(r, g, b)
        if n is None:
            return m.group(0)
        stats.setdefault(hexof(r, g, b), [hexof(*n), 0])[1] += 1
        return "{r: %s, g: %s, b: %s, a: %s}" % (fmt(n[0]), fmt(n[1]), fmt(n[2]), m.group(4))

    text = COL.sub(sub, text)

    # keep each TMP text's m_fontColor32 in step with its m_fontColor
    def fix_doc(doc):
        fc = re.search(r"m_fontColor: " + COL.pattern, doc)
        if not fc or "m_fontColor32:" not in doc:
            return doc
        r, g, b, a = (min(255, max(0, round(float(fc.group(i)) * 255))) for i in range(1, 5))
        rgba = (a << 24) | (b << 16) | (g << 8) | r
        return re.sub(r"(m_fontColor32:\s*\n\s*serializedVersion: 2\s*\n\s*rgba: )\d+", lambda mm: mm.group(1) + str(rgba), doc)

    parts = re.split(r"(?m)(?=^--- !u!)", text)
    return "".join(fix_doc(p) for p in parts)


def swatch(stats, path):
    from PIL import Image, ImageDraw, ImageFont
    rows = sorted(stats.items(), key=lambda kv: -kv[1][1])
    f = ImageFont.truetype("arial.ttf", 13)
    im = Image.new("RGB", (560, 24 * len(rows) + 10), (30, 30, 30))
    d = ImageDraw.Draw(im)
    for i, (old, (new, n)) in enumerate(rows):
        y = 5 + i * 24
        d.rectangle([5, y, 125, y + 20], fill="#" + old)
        d.rectangle([135, y, 255, y + 20], fill="#" + new)
        d.text((265, y + 3), f"#{old} -> #{new}  x{n}", fill="white", font=f)
    im.save(path)


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("files", nargs="+")
    ap.add_argument("--dry-run", action="store_true")
    ap.add_argument("--swatch")
    a = ap.parse_args()
    stats = {}
    for p in a.files:
        with open(p, encoding="utf-8", newline="") as fh:
            t = fh.read()
        before = len(stats)
        out = process(t, stats)
        changed = out != t
        print(("would change " if a.dry_run else "changed ") if changed else "unchanged ", p)
        if changed and not a.dry_run:
            with open(p, "w", encoding="utf-8", newline="") as fh:
                fh.write(out)
    print("colours remapped:", len(stats), "uses:", sum(v[1] for v in stats.values()))
    if a.swatch:
        swatch(stats, a.swatch)


if __name__ == "__main__":
    main()
