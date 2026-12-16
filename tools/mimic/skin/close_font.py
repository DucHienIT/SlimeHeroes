"""Fill a font's ink traps (2026-12-15): Nunito cuts small V notches where an arch meets a stem (n, m, u, a, d...).
Under the UI's dark text outline they show as dark wedges, and the approved concept's lettering has none.

    python tools/mimic/skin/close_font.py SRC.ttf DST.ttf [--radius 22]

Each simple glyph is morphologically closed with a disc of `radius` font units (`--big` for the arch-on-stem letters,
BIG): dilated (union with its own stroke), then eroded (minus the stroke of the result). Notches narrower than
2 x radius fill, stroke weight and convex corners stay; advance widths and metrics are untouched; composite glyphs
follow their (closed) bases.

Needs fontTools and skia-pathops (`pip install fonttools skia-pathops`).
"""
import argparse
import pathops
from fontTools.ttLib import TTFont
from fontTools.ttLib.removeOverlaps import skPathFromGlyph, ttfGlyphFromSkPath


# Arch-on-stem letters: deep traps and no narrow gap a big disc could shut (a bigger radius on e, a, g, s... would
# close their apertures), so they take the big radius and lose the dimple a small one leaves.
BIG = set("nmhurbdpq") | {"ntilde"}


def close_path(path, r):
    def ring(p):
        s = pathops.Path()
        s.addPath(p)
        s.stroke(2 * r, pathops.LineCap.ROUND_CAP, pathops.LineJoin.ROUND_JOIN, 4)
        s.convertConicsToQuads()   # the stroke's round joins are conics, which the boolean ops refuse
        return s

    grown = pathops.op(path, ring(path), pathops.PathOp.UNION, fix_winding=True)
    closed = pathops.op(grown, ring(grown), pathops.PathOp.DIFFERENCE, fix_winding=True)
    closed.simplify(fix_winding=True)
    closed.convertConicsToQuads()
    return closed


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("src")
    ap.add_argument("dst")
    ap.add_argument("--radius", type=float, default=22.0, help="font units (Nunito: 1000 per em)")
    ap.add_argument("--big", type=float, default=60.0, help="radius for the BIG glyphs")
    a = ap.parse_args()
    font = TTFont(a.src)
    glyf = font["glyf"]
    gs = font.getGlyphSet()
    done = 0
    for name in font.getGlyphOrder():
        g = glyf[name]
        if g.isComposite() or g.numberOfContours <= 0:
            continue
        closed = close_path(skPathFromGlyph(name, gs), a.big if name in BIG else a.radius)
        ng = ttfGlyphFromSkPath(closed)
        ng.recalcBounds(glyf)
        glyf[name] = ng
        done += 1
    font.save(a.dst)
    print("closed", done, "glyphs ->", a.dst)


if __name__ == "__main__":
    main()
