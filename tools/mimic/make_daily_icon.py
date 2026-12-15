"""Daily Login icon (docs/Mimic/ui.md, "Daily Login button"): the pack's calendar with its grid cleared, a big "7" on
the page, the pack's gift on its corner, so it reads "a gift every day for 7 days" in the pack's own drawing style.
Usage: python tools/mimic/make_daily_icon.py <preview dir> [out png]
Out defaults to Assets/_Mimic/Art/Icons/ui_daily_login.png (256x256); the preview sheet sets it beside the pack's icons."""
import os
import sys
from PIL import Image, ImageDraw, ImageFont

root = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
icons = root + "/Assets/Layer Lab/GUI Pro-FantasyHero/ResourcesData/Sptites/Components/Icon_ItemIcons/512/"
font_path = root + "/Assets/_Template/Font/HelveticaRoundedLTStd-Black.ttf"
out_dir = sys.argv[1]
out_png = sys.argv[2] if len(sys.argv) > 2 else root + "/Assets/_Mimic/Art/Icons/ui_daily_login.png"

OUTLINE = (21, 20, 40, 255)      # the pack's icon outline
CREAM = (255, 244, 233, 255)     # the calendar page
RED = (244, 84, 66, 255)
RED_DARK = (190, 52, 48, 255)

cal = Image.open(icons + "ItemIcon_Calendar.png").convert("RGBA")
gift = Image.open(icons + "ItemIcon_Gift_Yellow.png").convert("RGBA")

# 1. clear the grid: the page between its top shade and its bottom shade
d = ImageDraw.Draw(cal)
d.rectangle((84, 198, 411, 426), fill=CREAM)

# 2. a big "7" on the page, outlined like the pack's icons, with a darker lower half for the pack's two-tone shading
page = (84, 198, 411, 426)
font = ImageFont.truetype(font_path, 250)
text = "7"
bbox = d.textbbox((0, 0), text, font=font, stroke_width=0)
tw, th = bbox[2] - bbox[0], bbox[3] - bbox[1]
cx = (page[0] + page[2]) // 2 - 18
cy = (page[1] + page[3]) // 2 + 4
pos = (cx - tw // 2 - bbox[0], cy - th // 2 - bbox[1])
glyph = Image.new("RGBA", cal.size, (0, 0, 0, 0))
gd = ImageDraw.Draw(glyph)
gd.text(pos, text, font=font, fill=RED, stroke_width=14, stroke_fill=OUTLINE)
# shade the glyph's lower part (inside the outline only)
fill_mask = Image.new("L", cal.size, 0)
ImageDraw.Draw(fill_mask).text(pos, text, font=font, fill=255)
shade = Image.new("L", cal.size, 0)
ImageDraw.Draw(shade).rectangle((0, cy + th // 6, cal.size[0], cal.size[1]), fill=255)
from PIL import ImageChops
shade = ImageChops.multiply(shade, fill_mask)
glyph.paste(Image.new("RGBA", cal.size, RED_DARK), (0, 0), shade)
cal.alpha_composite(glyph)

# 3. the gift on the lower-right corner, over the page's edge
g = gift.crop(gift.getbbox())
gs = 230
g = g.resize((gs, int(g.size[1] * gs / g.size[0])), Image.LANCZOS)
canvas = Image.new("RGBA", (640, 640), (0, 0, 0, 0))
ox, oy = 40, 40
canvas.alpha_composite(cal, (ox, oy))
canvas.alpha_composite(g, (ox + 300, oy + 285))

# 4. fit into 256 with the pack's margin (its icons fill ~80 % of the square)
bb = canvas.getbbox()
icon = canvas.crop(bb)
side = max(icon.size)
sq = Image.new("RGBA", (side, side), (0, 0, 0, 0))
sq.alpha_composite(icon, ((side - icon.size[0]) // 2, (side - icon.size[1]) // 2))
margin = int(side * 0.1)
big = Image.new("RGBA", (side + 2 * margin, side + 2 * margin), (0, 0, 0, 0))
big.alpha_composite(sq, (margin, margin))
final = big.resize((256, 256), Image.LANCZOS)
final.save(out_png)

# preview on the Play page's navy, next to the pack's own icons at the same size
names = ["ItemIcon_Chest_Wood", "ItemIcon_Gift_Yellow", "ItemIcon_Calendar"]
sheet = Image.new("RGBA", (256 * 4, 256), (36, 29, 58, 255))
sheet.alpha_composite(final, (0, 0))
for i, n in enumerate(names):
    im = Image.open(icons + n + ".png").convert("RGBA").resize((256, 256), Image.LANCZOS)
    sheet.alpha_composite(im, (256 * (i + 1), 0))
sheet.save(out_dir + "/daily_icon_sheet.png")
print("ok", final.size)
