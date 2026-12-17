"""Take the faint light / dark bands out of seamless tiles (2026-12-16, the simple maps): ground_art.py seam repaints
the seam through a mask, and on a tile of one flat colour the repainted band comes back a shade off, which repeats as
stripes along the road. Per column, then per row: the base colour's offset from the whole tile's (the median down the
column, so sparse marks do not count), kept only where it is broad (a running median of 41 px, then a little blur,
both wrapping round so the tile stays seamless), subtracted.
  python tools/mimic/road/flatten_bands.py <tile.png> ...   (in place; writes <tile>_2x2.png previews)"""
import sys
import numpy as np
from PIL import Image


def wrap_running(v, width, fn):
    n = len(v)
    pad = width // 2
    w = np.concatenate([v[-pad:], v, v[:pad]])
    return np.array([fn(w[i:i + width], axis=0) for i in range(n)])


def flatten(a):
    a = a.astype(float)
    base = np.median(a.reshape(-1, 3), axis=0)
    for axis in (0, 1):  # 0: offsets per column (median down it), 1: per row
        med = np.median(a, axis=axis) - base
        med = wrap_running(med, 41, np.median)
        k = np.exp(-0.5 * (np.arange(-12, 13) / 5.0) ** 2)
        med = wrap_running(med, 25, lambda w, axis: (w * k[:, None]).sum(axis) / k.sum())
        a = a - (med[None, :, :] if axis == 0 else med[:, None, :])
    return np.clip(a, 0, 255).astype(np.uint8)


if __name__ == "__main__":
    for path in sys.argv[1:]:
        im = Image.open(path).convert("RGB")
        out = Image.fromarray(flatten(np.asarray(im)))
        out.save(path)
        prev = Image.new("RGB", (2048, 2048))
        for dx in (0, 1024):
            for dy in (0, 1024):
                prev.paste(out, (dx, dy))
        prev.resize((1024, 1024)).save(path[:-4] + "_2x2.png")
        print("flattened", path)
