"""Contact sheets of the baked art: one page per Art/ folder plus contact_sheet.png (all pages stacked).

    python tools/mimic/bake/contact_sheet.py [folder ...]

Output: tools/mimic/bake/out/sheet_<Folder>.png and tools/mimic/bake/out/contact_sheet.png.
Each tile shows the sprite on a checkerboard, its pivot as a red cross, and the file name.
"""
import json
import sys
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

ROOT = Path(__file__).resolve().parents[3]
ART = ROOT / "Assets" / "_Mimic" / "Art"
OUT = Path(__file__).resolve().parent / "out"

TILE = 200          # thumbnail box
LABEL = 28
COLS = 10
BG = (24, 18, 22)


def font(size):
    for name in ("arial.ttf", "DejaVuSans.ttf"):
        try:
            return ImageFont.truetype(name, size)
        except OSError:
            pass
    return ImageFont.load_default()


F_SMALL, F_HEAD = font(12), font(28)


def checker(w, h, s=10):
    img = Image.new("RGB", (w, h), (58, 52, 60))
    d = ImageDraw.Draw(img)
    for y in range(0, h, s):
        for x in range((y // s) % 2 * s, w, 2 * s):
            d.rectangle([x, y, x + s - 1, y + s - 1], fill=(74, 68, 78))
    return img


def tile(path, pivot):
    im = Image.open(path).convert("RGBA")
    k = min(TILE / im.width, TILE / im.height, 1.0)
    th = im.resize((max(1, round(im.width * k)), max(1, round(im.height * k))), Image.LANCZOS)
    cell = Image.new("RGB", (TILE, TILE + LABEL), BG)
    bg = checker(th.width, th.height)
    ox, oy = (TILE - th.width) // 2, (TILE - th.height) // 2
    bg.paste(th, (0, 0), th)
    cell.paste(bg, (ox, oy))
    d = ImageDraw.Draw(cell)
    if pivot:
        px, py = ox + pivot[0] * th.width, oy + (1 - pivot[1]) * th.height
        d.line([px - 6, py, px + 6, py], fill=(255, 40, 40), width=2)
        d.line([px, py - 6, px, py + 6], fill=(255, 40, 40), width=2)
    name = path.stem
    d.text((4, TILE + 2), name[:32], fill=(230, 220, 200), font=F_SMALL)
    d.text((4, TILE + 15), f"{im.width}x{im.height}", fill=(150, 140, 130), font=F_SMALL)
    return cell


def page(folder, files, pivots):
    rows = (len(files) + COLS - 1) // COLS
    img = Image.new("RGB", (COLS * TILE, 48 + rows * (TILE + LABEL)), BG)
    ImageDraw.Draw(img).text((10, 8), f"{folder}  ({len(files)} files)", fill=(240, 192, 78), font=F_HEAD)
    for i, f in enumerate(files):
        rel = f.relative_to(ART).as_posix()
        p = pivots.get(rel)
        img.paste(tile(f, p["pivot"] if p else None), ((i % COLS) * TILE, 48 + (i // COLS) * (TILE + LABEL)))
    return img


def main():
    pivots = {}
    if (ART / "art_pivots.json").exists():
        pivots = {e["file"]: e for e in json.loads((ART / "art_pivots.json").read_text(encoding="utf8"))["entries"]}
    OUT.mkdir(exist_ok=True)
    folders = sys.argv[1:] or sorted({p.relative_to(ART).parts[0] for p in ART.rglob("*.png")})
    pages = []
    for folder in folders:
        files = sorted((ART / folder).rglob("*.png"))
        if not files:
            continue
        pg = page(folder, files, pivots)
        pg.save(OUT / f"sheet_{folder}.png")
        pages.append(pg)
        print(f"{folder}: {len(files)}")
    if len(sys.argv) == 1 and pages:
        w, h = max(p.width for p in pages), sum(p.height for p in pages)
        sheet = Image.new("RGB", (w, h), BG)
        y = 0
        for p in pages:
            sheet.paste(p, (0, y))
            y += p.height
        sheet.save(OUT / "contact_sheet.png")
        print(f"contact_sheet.png {w}x{h}")


if __name__ == "__main__":
    main()
