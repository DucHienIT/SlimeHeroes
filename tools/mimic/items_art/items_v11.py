"""Every item's picture in the v11 sticker style (the user's pick, 2026-12-15): draw, then install into the game.

    python tools/mimic/items_art/items_v11.py gen1 [id ...]     # star 1 drafts (gen), skips drafts already there
    python tools/mimic/items_art/items_v11.py gen5 [id ...]     # top-star drafts: an edit of the star 1 draft
    python tools/mimic/items_art/items_v11.py install [id ...]  # fit the drafts into the game's files
    python tools/mimic/items_art/items_v11.py sheet             # GPTImage/items_v11/_sheet.png: every item on its block

Drafts come from the gpt-image skill, preset `items_v11` (.claude/gpt-image/presets/items_v11.json, refs = the user's
reference row), into GPTImage/items_v11/it_<id>.png and it_<id>_max.png (--force redraws one that exists). `install`
overwrites, keeping each file's size, .meta, GUID and pivot:
  Art/Items/item_<id>_art.png          the belly picture, in the item's rotation-0 cell box (CELL_PAD inside it)
  Art/Items/Max/item_<id>_max_art.png  the same for the top star
  Art/Icons/item_<id>.png, item_<id>_max.png   256 px icons (menu, reward cards, floor loot, HUD)
Each item is drawn for its cells (LAYOUT): an L or a T keeps clear of its empty cells, and the script only fits the
picture's box into the cell box, so check L / T items on their blocks (`sheet`).
"""
import concurrent.futures as cf
import json
import os
import subprocess
import sys

from PIL import Image

REPO = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", "..", ".."))
GEN = os.path.expanduser("~/.claude/plugins/cache/imba/imba-art-2d/0.6.1/skills/gpt-image/scripts/gpt_image.py")
DRAFTS = os.path.join(REPO, "GPTImage", "items_v11")
ART = os.path.join(REPO, "Assets", "_Mimic", "Art")
# Baked cells: 88 logical px at 2x = 176; a canvas keeps 16 px round its cell box; the picture stays 18 px inside it.
CANVAS_MARGIN = 16
CELL_PAD = 18
ICON_FILL = 0.82

# Footprint words, by the rotation-0 cells of Items.asset.
FIT = {
    "1x1": ("1024x1024", "Compact, about as wide as tall, filling a square."),
    "2x2": ("1024x1024", "Big and compact, about as wide as tall, filling a square."),
    "1x2": ("1024x1536", "Standing upright, about twice as tall as wide."),
    "2x1": ("1536x1024", "Lying horizontally, about twice as wide as tall."),
    "1x3": ("1024x1536", "Standing perfectly vertical, long and slender, about three times taller than wide."),
    # cells (0,0) (0,1) (1,0)
    "L_left_top": ("1024x1024", "Laid out as an L in a square: one part goes straight down along the whole LEFT side, another spans the whole TOP; the bottom-right quarter of the square stays completely empty."),
    # cells (0,0) (1,0) (1,1)
    "L_top_right": ("1024x1024", "Laid out as an L in a square: one part spans the whole TOP of the square, another goes straight DOWN along the RIGHT side; the bottom-left quarter of the square stays completely empty."),
    "T_down": ("1536x1024", "Laid out as a T in a picture 1.5 times wider than tall: its widest part spans the whole TOP half, a single straight part goes down the MIDDLE of the bottom half; the bottom-left and bottom-right thirds stay completely empty."),
    "T_up": ("1536x1024", "Laid out as an upside-down T in a picture 1.5 times wider than tall: a narrow top part sits in the MIDDLE of the top half, the widest part spans the whole BOTTOM half; the top-left and top-right thirds stay completely empty."),
}

# The item set since 2026-12-15 (the user's calls: familiar fantasy gear, unlike the old game's items, in six roles;
# see docs/Mimic/belly-and-input.md "The item set").
# id: (footprint, star 1, top star: what changes on the star 1 picture)
ITEMS = {
    "hammer": ("2x2", "A big heavy war hammer pointing up-right diagonally: a large grey iron hammer head, a thick wooden handle with a leather grip.", "a gold hammer head engraved with runes and a big ruby, a gold-banded handle."),
    "froststar": ("1x1", "A four-pointed steel throwing star with pale frosty-blue edges and a hole in the middle.", "a sapphire-blue crystal star with silver tips and a white diamond centre."),
    "sword": ("1x3", "A plain sword standing perfectly vertical, point up: a straight steel blade, a simple iron crossguard, a leather-wrapped grip, a round iron pommel.", "a gleaming golden blade, a winged gold crossguard with a big sapphire, a gold grip."),
    "scythe": ("L_left_top", "A scythe: a long wooden handle stands along the LEFT side, its curved iron blade spans the TOP pointing to the RIGHT.", "a curved obsidian-black blade with a gold edge and an amethyst, a gold-banded handle."),
    "bow": ("1x2", "A plain wooden longbow standing upright, a simple string on the right, a leather grip.", "a moon-white silver bow with gold tips and a sapphire at the grip."),
    "trident": ("T_down", "An iron trident pointing UP: its three plain iron prongs and crossbar span the whole top half, a wooden shaft goes down the middle.", "a golden trident with sea-blue gems on the crossbar and gold coral shapes."),
    "target": ("1x2", "An archery target of plain straw and painted rings standing on a small wooden easel.", "a gold-rimmed target with a sun-shaped gold frame on a gold easel."),
    "flame": ("1x3", "A plain wooden staff standing perfectly vertical, an iron claw at the top holding a small flame.", "a crimson-and-gold staff with a gold claw holding a big red-orange meteor gem."),
    "thunderring": ("1x1", "A plain iron ring with a small purple stone marked with a tiny lightning bolt.", "a gold ring with a big amethyst holding a gold lightning bolt, diamonds round it."),
    "tome": ("2x1", "A closed plain leather-bound book lying horizontally, with an iron clasp and iron corners.", "a deep navy book with a gold sun-and-moon emblem, gold corners and gems."),
    "shield": ("2x2", "A round wooden shield with iron rim and an iron boss in the middle.", "an ornate gold-and-blue shield with a big gold star emblem and rivets."),
    "potion": ("1x1", "A plain round glass bottle of red potion with a cork.", "a heart-shaped crystal bottle of glowing red potion with an ornate gold cap and a ruby."),
    "bell": ("T_up", "An iron bell: its small handle at the top middle, the wide bell mouth across the whole bottom half.", "a gold bell with engraved patterns and a big ruby on its waist."),
    "clover": ("1x1", "A green four-leaf clover with a short stem.", "a clover with gold leaves edged in green and a ruby in the centre."),
    "gem": ("1x1", "A plain brass-and-iron pocket watch with a white dial and a ring on top.", "a gold pocket watch with a blue dial, an engraved gold band and four small sapphires."),
    "whet": ("2x1", "A dark iron blacksmith's anvil seen from the side.", "a black anvil with gold trim along its top and a big ruby on its side."),
    "bomb": ("1x1", "A round black iron bomb with a lit fuse on top.", "a round bomb with yellow-and-black hazard stripes, gold bands and a gold skull."),
    "boomerang": ("L_top_right", "A plain wooden boomerang shaped like an L: one arm across the whole TOP, the other going straight DOWN along the RIGHT side.", "a gold boomerang with engraved patterns and sapphires at its tips."),
    "tnt": ("2x1", "A bundle of three plain red dynamite sticks tied with rope, lying horizontally, a short fuse at the right end.", "four crimson dynamite sticks tied with gold bands and a gold skull plate, the same fuse."),
    "skull": ("1x1", "A plain bone-white skull with dark eye sockets and a crack on the forehead.", "the skull wearing an ornate gold crown with a purple gem, glowing purple eyes."),
    "candle": ("1x2", "A plain white candle with a small flame in a simple iron holder.", "a tall candle in an ornate gold holder with rubies and a bigger flame."),
    "scale": ("2x1", "A plain green dragon scale-mail sleeve lying across, its scales in neat rows with iron rivets.", "red dragon scales with gold edges and a gold dragon emblem."),
    "pouch": ("1x1", "A plain cloth coin pouch tied with a string, a coin peeking out.", "a purple velvet purse with a gold clasp, a diamond and gold coins spilling out."),
    "icespear": ("1x3", "A plain spear standing perfectly vertical: a wooden shaft with an ice-crystal spearhead and iron bands.", "a silver spear with a big sapphire ice-crystal head and silver-and-blue bands."),
    "snowball": ("1x1", "A big round snowball.", "an icy blue ball covered in sharp ice crystals and a silver frost crown."),
    "croctooth": ("1x2", "A green crocodile jaw standing upright, mouth open with white teeth.", "a golden crocodile jaw with ruby eyes and gold teeth."),
    "venom": ("1x1", "A plain round glass flask of green venom with a cork.", "a crystal flask of glowing green venom with a gold snake coiled round it and a gold cap."),
    "thornwhip": ("1x3", "A thorn whip hanging straight down: a green thorny vine with a plain wooden handle at the bottom.", "a vine with red roses and gold thorns, a gold handle with an emerald."),
    "elvenbow": ("1x3", "A plain wooden longbow standing perfectly vertical with a few green leaves, the string on the right.", "a white-and-gold bow with white flowers along it and gold tips."),
    "holywater": ("1x1", "A plain round blue glass flask of holy water with a cork.", "a crystal flask with small gold wings, a gold cap and a gold star emblem."),
    "mace": ("1x2", "A mace standing upright: a round iron head with short spikes at the top, a wooden handle with a leather grip.", "a gold spiked head with a big sapphire, a gold handle with silver bands."),
    "stake": ("1x2", "A plain sharpened wooden stake standing upright, point up, a leather-wrapped grip.", "an ivory-and-gold stake with a gold sun emblem and a diamond."),
    "crossbow": ("T_down", "A plain crossbow pointing UP: steel bow limbs span the whole top half, a wooden stock goes down the middle.", "a dark purple-and-gold crossbow with a red gem and silver bolt."),
}

def draft(id, top=False):
    return os.path.join(DRAFTS, "it_%s%s.png" % (id, "_max" if top else ""))


def run(args):
    r = subprocess.run([sys.executable, GEN] + args, cwd=REPO, capture_output=True, text=True)
    out = (r.stdout + r.stderr).strip().splitlines()
    return "\n".join(l for l in out if "saved" in l or "FAILED" in l or "rror" in l) or "\n".join(out[-3:])


# Star 1 is plain gear (the user's call, 2026-12-15: simple icons, mostly iron, steel and wood); only the evolved top
# star is grand.
PLAIN = ("A plain, simple, everyday version: made mostly of iron, steel and wood (leather, rope, cloth, glass where it needs "
         "them), muted natural colours, no gold, no gems, no ornaments, few details.")


def gen1(id):
    fp, star1, _ = ITEMS[id]
    size, words = FIT[fp]
    return run(["gen", "--preset", "items_v11", "--name", id, "--size", size, "--prompt", star1 + " " + PLAIN + " " + words])


def gen5(id):
    fp, _, top = ITEMS[id]
    size, words = FIT[fp]
    prompt = ("Turn this plain game item into its grand, legendary evolved version: " + top + " Rich materials (polished "
              "gold, silver, jewels, ornate engraving), bold and impressive, clearly more precious than the plain one. Keep the "
              "same kind of object, the same overall silhouette and layout, the dark navy outline and the white die-cut "
              "border. Still chunky and readable. No glow, no sparkles, no halo, no light rays. " + words)
    return run(["edit", "--preset", "items_v11", "--image", draft(id), "--name", id + "_max", "--size", size, "--prompt", prompt])


def batch(fn, ids, top, force):
    todo = [i for i in ids if force or not os.path.exists(draft(i, top))]
    if top:
        missing = [i for i in todo if not os.path.exists(draft(i))]
        if missing:
            print("no star 1 draft yet:", " ".join(missing))
        todo = [i for i in todo if i not in missing]
    print("drawing", len(todo), ":", " ".join(todo))
    with cf.ThreadPoolExecutor(max_workers=12) as ex:
        for id, out in zip(todo, ex.map(fn, todo)):
            print(id, "|", out)


def fit_into(pic, w, h, avail_w, avail_h):
    pic = pic.crop(pic.getbbox())
    s = min(avail_w / pic.width, avail_h / pic.height)
    pic = pic.resize((max(1, round(pic.width * s)), max(1, round(pic.height * s))), Image.LANCZOS)
    c = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    c.alpha_composite(pic, ((w - pic.width) // 2, (h - pic.height) // 2))
    return c


def install_one(id, top):
    src = draft(id, top)
    if not os.path.exists(src):
        return "missing draft " + os.path.basename(src)
    pic = Image.open(src).convert("RGBA")
    belly = os.path.join(ART, "Items", "Max", "item_%s_max_art.png" % id) if top else os.path.join(ART, "Items", "item_%s_art.png" % id)
    icon = os.path.join(ART, "Icons", "item_%s%s.png" % (id, "_max" if top else ""))
    w, h = Image.open(belly).size
    pad = CANVAS_MARGIN + CELL_PAD
    fit_into(pic, w, h, w - 2 * pad, h - 2 * pad).save(belly)
    iw, ih = Image.open(icon).size
    fit_into(pic, iw, ih, iw * ICON_FILL, ih * ICON_FILL).save(icon)
    return "ok %s %dx%d" % (os.path.basename(belly), w, h)


def sheet():
    sp = {it["id"]: it for it in json.load(open(os.path.join(ART, "item_sprites.json")))["items"]}
    tiles = []
    for id in ITEMS:
        for top in (False, True):
            blk = Image.open(os.path.join(ART, "Items", sp[id]["block"] + ".png")).convert("RGBA")
            if sp[id]["turn"]:
                blk = blk.rotate(-90 * sp[id]["turn"], expand=True)
            art = os.path.join(ART, "Items", "Max", "item_%s_max_art.png" % id) if top else os.path.join(ART, "Items", "item_%s_art.png" % id)
            c = Image.new("RGBA", blk.size, (0, 0, 0, 0))
            c.alpha_composite(blk)
            c.alpha_composite(Image.open(art).convert("RGBA").resize(blk.size))
            tiles.append(c)
    cols, cell = 12, 300
    rows = (len(tiles) + cols - 1) // cols
    out = Image.new("RGBA", (cols * cell, rows * cell), (170, 229, 253, 255))
    for k, t in enumerate(tiles):
        t.thumbnail((cell - 16, cell - 16), Image.LANCZOS)
        x, y = (k % cols) * cell, (k // cols) * cell
        out.alpha_composite(t, (x + (cell - t.width) // 2, y + (cell - t.height) // 2))
    dst = os.path.join(DRAFTS, "_sheet.png")
    out.convert("RGB").save(dst)
    print("sheet", dst)


def main():
    if len(sys.argv) < 2:
        print(__doc__)
        return
    cmd, args = sys.argv[1], [a for a in sys.argv[2:] if not a.startswith("--")]
    force = "--force" in sys.argv
    ids = args or list(ITEMS)
    if cmd == "gen1":
        batch(gen1, ids, False, force)
    elif cmd == "gen5":
        batch(gen5, ids, True, force)
    elif cmd == "install":
        for id in ids:
            print(id, install_one(id, False), "|", install_one(id, True))
    elif cmd == "sheet":
        sheet()
    else:
        print(__doc__)


if __name__ == "__main__":
    main()
