# Art, audio and fonts

Everything under `Assets/_Mimic/Art/` and `Sound/` is **generated or downloaded by a script**.
Nothing is hand-drawn, and no PNG or WAV is edited by hand: change the job that makes it and re-run.
The UI chrome and fonts are the exception: they come from the Layer Lab **GUI Pro-FantasyHero** pack
(`Assets/Layer Lab/GUI Pro-FantasyHero/`, bought, never edited; see [ui.md](ui.md), "Look"), and so are the
unused ColorTD leftovers in `Sound/ColorTD/` (see "Audio: the ColorTD leftovers" below). The per-file list (size, pivot, which demo function draws it) is
[tools/mimic/bake/MANIFEST.md](../../tools/mimic/bake/MANIFEST.md).

## Art: baked from the demo's canvas code

```
node tools/mimic/bake/bake.js [group]       # fx icons items enemies mimic corridor menu ui; ~7 s for all
                                            # (a substring: `icons` = all icons, `icons-mutation` / `icons-drawn` = one set)
node tools/mimic/bake/manifest_md.js        # regenerate MANIFEST.md
python tools/mimic/bake/contact_sheet.py    # tools/mimic/bake/out/contact_sheet.png + sheet_<Folder>.png
```

`bake.js` (Node, no npm packages) serves the repo root over HTTP on localhost, starts headless
Chrome (or Edge) on `harness.html`, and writes each PNG the page posts back. The page loads the
demo's own `mimic-gobble-fpv/js/*.js` unchanged, except for the two font constants in `render.js` and the
belly's rows (`CFG.LAYOUT.rows = 4` in `harness.js`: the port's belly is 6 x 4, so the chest, its board, the carpet
and the column hexes are baked for it).
**What the port has and the demo does not** (2026-12-08, chapter 5 on) is in `port_config.js`, the first job file: it
adds to the demo's tables only what a job reads (a theme's palette in `THEMES`, a hex's colour and icon in `CFG.TELE`,
a foe's size, look and casts in `CFG.ENEMIES` (its casts give the hexes' rect warnings), an item's shape and type in
`CFG.ITEMS`, a chapter's icon and theme in `CFG.CHAPTERS`). The Unity assets stay the
source of truth for every number. The corridor job bakes only the themes in `CORRIDOR_THEMES` (a theme whose painted
corridor is not in `source/corridor/` yet is left out); the menu job baked only `menu_jaws` since the chapter pictures
went (2026-12-16), and `menu_jaws` left the game on 2026-12-17 (do not copy it back after a bake). A
theme's stage and carpet (`Mimic/stage_bg_{theme}`, `carpet_{theme}`) also need it in `ArtTables.Themes`.
`jobs_*.js` say what to draw. `split.js` holds copies of `drawCorridor` and the mine/lair scenery
with the time-driven lines taken out (see *Corridor* in the manifest). If the demo's corridor code
changes, re-copy those functions.

- **1 logical px = 0.01 unit, always.** The demo's frame is 720x1280 logical px. A sprite is baked at
  k texture px per logical px (2 by default), and its PPU is `100 * k`. Both are recorded in
  `Art/art_pivots.json` together with the pivot and the 9-slice border.
- **Import settings come from `Scripts/Editor/UI/MimicArtPostprocessor.cs`** for every texture under
  `Art/`: Sprite, Single, no mips, bilinear, clamp, alpha is transparency, plus the pivot / PPU /
  border from the json, and the Android / WebGL compression rows (see *Texture compression* below).
  Never set these by hand in the Inspector, because the next import overwrites
  them. If a re-bake changes only the json, the postprocessor reimports the sprites whose settings
  no longer match.
- **No menu or HUD chrome is baked any more.** The `kit` group (the demo's CSS boxes), the HUD pieces
  of the `ui` group, the chapter chests of `menu` and the `ui_*` icons the pack covers were dropped
  on 2026-10-30 for GUI Pro-FantasyHero. `Ui/` keeps only what the belly draws in world space
  (`panel_fill` / `panel_frame` / `soft_shadow` and `box_fill` / `box_frame` for the item card, `ribbon_red`, `merge_tag`):
  `SpriteFit` reads the baked pivot as the art's margin, which the pack's sprites do not carry.
- **Colours of foes and hexes are on `Data/MimicPalette.asset`**, tuned there. **Tools ▸ Mimic ▸ Build Catalogs** keeps every
  foe and hex row it finds on the palette (2026-12-08; before, it rebuilt them from `config.json` and dropped the rows
  of anything the demo did not have) and only adds the ids it lacks from `config.json` `visual`.
- **White sprites are tinted from data.** When the demo picks a colour at runtime (glows, aura,
  evolve ring, tele countdown, panel frames), the sprite is baked white. The colour is in
  `tools/mimic/config.json` (`visual`), in `bake/out/tables/corridor_*.json`, or in the manifest note.

**Until 2026-12-15 the item pictures were vector cartoons** (since then: "Art: the item set" below; do not run the
`items` bake job any more, it would write the old items' pictures over the new ones) (`item_art.js`, 2026-10-30), not emoji: one drawing per item in its
rotation-0 cell box, baked once over the item's rotation-0 tile block (`Items/item_{id}_art`) and fitted to
the icon square (`Icons/item_{id}`, used by the menu, reward cards, floor loot and thrown items). The tile
colour is the item's type, its first tag (`TILE`: the demo's tags on the GD's types; `TILE_COLOR`: the GD's tag
sheet, 2026-11-06, the same hexes as `MimicCatalogBuilder.TypeHex`). The bake reads the demo's `config.js` tags, so
an item whose first tag in `Items.asset` is not the demo's gets a `PORT_TILE` entry (the Holy Bell: Holy, the demo
heal; the Bullseye, the Anvil and the Spellbook: Boost since 2026-11-11, the demo ranged, blade and magic: every item
that buffs its neighbours is Boost, on a pink block since 2026-11-12: the yellow one hid the yellow stars). A GD who changes an item's first
tag in the Designer gets the new colour on the card at once, on the block only after that entry, `node
tools/mimic/bake/bake.js items` (then `git checkout` the hand-made fang art, see below) and **Tools ▸ Mimic ▸ Art
Tables ▸ Refresh Belly Art**. A new item needs an entry in `ITEM_ART`, or the bake fails. An item the port has and the
demo does not still goes in the demo's `config.js` `ITEMS`, for the bake alone, at rarity 0 so the demo never drops it:
the Coin Pouch (`pouch`, 2026-11-19, a burlap sack with a gold coin on a `resource` leather-brown `#9c6438` block; then
`bake.js icons`, `git checkout` the fang icon too, and **Tools ▸ Mimic ▸ Build Catalogs** for its icon).
In the belly the picture is shrunk to keep its ink `ART_FIT` inside its tiles; on an L / T shape draw it
clear of the empty cell yourself (the shrink only looks at the bounding box). See the
"Item pictures" decision in [MANIFEST.md](../../tools/mimic/bake/MANIFEST.md).

**Every item sprite is baked once and turned with the item** (the user's call, 2026-11-02: no sprite per
rotation). Each has its pivot on the centre of its cell box, so `ItemView` turns the SpriteRenderers 90 deg
clockwise per quarter turn about it and they land on the rotation's box; the menu's `ItemArt` turns each
Image and swaps its sides. The light turns too (the block's bevel and the stone gradient sit at the top at
180 deg). Two kinds:

- **The picture**, one per item (`item_{id}_art`), baked at the item's rotation 0: turned `Rot`.
- **The block and the shape layers** depend on the cells alone, so `jobs_items.js` bakes them once per
  shape, in its canonical turn (of its four rotations, the one with the smallest key, `canonOf`):
  `block_{tile}_{fp}`, `shape_{fp}[_ring|_glow|_stone]`, `fp` = box size + cells row by row, e.g.
  `2x2_0111` for every L of three cells. Every item with that shape shares them: turned `Turn + Rot`,
  `Turn` being the item's own offset from the canonical turn.
- **The coats** (job `coats`, 2026-12-08): `shape_{fp}_ice`, `shape_{fp}_mud`, `shape_{fp}_vine` (chapter 7: roots
  crossing each cell both ways, a leaf on each, the item dim under them) and `shape_{fp}_blood` (chapter 9, 2026-12-10: a
  glossy deep red, darker clots with a shine, a bubble per cell, the item dim under it), what a stunned item wears when its
  hex's `Look` is not the stone ([sim.md](sim.md) "Hex coats"). Baked like `shape_{fp}_stone` (same box, pivot and
  canonical turn) and turned the same way, so nothing in them points one way: clear blue ice with a frosted rim, a crack
  and a glint per cell (the picture shows through), or wet mud with lumps and a bubble per cell. Their own job, so a run
  of it leaves the hand-made item pictures alone. Refresh Belly Art picks them up (optional: a shape with none wears
  the stone). The rim is a band, the shape less the shape inset, not a stroke of `shapePath` (see below).
- **The sick marks** (job `icons-status`, 2026-12-08): `Icons/ui_frost` ❄️ and `Icons/ui_mud` 🐌, the corner mark of an
  item a frost or mud Sick hex slowed down (`ItemView` `SickStyle.Mark`; the demo's plague keeps `ui_sick` ☠️). Their own
  group, so a run of it leaves the hand-made icons alone.

The bake writes `Art/item_sprites.json` (per item: picture, block, shape, turn) and `ArtTables` (Refresh
Belly Art) fills `BellyArt` from it; `UiArt` reads the items from `BellyArt`.

**The port's own pictures** (2026-11-05): id `coin` is drawn as a **war crown**, id `gem` as a **golden
pocket watch** and id `whet` as an **anvil**, not the demo's money bag, cut gem and whetstone, so the picture fits
the effect (all adjacent items +damage / +speed, adjacent blades +damage). The ids, shapes and tags stay the demo's.

⚠️ **Some baked sprites were replaced by hand afterwards**: `Items/item_fang_art` + `Icons/item_fang` (34c6b21e),
`Icons/ui_spit` (1076dc4c; deleted 2026-12-17, nothing shows spit any more), `Fx/chomp_upper` + `chomp_lower` (2026-12-17:
the baked wooden lid recoloured to the slime's blue jelly and navy ink, teeth kept). The `items`, `icons` and `icons-drawn` jobs overwrite them: after a bake, `git checkout` those files (and `art_pivots.json` /
`out/manifest.json` if only those entries changed). Today: 22 pictures, 16 blocks,
6 shapes x 4 layers, 2 evo badges (64 files, 530 before 2026-11-02), and 6 shapes x 3 coats (job `coats`). A block colour has a name
(`TILE_COLOR`): its type (`block_melee_1x1_1`, ...; until 2026-11-06 a colour, `block_blue_*`).

⚠️ **The bake never deletes a PNG.** A sprite a job stops baking stays on disk, in its atlas and in git.
`bake.js` lists every PNG under `Art/` that is no longer in the manifest at the end of a run: delete
those with their `.meta`, then run the Art Tables refresh, and grep the prefabs for their GUIDs (a
prefab can hold one as a placeholder sprite).

**42 foes since 2026-12-17** (the roster cut, [sim.md](sim.md) "42 foes, met again from chapter to chapter"): `FoeArt`,
`IconCatalog` and `MimicPalette` list only those. The 27 cut foes' pictures (Frost Raider, Great Yeti, Croc Brute, Elf
Queen, Werewolf Alpha...: 135 sprites in `Art/Enemies/`, 27 portraits in `Art/Icons/`) and their `art_pivots.json`
entries were deleted the same day (the user's call).

### The foes' art in the slime theme (2026-12-17, `tools/mimic/foes/`)

The user's call (2026-12-17): the foes look like the chibi adventurers of the approved fight concept
(`GPTImage/ui_concept`), not the old Mimic's: a big round head, two black oval eyes and nothing else on the face
(a skull, a goblin's grin, a toad's mouth where the foe needs one), flat colours with one shade and one highlight, the
UI's dark teal outline `#12303A`. A first try with other body shapes and more detail (bean, 3-heads hero, brawler) was
turned down for this one. Every foe, its enraged / broken form, bone piles, coffin and wings is a gpt-image picture,
drawn by preset `foes_jelly` (`.claude/gpt-image/presets/`; its refs are the two the user picked, the Warrior and the
Paladin of Light, and the concept's three foes).

- `foes.json`: what each picture shows (the preset carries the style); a variant redraws its foe's picture (`edit`)
  or refers to it (`ref`).
- `gen_foes.py [names] [--jobs 8]`: draws what has no picture in `source/` yet into `GPTImage/foes_jelly/foe_v3_*`;
  `--keep names` copies the drafts that passed into `source/` (trimmed).
- `source/{name}.png`: the pictures the game is built from, full size.
- `install_foes.py [ids] [--sheet]`: writes the game's sprites under their old names (the `.meta`, `FoeArt` and every
  reference stay) and their `art_pivots.json` entries: idle with the pivot on the feet, `_flash` (everything lighter
  than the ink turns white), `_stepA` / `_stepB` for the foes that walk (the old bake's leg band: the bottom 0.3r cut at
  the gap between the feet, each half stretched / shrunk by 0.15r), the enraged / broken forms with theirs, the bone
  piles and coffin, the wings (pivot on the root), and the Encyclopedia portrait `Icons/enemy_{id}.png` (256, wings
  on, a soft shadow). Each sprite keeps the logical size its old one had (content height; a pile's or wing's width),
  read from the PNG and its ppu, so it can run again; a flyer keeps the 34 px hover gap under its body. The burrow
  mounds (miner, King Croc, zombie) are still the bake's.
- **4 texture px a logical px** (PPU 400): a foe is drawn x2.25 (`FoeView._size`) and up to K 1.43 at the mouth
  (`Rules.Fpv`), ~4.8 screen px a logical px on a 1080-wide phone; the old bake's 2 (shipped at 1.5) was blown up
  ~2.5x there. `TextureOverrides` ships `Enemies/` above 2x as drawn. The Field atlas grows to several 2048 pages.

*History, replaced by the section above on 2026-12-17:* **Chapters 5 to 7's foes were ChatGPT pictures from 2026-12-09** (the user's call): three concept lineups drawn from
a sheet of chapters 1-4's foes, cut apart and fitted into the old sprites by a local script (same height and feet, wider
canvas where needed, so `art_pivots.json`'s pivot x moved); flash, stepA / stepB and the enraged frames (Yeti, King
Croc) and the bestiary icons were rebuilt from them the way the bake builds them. The crocs' `burrow` ripples are
unchanged (their pale rings were cut out later, see below). The rest of the paragraph below describes how they were first made.

*History:* **Chapters 5 to 9's art was drawn in code at first** (2026-12-08, the user's call: no image service, "gen tạm"; for
chapter 7, code first and painted pictures later): their foes and the bosses' enraged forms (`source/soldiers/`:
chapter 5's seven and the Great Yeti's, chapter 6's eight and King Croc's, chapter 7's nine, chapter 8's five with the
Ghoul King's and the Horseman's and the Zombie lying in its grave, `zombie_bones`, chapter 9's nine with the Werewolf's,
the Werewolf Alpha's and the Vampire Lord's coffin, `vampirelord_bones`, which `soldier_art.js` lights red instead of the
undead's green; the Vampire Bat's body and its right wing apart, `bat_wing`, baked like the Dragon Rider's wing at
`SOLDIER_WING_R` 2r wide instead of 1.6r so the game can flap it), their two gift items each
at star 1 and the top star (`source/items/`), and their corridors and flames (`source/corridor/`: chapter 1's in ice-cave
colours with icicles and snow; in murky swamp colours with moss, vines, black pools, lily pads and reeds, an amber flame;
in old-forest colours with a leaf canopy, roots down the walls' edges, shafts of sunlight, fallen leaves and glowing
mushrooms, a pale gold flame; in cold moonlit stone with a round window on the full moon, headstones where chapter 1
keeps its crates, an iron fence, cobwebs and low fog, a pale violet flame; as a vampire's hall in dark plum stone with a
red carpet, a round window on a red moon, portraits, velvet curtains, upright coffins and candle stands, a crimson
flame) were made by small Python scripts kept off the repo, in the foes' style (chibi, front view, thick dark-brown ink, flat fills with a shade
and a light band). They go through the bake like painted ones (SOLDIER_TALL, `port_config.js`), so painted pictures
replace them by replacing those files and baking again. An item with a picture instead of a drawing is in
`PORT_ITEM_PICTURES` (`port_config.js`): `item_art.js` fits `source/items/{id}.png` into its box, and the bake also writes
its top star's `Items/Max/item_{id}_max_art.png` and `Icons/item_{id}_max.png` from `{id}_max.png` (the demo's items get
theirs from `tools/mimic/max_art`). A foe with `noLegs` gets no walk steps: the snowman, and the Bloated Toad and the
Froglet, whose round bodies sit on the ground, so the leg cut would tear their bellies (they hop with the walk bob).
The Bloated Toad's painted picture has its feet apart from its belly, so it got `enemy_toad_stepA/B` by hand on
2026-12-14 (the user's call: it should move its legs): the bottom 44 px of each outer 72 px column, its foot, squeezed
6 px up, left foot for A, right for B, same canvas and pivot as the idle; wired in `FoeArt`, with `Cadence` 0.55 there (a slower hop, the user's call). A rebake does not make
them (`noLegs`), so keep the files. A
swimmer (`ripple` in `port_config.js`: Croc Brute, King Croc) gets `_burrow0..3` drawn by `jobs_enemies.js paintRipple`
instead of the miner's mound: its eyes and snout above a dark pool; `FoeArt.Burrow` takes them as it takes the mound.
The pale halo, rings and bubble round the pool were cut out of the PNGs on 2026-12-14 (the user's call: they read
as an odd fog); `paintRipple` is no longer in the repo, so the PNGs are the source now. The torch flames (`Corridor/torch_flame_*`, listed in the `Field` atlas) and their sources were removed on 2026-12-16.
A sprite added to an atlas after its import keeps the compressed import a loose sprite gets: run **Tools ▸ Mimic ▸
Build ▸ Apply Texture Overrides** after listing it (the glacier's torch flames had missed it until chapter 6).

**Every adventurer is a painted picture** (`soldier_art.js`, 2026-11-02/03): the common foes and bosses of
all four chapters come from ChatGPT sheets (project "[Hybrid Team] Lion Fantasy Artstyle", chat "Create
Character Sheet"), split into `tools/mimic/bake/source/soldiers/{name}.png`, instead of the demo's `drawEnemy`
body. Each is placed with its feet at 0.95r and scaled to `SOLDIER_TALL[type]` r tall (about 2.7 for a common
foe, 3 for a boss, which is also drawn with more detail), so pivot and hp-bar room stay the demo's.
`SOLDIER_VARIANT` gives a foe its other pictures, drawn at its base picture's scale: `enraged` (golem's broken
shell, berserker, slayer), `bones` (the pile skeleton and death knight lie in while `reviveT > 0`, with the
demo's shadow and green glow) and `wing` (rider: root at the picture's left edge, baked apart as
`enemy_rider_wing` and drawn behind the body only in whole-figure draws like the menu and bestiary). A flyer
hangs 34 px over its feet like the demo's. Every foe is drawn in a strict front view with an angry face (2026-11-03: each sheet redrawn by ChatGPT
from the previous one, front-facing, symmetric stance, feet apart). The walk steps
step the legs like the demo's: the bottom `SOLDIER_LEG` r of the picture is cut at the gap between the feet
(`soldierSplit`, the middle under a robe) and one half is stretched, the other shrunk, by `SOLDIER_STEP` r at the
feet, so one foot goes down and the other up while the body stays; nothing tilts, so a foe always faces the player.
Every foe but the ghost (it floats) gets the two step pictures, the golem's shell and broken form too since
2026-11-13 (`jobs_enemies.js` used to skip the demo's leg-less forms); how fast each steps is `FoeArt`'s, see
[field-view.md](field-view.md) "The walk". The hit flash whitens every pixel lighter than the ink. The file wraps `R.drawEnemy`, so `Enemies/`, the bestiary
portraits (`Icons/enemy_{type}`) pick it up (the menu's chapter pictures hold no foes since 2026-11-03); the
miner's burrow mound is still the demo's. To redo one, replace its source PNG (transparent, feet at the bottom)
and re-bake `enemies` and `icons`; to add one, also give it a `SOLDIER_TALL` entry.

**Each foe has its own folder** (the user's call, 2026-12-08: one flat `Enemies/` of 130 files was hard to browse):
`Enemies/{type}/enemy_{type}[_{state}].png`, its variants (`_enraged`, `_broken`, `_bones`, `_burrow0..3`, `_wing`) with
it. The bake writes there (`jobs_enemies.js`); the `Field` atlas packs `Art/Enemies` with its subfolders, and
`FoeArt.asset` holds the sprites by GUID, so a move keeps them. The bestiary portraits stay in `Icons/enemy_{type}`.

**Drawn icons are in the GUI Pro-FantasyHero pack's icon style** (the painter `pkPart()`, `PK` colours, in
`talent_art.js`, on the item painter's layers and mask builders). It was written for the talent icons (2026-11-09,
the user's call: follow the pack's icons, `Icon_ItemIcons/ItemIcon_*`); the drawn `ui_*` icons use it now:

- **One object, no badge**, filling the square, fitted like a 1x1 item's icon (106 px).
- **Flat bright colours cut into two-tone facets**: the lit half up and to the left, the shaded half down and to the
  right (`leftOf`, `upLeftOf`, `side`), a shaded band of thickness along the bottom-right edge, a small white spot.
- **The pack's thick navy ink** (`PK_INK` #151428) round the whole picture, navy only where one part must stand off
  another (`PK_LINE`).
- **The pack's own symbol for a stat** where it has one (sword = damage, as the stats bar's `ItemIcon_Gear_Sword`;
  sword and red slash = crit; red burst = crit damage; steel-and-blue shield = defense), otherwise a thing of the
  game's world. ⚠️ Keep them simple (one object, two only when the second is the point) and check them at ~72-100 px.

⚠️ **Drawn and mutation icons show only things of the game's world** (the user's call, 2026-11-09: "why is there a
shark?"): the Mimic and its parts, the game's items, loot, foes, and the UI's own symbols (the pack's, an item's
stars). No outside objects or animals, even when a name is a metaphor: the demo's Shark Jaw and Treasure
Magnet brought a shark and a magnet (now Long Fangs and Good Taste), and a drumstick stood for Hiccups before they
were redrawn.

The talent and quest icons went with those features on 2026-12-15 (`Icons/talent_*`, `Icons/quest_*` deleted, and
their jobs out of `jobs_icons.js`). `talent_art.js` and `source/talents/` stay: `UI_DRAWN`
takes its navy ink and `pkPart`.

**A `ui_*` icon that neither the pack nor a fitting emoji covers is drawn in the same style** (`jobs_icons.js`
`UI_DRAWN`, job `icons-drawn`, fitted in a 1 x 1 box and outlined in the pack's navy ink). Two so far:
- **spit** (`ui_spit`; deleted 2026-12-17 with the game-over Spits line, `ui_lips` and `ui_yum` with it) was a green curved arrow thrown up and
  over and down to the right, a thin swoosh under its tail (2026-11-13, the user's call and shape: the vomiting face 🤮
  went). The file in the repo is a hand-made redraw (1076dc4c): `git checkout` it after the job.
- **xp** (`ui_xp`, the game-over XP tile; unused since the account level went, 2026-12-16) is the word **EXP** in the UI font's black weight (Nunito Black), yellow like
  the pack's gold coin, its top half lit, the shade band and navy ink round it (2026-11-25, the user's call: the
  sparkles ✨ did not read as XP). The word is 1.06 boxes wide (`XP_WIDTH`), wider than the 1 x 1 box, so it
  still reads in the 84-unit tile.

**Slime mutation icons (2026-12-17)**

Run `node tools/mimic/bake/bake.js icons-mutation` to rebuild the 12 active sprites from
`tools/mimic/bake/slime_mutations.png`, a transparent 4 by 3 sheet generated with gpt-image.
`jobs_mutations.js` maps cells to stable save IDs in row order, trims transparent edges and centers
each symbol in a 256 px square. Keep the existing sprite GUIDs and center pivots.
This job runs independently of the demo and leaves shared pivot data unchanged.
Names and descriptions live in `Mutations.asset` and are mirrored in `tools/mimic/strings_en.json`.

The other emoji icons (chapters, tele, UI) stay bare Noto glyphs (until 2026-11-09 the mutation and talent
emoji had one ink outline round them).

⚠️ **Emoji are Noto Color Emoji (OFL 1.1)**, loaded from `tools/mimic/bake/vendor/Noto-COLRv1.ttf`.
Segoe UI Emoji, which the demo uses on Windows, is not licensed for a shipped game. Chrome silently
falls back to a system font for any glyph a web font lacks, so the icon job renders each emoji with
Noto and with Segoe, and fails the bake if the two match.

⚠️ **The demo's `shapePath` is a union of overlapping rects.** Filling it is fine. Stroking it also
strokes the seams between cells (the demo hides them under the fill, except the rarity line). Any
new outline of an item shape must cut the interior out with the shape inset (see `jobs_items.js`).

⚠️ **Canvas `shadowBlur` and strokes reach past the shape.** Every job draws into a generous box and
the harness alpha-crops the result. A pivot is a logical point, converted after the crop, so it can
sit outside 0..1 (for example, the tele fills whose pivot is the cell corner).

## Art: the item set (gpt-image, 2026-12-15)

The 33 items of [belly-and-input.md](belly-and-input.md) "The item set" (26 old Mimic items back, seven new ones) all
have new pictures in this style (the user's calls, 2026-12-15: the old items drawn again like the new ones). Every picture is drawn with
the gpt-image skill, preset `items_v11` (`.claude/gpt-image/presets/items_v11.json`: the style the user picked, glossy
stickers with a dark navy outline and a thick white die-cut border; refs in `.claude/gpt-image/refs/items_v11/`), and
fitted by `tools/mimic/items_art/items_v11.py`:

```
python tools/mimic/items_art/items_v11.py gen1 [id ...]    # star 1 drafts -> GPTImage/items_v11/it_<id>.png
python tools/mimic/items_art/items_v11.py gen5 [id ...]    # the top star: an edit of the star 1 draft, same silhouette
python tools/mimic/items_art/items_v11.py install [id ...] # overwrite the game's files (sizes, .meta, GUIDs kept)
python tools/mimic/items_art/items_v11.py sheet            # GPTImage/items_v11/_sheet.png: each item on its block
python tools/mimic/items_art/blocks.py                     # the type blocks, and item_sprites.json (--recolour: new colours)
```

`ITEMS` in the script says what each item is (footprint word, star 1, top star); `FIT` words each footprint (an L or
a T keeps its empty cells clear). **Star 1 is plain gear, only the evolved top star is grand** (the user's call,
2026-12-15): `gen1` adds `PLAIN` (mostly iron, steel and wood, leather, rope, cloth or glass where needed, muted, no gold,
no gems, no ornaments); `gen5` turns the star 1 draft into a grand, legendary version (polished gold, silver, jewels,
engraving), same object and silhouette, still no glow, sparkles, halo or rays. Stars 1-4 show the star 1 picture, the
top star (`Star.Max`) its own. A draft that exists is kept (the tool saves a second one as `_2`: delete the old one
first). `install` writes `Art/Items/item_<id>_art.png` (the belly picture, 18 px inside the rotation-0 cell box),
`Items/Max/item_<id>_max_art.png`, and the 256 px `Icons/item_<id>.png` / `item_<id>_max.png`. Slender 1x3 items come out
thin: their prompts ask for a CHUNKY, THICK item as wide as the picture. Keep faces off plants (a flower once came out
like a famous game's fire flower).

**Blocks**: `block_<role>_<footprint>` in the role's colour (`MimicCatalogBuilder.TypeHex`, `blocks.py` `HEX`; new
colours on 2026-12-17, put on the blocks in place by `blocks.py --recolour`, GUIDs kept). The roles took colours
blocks already had, so `blocks.py` renamed the blocks of that colour (GUID kept) and recoloured another colour's block
of the same footprint for the ones it lacked (hue moved, shading kept; a `.meta` copied with a new GUID;
`art_pivots.json` rows added). Blocks no item uses are still in `Art/Items/` (`block_crystal_*`, `block_fire_*`,
`block_goo_1x3_111`, `block_ice_*`, `block_light_*`, `block_explosion_1x1_1`, `block_melee_2x2_0111`, `block_ranged_2x2_1111`).

**Shots**: a thrown item flies as its icon, or as `Icons/shot_<id>.png` when there is one (`FieldIcons.Shot`; the Bee
Hive's bee was one while it was an item). Arrows, fireballs and bolts keep their old sprites.

After a change: **Tools ▸ Mimic ▸ Build Catalogs** (icons) and **Art Tables ▸ Refresh Belly Art**.

## Art: the top star's pictures (generated, 2026-12-03; replaced 2026-12-15 by the item set above)

The generator (`tools/mimic/max_art/`: `import_max_art.py`, `cut_bg.py`, `sheet.py`, the `src/`, `base/` and `style/`
pictures) lives on the art machine only, not in the repo (the user's rule, 2026-12-07: generator tools stay local; an
art push carries only the pictures and their `.meta`). What follows is how it works there.
An item at its top star (`Star.Max`, 5, the ultimate evolution) has its own picture (the user's call, 2026-12-03).
Like the intro comic these are not baked: ChatGPT drew them (image generation) from each item's own picture,
with the finished Moonlight Bow as the style reference; the user's calls: no effects in the sprite (no sparkles,
glow, rings, light rays), a royal gold Fang, an open Celestial Tome, no infinity sign on the Watch of Eternity,
a round Mini Nuke, a plain Cave-In bundle (no rocks or detonator); the Bell, the Target and the Potion redrawn on
their star-1 silhouettes, with no wings, halo or feather (2026-12-04: those did not fit their tiles; the Target's
white between its legs, closed in, was cleared by hand after `cut_bg.py`); the Watch of Eternity made plainer (no gears or
scrollwork: a blue dial, an engraved gold band, four small blue gems; its ring's hole cleared the same way). The originals are kept at
`tools/mimic/max_art/src/<id>.png` (transparent, about 1254 px).

```
python tools/mimic/max_art/import_max_art.py     # fits, writes, wires
python tools/mimic/max_art/sheet.py out.png      # each item next to its top star, to check
```

The import scales each original so its long side matches the item's own picture (a wider guard may stick out
of its box, never off the canvas), centred on it, on the same canvas, so it lies where the old one did. The belly
picture is then shrunk, where it must, to stay 9 px (at an 88-px cell) inside its cell box, as the items' own
pictures do (`CELL_PAD`; the user's call, 2026-12-04: the Trident and the Target stuck out of their tiles, the
Sword, the Fire Staff, the Pick and the Tome touched the edge; the Target, wide on its upright 1x2, came out the
smallest). For an item whose shape is not its whole box (Axe, Trident, Bell, Pick), the import warns when a belly
picture has ink outside its own cells less `CELL_PAD` (`check_shape`, cells from `Items.asset`). It does not shrink
it: the shrunk Axe and Bell looked worse than the overflow (the user's call, 2026-12-04). Redraw such a picture to fit
its cells instead. A few px into the pad is fine; the Axe's blade hanging into the empty corner was not. The HUD icon is not shrunk:
`Art/Items/Max/item_<id>_max_art.png` (the belly picture, `BellyArt.ItemLayers.PictureMax`) and
`Art/Icons/item_<id>_max.png` (256, the HUD icon, `IconCatalog` key `item_<id>_max`). Each `.meta` is a copy
of the item's own picture's with a new guid (kept on a re-run), and the script writes both into
`BellyArt.asset` and `IconCatalog.asset` itself, as Refresh Belly Art and Build Catalogs would (both pick the
files up too: `ArtTables` looks for `Items/Max/item_<id>_max_art`, the catalog takes every file under `Icons`).
The `Belly` and `Icons` atlases pack them with their folders. An item with no top-star picture keeps its own.
⚠️ **The Bow's and the Sword's top-star icons are not fitted to their star-1 icons** (2026-12-07: the top-star
showcase showed the Bow small). The import fitted them to their baked star-1 icons, which lie on the diagonal: a
diagonal's box is only about 0.7 of its length, so the upright top stars came out filling 0.6 of the 256 canvas, the
rest about 0.8 (and the upright star-1 redraws, fitted back to them, were as small). `Icons/item_bow_max.png` and `item_sword_max.png` are their belly pictures (`Items/Max/..._max_art.png`)
scaled so the long side fills 0.8 of the canvas, centred. Re-running the import puts them back small: refit them.

**⚠️ Reverted (the user's call, 2026-12-07): every item's own (star 1) picture and HUD icon is the baked one again**,
the demo's art from before the two redraws below; only the top stars keep their own pictures. The redrawn originals
are kept on the art machine in `tools/mimic/max_art/base_redraw_2026-12-04/`, renamed from `base/` so that
`import_max_art.py` no longer writes them over the baked pictures. What the two redraws were:

**An item's own picture redrawn the same way** (the user's calls, 2026-12-03: the Cursed Skull's and the Dragon
Scale's star-1 pictures read badly; kept as simple as the other star-1 items, the Scale in its own greens; the
Fire Staff's, Lightning Orb's and Coin Pouch's redrawn in their top star's style, keeping their own form; the Pouch
with no coin on its front, the Staff a plain wood staff with a bronze claw head; both Dragon Scales a straight
scale-mail sleeve lying across the two cells, its scales in rows along it, only its right end's opening seen): `tools/mimic/max_art/base/<id>.png` replaces `Items/item_<id>_art.png` and `Icons/item_<id>.png`
(same `.meta` and guid) before the top stars are fitted: the belly picture as big as fits 9 px inside its cell box,
centred on it (`fill`), the HUD icon on its top star's icon's box.

**Every star-1 picture redrawn as its top star's humblest version** (the user's call, 2026-12-04: the baked
star-1 pictures were off style, and some lay at another angle than their top star, the Sword and the Bow on the
diagonal). ChatGPT drew each of the other 18 from its top star's picture: the same silhouette and turn, in plain
iron, wood, leather, glass and brass, no gold, gems or ornaments, as simple as it reads (the user's calls: the Axe a
plain wedge, the Dagger a straight blade, the Candle a tall plain candle, the Pickaxe with one long and one short
point, the Trident a classic barbed one, the Shield bare planks). Both Tridents were then redrawn on its T of cells
(`trident_layout.png` in `style/`): the head across the three top cells, the shaft down the one below. Both Axes the same way on its three cells
(`axe_layout.png`): the handle up the left column, the head across the top-right cell. Both Axes were redrawn once more (same day) with a
compact head that stays inside the top-right cell: the blade had hung into the empty corner, and shrinking the picture
to fit looked worse (the user's call). They are in `base/` with the five above.
`cut_bg.py` misses ground shut in by the picture (between the Bow's string and its limbs, the Target's legs, the
Watch's ring): clear it by hand. The art style itself, for later generations, is in `tools/mimic/max_art/style/`
(`mimic_items_style_guide.md`, the top-star sheet and the star-1 / top-star sheet), and the same files are the
Sources of the ChatGPT project these were drawn in. ⚠️ A re-bake of the items
(`tools/mimic/bake`) writes the demo's picture back over it: run the import again after one. ChatGPT may hand back
a picture on a white or baked-in checkerboard ground instead of a transparent one (the Scale and the Fire Staff did):
`python tools/mimic/max_art/cut_bg.py in.png out.png` cuts it out (a flood fill from the edges that stops at the
thick outline) before it goes in `base/` or `src/`.

## Art: the intro comic (gpt-image, 2026-12-16)

`Art/Intro/` is the first-launch intro ([ui.md](ui.md), "First-launch intro"): nine comic panels of the slime's
story, drawn with the gpt-image skill and framed by a script. It replaced the Mimic comic cut from the user's
picture (2026-11-04; its art, `cut_intro.py` and the source page are in git before this).

- **The look** (the user's reference GIF, after two rejected rounds, kept in `GPTImage/intro_comic/v1`, `v2`): a
  simple 2D cartoon web-animation, thick even outlines, flat colours with one shade, plain backgrounds, a muted
  palette with one mood colour per panel, characters big in the frame. Not the game's glossy UI look ("too flat, no
  comic feel") and not ink key art ("too grand"). Light and FX are not painted in: the intro lays glows and stickers
  over the panels and animates them, as the reference does.
- **Presets** (`.claude/gpt-image/presets/`): `intro_comic` (the panels, `cx/gpt-image-2.5`) and `intro_sticker`
  (the stickers, transparent). The hero is held to a model sheet, `.claude/gpt-image/refs/intro_comic/slime_sheet.png`
  (six poses: calm, sad, crying in flight, shocked, eyes closed glowing, brave grin), the preset's only reference;
  each prompt names the pose, the slime's size in the frame and the mood colour.
- **The proxy picks the ratio** from the prompt (a "wide" shot comes back 3:1, a portrait ask may come back
  landscape) and the script's `fit: cover` then crops it: take the raw file from `Temp/gpt_image_raw/` and lay the page
  out around it instead. The picks, as returned, are kept in `tools/mimic/intro/src/` (`p1`..`p9`, `huh`, `sparkle`,
  `star`, `crown`).

```
python tools/mimic/intro/make_intro.py [--src dir] [--out dir] [--json layout.json] [--board storyboard.png]
```

writes, per panel, `intro_p{N}.png` (its picture, cropped round its focus to the panel's box; the road's is its source's
whole width, as it slides along), `intro_p{N}_shape.png` (the panel's shape, a slanted quad or a rectangle, white, half
resolution: the Mask the picture is seen through, its hard edge hidden under the line), `intro_p{N}_line.png` (the
thin black ink line inside the shape's edge, at a 1080-wide screen's resolution) and `intro_p{N}_blur.png` (32 px wide,
blurred: stretched behind the comic, the beat's colour on the ground, not a picture); the stickers (`intro_huh`,
`intro_sparkle`, `intro_star`, `intro_crown`), the effects (`intro_impact`, `intro_pow`, `intro_smoke`,
`intro_lightburst`, `intro_speedlines`, `intro_swirl`, `intro_crackle`, `intro_tear`: drawn with the `intro_sticker`
preset, kept in `src/` as `fx_<name>.png`), `intro_rays` (drawn by the script) and `intro_glow` (the lights'
round soft glow, drawn by the script: `Fx/glow_torch` shows its square edge under a strong tint). It lays the three
manga pages out (`PANELS`: each panel's shape, focus and in-panel motion; shots, pans, every light and bit, all from
shares of the source pictures) and prints how big each panel's picture is shown against its pixels (the biggest: the
holy light x1.17 (its tall picture, redrawn for the scroll-down panel, is 941 px wide), the splash x1.19 at the End's
push-in; the image proxy's upscaler was down, 2026-12-16). `--board` draws
the pages as a storyboard. If a picture or the layout changes: re-run, and re-place the rects under
`Intro/.../Content` in UIRoot.prefab. The importer gives these the folder's defaults (no json entry: PPU 200, centred
pivot); they are UI Images sized by hand, so neither matters. They are in no atlas (a cutscene).

## Art: the runes (gpt-image, 2026-12-15)

`Art/Runes/` holds the rune stones (`runestone_1..6`, one per tier) and glyphs (`rune_{id}`, white, tinted per tier in
the game), drawn with the gpt-image skill, preset `rune`. How they were made and laid together: [runes.md](runes.md)
"Art". No json entry (PPU 200, centred pivot: UI Images sized by hand), in no atlas; `TextureOverrides` ships them as
drawn (256 px).

## Art: the skill tree's icons (2026-12-15)

`Art/Skills/skill_{id}.png`, one per skill of the tree: six copied from the slime skin's icons, seven drawn with the
gpt-image skill (preset `ui_slime`). Which is which: [skill-tree.md](skill-tree.md) "Art". No json entry (PPU 200,
centred pivot), in no atlas; `TextureOverrides` ships them as drawn (256 px).

## Art: the slime fight's sprites (gpt-image, 2026-12-15)

`Art/Slime/` holds the third-person fight's own pieces (the hero is a slime since 2026-12-15:
[field-view.md](field-view.md) "The slime", [belly-and-input.md](belly-and-input.md) "Look"). They are painted with the
gpt-image skill, preset `fight_slime` (`.claude/gpt-image/presets/fight_slime.json`, refs: crops of the approved concept
`GPTImage/ui_concept/img_sl2_fight.png` in `.claude/gpt-image/refs/fight_slime/`), drafts in `GPTImage/fight_slime/`,
and cut into sprites by

```
python tools/mimic/slime/build_slime.py [--preview]
```

| Sprite | From | Use |
|---|---|---|
| `slime_back`, `slime_shadow` | `Art/Menu/hero_slime_back.png` (the menu's hero, cut from the concept), split at alpha 150 below row 355 | the slime's body (pivot on its feet) and floor shadow (black, tinted in the prefab) |
| `board` | draft `fs_belly_panel` x0.3, 9-sliced 72 | the jelly board round the belly's grid |
| `cell_open`, `cell_closed`, `cell_locked` | drafts `fs_cell_open`, `fs_cell_closed`, the padlock `fs_lock` | the belly's and the tray's slots: a 160-px tile on a 176-px cell (88 logical at 2x), pivot top-left as the bake's sockets |
| `lock_shackle`, `lock_body` | `fs_lock` cut where its body's top row starts | `CellUnlockFx`'s two lock parts; the script prints their `_hingeAt` / `_bodyAt` |
| `tray_panel` | draft `fs_tray_panel_2` x0.42, 9-sliced 60 | the tray, the shelf and the stats strip: the frame the whole sprite, pivot top centre (`SpriteFit.Board`), a 28-px (14 logical) teal frame round a dark well |
| `ground` | white 8 x 8 | the flat ground behind the belly (tinted `#241D3A` on `Stage` / `StageBelow`) |

The model paints the jelly half see-through, so a board's or a slot's middle is rebuilt: the draft is kept down to a
rim depth from the outer edge (a distance transform of its shape) and everything deeper is one flat colour, all
opaque (a 9-slice's middle must be flat or it smears when stretched). Every sprite is 2x its logical size (PPU 200)
and gets its `.meta` from the script (GUID from its name, so a rebuild keeps every reference; pivot; border):
`MimicArtPostprocessor` leaves `Art/Slime/` alone (`SlimeRoot`, as `Ui/Skin/`) and `TextureOverrides` ships it as drawn.
The slots and the lock are listed in the `Belly` atlas; the 9-sliced board and tray panel are left out on purpose: a
sliced sprite drawn from the packed atlas lost its slicing in the editor (it drew at a fraction of its size).

⚠️ **A SpriteRenderer switched from Simple to Sliced by script keeps its old look by changing its transform's scale**
(the board's became 0.39 x 0.29): set the scale back to 1 after setting `drawMode` and `size`.

## Art: the corridors' near floors (gpt-image, 2026-12-15; removed 2026-12-16)

Removed on 2026-12-16 with `CorridorTheme._near` and `MimicArtPostprocessor.NearRoot`: every chapter is a road map
now, whose own floor goes on under the slime ([field-view.md](field-view.md) "The floor under the slime and the items
behind it"). The road install scripts' .meta template, theirs, is kept as `tools/mimic/road/sprite_template.meta`. How
they were made, for the record: `Art/Corridor/Near/near_{theme}.png`, one per theme, 1200 x 1650 (1.5 px a logical px; logical x -40..760, y
600..1700). Painted by a subagent with the gpt-image skill: a 1024 x 1536 canvas mapping logical x -106.7..826.7 and y
300..1700, the corridor picture's band y 300..624 pasted in place and the rest flat grey, an edit with no mask
(`cx/gpt-6.1-terra-image`, quality high, the whole corridor as `--ref`) asked to paint the grey as the same floor going on
toward the viewer (units growing toward the bottom), the middle plain floor, small props only at the far sides, then one
line per theme (the castle's carpet and the mine's rails carried on). Variants whose pasted band drifted over 1 px were
dropped (2-3 generations a theme, 20 in all). Then cropped and Lanczos-resized (the skill's AI upscaler answered 503),
a light unsharp mask, the corridor's own pixels blended into its top 24 logical px, a vignette (about 42% darker at
the bottom, 14% at the sides) and an alpha feather over its top 20 logical px. Drafts, previews and the scripts' outputs
are in `GPTImage/near_floor/` (`preview_all.png`: each theme under its corridor). The .meta files are written by hand
(PPU 150, pivot (0.5, 1), GUID = md5 of `Art/Corridor/Near/near_{theme}`; `MimicArtPostprocessor.NearRoot` left them
alone).

**Painted again for the road pictures** (2026-12-16, [field-view.md](field-view.md) "Every chapter is a road"), the same
way but with a preset, `road_extend` (`.claude/gpt-image/presets/`): the same canvas (the picture's band at x 74, 876 x
355), one generation a theme, the band's drift measured and the crop shifted by it (0 to 2 px), then the same finish
(unsharp mask, the picture's pixels over the top 24 logical px, the vignette measured on the 12-15 finals: the middle
x0.995 / 0.927 / 0.833 at rows ~200 / 700 / 1400 of 1650, the outer quarter on each side 8-14% darker; the alpha
feather). Inputs and drafts in `GPTImage/road_extend/` (`inputs/near_{theme}.png`, `ext_near_{theme}.png`).

## Art: the menu's stage pictures (gpt-image, 2026-12-16)

Since the road maps walk on (the same day): `tools/mimic/road/stages.py` puts each chapter's far picture 1024 wide on a
1024 x 1536 grey canvas with the landmark's door (800, 410 of 1600 x 1096, the horizon's middle) at (512, 645) =
(0.5, 0.42), and the model paints the sky above, the path below, and the chapter's tall things as an avenue on both
sides with a few small things by the path, leaving the middle open; Lanczos to 1080 x 1620, a light unsharp mask.
Drafts `GPTImage/road_extend/ext_stage2_{theme}.png`. The paragraph below is the first version (the corridor-style
road pictures).

`Art/Menu/stage_{chapter}.png` (1080 x 1620, [ui.md](ui.md) "Play tab: the stage") are the chapter's road picture
painted on up and down with the same preset `road_extend`: the whole picture 1024 wide on a 1024 x 1536 grey canvas
with its gate (790, 244 of 1600 x 1096) at (512, 645) = (0.5, 0.42), `DiveCurtain._gate`, so PLAY's dive goes into
its entrance; the model paints sky above and the road below (it may draw the scene a little smaller, as long as the
entrance stays at 0.42; castle's first try put it at 0.37 and was drawn again). Lanczos to 1080 x 1620, a light unsharp
mask. Drafts `GPTImage/road_extend/ext_stage_{theme}*.png`.

## Art: the road maps' roadside props (gpt-image, 2026-12-16)

For the walk along the road ([field-view.md](field-view.md) "Road maps walk on along the road"): per chapter, the
road picture with every roadside thing painted out (an edit of the approved picture, `road_map` preset, no refs;
castle: `road_castle_base.png`) replaces `Art/Corridor/corridor_{theme}.png`, and
the roadside things are drawn one by one with the preset `road_props` (transparent, the chapter's road picture as
`--ref`): eight a chapter, four tall for the tree line and four small by the path (castle: four dead trees; a grass
tuft, a thorny bush, a rose bush, rocks with petals. A lamp post, a coffin, a broken wall, a candelabra, a gargoyle and
an iron fence were drawn too and dropped: cluttered next to the reference). The other eight chapters' lists, their
far bases and tiles are in `tools/mimic/road/chapters.py` (`SPEC`), installed by `tools/mimic/road/chapter_install.py <theme> <base>
<side darkness>` (side tiles at 0.85, mine 0.72 so its dirt path reads on its dirt, glacier 0.95). The install script (`tools/mimic/road/props_install.py`, castle; `chapter_install.py` the others) crops each to the
object + 4 px, scales it to at most 512 px, writes `Art/Corridor/Props/{theme}/prop_{theme}_{name}.png` with its own
.meta (PPU 100, pivot on the base's middle, tight mesh (the scripts wrote FullRect until 2026-12-17, read as "tight" by
mistake: `RoadPropAtlases` turns a packed prop tight), GUID = md5 of `Art/Corridor/Props/{theme}/prop_{theme}_{name}`;
`MimicArtPostprocessor.PropsRoot` leaves them alone) and the theme's `_props` rows: `Height` and `Lane` per prop by
eye (castle: trees 290-360 lane 1, out 320-800; bushes 40-60 lane 0, out 30-300). Each is kept up to
1024 px (512 was too few: a tree sliding out at the side is about 600 logical px tall). Since 2026-12-17 each theme's
props pack into an atlas of their own, `Props_{theme}` ("Sprite atlases and batching"), the small ones shipped at
256-512.

**The ground tiles** (`Art/Corridor/Ground/{theme}_road.png` / `_side.png`, 1024 x 1024, preset `ground_tile`: top-down,
the chapter's road picture as `--ref`): the road's with big stones (castle: about three across, so a tile covers only
`RoadTile` 270 sim units and has 3.8 texture px a unit: about 1:1 on a 1080-wide screen right in front of the slime; the
first, six stones across over 520 units, was blurred there), the side ground's (`SideTile` 360; castle's a dense dark
meadow, installed at 0.8 brightness so the path reads on it). Made exactly seamless by
`tools/mimic/road/ground_art.py seam`: one axis at a time, a strip of 1.5 periods (1536 x 1024 or 1024 x 1536, the sizes the
proxy answers in, so nothing is squashed) with the tile's edge seam in its middle, the seam repainted through a mask
(feather 20) and one period cropped back. Plain textures, not sprites: .meta by `tools/mimic/road/ground_install.py` (Default,
mipmaps, repeat, trilinear, aniso 8; `MimicArtPostprocessor.GroundRoot`). ⚠️ The postprocessor only skips a folder once
its code is compiled: a tile imported in the same refresh as the code that adds its folder got the sprite settings
(clamped: the floor smeared into stripes on a walk) and had to be written and imported again. The skill's AI upscaler
answered 503 again, so bigger features in the tile were the way to more texture px.

⚠️ **The proxy may answer a landscape edit in portrait** (2026-12-16: 5 of 20 `road_map` edits of a 1600 x 1096
corridor came back 1086 x 1448), and the skill's script resizes whatever comes back to the source's size, so the
picture is squashed (flat stones, a wide crown) with no warning. Check the raw sizes in `Temp/gpt_image_raw/` (about
1516 x 1038 is right for these) before picking; dungeon's and forest's first picks had to be drawn again.

## Art: the simple maps (gpt-image, 2026-12-16)

The user found the painted road maps too complex and asked for the art style of a reference screenshot (a casual
battler in a flat vector-like cartoon: `.claude/gpt-image/refs/map_simple/ref_simple_field.png`); [field-view.md](field-view.md)
"The simple maps". Three presets carry the style, each told to take only the style from the reference (never its
camera): `map_simple` (whole pictures, 1024 x 1536, as edits), `tile_simple` (top-down tiles, mostly one flat colour
with a few sparse marks), `props_simple` (one object on transparent). All three forbid crosses and religious symbols.

- **The picks**: chapter 1 is an edit of a game screenshot's field (`Captures/road_fight_0.png` y 84..1280, edge-padded
  to 798 x 1196 = 2:3, the proxy's portrait shape, and scaled to 1024 x 1536, so nothing comes back squashed; its
  mocks paste the HUD, the slime and the fight card from the screenshot back over it). The others are edits of the
  chapter 1 pick that change only the theme (`tools/mimic/road/simple.py`), so the camera, the path, the fence line
  and the style match across chapters. Drafts, mocks and review sheets in `GPTImage/map_simple/`.
- **From each pick** (`tools/mimic/road/simple_art.py gen far tile prop post stage`, 97 calls 6 at a time): the far
  picture (the pick with every near thing painted out), the path and ground tiles (`--ref` the pick; made seamless by
  `ground_art.py seam` into `GPTImage/tile_simple/seam/`), two or three tall and three to five small props and the
  fence post (`--ref` the pick), and the menu's stage (the pick moved down so its door, about y 240 of 1536, is at
  645 = 0.42, the grey band above painted as sky through a mask).
- **Installed** by `tools/mimic/road/simple_install.py`: the far picture mapped into the corridor box (bicubic, a
  light unsharp mask; the pick has 1.28 px a logical px, the box 2), the tiles, the props and the post (cropped, at
  most 1024 px, own .meta as the road props'), the fence's rails drawn by the script in the post's colours (the post's
  median body colour, its darkest tenth for the outlines), the theme assets, the stages (1080 x 1620). The painted
  maps' files with the same names were overwritten; their other props are no longer referenced.
- **Fixes on the way**: the proxy answered two `tile_simple` asks with a transparent background (saved as black:
  the graveyard's grass), so its tufts were laid on the pick's grass colour (#236c75) by hand; the glacier's first ice
  tile had cloud-like snow patches (drawn again: "no clouds, no snow patches"). `ground_art.py seam` repaints the seam
  a shade off, which on a flat tile shows as faint stripes along the road: `tools/mimic/road/flatten_bands.py` takes
  them out (per column, then per row, the base colour's broad offset, wrapping round), except on the forest's slabs,
  whose green joints it tinted magenta (kept as seamed). The stages' painted sky met the pick with a faint line at
  the old grey band's edge: `smooth_seam` blends it away where the band is plain sky.

## Sprite atlases and batching

Sprites are packed into four Sprite Atlas V2 assets in `Assets/_Mimic/Atlases/`, plus one per road map (Editor
Settings: Sprite Packer = Sprite Atlas V2, enabled). Each atlas holds what is drawn one after another, so the whole run
of sprites shares one texture and batches. Settings: no rotation, no tight packing (the props' atlases allow both),
alpha dilation, padding 4, no mips, bilinear, max page 2048, Android / WebGL rows from *Texture compression* below.
Pages as measured on 2026-12-17 (on 2026-11-04, after *Shipped size* below: Field 2 × 2048² + 2048×1024, Belly
2048², Icons 2048² + 512²; before it: Field 4096² + 2048², Belly and Icons 4096×2048 each):

| Atlas | Packs | Pages |
|---|---|---|
| `Field` | folders `Art/Enemies`, `Art/Fx` (Tele included); nothing listed since 2026-12-16 (`Corridor/torch_flame_*` until the road maps; the Mimic's jaws, rim, tongue and vignette until the slime, 2026-12-15) | 9 × 2048²: the foes' gpt-image pictures (4x, 2026-12-17) fill eight, the Fx and Tele the ninth. Each page boundary breaks the field's batch: a fight draws about one batch per foe page on screen |
| `Belly` | folders `Art/Items`, `Art/Ui`; listed: `Slime/` cell_open, cell_closed, cell_locked, lock_shackle, lock_body (the Mimic's cell_locked, socket, corner, tray_slot, tray_slot_hot until 2026-12-15) | 3 × 2048² + 1 × 2048×1024 |
| `Icons` | folder `Art/Icons` (the field, the reward cards and the menu all draw them) | 1 × 2048² + 1 × 2048×1024 |
| `UI` | listed: the GUI Pro-FantasyHero sprites that `Prefabs/UI` and `Data` use (the pack's art is not edited; 32 more added 2026-11-04 that had been left loose: buttons Main_l/s, PictoIcons, `Title_LineTopBottom_03_*`, Switch_01, ...); 121 `Ui/Skin` sprites listed one by one | 1 × 2048² + 1 × 1024×2048 |
| `Props_{theme}` (9) | listed by `RoadPropAtlases`: the theme's roadside props (`CorridorTheme.Props`) and fence post, nothing else from its folder (the dropped props stay loose and unused); rotation and tight packing on | 1 page each: 2048², 2048×1024 or 1024×2048 |

- **New art in a packed folder is packed automatically.** A new file elsewhere (a belly
  tile in `Art/Mimic`, a pack sprite the UI starts using) has to be added to its atlas by hand. If it is
  not added, it still draws, but as a draw call of its own.
- **Left out on purpose:** the corridor pictures `Corridor/corridor_*` (they go to `CorridorView` as raw
  `Texture2D`, so packing them would ship them twice), `Art/Menu`, and the big one-off backgrounds in
  `Art/Mimic` (stage_bg_*, carpet_*; the Mimic's chest_body*, belly*, tray, chest_shadow and the rest of its parts
  were deleted on 2026-12-17). Each of those is one draw either way.
- A sprite lives in one atlas only. `dot`, `pill`, `star` and `glow_linear` (Fx) are shared by the field
  and the belly. They sit in `Field`, so where the belly draws them, the batch breaks.
- ⚠️ **The `Ui/Skin` sprites are in two atlases** (found 2026-12-17, not fixed): `UI` lists 121 of them and `Belly` packs
  the whole `Art/Ui` folder, skin included. Unity warns "matches more than one built-in atlases" and binds each to the
  first it finds, so the skin ships twice and the HUD draws it from `Belly`'s four pages (the fight's HUD switches
  between them: about 25-40 batches). One home for the skin is the fix: `Belly` packing `Art/Ui`'s own files and not
  `Skin/`, or `UI` dropping its list.
- `sprite.texture` is the atlas page in Play mode and builds, **and in the editor too once the sprite is packed**. No
  runtime code reads it. An editor script that wants the sprite's own file takes `AssetDatabase.GetAssetPath(sprite)`
  (`RoadPropAtlases` read `sprite.texture` at first, found the atlas instead of the PNG and wrote empty atlases).
- **Pack Preview is greyed out unless the inspector has unapplied changes.** That is how V2 works: the
  atlas is packed when it is imported. The pages show in the inspector's preview pane. To repack, use
  **Reimport** on the atlas.

⚠️ **The SRP Batcher is off on purpose** (URP asset: SRP Batcher off, Dynamic Batching on). Under URP 17
every SpriteRenderer goes through the SRP Batcher when it is on, and that never merges draws: one sprite,
one draw call, atlas or not. With it off, the sprites of one atlas page batch dynamically. Measured on
2026-11-02 in a wave-4 fight (5 foes, 5 items): ~200 batches before, ~92 with the SRP Batcher off alone,
~35 with the atlases too (the whole field is 1 draw). SetPass stayed at ~33. The game draws no lit 3D
mesh, which is the case the SRP Batcher is built for. The renderer's default SSAO feature was also
removed: four full-screen passes that darkened nothing in an unlit game.

What still breaks the belly: each charging item's grey copy is in its own material (`Mimic/SpriteGrey`, one draw an
item while it charges; none when full or out of a fight; its `SpriteMask`, two more stencil draws an item, was replaced
by a clip in the shader on 2026-12-17, [belly-and-input.md](belly-and-input.md) "Charge"). Each item is a
`SortingGroup`, so its layers draw together and its picture's page (one of `Belly`'s four) changes from item to item.
The Fx sprites the belly borrows from `Field` break it too.

### The road props' atlases (`RoadPropAtlases`, 2026-12-17)

Loose, each roadside prop was a draw call of its own: about 60 a frame on a road, in the menu and the fight alike
(sorted by depth, two props in a row almost never share a texture). `Editor/RoadPropAtlases.cs` packs each theme's
props and fence post (from `CorridorView._themes`) into `Atlases/Props_{theme}`, so the props behind the crest draw as
one batch and the props on the ground as one more. It runs first in **Tools ▸ Mimic ▸ Build ▸ Apply Texture
Overrides**: run that after adding a prop to a theme, changing its `Height` or `Out`, or adding a theme.

- **A theme fits one 2048 page because each prop ships at the size it is drawn at**: the smallest power-of-two max size
  (the texture's Default row, which `TextureOverrides` copies into Android / WebGL) that still gives the picture 1.5
  texels a logical px at the biggest `CorridorView.Stand` ever draws it (its nearest depth still on the screen, from
  `_propNear`, `_groundDepth` and the theme's `Out.x`). The trees stay as drawn (1024; the nearest want ~1100-1350), the
  bushes, rocks and posts go to 256-512, a skull or a flower to 128. Checked 1:1 at 1080×1920 (chapters 1 and 9).
- `CorridorView.Stand` sizes a prop by `rect / pixelsPerUnit`, not by its rect: Unity shrinks both together for a
  texture shipped smaller, so the world size stays.
- A packed prop gets a tight mesh, and its atlas rotation and tight packing (props are SpriteRenderers only): the
  dungeon's three 1024-tall trees overflow a 2048 page upright (two rows of 1024 and the padding), and a tight tree
  no longer draws its transparent box.
- The props of the dropped first road maps (still in the theme folders, unused) are not packed and not in the build.

## Texture compression (Android, WebGL)

Both build targets run on phones (the WebGL build is played in a mobile browser; the user's call, 2026-11-04),
so both ship **ASTC**, as explicit `Android` and `WebGL` platform overrides. Default is left alone, so the editor
and any other target keep their own settings. The table is in `Scripts/Editor/TextureOverrides.cs`:

| What | Format | Max size |
|---|---|---|
| Atlas `UI` | ASTC 4x4 | 2048 |
| Atlases `Field`, `Belly`, `Icons` | ASTC 6x6 | 2048 |
| A texture of ours that an atlas packs (an atlas source) | RGBA32, uncompressed | *Shipped size* below |
| Loose `Art/Intro/*` | ASTC 4x4 | the Default row's (2048) |
| Loose `Branding/*` | ASTC 4x4 | set by hand (512) |
| Every other loose texture under `Art/` | ASTC 6x6 | *Shipped size* below |

- **An atlas source is never compressed.** A packed sprite ships as its atlas page, and V2 packs the pixels the
  source was imported with: from an ASTC source the page carries two compressions' loss (Unity warns `Source
  Texture ... is using compressed format`). The source itself never ships, so RGBA32 costs only `Library/`.
  `TextureOverrides` reads which textures are packed from the `.spriteatlasv2` files (a folder packs
  everything under it).
- What ships loose is the ~50 textures left out of the atlases on purpose (above), the intro comic, the splash
  logo and TMP's `EmojiOne`.
- ⚠️ **The pack's own sprites in `UI` are still packed from compressed pixels** (Android / WebGL Automatic =
  ASTC 6x6): their `.meta` belong to the bought pack, which is not edited. The audit lists them apart.
- **New art is covered on import** (`MimicArtPostprocessor` calls `TextureOverrides.Apply`). After changing the
  table or adding a sprite to an atlas, run **Tools ▸ Mimic ▸ Build ▸ Apply Texture Overrides**: it rewrites
  what is already imported, repacks the four atlases, then audits.
- **Tools ▸ Mimic ▸ Build ▸ Audit Texture Formats** walks the build (the build scenes and every `Resources`
  folder, with their dependencies) and writes `Logs/texture_audit.txt`: each loose texture with its Android /
  WebGL format, then the atlases. It flags anything loose that is not ASTC and any atlas source of ours imported
  compressed. Package textures (URP's 32 px debug UI, TMP's editor gizmos) are read-only and skipped.
- ⚠️ **DXT is WebGL's desktop default and phones cannot decode it**: the browser unpacks each texture to RGBA32
  at load (4-8x the memory), with a `... not supported, decompressing texture` warning. Player Settings' WebGL
  default is ASTC, and `TextureOverrides` sets the WebGL build subtarget (Build Settings ▸ Texture Compression,
  kept in `Library/`) back to ASTC on every editor load. Set during `InitializeOnLoad` itself, the value is lost
  by the end of the reload (Unity 6.0), so it is set one `delayCall` later.
- ⚠️ **Sprite Atlas V2 settings go through `SpriteAtlasImporter`.** `SpriteAtlasExtensions.SetPlatformSettings`
  on the atlas object does not persist.
- A desktop-browser build would want DXT instead: that is a second build with the subtarget on DXT, which the
  editor hook would have to let through. It does not exist today.

### Shipped size: smaller than baked, through the max size

The bake draws at 2 texture px per logical px (a few small Fx at 4), but a 1080-wide phone shows only 1.5 screen
px per logical px. So the baked art ships smaller than it is baked, through the `Android` / `WebGL` overrides'
**max size** (the user's call, 2026-11-04: in the `.meta`, not by re-baking; the PNGs stay as the bake draws them).
`TextureOverrides.MaxSizeFor` gives each baked texture a target density (texture px per logical px):

| Baked art | Target | Rounding |
|---|---|---|
| `Enemies/` | 1.5 | up: a foe at the mouth is drawn 2x its logical size (perspective 1.43 × `enemyDraw` 1.4) |
| `Mimic/` | 1.25 | up |
| `Fx/Tele/` (flat soft cell fills) | 1.0 | nearest |
| `Icons/item_*`, `enemy_*`, `mut_*` (drawn at 126-200 canvas units) | as baked (256 px) | - |
| Other `Icons/` (`ui_`, `chapter_`, `tele_`: at most 100 units) | 1.0 (128 px) | nearest |
| Anything else baked at 2 | 1.25 | nearest |
| Anything baked at 4 | 2.0 | nearest |
| Baked at 1.5 or less (menu pictures, stage backgrounds, carpets, burp, banner rays, vignettes) | as baked | - |
| `Runes/` (gpt-image, not baked: up to 164 canvas units) | as drawn (256 px) | - |
| `Skills/` (gpt-image and skin icons: ~82 canvas units on a node) | as drawn (256 px) | - |
| `Guide/` (the tutorial guide's portrait, gpt-image: 190 canvas units on the dialog; loose, not in an atlas) | as drawn (512 px) | - |

A max size can only be a power of two, so the target is rounded to the nearest one (in log scale) or up, and the
density a texture really gets varies: foes 1.5-2.0, items 0.9-1.7, Fx 0.5-2.6, the corridor pictures 1.28.
Unity scales a downsized sprite's rect, border and pixels-per-unit with it, so it keeps its size in the world
(checked: `Fx/Tele/tele_slash_3x3_fill` packed at 255 px instead of 520, same 2.63-unit bounds; a 9-sliced
`Ui/panel_frame` keeps its 0.26-unit border). V2 packs the downsized source, so the atlases shrink with it.

Measured on 2026-11-04 (ASTC sizes): atlases 21.0 → 12.7 MB, loose baked art 10.8 → 8.6 MB.

**Eight GUI Pro-FantasyHero sprites ship smaller too** (`TextureOverrides.PackSizes`, named one by one: their `.meta`
is the pack's, and only its Android / WebGL rows are ours; a pack update that rewrites them needs Apply again).
They were the biggest pieces of the `UI` page and are drawn 1:1 or less on a 1080-wide phone:

| Sprite | Source | Drawn (canvas units) | Ships at |
|---|---|---|---|
| `Effect_Lihgt_02` (game-over rays) | 831×855 | 554×570 | 256 (at 512 the page stayed 2048²: 1.91 MP of sprites, and V2 needs ~15 % slack) |
| `Image_Glow_Circle_03` | 597² | 419² | 256 |
| `Image_Glow_Oval_01` | 851×155 | 230×54 | 256 |
| `Title_Result_Victory` / `_Defeat` | 753×~400 | 502×~270 | 512 (~1.5x softer than 1:1) |
| `Title_LineTopBottom_03_Line` / `_Bg`, `ToastMessage_01_Line` (9-sliced, stretched across) | 761-920 wide | 540-600 wide | 512 |

As atlas sources they also become RGBA32 (packed once, not twice). The other pack sprites in `UI` are left as the
pack ships them. The `UI` page went from 2048² to 1024×2048 with it (4.2 → 2.1 MB).

## Audio: generated with ElevenLabs (the slime set)

Since 2026-12-16 every sound the game plays (33 SFX, the music and the intro's music) is made for the slime theme
with ElevenLabs, through the Imba plugin `imba-audio` (skill `elevenlabs-audio`). Two steps, both in `tools/mimic/audio/`:

```
python tools/mimic/audio/gen_slime_audio.py [--only ui,hit] [--n 3] [--dry-run]   # drafts -> AudioDraft/slime/
python tools/mimic/audio/install_slime_audio.py [--only ...]                       # drafts -> Assets/_Mimic/Sound/ + SfxMix
```

- **`slime_audio.json`** is the source: one job per clip, named as the game plays it (`sfx_<name>`, `bgm_<name>`),
  with its group (ui, belly, fight, stinger, music), preset, prompt, length and `level` (see the mix below). A clip
  that needs another draft: re-generate it (`--only name --n 3`), listen, put `"pick": "sfx_hit_2"` on the job if
  the one wanted is not the first, re-install it.
- **Presets** (`.claude/elevenlabs/presets/mg_*.json`) carry the shared style: a squishy jelly slime against cartoon
  adventurers, bouncy and toy-like, clean and tonal (the user hates hiss). `mg_ui` for menus and popups, `mg_sfx` for
  the belly and the fight, `mg_sting` for win / lose, `mg_loop` for the music.
- ⚠️ **The account is on the free plan: the Music API refuses it** (HTTP 402). So win / lose (`mg_sting`) and the
  music (`mg_loop`, a seamless 30 s loop) come from the sound-effects model. `mg_jingle` / `mg_bgm` are the Music
  API presets, for a paid plan (a 90 s track).
- The key is `ELEVENLABS_API_KEY` in `.claude/elevenlabs/.env` (gitignored) or `~/.claude/elevenlabs.env`. It needs the
  Sound Effects (and, paid, Music) permissions; User read lets the plugin's `usage` show the credits. The 36 drafts
  of 2026-12-16 cost about 300 of the 10,000 monthly credits.
- **Install** overwrites the clip in place, so its `.meta` (GUID, import settings) and every reference stay. SFX:
  leading and trailing silence cut (ElevenLabs makes 0.5 s at least), a 15 ms fade out, mono (the stings stay
  stereo), peak at -1 dBFS, 16-bit WAV. Music: stereo OGG, nothing cut, gained in the file.

Play a clip with `AudioManager.Play("sfx_chomp")`, which looks it up by file name on
`Prefabs/Shared/AudioManager.prefab`. That prefab's `audioClips` holds every one-shot (the music is not in it); a new
sound needs a job, a slot in that array and a row in the mix, or it plays as a `Clip not found` warning (`SoundTests`
fails first). The 25 sim sounds (`Sfx`, the demo's names: `chomp`, `throw` ... `burp`, then the port's `bell`) come
first, in `audio.js`'s order. `spit` is the one left from the demo's synthesis (`synth_sfx.py`, deleted 2026-12-16
with the slime set; in git before it): nothing plays it since the spit went (2026-12-15).

## Audio: the ColorTD leftovers

`Assets/_Mimic/Sound/ColorTD/` keeps the recorded ColorTD clips nothing plays (restored 2026-11-10 from
`Assets/_TDColor/Sound/` with their original `.meta`): `sfx_ui_confirm` (the old `ui_tap`), `ui_skill_rotating`,
`ui_skill_rotate_done`, `card_flip`, `talent_card_merge`, `fail`, `base_attacked`, `bomb_blast`,
`building_destroy`, `eff_cannon_shoot`, `monster_explode` (still in `audioClips`), and four music tracks in `BGM/`
(`bgm_menu_A`, `bgm_menu_B`, `bgm_win`, `bgm_lose`). The nine ColorTD clips the UI did play, and the two music
tracks, were replaced by the slime set and moved to `Sound/` with their `.meta`.

**Music**: `Sound/bgm_battle.ogg` on the AudioManager prefab's looping AudioSource (volume 0.2), menu and fights
alike; the intro comic swaps `Sound/bgm_intro.ogg` onto that same source while it plays (`IntroComic._music`,
[ui.md](ui.md) "First-launch intro"). Both stream (Vorbis).

## Audio: the mix

`Data/SfxMix.asset` (`SfxMix`, on the AudioManager prefab as `_mix`) has one row per clip:

- **`Volume`** (0 to 1) goes on the one-shot AudioSource.
- **`PitchJitter`** pitches each play up or down by a random amount up to that (0.05 = 5%). It is set on the sounds
  heard many times in a row: shots, hits, gulps, taps, coins.

A clip with no row plays at full volume. **A row at volume 0 turns the sound off**: `AudioManager.Play` plays
nothing, while the sim still sends the `Sfx`, so its buzz (Haptics) stays. `boom` is off this way. This asset is the
game's only mix, so change a level here, in Play mode
too: an asset keeps what Play mode changes, a component does not. The music's level is its AudioSource's.

The first levels (2026-11-13) were measured, not listened to. Each clip's loudest 100 ms was measured K-weighted
(as LUFS) and brought to a target set by the clip's role. `bgm_battle` at 0.2 sits at about -26 LUFS, and about -20
at its loudest.

**The slime set (2026-12-16) kept that balance.** Each job's `level` in `slime_audio.json` is how loud the clip it
replaced played (its loudest 100 ms K-weighted, plus its volume in dB), and `install_slime_audio.py` sets the new
clip's volume to play at that level. `ui_popup` went up to -22 (it was -27, see below); `boom`'s level is -15.5 and
its `"mute": true` keeps it off. A clip too quiet even at volume 1 has its peaks limited instead (`merge`, the
limiter driven 7.8 dB). The music has its own level (whole-file loudness: `battle` -15.4, `intro` -23.4, the old
tracks'), reached by gaining the file, so the AudioSource stays at 0.2. The roles, as first set:

| Role | Target (LUFS) | Clips |
|---|---|---|
| A tap, a move | -20 to -22 | `ui_tap`, `ui_switch_tab`, `ui_cancel`, `place`, `bad` |
| Something won, coins | -14 to -17 | `ui_upgrade`, `ui_collect_coin`, `card_revealed`, `talent_card_merge`, `merge`, `evolve`, `reward_appear` |
| The fight, many a second | -25 to -28, under the music | `throw`, `arrow`, `hit`, `zap` |
| The fight | -18 to -24 | `chomp`, `fire`, `gulp`, `kill`, `heal`, `shield`, `stone`, `hex`, `steal`, `spit`, `bell`; `hurt` is the loudest (the Mimic is hit) |
| Big | -15 to -16 | `boom`, `burp` |
| Stingers | -13 to -17 | `win`, `lose`, `wave` |

The new `evolve` (2026-11-16) was brought to the level the old one had: 0.65 (-15). The new `boom` measured -15.5 at
0.74, before it was turned off.

The old ColorTD `ui_popup` stayed at -27 even at volume 1 (and `card_flip`, unused, at -30); the slime `ui_popup` reaches its -22.

## Audio: which sound a UI action plays

The menu, the popups and the HUD's buttons play the `mg_ui` clips; the belly and the fight the sim's `Sfx`, played by
`FeedbackRouter`. `UiSfx` names each UI clip by what it means:

| `UiSfx` | Clip | Played by |
|---|---|---|
| `Tap` | `ui_tap` | any button that does what it says: the button that opens a popup and the popup's X or a tap outside, a card or tile, the switches, a filter, Normal, PLAY, Pause, Speed, Resume, Home, Skip |
| `Tab` | `ui_switch_tab` | the tab bar, the Encyclopedia's sub-tabs, a chapter slid in |
| `Popup` | `ui_popup` | `UiDialogs.Open` (the first popup of a chain) and `UiOverlay.SetVisible(true)` (the pause), together with the tap that opened it |
| `Denied` | `ui_cancel` | a locked tab, Encyclopedia sub-tab, chapter or Nightmare (the toast says why) |
| `Coins` | `ui_collect_coin` | a chapter chest, a collection star or Collect All, the doubled run coins; the sold shelf landing on the HUD (`HudCoinFly._landSfx`) |
| `Upgrade` | `ui_upgrade` | a run's reward card taken; also a feature reveal landing (`FeatureReveal._landSfx`) and a belly cell unlocking (`CellUnlockFx._clickSfx`) |
| `Deal` | `card_shuffle` | the reward cards dealt (`RewardOverlay.Refresh`) |

Nightmare plays `hex`, the dive `chomp`. Where the moment already has a sound, its overlay plays none of its own
(`OpenSfx` null): the game over (the run's `win` or `lose`) and the reward (the deal). The sequences name their sounds in the
Inspector: `FeatureReveal` (`reward_appear`, `ui_upgrade`), `HudShowcase`, `HudNewItem` (`reward_appear`, `card_revealed`, `place`) and
the intro's panels. Nothing plays `card_flip` or `talent_card_merge` since the talents' reveal went (2026-12-15).

`SoundTests` checks that every `Sfx`, every `UiSfx` and every `...Sfx` string field in the prefabs names a clip on
the AudioManager, and that every clip has a row in the mix.

## Fonts

The game ships no font of its own: every TMP text uses the GUI Pro-FantasyHero fonts (OFL, licence
txt next to them in `Assets/Layer Lab/GUI Pro-FantasyHero/ResourcesData/Fonts/`).

| Font asset | Use |
|---|---|
| `GermaniaOne-Regular SDF_OutlineDark` | Titles, page / dialog headers, banners, big numbers |
| `AfacadFlux-ExtraBold SDF_OutlineDark` | Light labels on dark ground (tabs, pills, HUD text, white button labels) |
| `AfacadFlux-ExtraBold SDF` | Body text, dark labels on light buttons; the `TMP Settings` default |

Each outline colour is its own font asset with its own atlas (the pack's way), not a material preset.
The pack ships them **Dynamic without their source TTF**, so they hold only the glyphs already in the
atlas (full ASCII, which is all the UI writes: text is ASCII by rule). Afacad Flux sits ~12 % smaller
than Nunito at the same point size, so sizes moved from Nunito were scaled by 1.12 (Germania 1.05).
The field's world-space text (`FloatText`, `FoeView`) keeps its thick-outline material
`Prefabs/Battle/Data/FieldText.mat` (TMP SDF Mobile), pointed at the Afacad Flux atlas.

The bake still draws a few letters into art (thief "$", bard notes, evo badge digits) with Nunito
Black: those TTFs live in `tools/mimic/bake/vendor/` for the bake only, not in the game.
