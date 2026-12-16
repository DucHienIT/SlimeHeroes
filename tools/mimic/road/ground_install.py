"""Install a chapter's seamless ground tiles (GPTImage/ground_tile/seam/<theme>_<road|side>.png) as plain textures:
Assets/_Mimic/Art/Corridor/Ground/<theme>_<kind>.png + a hand-made .meta (Default type, mipmaps, repeat, trilinear,
aniso 4, GUID = md5 of its Art path). Prints the GUIDs. Usage: python ground_install.py <theme>"""
import hashlib, re, shutil, sys
from pathlib import Path

T = Path("Assets/_Mimic/Art/Corridor/Near/near_castle.png.meta").read_text(encoding="utf-8")
SIDE_DARK = {"castle": 0.8}
theme = sys.argv[1]
out = Path("Assets/_Mimic/Art/Corridor/Ground"); out.mkdir(parents=True, exist_ok=True)
for kind in ("road", "side"):
    rel = f"Art/Corridor/Ground/{theme}_{kind}"
    guid = hashlib.md5(rel.encode()).hexdigest()
    # The side ground a little darker than drawn, so the road reads on it like the reference's path on its meadow.
    from PIL import Image, ImageEnhance
    im = Image.open(f"GPTImage/ground_tile/seam/{theme}_{kind}.png").convert("RGB")
    if kind == "side":
        im = ImageEnhance.Brightness(im).enhance(SIDE_DARK.get(theme, 1.0))
    im.save(f"Assets/_Mimic/{rel}.png", optimize=True)
    m = T.replace("guid: 49ed7059ee8bfd48607dc6f862d48866", f"guid: {guid}")
    for a, b in [("    enableMipMap: 0", "    enableMipMap: 1"), ("    filterMode: 1", "    filterMode: 2"),
                 ("    aniso: 1", "    aniso: 8"), ("    wrapU: 1", "    wrapU: 0"), ("    wrapV: 1", "    wrapV: 0"),
                 ("    wrapW: 1", "    wrapW: 0"), ("  spriteMode: 1", "  spriteMode: 0"),
                 ("  alphaIsTransparency: 1", "  alphaIsTransparency: 0"), ("  textureType: 8", "  textureType: 0")]:
        assert m.count(a) == 1, a
        m = m.replace(a, b)
    m = re.sub(r"maxTextureSize: 2048", "maxTextureSize: 1024", m)
    Path(f"Assets/_Mimic/{rel}.png.meta").write_text(m, encoding="utf-8", newline="\n")
    print(kind, guid)
