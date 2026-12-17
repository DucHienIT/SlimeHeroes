"""Install the SIMPLE flat-style road maps (2026-12-16) from simple_art.py's drafts:
  python tools/mimic/road/simple_install.py [theme ...]
- the far picture (GPTImage/map_simple/simple_far_<theme>.png, the pick's space: logical x -39..759, y 84..1280 at
  1024 / 798 px a logical px) -> Assets/_Mimic/Art/Corridor/corridor_<theme>.png (1600 x 1096 = logical x -40..760,
  y 76..624 at 2 px; + the bake's copy for the first four themes)
- the ground tiles (GPTImage/tile_simple/seam/<theme>_<road|side>.png, made seamless by ground_art.py seam)
  -> Art/Corridor/Ground/<theme>_<road|side>.png
- the props and the fence post (GPTImage/props_simple/prop_<theme>_<name>.png): cropped, <= 1024 px, own .meta (PPU 100,
  pivot on the base's middle) -> Art/Corridor/Props/<theme>/
- the fence's rails, drawn here (flat fills and outlines in the post's own colours, exactly periodic)
  -> Art/Corridor/Ground/<theme>_fence.png (512 x 128: one gap between posts across, the ground up to the top)
- CorridorTheme_<theme>.asset: _props (lanes, heights, outs), _roadHalf, tiles, tint, haze, the fence
- the menu's stage (GPTImage/map_simple/simple_stage_<theme>.png) -> Art/Menu/stage_<chapter>.png (1080 x 1620)
Run from the project root."""
import hashlib, re, shutil, sys
from pathlib import Path
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

sys.path.insert(0, str(Path(__file__).parent))
from simple_art import SPEC  # noqa: E402

K = 1024 / 798                 # pick px a logical px
KX, MAXPX, PAD = 0.55, 1024, 4
ROAD_HALF, FENCE_OUT, FENCE_GAP = 148, 60, 120
CHAPTER = {"dungeon": "crypt"}  # the menu's stage files are named by chapter id
TEMPLATE = Path(__file__).with_name("sprite_template.meta").read_text(encoding="utf-8")
GROUND = Path("Assets/_Mimic/Art/Corridor/Ground/castle_road.png.meta").read_text(encoding="utf-8")

# The rails between two posts: (kind, bands as (v0, v1) from the ground, 0..1 of the fence's height).
RAILS = {
    "dungeon": ("log", [(0.30, 0.68)]),
    "mine": ("plank", [(0.18, 0.40), (0.54, 0.76)]),
    "tomb": ("wall", [(0.0, 0.55)]),
    "lair": None,
    "glacier": ("snowplank", [(0.36, 0.62)]),
    "swamp": ("rope", [(0.72, 0.09)]),     # (height at the posts, thickness)
    "forest": ("plank", [(0.24, 0.44), (0.58, 0.78)]),
    "graveyard": ("iron", [(0.18, 0.23), (0.76, 0.81)]),
    "castle": ("iron", [(0.18, 0.23), (0.76, 0.81)]),
}


def md5(s):
    return hashlib.md5(s.encode()).hexdigest()


def sprite_meta(guid, pivot_y, sprite_id):
    m = TEMPLATE.replace("guid: 49ed7059ee8bfd48607dc6f862d48866", f"guid: {guid}")
    for a, b in [("  spritePivot: {x: 0.5, y: 1}", f"  spritePivot: {{x: 0.5, y: {pivot_y:.4f}}}"),
                 ("  spritePixelsToUnits: 150", "  spritePixelsToUnits: 100"), ("  spriteMeshType: 1", "  spriteMeshType: 0"),
                 ("    spriteID: 5e97eb03825dee720800000000000000", f"    spriteID: {sprite_id}")]:
        assert m.count(a) == 1, a
        m = m.replace(a, b)
    return m


def path_top(src):
    """Logical y of the path's far end in a far picture: going up the middle, the last row where the path's colour (the
    bottom middle's) still fills most of the middle (smoothed over 41 rows, so a slab path's joints do not stop it)."""
    a = src.astype(int)
    road = np.median(a[1380:1500, 470:554].reshape(-1, 3), 0)
    share = (np.abs(a[:, 500:524] - road).sum(2) < 70).mean(1)
    share = np.convolve(share, np.ones(41) / 41, mode="same")
    y = 1400
    while y > 150 and share[y - 1] > 0.3:
        y -= 1
    # The smoothing crosses 0.3 about 8 rows before the real edge.
    return (y + 8) / K + 84


def far(theme):
    """The far picture into the corridor box, moved up so the path's far end is on the crest (288: the ground the
    RoadGround shader draws starts at 289, so nothing of the landmark is under it), edge-padded where it stops short."""
    src = np.asarray(Image.open(f"GPTImage/map_simple/simple_far_{theme}.png").convert("RGB"))
    shift = path_top(src) - 288
    pad = 24
    big = Image.fromarray(np.pad(src, ((pad, pad), (pad, pad), (0, 0)), mode="edge"))
    # corridor px (cx, cy) -> logical (-40 + cx/2, 76 + cy/2 + shift) -> pick px ((lx + 39) K, (ly - 84) K) (+ pad)
    data = (K / 2, 0, -K + pad, 0, K / 2, (shift - 8) * K + pad)
    print(f"  far: path end at {shift + 288:.0f}, moved up {shift:.0f}")
    out = big.transform((1600, 1096), Image.AFFINE, data, resample=Image.BICUBIC)
    out = out.filter(ImageFilter.UnsharpMask(radius=1.2, percent=60, threshold=2))
    dst = f"Assets/_Mimic/Art/Corridor/corridor_{theme}.png"
    out.save(dst, optimize=True)
    if theme in ("dungeon", "mine", "tomb", "lair"):
        shutil.copy(dst, f"tools/mimic/bake/source/corridor/corridor_{theme}.png")
    # The haze the ground fades into toward the crest: the far picture just over the horizon, at the sides.
    a = np.asarray(out).astype(float) / 255
    row = (275 - 76) * 2
    return np.concatenate([a[row - 20:row, 0:500].reshape(-1, 3), a[row - 20:row, 1100:1600].reshape(-1, 3)]).mean(0)


def tiles(theme):
    guids = {}
    for kind in ("road", "side"):
        rel = f"Art/Corridor/Ground/{theme}_{kind}"
        Image.open(f"GPTImage/tile_simple/seam/{theme}_{kind}.png").convert("RGB").save(f"Assets/_Mimic/{rel}.png", optimize=True)
        guids[kind] = md5(rel)
        Path(f"Assets/_Mimic/{rel}.png.meta").write_text(
            GROUND.replace("guid: 8f96e43f4d2eccc166120a799ba0b765", f"guid: {guids[kind]}"), encoding="utf-8", newline="\n")
    return guids


def install_sprite(theme, name):
    im = Image.open(f"GPTImage/props_simple/prop_{theme}_{name}.png").convert("RGBA")
    im = im.crop(im.getchannel("A").point(lambda a: 255 if a > 8 else 0).getbbox())
    k = min(1.0, (MAXPX - 2 * PAD) / max(im.size))
    im = im.resize((max(1, round(im.width * k)), max(1, round(im.height * k))), Image.LANCZOS)
    canvas = Image.new("RGBA", (im.width + 2 * PAD, im.height + 2 * PAD), (0, 0, 0, 0))
    canvas.alpha_composite(im, (PAD, PAD))
    rel = f"Art/Corridor/Props/{theme}/prop_{theme}_{name}"
    png = Path("Assets/_Mimic") / (rel + ".png")
    png.parent.mkdir(parents=True, exist_ok=True)
    canvas.save(png, optimize=True)
    guid = md5(rel)
    (png.parent / (png.name + ".meta")).write_text(sprite_meta(guid, PAD / canvas.height, md5(rel + "#sprite")),
                                                   encoding="utf-8", newline="\n")
    return guid, canvas


def props(theme):
    s = SPEC[theme]
    rows = ["  _props:"]
    for lane, key in ((1, "tall"), (0, "small")):
        for name, _, height, *weight in s[key]:
            guid, canvas = install_sprite(theme, name)
            if lane == 1:
                lo = max(320, round(0.5 * height * canvas.width / canvas.height * 0.6 / KX + FENCE_OUT + 40))
                hi = lo + 480
            else:
                lo, hi = FENCE_OUT + 30, 320
            # A lane picks its props by a hash, evenly: a heavier one is listed that many times.
            rows += [f"  - Sprite: {{fileID: 21300000, guid: {guid}, type: 3}}", f"    Height: {height}",
                     f"    Out: {{x: {lo}, y: {hi}}}", f"    Lane: {lane}"] * (weight[0] if weight else 1)
            print(f"  {name:12} lane {lane} {canvas.size} h {height} out {lo}..{hi}")
    return rows


def post_colours(canvas):
    """The post's body colour (the median of its opaque middle) and its outline (the darkest opaque tenth)."""
    a = np.asarray(canvas).astype(float)
    op = a[..., 3] > 200
    h, w = op.shape
    mid = a[h // 4:3 * h // 4, w // 4:3 * w // 4][op[h // 4:3 * h // 4, w // 4:3 * w // 4]][:, :3]
    body = np.median(mid, axis=0)
    allop = a[op][:, :3]
    lum = allop.mean(1)
    dark = allop[lum <= np.percentile(lum, 8)].mean(0)
    return tuple(int(v) for v in body), tuple(int(v) for v in dark)


def rails(theme, body, dark):
    """The rails' texture: 512 (one post gap) x 128 (the ground at the bottom, the fence's top at the top), drawn 4x and
    scaled down; the outlines are the post's own dark colour, the fill its body, a lighter band on top."""
    spec = RAILS[theme]
    if spec is None:
        return None
    kind, bands = spec
    S = 4
    W, H = 512 * S, 128 * S
    im = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    light = tuple(min(255, int(c * 1.18 + 12)) for c in body) + (255,)
    fill, line = body + (255,), dark + (255,)
    lw = 3 * S

    def y(v):
        return H - v * H

    if kind in ("log", "plank", "snowplank"):
        for v0, v1 in bands:
            d.rectangle([-10, y(v1), W + 10, y(v0)], fill=line)
            d.rectangle([-10, y(v1) + lw, W + 10, y(v0) - lw], fill=fill)
            d.rectangle([-10, y(v1) + lw, W + 10, y(v1) + lw + (y(v0) - y(v1)) * 0.28], fill=light)
            if kind == "snowplank":
                d.rectangle([-10, y(v1 + 0.11), W + 10, y(v1) + lw], fill=(206, 224, 242, 255))
                d.rectangle([-10, y(v1 + 0.11), W + 10, y(v1 + 0.11) + lw], fill=(150, 175, 205, 255))
                d.rectangle([-10, y(v1 + 0.11) + lw, W + 10, y(v1) - lw], fill=(244, 250, 255, 255))
    elif kind == "wall":
        v0, v1 = bands[0]
        d.rectangle([-10, y(v1), W + 10, y(v0)], fill=line)
        d.rectangle([-10, y(v1) + lw, W + 10, y(v0)], fill=fill)
        d.rectangle([-10, y(v1) + lw, W + 10, y(v1) + lw + 10 * S], fill=light)
        mid = (v0 + v1) / 2
        d.rectangle([-10, y(mid) - lw / 2, W + 10, y(mid) + lw / 2], fill=line)
        for i in range(3):
            x = (i + 0.5) * W / 3
            d.rectangle([x - lw / 2, y(v1), x + lw / 2, y(mid)], fill=line)
            x2 = i * W / 3
            d.rectangle([x2 - lw / 2, y(mid), x2 + lw / 2, y(v0)], fill=line)
    elif kind == "rope":
        top, th = bands[0]
        pts = [(x, y(top - 0.24 * np.sin(np.pi * x / W))) for x in np.linspace(-8, W + 8, 120)]
        d.line(pts, fill=line, width=int(th * H + 2 * lw))
        d.line(pts, fill=fill, width=int(th * H))
    elif kind == "iron":
        for v0, v1 in bands:
            d.rectangle([-10, y(v1), W + 10, y(v0)], fill=line)
        n = 8
        for i in range(n):
            x = (i + 0.5) * W / n
            bw = 0.018 * W
            d.rectangle([x - bw / 2, y(0.9), x + bw / 2, H + 10], fill=line)
            d.polygon([(x - bw * 1.4, y(0.9)), (x + bw * 1.4, y(0.9)), (x, y(1.0))], fill=line)
        d.rectangle([-10, y(bands[1][1]) + S, W + 10, y(bands[1][1]) + 2 * S], fill=fill)
    tex = im.resize((512, 128), Image.LANCZOS)
    rel = f"Art/Corridor/Ground/{theme}_fence"
    tex.save(f"Assets/_Mimic/{rel}.png", optimize=True)
    meta = GROUND.replace("guid: 8f96e43f4d2eccc166120a799ba0b765", f"guid: {md5(rel)}")
    # Repeat along the road (u), clamped up the fence (v); its alpha is its shape.
    meta = re.sub(r"(?m)^    wrapV: \d+$", "    wrapV: 1", meta, count=1)
    meta = re.sub(r"(?m)^  alphaIsTransparency: \d+$", "  alphaIsTransparency: 1", meta, count=1)
    meta = re.sub(r"(?m)^    aniso: \d+$", "    aniso: 16", meta, count=1)
    Path(f"Assets/_Mimic/{rel}.png.meta").write_text(meta, encoding="utf-8", newline="\n")
    return md5(rel)


def smooth_seam(im, y0, half=14, tol=22):
    """The painted sky meets the pick at row y0, and the model tends to draw a faint line there: where the band round it
    is plain sky (close to the straight blend between the rows above and below it), that blend replaces it; where a
    cloud or a tree crosses the band, it stays."""
    a = np.asarray(im).astype(float)
    top, bot = a[y0 - half - 1], a[y0 + half + 1]
    for i, y in enumerate(range(y0 - half, y0 + half + 1)):
        t = (i + 1) / (2 * half + 2)
        lerp = top * (1 - t) + bot * t
        plain = (np.abs(a[y] - lerp).max(1) < tol) & (np.abs(top - bot).max(1) < tol)
        a[y][plain] = lerp[plain]
    return Image.fromarray(np.clip(a, 0, 255).astype(np.uint8))


def stage(theme):
    im = Image.open(f"GPTImage/map_simple/simple_stage_{theme}.png").convert("RGB").resize((1080, 1620), Image.LANCZOS)
    from simple_art import DOOR_Y, STAGE_DOOR_Y
    im = smooth_seam(im, round((STAGE_DOOR_Y - DOOR_Y) * 1620 / 1536))
    im = im.filter(ImageFilter.UnsharpMask(radius=1.0, percent=50, threshold=2))
    im.save(f"Assets/_Mimic/Art/Menu/stage_{CHAPTER.get(theme, theme)}.png", optimize=True)


def theme_asset(theme, rows, guids, haze, post_guid, rails_guid):
    p = Path(f"Assets/_Mimic/Prefabs/Battle/Data/CorridorTheme_{theme}.asset")
    s = p.read_text(encoding="utf-8")
    s = re.sub(r"  _props:\n(  [ -].*\n)*", "", s)
    s = re.sub(r"  _(roadHalf|groundRoad|groundSide|roadTile|sideTile|groundTint|groundHaze|fencePost|fencePostHeight|"
               r"fenceRails|fenceHeight|fenceOut|fenceGap): .*\n", "", s)
    post_h = SPEC[theme]["post"][1]
    rails_ref = f"{{fileID: 2800000, guid: {rails_guid}, type: 3}}" if rails_guid else "{fileID: 0}"
    s = s.rstrip("\n") + "\n" + "\n".join(rows) + "\n" + "\n".join([
        f"  _roadHalf: {ROAD_HALF}",
        f"  _groundRoad: {{fileID: 2800000, guid: {guids['road']}, type: 3}}",
        f"  _groundSide: {{fileID: 2800000, guid: {guids['side']}, type: 3}}",
        "  _roadTile: 270", "  _sideTile: 360", "  _groundTint: {r: 1, g: 1, b: 1, a: 1}",
        f"  _groundHaze: {{r: {haze[0]:.3f}, g: {haze[1]:.3f}, b: {haze[2]:.3f}, a: 0.3}}",
        f"  _fencePost: {{fileID: 21300000, guid: {post_guid}, type: 3}}",
        f"  _fencePostHeight: {post_h}",
        f"  _fenceRails: {rails_ref}",
        f"  _fenceHeight: {post_h}",
        f"  _fenceOut: {FENCE_OUT}",
        f"  _fenceGap: {FENCE_GAP}"]) + "\n"
    p.write_text(s, encoding="utf-8", newline="\n")


if __name__ == "__main__":
    for theme in sys.argv[1:] or list(SPEC):
        haze = far(theme)
        rows = props(theme)
        post_guid, post = install_sprite(theme, "post")
        body, dark = post_colours(post)
        rails_guid = rails(theme, body, dark)
        guids = tiles(theme)
        theme_asset(theme, rows, guids, haze, post_guid, rails_guid)
        stage(theme)
        print(theme, "installed; post", body, dark)
