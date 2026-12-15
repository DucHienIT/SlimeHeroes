# Mimic art manifest

Every PNG under `Assets/_Mimic/Art/`, baked from the demo's own canvas code
(`mimic-gobble-fpv/js/render.js`, `scenery.js`, `menu.js`) in headless Chrome.
This file is generated: edit `MANIFEST.head.md` (this part) or the job files, then re-run.

```
node tools/mimic/bake/bake.js [group]          # all, or one of: fx icons items enemies mimic corridor menu ui
node tools/mimic/bake/manifest_md.js           # this file
python tools/mimic/bake/contact_sheet.py       # tools/mimic/bake/out/contact_sheet.png + one sheet per folder
```

| Output | What |
|---|---|
| `Assets/_Mimic/Art/<Folder>/*.png` | the sprites |
| `Assets/_Mimic/Art/art_pivots.json` | per file: pivot, PPU, 9-slice border. `MimicArtPostprocessor` applies it on import |
| `Assets/_Mimic/Art/item_sprites.json` | per item: its picture, block and shape file and the turn of the last two. `ArtTables` fills `BellyArt` from it |
| `tools/mimic/bake/out/manifest.json` | the rows below, as data (logical anchor, top-left origin, source function) |
| `tools/mimic/bake/out/tables/corridor_{theme}.json` | animated corridor instances (torches, mist, glows, twinkles, embers, motes) + theme palette |

## Conventions

- **Scale.** Logical 720x1280 frame, 1 logical px = 0.01 unit. Most sprites are baked at k = 2
  texture px per logical px; tiny ones at 4, big smooth gradients at 1, 0.5 or 1.5. PPU is
  `100 * k` per file, so **every sprite has its demo size in world units whatever k is**.
- **Pivot.** Unity normalized pivot (0,0 = bottom-left). The `at` column is the logical point
  the pivot stands for. For parts drawn at a fixed place in the frame (jaws, chest, belly, tray,
  corridor, burp) put the pivot at that point and the sprite lands exactly where the demo draws it.
- **Base size.** Generic sprites are baked at a stated base size (radius 16, 50, 64, 100…); the
  runtime scale is wanted / base. Each note says which.
- **Colour.** Where the demo varies a colour at runtime (glows, rings, tele countdown, aura,
  evolve ring, panel frame), the sprite is **white** and is tinted from data. Fixed demo
  colours stay baked. The colours to tint with are in the notes, in `tools/mimic/config.json`
  (`visual`) and in the corridor tables (`palette` = scenery.js `THEMES`).
- **Fonts.** Emoji: Noto Color Emoji COLRv1 (OFL 1.1, `tools/mimic/bake/vendor/`); the bake checks
  each glyph really came from Noto, not a system fallback. The few letters drawn into art
  (thief "$", bard notes, evo badge digits) use Nunito Black (OFL, `tools/mimic/bake/vendor/`; the game itself no longer ships Nunito).
  No Segoe UI / system-ui glyph is in any PNG.
- **Text** is never baked (except those three). All labels are TMP.

## Decisions

### Item blocks: layered sprites + tint, no custom shader
Star 4/5 frames are **baked layers** (`_ring`, `_glow`, shared `Fx/sweep`, `Fx/evo_rays`,
`Items/evo_badge_{4,5}`) tinted at runtime. Why: every effect the demo draws on a block is the
block's silhouette in one colour (outline, blurred aura, flash, sick tint, merge glow, sweep mask),
so a white silhouette sprite per shape covers all of them with the stock sprite shader +
`SpriteMask`. A shader (SDF outline) would need an SDF bake per shape anyway and a custom material
per item view, and buys only a smoother blur pulse. Rainbow at star 5: tint the ring/glow from a
`Gradient` asset sampled over time (keeps colour out of code).

Every item sprite is baked once and turned with the item, 90 deg clockwise per quarter turn, by the belly
(`ItemView`) and the menu (`ItemArt`); its light turns with it (the user's call, 2026-11-02: no sprite per
rotation, no bake per rotation that kept the light top-left). Pivot = centre of the cell box for all of
them, so a turn about it lands on any rotation's box; cs = 88.
- `item_{id}_art`: the item's cartoon picture over its rotation-0 shape (`item_art.js`), one per item.
- Per shape, shared by every item with that shape: `block_{tile}_{fp}` (a tile per cell in a named tile
  colour, joined over the item's own seams), `shape_{fp}` (white silhouette), `shape_{fp}_ring` (white
  evolve outline band, sits over the block edge), `shape_{fp}_glow` (white blurred aura, behind the
  block), `shape_{fp}_stone` (petrified overlay). They are baked in the shape's canonical turn (of its four
  rotations, the one with the smallest `fp` = box size + cells row by row, e.g. `2x2_0111` for every L of
  three cells); each item carries the turn from there to its own rotation 0.

22 pictures, 17 blocks, 6 shapes: 65 files with the evo badges (2026-11-02; before that every layer was
baked per item rotation, 530 files). `Art/item_sprites.json` says, per item, its picture, block, shape and
turn; `ArtTables` reads it. Block and `_art` are not cropped (cell box + 8 px), so the menu lays one over
the other with two preserve-aspect Images, each turned on its own with its sides swapped. Layer order:
`glow < block < ring < sweep (masked by shape) < picture < grey picture (masked by Fx/square down to the charge line) < star pips (Fx/star) / evo badge < stone`.

### Item pictures: vector cartoons, not emoji (2026-10-30)
The belly mock-up's look: thick dark-brown ink, flat two-tone shading lit from the top-left, white
glints, on a tile coloured by the item's first tag (`TILE` in `item_art.js`, the GD's tag sheet since
2026-11-06: melee brown-red (royal blue since 2026-11-09), ranged green, magic cyan, defense blue, boost yellow, explosion orange,
heal salmon, holy milky white). Each picture is drawn
in `item_art.js` with canvas paths in its rotation-0 cell box; a part = base fill + shade rim +
light rim (the mask minus itself moved, in device pixels so the 45 deg icons keep the light) + ink stamped
round its silhouette, and the whole picture gets a thicker outer ink (`ART_LINE` / `ART_EDGE`, kept thin:
the first bake's 0.05 cell read as too heavy). In the belly each picture is shrunk about its box centre
until its ink sits `ART_FIT` (0.1 cell) inside the box, measured on a test bake, so nothing spills over the
tile edge; on L / T shapes the drawing itself keeps out of the empty cell. `Icons/item_{id}` is the same
picture fitted to the 128 square (long ones turned 45 deg, the trident kept point-up for the pierce
shot), so the menu, reward cards, floor loot and thrown items match the belly.

### Corridor: static image + animated instances
`corridor_{theme}.png` is drawCorridor + the theme scenery **without** anything time-driven, at
camX = 0, bob = 0, overscanned 40 px left/right (pan) and 8 px top/bottom (bob). The torch sticks
are in it. The flames (`torch_flame_{theme}_{0..6}`, 7 flicker frames), torch glows
(`Fx/glow_torch`, additive), gate mist (`Fx/dot` scaled to ellipses), mine crystal glows
(`Fx/glow_linear`, additive), lair gold twinkles (`Fx/twinkle`), dragon-skull ember eyes and motes
(`Fx/dot`) are instances in `out/tables/corridor_{theme}.json`, each with its logical position,
size, colour, the demo's time formula and its depth scale `s`. The lair lava cracks pulse, so
they are one extra layer `corridor_lair_lava.png` (alpha 0.7 + 0.3·glow).
The static split lives in `tools/mimic/bake/split.js` (copies of drawCorridor / scenery mine &
lair with the animated lines gated out); tomb and dungeon have nothing animated beyond the
shared torches / mist / motes.

### Enemies: body sprites, runtime extras
Pivot = feet (the floor point the demo projects, `withProj` yOff = r·0.95, r = d.r·1.4).
Baked at G.time = 0. Per type: idle, `_stepA` / `_stepB` (legs at the two walk extremes; pick by
sign of sin(walkT·9)), `_flash` (hit flash keeps the ink, like the demo). Variants:
`_enraged` (berserker, slayer: red eyes), golem `_broken`, miner `_burrow0..3` (mound),
skeleton / deathknight `_bones` (revive pile), rider `_wing` (one wing, pivot at the root,
rotate + mirror at runtime; the body is baked 34 px above the feet = the hover height).
Not in the body: ground shadow (`Fx/enemy_shadow`), boss/enrage glow (`Fx/glow_linear`, colour
`aura.glow`), aura ring (`Fx/aura_ring_150/200`), shield arc (`Fx/aura_arc`), slow ring, bleed
drop, stun stars (`Fx/star`), carried item (icon + glow), hp bar (`Fx/pill`). The walk bob
(|sin(walkT·9)|·4), lunge (+lunge·10) and hover wobble (±6) move the whole sprite.
Small G.time animations inside the gear (mage orb pulse, drill stripes, censer smoke, bard notes,
fire-staff flicker, bomb fuse spark, ghost hem) are frozen at t = 0.

### Mimic
`stage_bg_{theme}` is the full-frame stage behind everything (R.buildBg with the theme tint).
The first-person mouth is five pieces: `view_vignette` (over the corridor), `tongue_big`,
`jaw_lower` (gum + teeth), `jaw_upper_wood` (stretched from hudH to top + 16), `jaw_upper`
(gold band + gum + teeth), all clipped to the view rect (0, hudH, 720, viewBot − hudH), then `rim`
unclipped. Chest: `chest_shadow`, `chest_body` (+`_hurt`), `belly` (+`_hurt`) with `belly_breathe`
(alpha = breathe), `socket` / `cell_locked` per cell, `corner` ×4 (flips), `tray`, `tray_slot`
(+`_hot`, 9-slice). `eye_*` and `lock_plate` are R.eye / R.lockPlate parts: the first-person view
never draws the Mimic's eyes, they are there for menu/UI art. There is no sweat drawing in the demo.

### Menu
`menu_{chapter}` = drawMenuScene's picture (wood strip + corridor, static; no showcase horde since
2026-11-03, the user's call), `menu_jaws` = the mouth at rest on top. A locked chapter is dimmed between the two. The
Play page covers the wood strip with the HUD's navy top bar (`PlayPage/TopBand`).

### Not baked: the UI chrome
Since 2026-10-30 the menu, popups, overlays and HUD are drawn with the Layer Lab GUI Pro-FantasyHero
pack (frames, buttons, ribbons, bars, chapter chests, most `ui_*` icons, Afacad Flux / Germania One
fonts). Only the `ui_*` emoji the pack has no icon for are baked (plus `ui_spit` and `ui_xp`, drawn in the
pack's style, `UI_DRAWN`), and `Ui/` keeps the pieces the belly draws in world space.

### Not baked (runtime)
Text; lightning shape per frame (use `Fx/bolt_0..3` stretched or a LineRenderer); beams
(`Fx/beam`); the loot tongue tube (`Fx/tongue_seg_outline` / `_fill`, 25 circles: all outlines
first, then fills); spit aim curve and ellipse; the charge fill (grey picture + Fx/square mask); tele lines from caster to
belly; drag cell highlights (`Fx/cell_glow` tinted green/red); boss bar ticks.

---

## Files

Columns: **px** texture size · **pivot** Unity normalized (0,0 = bottom-left) · **at** the logical point the pivot stands for · **k** texture px per logical px (PPU = 100k) · **9s** 9-slice border L,B,R,T in px. A note is printed once for a run of rows that share it.

Total: 517 files.

### Corridor/ (32)

| file | px | pivot | at | k | 9s | drawn by | note |
|---|---|---|---|---|---|---|---|
| corridor_dungeon.png | 1600x1096 | 0.5, 0.9854 | 360, 84 | 2 |  | source/corridor/corridor_dungeon.png (painted) | Pivot = (360, hudH) at camX = 0. Pan: shift x by -camX*kx*s. Torch holders are empty; the flames are sprites. |
| corridor_lair.png | 1600x1096 | 0.5, 0.9854 | 360, 84 | 2 |  | source/corridor/corridor_lair.png (painted) | 〃 |
| corridor_mine.png | 1600x1096 | 0.5, 0.9854 | 360, 84 | 2 |  | source/corridor/corridor_mine.png (painted) | 〃 |
| corridor_tomb.png | 1600x1096 | 0.5, 0.9854 | 360, 84 | 2 |  | source/corridor/corridor_tomb.png (painted) | 〃 |
| torch_flame_dungeon_0.png | 194x210 | 0.532, 0.0124 | 0, 0 | 4 |  | source/corridor/flame_dungeon.png | Flame for flicker f = -0.280 (frame = round((f + 0.28)/0.0933)). Pivot = flame base; place at (torch.x, torch.y + 4), scale 1. |
| torch_flame_dungeon_1.png | 189x218 | 0.5196, 0.0073 | 0, 0 | 4 |  | 〃 | Flame for flicker f = -0.187 (frame = round((f + 0.28)/0.0933)). Pivot = flame base; place at (torch.x, torch.y + 4), scale 1. |
| torch_flame_dungeon_2.png | 185x226 | 0.5092, 0.0071 | 0, 0 | 4 |  | 〃 | Flame for flicker f = -0.093 (frame = round((f + 0.28)/0.0933)). Pivot = flame base; place at (torch.x, torch.y + 4), scale 1. |
| torch_flame_dungeon_3.png | 179x235 | 0.4983, 0.0068 | 0, 0 | 4 |  | 〃 | Flame for flicker f = 0.000 (frame = round((f + 0.28)/0.0933)). Pivot = flame base; place at (torch.x, torch.y + 4), scale 1. |
| torch_flame_dungeon_4.png | 177x243 | 0.487, 0.0066 | 0, 0 | 4 |  | 〃 | Flame for flicker f = 0.093 (frame = round((f + 0.28)/0.0933)). Pivot = flame base; place at (torch.x, torch.y + 4), scale 1. |
| torch_flame_dungeon_5.png | 173x253 | 0.4751, 0.0103 | 0, 0 | 4 |  | 〃 | Flame for flicker f = 0.187 (frame = round((f + 0.28)/0.0933)). Pivot = flame base; place at (torch.x, torch.y + 4), scale 1. |
| torch_flame_dungeon_6.png | 169x261 | 0.4627, 0.0061 | 0, 0 | 4 |  | 〃 | Flame for flicker f = 0.280 (frame = round((f + 0.28)/0.0933)). Pivot = flame base; place at (torch.x, torch.y + 4), scale 1. |
| torch_flame_lair_0.png | 193x209 | 0.5295, 0.0077 | 0, 0 | 4 |  | source/corridor/flame_lair.png | Flame for flicker f = -0.280 (frame = round((f + 0.28)/0.0933)). Pivot = flame base; place at (torch.x, torch.y + 4), scale 1. |
| torch_flame_lair_1.png | 189x218 | 0.5196, 0.0073 | 0, 0 | 4 |  | 〃 | Flame for flicker f = -0.187 (frame = round((f + 0.28)/0.0933)). Pivot = flame base; place at (torch.x, torch.y + 4), scale 1. |
| torch_flame_lair_2.png | 185x227 | 0.5092, 0.007 | 0, 0 | 4 |  | 〃 | Flame for flicker f = -0.093 (frame = round((f + 0.28)/0.0933)). Pivot = flame base; place at (torch.x, torch.y + 4), scale 1. |
| torch_flame_lair_3.png | 180x235 | 0.5011, 0.0068 | 0, 0 | 4 |  | 〃 | Flame for flicker f = 0.000 (frame = round((f + 0.28)/0.0933)). Pivot = flame base; place at (torch.x, torch.y + 4), scale 1. |
| torch_flame_lair_4.png | 177x244 | 0.487, 0.0066 | 0, 0 | 4 |  | 〃 | Flame for flicker f = 0.093 (frame = round((f + 0.28)/0.0933)). Pivot = flame base; place at (torch.x, torch.y + 4), scale 1. |
| torch_flame_lair_5.png | 173x253 | 0.4751, 0.0063 | 0, 0 | 4 |  | 〃 | Flame for flicker f = 0.187 (frame = round((f + 0.28)/0.0933)). Pivot = flame base; place at (torch.x, torch.y + 4), scale 1. |
| torch_flame_lair_6.png | 170x261 | 0.4659, 0.0061 | 0, 0 | 4 |  | 〃 | Flame for flicker f = 0.280 (frame = round((f + 0.28)/0.0933)). Pivot = flame base; place at (torch.x, torch.y + 4), scale 1. |
| torch_flame_mine_0.png | 194x209 | 0.532, 0.0077 | 0, 0 | 4 |  | source/corridor/flame_mine.png | Flame for flicker f = -0.280 (frame = round((f + 0.28)/0.0933)). Pivot = flame base; place at (torch.x, torch.y + 4), scale 1. |
| torch_flame_mine_1.png | 190x218 | 0.5221, 0.0073 | 0, 0 | 4 |  | 〃 | Flame for flicker f = -0.187 (frame = round((f + 0.28)/0.0933)). Pivot = flame base; place at (torch.x, torch.y + 4), scale 1. |
| torch_flame_mine_2.png | 185x226 | 0.5092, 0.0071 | 0, 0 | 4 |  | 〃 | Flame for flicker f = -0.093 (frame = round((f + 0.28)/0.0933)). Pivot = flame base; place at (torch.x, torch.y + 4), scale 1. |
| torch_flame_mine_3.png | 181x235 | 0.4983, 0.0068 | 0, 0 | 4 |  | 〃 | Flame for flicker f = 0.000 (frame = round((f + 0.28)/0.0933)). Pivot = flame base; place at (torch.x, torch.y + 4), scale 1. |
| torch_flame_mine_4.png | 177x243 | 0.487, 0.0066 | 0, 0 | 4 |  | 〃 | Flame for flicker f = 0.093 (frame = round((f + 0.28)/0.0933)). Pivot = flame base; place at (torch.x, torch.y + 4), scale 1. |
| torch_flame_mine_5.png | 174x252 | 0.4782, 0.0063 | 0, 0 | 4 |  | 〃 | Flame for flicker f = 0.187 (frame = round((f + 0.28)/0.0933)). Pivot = flame base; place at (torch.x, torch.y + 4), scale 1. |
| torch_flame_mine_6.png | 170x261 | 0.4659, 0.0061 | 0, 0 | 4 |  | 〃 | Flame for flicker f = 0.280 (frame = round((f + 0.28)/0.0933)). Pivot = flame base; place at (torch.x, torch.y + 4), scale 1. |
| torch_flame_tomb_0.png | 193x209 | 0.5295, 0.0077 | 0, 0 | 4 |  | source/corridor/flame_tomb.png | Flame for flicker f = -0.280 (frame = round((f + 0.28)/0.0933)). Pivot = flame base; place at (torch.x, torch.y + 4), scale 1. |
| torch_flame_tomb_1.png | 189x218 | 0.5196, 0.0073 | 0, 0 | 4 |  | 〃 | Flame for flicker f = -0.187 (frame = round((f + 0.28)/0.0933)). Pivot = flame base; place at (torch.x, torch.y + 4), scale 1. |
| torch_flame_tomb_2.png | 184x227 | 0.5065, 0.007 | 0, 0 | 4 |  | 〃 | Flame for flicker f = -0.093 (frame = round((f + 0.28)/0.0933)). Pivot = flame base; place at (torch.x, torch.y + 4), scale 1. |
| torch_flame_tomb_3.png | 181x236 | 0.4983, 0.0068 | 0, 0 | 4 |  | 〃 | Flame for flicker f = 0.000 (frame = round((f + 0.28)/0.0933)). Pivot = flame base; place at (torch.x, torch.y + 4), scale 1. |
| torch_flame_tomb_4.png | 177x244 | 0.487, 0.0066 | 0, 0 | 4 |  | 〃 | Flame for flicker f = 0.093 (frame = round((f + 0.28)/0.0933)). Pivot = flame base; place at (torch.x, torch.y + 4), scale 1. |
| torch_flame_tomb_5.png | 173x253 | 0.4751, 0.0063 | 0, 0 | 4 |  | 〃 | Flame for flicker f = 0.187 (frame = round((f + 0.28)/0.0933)). Pivot = flame base; place at (torch.x, torch.y + 4), scale 1. |
| torch_flame_tomb_6.png | 170x262 | 0.4659, 0.0061 | 0, 0 | 4 |  | 〃 | Flame for flicker f = 0.280 (frame = round((f + 0.28)/0.0933)). Pivot = flame base; place at (torch.x, torch.y + 4), scale 1. |

### Enemies/ (130)

| file | px | pivot | at | k | 9s | drawn by | note |
|---|---|---|---|---|---|---|---|
| enemy_archer_flash.png | 94x127 | 0.563, 0.0225 | 0, 22.61 | 2 |  | R.drawEnemy flash | Hit flash, shown for e.flash > 0. |
| enemy_archer_stepA.png | 93x132 | 0.569, 0.0671 | 0, 22.61 | 2 |  | R.drawEnemy walk legs | sin(walkT*9) = +1. |
| enemy_archer_stepB.png | 93x132 | 0.569, 0.0671 | 0, 22.61 | 2 |  | 〃 | sin(walkT*9) = -1. |
| enemy_archer.png | 93x125 | 0.569, 0.0149 | 0, 22.61 | 2 |  | R.drawEnemy | r = 23.799999999999997. |
| enemy_bard_flash.png | 107x133 | 0.4759, 0.014 | 0, 22.61 | 2 |  | R.drawEnemy flash | Hit flash, shown for e.flash > 0. |
| enemy_bard_stepA.png | 105x140 | 0.4754, 0.0633 | 0, 22.61 | 2 |  | R.drawEnemy walk legs | sin(walkT*9) = +1. |
| enemy_bard_stepB.png | 105x140 | 0.4754, 0.0633 | 0, 22.61 | 2 |  | 〃 | sin(walkT*9) = -1. |
| enemy_bard.png | 105x133 | 0.4754, 0.014 | 0, 22.61 | 2 |  | R.drawEnemy | r = 23.799999999999997. |
| enemy_berserker_enraged_flash.png | 156x180 | 0.4869, 0.0177 | 0, 27.93 | 2 |  | R.drawEnemy flash | Hit flash, shown for e.flash > 0. |
| enemy_berserker_enraged_stepA.png | 156x187 | 0.4869, 0.0598 | 0, 27.93 | 2 |  | R.drawEnemy walk legs | sin(walkT*9) = +1. |
| enemy_berserker_enraged_stepB.png | 156x187 | 0.4869, 0.0598 | 0, 27.93 | 2 |  | 〃 | sin(walkT*9) = -1. |
| enemy_berserker_enraged.png | 156x178 | 0.4869, 0.0122 | 0, 27.93 | 2 |  | R.drawEnemy | r = 29.4. |
| enemy_berserker_flash.png | 148x158 | 0.4997, 0.0201 | 0, 27.93 | 2 |  | R.drawEnemy flash | Hit flash, shown for e.flash > 0. |
| enemy_berserker_stepA.png | 147x165 | 0.4963, 0.0678 | 0, 27.93 | 2 |  | R.drawEnemy walk legs | sin(walkT*9) = +1. |
| enemy_berserker_stepB.png | 147x165 | 0.4963, 0.0678 | 0, 27.93 | 2 |  | 〃 | sin(walkT*9) = -1. |
| enemy_berserker.png | 147x156 | 0.4963, 0.014 | 0, 27.93 | 2 |  | R.drawEnemy | r = 29.4. |
| enemy_cleric_flash.png | 93x132 | 0.5153, 0.0217 | 0, 22.61 | 2 |  | R.drawEnemy flash | Hit flash, shown for e.flash > 0. |
| enemy_cleric_stepA.png | 91x137 | 0.5156, 0.0647 | 0, 22.61 | 2 |  | R.drawEnemy walk legs | sin(walkT*9) = +1. |
| enemy_cleric_stepB.png | 91x137 | 0.5156, 0.0647 | 0, 22.61 | 2 |  | 〃 | sin(walkT*9) = -1. |
| enemy_cleric.png | 91x130 | 0.5156, 0.0143 | 0, 22.61 | 2 |  | R.drawEnemy | r = 23.799999999999997. |
| enemy_deathknight_bones.png | 291x271 | 0.4987, 0.1751 | 0, 49.21 | 2 |  | Scenery.bonePile | Bone pile waiting to stand up (reviveT = 0.5; the demo brightens the green glow as it counts down and shakes x by sin(30t)*0.6, *2 in the last 0.5 s). Has its own shadow. |
| enemy_deathknight_flash.png | 293x310 | 0.427, 0.0079 | 0, 49.21 | 2 |  | R.drawEnemy flash | Hit flash, shown for e.flash > 0. |
| enemy_deathknight_stepA.png | 293x325 | 0.427, 0.0537 | 0, 49.21 | 2 |  | R.drawEnemy walk legs | sin(walkT*9) = +1. |
| enemy_deathknight_stepB.png | 293x325 | 0.427, 0.0537 | 0, 49.21 | 2 |  | 〃 | sin(walkT*9) = -1. |
| enemy_deathknight.png | 293x310 | 0.427, 0.0079 | 0, 49.21 | 2 |  | R.drawEnemy | r = 51.8. |
| enemy_driller_flash.png | 86x119 | 0.4553, 0.0192 | 0, 21.28 | 2 |  | R.drawEnemy flash | Hit flash, shown for e.flash > 0. |
| enemy_driller_stepA.png | 84x125 | 0.4543, 0.0662 | 0, 21.28 | 2 |  | R.drawEnemy walk legs | sin(walkT*9) = +1. |
| enemy_driller_stepB.png | 84x125 | 0.4543, 0.0662 | 0, 21.28 | 2 |  | 〃 | sin(walkT*9) = -1. |
| enemy_driller.png | 84x119 | 0.4543, 0.0192 | 0, 21.28 | 2 |  | R.drawEnemy | r = 22.4. |
| enemy_dwarfking_flash.png | 327x318 | 0.5012, 0.0064 | 0, 50.54 | 2 |  | R.drawEnemy flash | Hit flash, shown for e.flash > 0. |
| enemy_dwarfking_stepA.png | 327x334 | 0.5012, 0.054 | 0, 50.54 | 2 |  | R.drawEnemy walk legs | sin(walkT*9) = +1. |
| enemy_dwarfking_stepB.png | 327x334 | 0.5012, 0.054 | 0, 50.54 | 2 |  | 〃 | sin(walkT*9) = -1. |
| enemy_dwarfking.png | 327x318 | 0.5012, 0.0064 | 0, 50.54 | 2 |  | R.drawEnemy | r = 53.199999999999996. |
| enemy_ghost_flash.png | 88x118 | 0.5445, 0.0242 | 0, 22.61 | 2 |  | R.drawEnemy flash | Hit flash, shown for e.flash > 0. |
| enemy_ghost.png | 86x116 | 0.5456, 0.016 | 0, 22.61 | 2 |  | R.drawEnemy / Scenery.form(ghost) | r = 23.799999999999997. |
| enemy_golem_broken_flash.png | 207x226 | 0.497, 0.009 | 0, 50.54 | 2 |  | R.drawEnemy flash | Hit flash, shown for e.flash > 0. |
| enemy_golem_broken_stepA.png | 206x241 | 0.4994, 0.0749 | 0, 50.54 | 2 |  | R.drawEnemy walk legs | sin(walkT*9) = +1. |
| enemy_golem_broken_stepB.png | 206x241 | 0.4994, 0.0749 | 0, 50.54 | 2 |  | 〃 | sin(walkT*9) = -1. |
| enemy_golem_broken.png | 206x225 | 0.4994, 0.0091 | 0, 50.54 | 2 |  | R.drawEnemy / Scenery.form(golem) | r = 53.199999999999996. |
| enemy_golem_flash.png | 331x319 | 0.5011, 0.0064 | 0, 50.54 | 2 |  | R.drawEnemy flash | Hit flash, shown for e.flash > 0. |
| enemy_golem_stepA.png | 330x335 | 0.4996, 0.0539 | 0, 50.54 | 2 |  | R.drawEnemy walk legs | sin(walkT*9) = +1. |
| enemy_golem_stepB.png | 330x335 | 0.4996, 0.0539 | 0, 50.54 | 2 |  | 〃 | sin(walkT*9) = -1. |
| enemy_golem.png | 330x319 | 0.4996, 0.0064 | 0, 50.54 | 2 |  | R.drawEnemy / Scenery.form(golem) | r = 53.199999999999996. |
| enemy_gunner_flash.png | 103x131 | 0.4847, 0.0218 | 0, 22.61 | 2 |  | R.drawEnemy flash | Hit flash, shown for e.flash > 0. |
| enemy_gunner_stepA.png | 102x137 | 0.4796, 0.0647 | 0, 22.61 | 2 |  | R.drawEnemy walk legs | sin(walkT*9) = +1. |
| enemy_gunner_stepB.png | 102x137 | 0.4796, 0.0647 | 0, 22.61 | 2 |  | 〃 | sin(walkT*9) = -1. |
| enemy_gunner.png | 102x130 | 0.4796, 0.0143 | 0, 22.61 | 2 |  | R.drawEnemy | r = 23.799999999999997. |
| enemy_hero_flash.png | 254x301 | 0.4935, 0.0062 | 0, 47.88 | 2 |  | R.drawEnemy flash | Hit flash, shown for e.flash > 0. |
| enemy_hero_stepA.png | 254x316 | 0.4935, 0.0534 | 0, 47.88 | 2 |  | R.drawEnemy walk legs | sin(walkT*9) = +1. |
| enemy_hero_stepB.png | 254x316 | 0.4935, 0.0534 | 0, 47.88 | 2 |  | 〃 | sin(walkT*9) = -1. |
| enemy_hero.png | 254x301 | 0.4935, 0.0062 | 0, 47.88 | 2 |  | R.drawEnemy | r = 50.4. |
| enemy_huntress_flash.png | 245x285 | 0.5422, 0.0095 | 0, 45.22 | 2 |  | R.drawEnemy flash | Hit flash, shown for e.flash > 0. |
| enemy_huntress_stepA.png | 245x299 | 0.5422, 0.0559 | 0, 45.22 | 2 |  | R.drawEnemy walk legs | sin(walkT*9) = +1. |
| enemy_huntress_stepB.png | 245x299 | 0.5422, 0.0559 | 0, 45.22 | 2 |  | 〃 | sin(walkT*9) = -1. |
| enemy_huntress.png | 245x285 | 0.5422, 0.0095 | 0, 45.22 | 2 |  | R.drawEnemy | r = 47.599999999999994. |
| enemy_knight_flash.png | 138x183 | 0.5052, 0.0151 | 0, 29.26 | 2 |  | R.drawEnemy flash | Hit flash, shown for e.flash > 0. |
| enemy_knight_stepA.png | 138x190 | 0.5052, 0.0566 | 0, 29.26 | 2 |  | R.drawEnemy walk legs | sin(walkT*9) = +1. |
| enemy_knight_stepB.png | 138x190 | 0.5052, 0.0566 | 0, 29.26 | 2 |  | 〃 | sin(walkT*9) = -1. |
| enemy_knight.png | 138x182 | 0.5052, 0.0152 | 0, 29.26 | 2 |  | R.drawEnemy | r = 30.799999999999997. |
| enemy_lich_flash.png | 225x306 | 0.4926, 0.0089 | 0, 45.22 | 2 |  | R.drawEnemy flash | Hit flash, shown for e.flash > 0. |
| enemy_lich_stepA.png | 225x319 | 0.4926, 0.0524 | 0, 45.22 | 2 |  | R.drawEnemy walk legs | sin(walkT*9) = +1. |
| enemy_lich_stepB.png | 225x319 | 0.4926, 0.0524 | 0, 45.22 | 2 |  | 〃 | sin(walkT*9) = -1. |
| enemy_lich.png | 225x305 | 0.4926, 0.0089 | 0, 45.22 | 2 |  | R.drawEnemy | r = 47.599999999999994. |
| enemy_mage_flash.png | 111x134 | 0.5398, 0.0213 | 0, 22.61 | 2 |  | R.drawEnemy flash | Hit flash, shown for e.flash > 0. |
| enemy_mage_stepA.png | 109x140 | 0.5406, 0.0633 | 0, 22.61 | 2 |  | R.drawEnemy walk legs | sin(walkT*9) = +1. |
| enemy_mage_stepB.png | 109x140 | 0.5406, 0.0633 | 0, 22.61 | 2 |  | 〃 | sin(walkT*9) = -1. |
| enemy_mage.png | 109x133 | 0.5406, 0.014 | 0, 22.61 | 2 |  | R.drawEnemy | r = 23.799999999999997. |
| enemy_miner_burrow0.png | 126x88 | 0.4975, 0.2436 | 0, 23.94 | 2 |  | Scenery.mound | Digging mound, frame 0/4 of the sin(walkT*14) wobble (period 0.45 s of walkT). Has its own shadow. |
| enemy_miner_burrow1.png | 126x89 | 0.4975, 0.2409 | 0, 23.94 | 2 |  | 〃 | Digging mound, frame 1/4 of the sin(walkT*14) wobble (period 0.45 s of walkT). Has its own shadow. |
| enemy_miner_burrow2.png | 126x88 | 0.4975, 0.2436 | 0, 23.94 | 2 |  | 〃 | Digging mound, frame 2/4 of the sin(walkT*14) wobble (period 0.45 s of walkT). Has its own shadow. |
| enemy_miner_burrow3.png | 126x88 | 0.4975, 0.2436 | 0, 23.94 | 2 |  | 〃 | Digging mound, frame 3/4 of the sin(walkT*14) wobble (period 0.45 s of walkT). Has its own shadow. |
| enemy_miner_flash.png | 116x130 | 0.411, 0.0265 | 0, 23.94 | 2 |  | R.drawEnemy flash | Hit flash, shown for e.flash > 0. |
| enemy_miner_stepA.png | 114x135 | 0.4095, 0.0699 | 0, 23.94 | 2 |  | R.drawEnemy walk legs | sin(walkT*9) = +1. |
| enemy_miner_stepB.png | 114x135 | 0.4095, 0.0699 | 0, 23.94 | 2 |  | 〃 | sin(walkT*9) = -1. |
| enemy_miner.png | 114x128 | 0.4095, 0.0191 | 0, 23.94 | 2 |  | R.drawEnemy | r = 25.2. |
| enemy_necro_flash.png | 132x162 | 0.4691, 0.0177 | 0, 22.61 | 2 |  | R.drawEnemy flash | Hit flash, shown for e.flash > 0. |
| enemy_necro_stepA.png | 132x167 | 0.4691, 0.0471 | 0, 22.61 | 2 |  | R.drawEnemy walk legs | sin(walkT*9) = +1. |
| enemy_necro_stepB.png | 132x168 | 0.4691, 0.0527 | 0, 22.61 | 2 |  | 〃 | sin(walkT*9) = -1. |
| enemy_necro.png | 132x161 | 0.4691, 0.0116 | 0, 22.61 | 2 |  | R.drawEnemy | r = 23.799999999999997. |
| enemy_ogre_flash.png | 169x228 | 0.5077, 0.0105 | 0, 39.9 | 2 |  | R.drawEnemy flash | Hit flash, shown for e.flash > 0. |
| enemy_ogre_stepA.png | 169x240 | 0.5077, 0.06 | 0, 39.9 | 2 |  | R.drawEnemy walk legs | sin(walkT*9) = +1. |
| enemy_ogre_stepB.png | 169x240 | 0.5077, 0.06 | 0, 39.9 | 2 |  | 〃 | sin(walkT*9) = -1. |
| enemy_ogre.png | 169x228 | 0.5077, 0.0105 | 0, 39.9 | 2 |  | R.drawEnemy | r = 42. |
| enemy_paladin_flash.png | 266x287 | 0.5069, 0.013 | 0, 45.22 | 2 |  | R.drawEnemy flash | Hit flash, shown for e.flash > 0. |
| enemy_paladin_stepA.png | 264x300 | 0.507, 0.0557 | 0, 45.22 | 2 |  | R.drawEnemy walk legs | sin(walkT*9) = +1. |
| enemy_paladin_stepB.png | 264x300 | 0.507, 0.0557 | 0, 45.22 | 2 |  | 〃 | sin(walkT*9) = -1. |
| enemy_paladin.png | 264x286 | 0.507, 0.0095 | 0, 45.22 | 2 |  | R.drawEnemy | r = 47.599999999999994. |
| enemy_plague_flash.png | 123x133 | 0.4221, 0.0215 | 0, 22.61 | 2 |  | R.drawEnemy flash | Hit flash, shown for e.flash > 0. |
| enemy_plague_stepA.png | 122x139 | 0.4174, 0.0637 | 0, 22.61 | 2 |  | R.drawEnemy walk legs | sin(walkT*9) = +1. |
| enemy_plague_stepB.png | 122x139 | 0.4174, 0.0637 | 0, 22.61 | 2 |  | 〃 | sin(walkT*9) = -1. |
| enemy_plague.png | 122x132 | 0.4174, 0.0141 | 0, 22.61 | 2 |  | R.drawEnemy | r = 23.799999999999997. |
| enemy_pyro_flash.png | 116x140 | 0.4734, 0.0204 | 0, 22.61 | 2 |  | R.drawEnemy flash | Hit flash, shown for e.flash > 0. |
| enemy_pyro_stepA.png | 116x145 | 0.4734, 0.0611 | 0, 22.61 | 2 |  | R.drawEnemy walk legs | sin(walkT*9) = +1. |
| enemy_pyro_stepB.png | 116x145 | 0.4734, 0.0611 | 0, 22.61 | 2 |  | 〃 | sin(walkT*9) = -1. |
| enemy_pyro.png | 116x138 | 0.4734, 0.0135 | 0, 22.61 | 2 |  | R.drawEnemy | r = 23.799999999999997. |
| enemy_rider_flash.png | 144x258 | 0.5119, 0.0029 | 0, 29.26 | 2 |  | R.drawEnemy flash | Hit flash, shown for e.flash > 0. |
| enemy_rider_stepA.png | 144x258 | 0.5119, 0.0029 | 0, 29.26 | 2 |  | R.drawEnemy walk legs | sin(walkT*9) = +1. |
| enemy_rider_stepB.png | 144x258 | 0.5119, 0.0029 | 0, 29.26 | 2 |  | 〃 | sin(walkT*9) = -1. |
| enemy_rider_wing_flash.png | 103x81 | 0.0338, 0.2114 | 0, 0 | 2 |  | soldier_art.js wing picture | Right wing at rest, pivot = wing root. Per side s = +-1: root at feet + (s*0.4r, -1.05r - 34), rotate s*(-0.3 + 0.35*sin(10(t + id))), mirror x for s = -1. Drawn behind the body. |
| enemy_rider_wing.png | 101x81 | 0.0246, 0.2114 | 0, 0 | 2 |  | 〃 | 〃 |
| enemy_rider.png | 144x258 | 0.5119, 0.0029 | 0, 29.26 | 2 |  | R.drawEnemy | r = 30.799999999999997. Flyer: the body is baked 34 px above the feet (hover), add sin(3t + id)*6. |
| enemy_sapper_flash.png | 92x104 | 0.5152, 0.026 | 0, 19.95 | 2 |  | R.drawEnemy flash | Hit flash, shown for e.flash > 0. |
| enemy_sapper_stepA.png | 90x109 | 0.5156, 0.0798 | 0, 19.95 | 2 |  | R.drawEnemy walk legs | sin(walkT*9) = +1. |
| enemy_sapper_stepB.png | 90x109 | 0.5156, 0.0798 | 0, 19.95 | 2 |  | 〃 | sin(walkT*9) = -1. |
| enemy_sapper.png | 90x103 | 0.5156, 0.0262 | 0, 19.95 | 2 |  | R.drawEnemy | r = 21. |
| enemy_shieldbearer_flash.png | 136x169 | 0.4979, 0.0163 | 0, 29.26 | 2 |  | R.drawEnemy flash | Hit flash, shown for e.flash > 0. |
| enemy_shieldbearer_stepA.png | 134x176 | 0.4979, 0.0611 | 0, 29.26 | 2 |  | R.drawEnemy walk legs | sin(walkT*9) = +1. |
| enemy_shieldbearer_stepB.png | 134x176 | 0.4979, 0.0611 | 0, 29.26 | 2 |  | 〃 | sin(walkT*9) = -1. |
| enemy_shieldbearer.png | 134x168 | 0.4979, 0.0164 | 0, 29.26 | 2 |  | R.drawEnemy | r = 30.799999999999997. |
| enemy_skeleton_bones.png | 136x125 | 0.4994, 0.1749 | 0, 22.61 | 2 |  | Scenery.bonePile | Bone pile waiting to stand up (reviveT = 0.5; the demo brightens the green glow as it counts down and shakes x by sin(30t)*0.6, *2 in the last 0.5 s). Has its own shadow. |
| enemy_skeleton_flash.png | 96x132 | 0.4262, 0.0217 | 0, 22.61 | 2 |  | R.drawEnemy flash | Hit flash, shown for e.flash > 0. |
| enemy_skeleton_stepA.png | 94x137 | 0.4247, 0.0647 | 0, 22.61 | 2 |  | R.drawEnemy walk legs | sin(walkT*9) = +1. |
| enemy_skeleton_stepB.png | 94x137 | 0.4247, 0.0647 | 0, 22.61 | 2 |  | 〃 | sin(walkT*9) = -1. |
| enemy_skeleton.png | 94x130 | 0.4247, 0.0143 | 0, 22.61 | 2 |  | R.drawEnemy | r = 23.799999999999997. |
| enemy_slayer_enraged_flash.png | 301x403 | 0.5345, 0.0051 | 0, 50.54 | 2 |  | R.drawEnemy flash | Hit flash, shown for e.flash > 0. |
| enemy_slayer_enraged_stepA.png | 301x419 | 0.5345, 0.0431 | 0, 50.54 | 2 |  | R.drawEnemy walk legs | sin(walkT*9) = +1. |
| enemy_slayer_enraged_stepB.png | 301x419 | 0.5345, 0.0431 | 0, 50.54 | 2 |  | 〃 | sin(walkT*9) = -1. |
| enemy_slayer_enraged.png | 301x403 | 0.5345, 0.0051 | 0, 50.54 | 2 |  | R.drawEnemy | r = 53.199999999999996. |
| enemy_slayer_flash.png | 317x317 | 0.4791, 0.0064 | 0, 50.54 | 2 |  | R.drawEnemy flash | Hit flash, shown for e.flash > 0. |
| enemy_slayer_stepA.png | 317x333 | 0.4791, 0.0542 | 0, 50.54 | 2 |  | R.drawEnemy walk legs | sin(walkT*9) = +1. |
| enemy_slayer_stepB.png | 317x333 | 0.4791, 0.0542 | 0, 50.54 | 2 |  | 〃 | sin(walkT*9) = -1. |
| enemy_slayer.png | 317x317 | 0.4791, 0.0064 | 0, 50.54 | 2 |  | R.drawEnemy | r = 53.199999999999996. |
| enemy_thief_flash.png | 86x115 | 0.4902, 0.0285 | 0, 21.28 | 2 |  | R.drawEnemy flash | Hit flash, shown for e.flash > 0. |
| enemy_thief_stepA.png | 85x120 | 0.4842, 0.069 | 0, 21.28 | 2 |  | R.drawEnemy walk legs | sin(walkT*9) = +1. |
| enemy_thief_stepB.png | 85x120 | 0.4842, 0.069 | 0, 21.28 | 2 |  | 〃 | sin(walkT*9) = -1. |
| enemy_thief.png | 85x114 | 0.4842, 0.02 | 0, 21.28 | 2 |  | R.drawEnemy | r = 22.4. |
| enemy_warrior_flash.png | 102x150 | 0.5729, 0.0201 | 0, 25.27 | 2 |  | R.drawEnemy flash | Hit flash, shown for e.flash > 0. |
| enemy_warrior_stepA.png | 102x156 | 0.5729, 0.0642 | 0, 25.27 | 2 |  | R.drawEnemy walk legs | sin(walkT*9) = +1. |
| enemy_warrior_stepB.png | 102x156 | 0.5729, 0.0642 | 0, 25.27 | 2 |  | 〃 | sin(walkT*9) = -1. |
| enemy_warrior.png | 102x148 | 0.5729, 0.0136 | 0, 25.27 | 2 |  | R.drawEnemy | r = 26.599999999999998. |

### Fx/ (108)

| file | px | pivot | at | k | 9s | drawn by | note |
|---|---|---|---|---|---|---|---|
| aura_arc.png | 230x121 | 0.5, 0.0083 | 0, 0 | 2 |  | drawEnemy auraArmor arc | Blue shield arc over an ally of the shieldbearer, base r = 50 (centre at body x, y - r*0.2). |
| aura_ring_150.png | 340x130 | 0.5, 0.5 | 0, 0 | 2 |  | drawEnemy aura ring | White dashed ellipse for aura radius 150 (shieldbearer 150 armor 140,190,255 / bard 200 haste 255,140,220), alpha 0.35+0.15*sin(4t). The demo scrolls the dash. |
| aura_ring_200.png | 449x170 | 0.4989, 0.5 | 0, 0 | 2 |  | 〃 | White dashed ellipse for aura radius 200 (shieldbearer 150 armor 140,190,255 / bard 200 haste 255,140,220), alpha 0.35+0.15*sin(4t). The demo scrolls the dash. |
| banner_rays_gold.png | 602x602 | 0.5, 0.5 | 0, 0 | 1 |  | R.drawBanner rays | 16 rays of length 300, rotate at 0.6 rad/s. Baked at 1 px per logical px. |
| banner_rays_purple.png | 602x602 | 0.5, 0.5 | 0, 0 | 1 |  | 〃 | 〃 |
| beam.png | 228x42 | 0.0614, 0.5 | 0, 0 | 2 |  | R.drawFx beam | White line (0,0)->(100,0), width 6, blur 12. Tint f.color (cleric heal #ffe680); stretch to length. |
| blast_green.png | 400x400 | 0.5, 0.5 | 0, 0 | 2 |  | R.drawFx blast | Blast fill for #99ff66, base radius 100 at a = 1. Radius f.r*(1.15 - a*0.4), alpha x a. Ring = Fx/ring tinted #99ff66. |
| blast_lime.png | 400x400 | 0.5, 0.5 | 0, 0 | 2 |  | 〃 | Blast fill for #9be86a, base radius 100 at a = 1. Radius f.r*(1.15 - a*0.4), alpha x a. Ring = Fx/ring tinted #9be86a. |
| blast_orange.png | 400x400 | 0.5, 0.5 | 0, 0 | 2 |  | 〃 | Blast fill for #ff8a3a, base radius 100 at a = 1. Radius f.r*(1.15 - a*0.4), alpha x a. Ring = Fx/ring tinted #ff8a3a. |
| blast_yellow.png | 400x400 | 0.5, 0.5 | 0, 0 | 2 |  | 〃 | Blast fill for #ffcf4a, base radius 100 at a = 1. Radius f.r*(1.15 - a*0.4), alpha x a. Ring = Fx/ring tinted #ffcf4a. |
| bleed_drop.png | 28x40 | 0.5, 0.5 | 0, 0 | 4 |  | R.drawStatus bleed | Red drop 3 x 4.5. |
| bolt_0.png | 438x76 | 0.0434, 0.3816 | 0, 0 | 2 |  | R.drawFx bolt | Lightning from (0,0) to (200,0); stretch/rotate to the two ends, pick a variant per frame. |
| bolt_1.png | 440x98 | 0.0455, 0.5408 | 0, 0 | 2 |  | 〃 | 〃 |
| bolt_2.png | 439x94 | 0.0456, 0.4468 | 0, 0 | 2 |  | 〃 | 〃 |
| bolt_3.png | 439x95 | 0.0456, 0.5263 | 0, 0 | 2 |  | 〃 | 〃 |
| burp.png | 720x532 | 0.5, 0 | 360, 616 | 1 |  | R.drawJaws burp | Fire belch over the whole view at a = 1 (alpha x a). Pivot = throat (360, bot). Baked at 1 px per logical px. |
| cell_glow.png | 208x208 | 0.0769, 0.9231 | -44, -44 | 2 |  | drawFxBelly stoneBurst / grow | White rounded cell (inset 4, r 14) with blur 20, pivot = cell top-left. Tint grow 160,255,180 / stone 220,220,230; alpha = a*0.6 / a*0.8. |
| power_up.png | 96x144 | 0.5, 0.5 | 0, 0 | 2 |  | jobs_fx power arrow | Green glowing up arrow 34 x 52, no ink, colour baked: not tinted. Pivot = centre. |
| power_down.png | 96x144 | 0.5, 0.5 | 0, 0 | 2 |  | 〃 | Red glowing down arrow 34 x 52 (the up one in red, turned over), no ink, colour baked: not tinted. Pivot = centre. |
| chomp_lower.png | 162x77 | 0.5, 0.4286 | 0, 0 | 2 |  | R.drawFx chomp | One half of the small wooden bite at the target. Place at y = +(4 + open*26), open = t < .45 ? 1 - t/.45 : 0; scale 1+(1-a)*0.15. |
| chomp_upper.png | 162x77 | 0.5, 0.5714 | 0, 0 | 2 |  | 〃 | One half of the small wooden bite at the target. Place at y = -(4 + open*26), open = t < .45 ? 1 - t/.45 : 0; scale 1+(1-a)*0.15. |
| dot.png | 132x132 | 0.5, 0.5 | 0, 0 | 4 |  | arc fills (sparks, motes, mist, embers) | White disc, base radius 16. Tint + alpha from data. Non-uniform scale gives the demo's ellipses (mist, hurt streaks). |
| enemy_shadow.png | 202x80 | 0.5, 0.5 | 0, 0 | 2 |  | drawEnemy ground shadow | Base r = 50 (scale = r/50), drawn at (e.x, e.y + r*0.9). Flyers: alpha x0.6, width x0.8. |
| evo_rays.png | 478x502 | 0.5, 0.5 | 0, 0 | 2 |  | R.drawAura star 5 rays | 10 rainbow rays of length 125 (R = 100) at cs = 88; scale = 1.25R/125, rotate 0.8 rad/s. |
| glow_linear.png | 256x256 | 0.5, 0.5 | 0, 0 | 2 |  | createRadialGradient glows | White, alpha 1 -> 0 linear over base radius 64. Tint with the glow colour, alpha = its peak. Additive where the demo uses lighter. |
| glow_torch.png | 256x256 | 0.5, 0.5 | 0, 0 | 2 |  | render.js drawCorridor torch glow | White, 3-stop torch falloff (1, 0.333 at 0.4, 0) over base radius 64. Tint = theme light, alpha 0.42, additive. |
| hurt_vignette.png | 360x640 | 0.5, 0.5 | 360, 640 | 0.5 |  | R.draw hurtFlash | Full-screen red vignette with edge alpha 1; runtime alpha = min(1, hurtFlash*1.4). Baked at 0.5 px per logical px (smooth gradient). |
| loot_glow.png | 152x152 | 0.5, 0.5 | 0, 0 | 2 |  | drawFloorLoot glow | Radius 38, drawn behind the item icon. |
| loot_rays.png | 156x180 | 0.5, 0.5 | 0, 0 | 2 |  | drawFloorLoot rays | 6 rays, rotate at 1.2 rad/s. |
| pill.png | 160x64 | 0.5, 0.5 | 0, 0 | 4 | 32,32,32,32 | roundRect bars, pierce trail | White capsule 40x16, 9-slice. HP bars, pierce trail (round-cap line). |
| proj_arrow.png | 114x24 | 0.7193, 0.5 | 0, 0 | 2 |  | R.drawProjs arrow | Points along +x; rotate to the flight angle. Trail included. |
| proj_earrow.png | 114x24 | 0.7193, 0.5 | 0, 0 | 2 |  | R.drawProjs eArrow | 〃 |
| proj_ebolt.png | 76x76 | 0.5, 0.5 | 0, 0 | 2 |  | R.drawProjs eBolt | 〃 |
| proj_fireball.png | 149x100 | 0.6644, 0.5 | 0, 0 | 2 |  | R.drawProjs fireball | 〃 |
| proj_spit_trail.png | 223x140 | 0.6861, 0.5 | 0, 0 | 2 |  | R.drawProjs spit | Green slime trail + glow behind a spat item (icon drawn on top, 48 px, spinning). |
| proj_throw_trail.png | 80x20 | 0.875, 0.5 | 0, 0 | 2 |  | R.drawProjs throw | White streak behind a thrown item (icon drawn on top, 32 px, spinning). |
| ring_glow.png | 244x244 | 0.5, 0.5 | 0, 0 | 2 |  | R.ringBurst | White glowing ring, base radius 50, width 5, blur 14. Tint (merge 255,217,74 / evolve 210,140,255 / sparkle 150,255,180). Radius 30+(1-a)*50; the 8 dots are Fx/dot. |
| ring.png | 212x212 | 0.5, 0.5 | 0, 0 | 2 |  | drawFx blast ring | White circle stroke, base radius 50, width 4. Tint. |
| slash.png | 314x185 | 0.4809, 0.0054 | 0, 0 | 2 |  | R.drawFx slash | Arc at f.r = 100 (radius 80), a = 1. Rotate by (1 - a) rad, fade, scale f.r/100. |
| slow_ring.png | 200x80 | 0.5, 0.5 | 0, 0 | 2 |  | R.drawStatus slow | Ice ring under the feet, base r = 50, at (e.x, e.y + r*0.9). |
| square.png | 16x16 | 0.5, 0.5 | 0, 0 | 2 |  | item charge fill | White square 8x8. Item charge: the mask over the part of the picture still to charge. |
| star.png | 104x100 | 0.5, 0.45 | 0, 0 | 4 |  | R.star | Gold star, base radius 12 (scale = r/12). Stun stars, star pips on items and loot, synergy star. |
| sweep.png | 176x600 | 0.5, 0.5 | 0, 0 | 2 |  | drawItem evo sweep | White band (0 -> .38 -> 0) one cell wide. Rotate 45 deg, move across the item under the item shape mask. |
| Tele/tele_burn_2x2_border.png | 388x386 | 0.0464, 0.956 | 0, 0 | 2 |  | R.drawTeleCells (rect shape) | 2x2 dashed border. Pivot = top-left of the cell block. Fill alpha = 0.22 + 0.18*sin(t*(8 + p*22)) + p*0.3 (p = progress). The demo scrolls the dash at 40 px/s. |
| Tele/tele_burn_2x2_fill.png | 349x349 | 0.0029, 0.9971 | 0, 0 | 2 |  | 〃 | 2x2 cells, inset 3, r 16. Pivot = top-left of the cell block. Fill alpha = 0.22 + 0.18*sin(t*(8 + p*22)) + p*0.3 (p = progress). The demo scrolls the dash at 40 px/s. |
| Tele/tele_burn_arc.png | 272x272 | 0.5, 0.5 | 0, 0 | 4 |  | R.drawTeleCells countdown arc | Full countdown ring r 30, width 7; the demo shows the remaining (1 - p) clockwise from 12 o'clock (radial fill). |
| Tele/tele_burn_cell_border.png | 208x206 | 0.0769, 0.9272 | 0, 0 | 2 |  | R.drawTeleCells (per-cell shapes) | One cell dashed border. Pivot = top-left of the cell block. Fill alpha = 0.22 + 0.18*sin(t*(8 + p*22)) + p*0.3 (p = progress). The demo scrolls the dash at 40 px/s. |
| Tele/tele_burn_cell_fill.png | 171x171 | 0.0058, 0.9942 | 0, 0 | 2 |  | 〃 | One cell, inset 4, r 14. Pivot = top-left of the cell block. Fill alpha = 0.22 + 0.18*sin(t*(8 + p*22)) + p*0.3 (p = progress). The demo scrolls the dash at 40 px/s. |
| Tele/tele_burn_rune.png | 208x208 | 0.5, 0.5 | 0, 0 | 2 |  | R.drawTeleCells rune ring | Base radius 50 (rr = min(w, h, 2 cells)*0.32; scale rr/50). Rotates 1.5 rad/s at the block centre. |
| Tele/tele_curse_arc.png | 272x272 | 0.5, 0.5 | 0, 0 | 4 |  | R.drawTeleCells countdown arc | Full countdown ring r 30, width 7; the demo shows the remaining (1 - p) clockwise from 12 o'clock (radial fill). |
| Tele/tele_curse_cell_border.png | 208x206 | 0.0769, 0.9272 | 0, 0 | 2 |  | R.drawTeleCells (per-cell shapes) | One cell dashed border. Pivot = top-left of the cell block. Fill alpha = 0.22 + 0.18*sin(t*(8 + p*22)) + p*0.3 (p = progress). The demo scrolls the dash at 40 px/s. |
| Tele/tele_curse_cell_fill.png | 171x171 | 0.0058, 0.9942 | 0, 0 | 2 |  | 〃 | One cell, inset 4, r 14. Pivot = top-left of the cell block. Fill alpha = 0.22 + 0.18*sin(t*(8 + p*22)) + p*0.3 (p = progress). The demo scrolls the dash at 40 px/s. |
| Tele/tele_curse_rune.png | 208x208 | 0.5, 0.5 | 0, 0 | 2 |  | R.drawTeleCells rune ring | Base radius 50 (rr = min(w, h, 2 cells)*0.32; scale rr/50). Rotates 1.5 rad/s at the block centre. |
| Tele/tele_drill_3x1_border.png | 564x210 | 0.0319, 0.919 | 0, 0 | 2 |  | R.drawTeleCells (rect shape) | 3x1 dashed border. Pivot = top-left of the cell block. Fill alpha = 0.22 + 0.18*sin(t*(8 + p*22)) + p*0.3 (p = progress). The demo scrolls the dash at 40 px/s. |
| Tele/tele_drill_3x1_fill.png | 525x173 | 0.0019, 0.9942 | 0, 0 | 2 |  | 〃 | 3x1 cells, inset 3, r 16. Pivot = top-left of the cell block. Fill alpha = 0.22 + 0.18*sin(t*(8 + p*22)) + p*0.3 (p = progress). The demo scrolls the dash at 40 px/s. |
| Tele/tele_drill_6x1_border.png | 1092x210 | 0.0165, 0.919 | 0, 0 | 2 |  | 〃 | 6x1 dashed border. Pivot = top-left of the cell block. Fill alpha = 0.22 + 0.18*sin(t*(8 + p*22)) + p*0.3 (p = progress). The demo scrolls the dash at 40 px/s. |
| Tele/tele_drill_6x1_fill.png | 1053x173 | 0.0009, 0.9942 | 0, 0 | 2 |  | 〃 | 6x1 cells, inset 3, r 16. Pivot = top-left of the cell block. Fill alpha = 0.22 + 0.18*sin(t*(8 + p*22)) + p*0.3 (p = progress). The demo scrolls the dash at 40 px/s. |
| Tele/tele_drill_arc.png | 272x272 | 0.5, 0.5 | 0, 0 | 4 |  | R.drawTeleCells countdown arc | Full countdown ring r 30, width 7; the demo shows the remaining (1 - p) clockwise from 12 o'clock (radial fill). |
| Tele/tele_drill_cell_border.png | 208x206 | 0.0769, 0.9272 | 0, 0 | 2 |  | R.drawTeleCells (per-cell shapes) | One cell dashed border. Pivot = top-left of the cell block. Fill alpha = 0.22 + 0.18*sin(t*(8 + p*22)) + p*0.3 (p = progress). The demo scrolls the dash at 40 px/s. |
| Tele/tele_drill_cell_fill.png | 171x171 | 0.0058, 0.9942 | 0, 0 | 2 |  | 〃 | One cell, inset 4, r 14. Pivot = top-left of the cell block. Fill alpha = 0.22 + 0.18*sin(t*(8 + p*22)) + p*0.3 (p = progress). The demo scrolls the dash at 40 px/s. |
| Tele/tele_drill_rune.png | 208x208 | 0.5, 0.5 | 0, 0 | 2 |  | R.drawTeleCells rune ring | Base radius 50 (rr = min(w, h, 2 cells)*0.32; scale rr/50). Rotates 1.5 rad/s at the block centre. |
| Tele/tele_hex_2x2_border.png | 388x386 | 0.0464, 0.956 | 0, 0 | 2 |  | R.drawTeleCells (rect shape) | 2x2 dashed border. Pivot = top-left of the cell block. Fill alpha = 0.22 + 0.18*sin(t*(8 + p*22)) + p*0.3 (p = progress). The demo scrolls the dash at 40 px/s. |
| Tele/tele_hex_2x2_fill.png | 349x349 | 0.0029, 0.9971 | 0, 0 | 2 |  | 〃 | 2x2 cells, inset 3, r 16. Pivot = top-left of the cell block. Fill alpha = 0.22 + 0.18*sin(t*(8 + p*22)) + p*0.3 (p = progress). The demo scrolls the dash at 40 px/s. |
| Tele/tele_hex_arc.png | 272x272 | 0.5, 0.5 | 0, 0 | 4 |  | R.drawTeleCells countdown arc | Full countdown ring r 30, width 7; the demo shows the remaining (1 - p) clockwise from 12 o'clock (radial fill). |
| Tele/tele_hex_cell_border.png | 208x206 | 0.0769, 0.9272 | 0, 0 | 2 |  | R.drawTeleCells (per-cell shapes) | One cell dashed border. Pivot = top-left of the cell block. Fill alpha = 0.22 + 0.18*sin(t*(8 + p*22)) + p*0.3 (p = progress). The demo scrolls the dash at 40 px/s. |
| Tele/tele_hex_cell_fill.png | 171x171 | 0.0058, 0.9942 | 0, 0 | 2 |  | 〃 | One cell, inset 4, r 14. Pivot = top-left of the cell block. Fill alpha = 0.22 + 0.18*sin(t*(8 + p*22)) + p*0.3 (p = progress). The demo scrolls the dash at 40 px/s. |
| Tele/tele_hex_rune.png | 208x208 | 0.5, 0.5 | 0, 0 | 2 |  | R.drawTeleCells rune ring | Base radius 50 (rr = min(w, h, 2 cells)*0.32; scale rr/50). Rotates 1.5 rad/s at the block centre. |
| Tele/tele_judge_1x4_border.png | 212x738 | 0.0849, 0.977 | 0, 0 | 2 |  | R.drawTeleCells (rect shape) | 1x4 dashed border. Pivot = top-left of the cell block. Fill alpha = 0.22 + 0.18*sin(t*(8 + p*22)) + p*0.3 (p = progress). The demo scrolls the dash at 40 px/s. |
| Tele/tele_judge_1x4_fill.png | 173x701 | 0.0058, 0.9986 | 0, 0 | 2 |  | 〃 | 1x4 cells, inset 3, r 16. Pivot = top-left of the cell block. Fill alpha = 0.22 + 0.18*sin(t*(8 + p*22)) + p*0.3 (p = progress). The demo scrolls the dash at 40 px/s. |
| Tele/tele_judge_arc.png | 272x272 | 0.5, 0.5 | 0, 0 | 4 |  | R.drawTeleCells countdown arc | Full countdown ring r 30, width 7; the demo shows the remaining (1 - p) clockwise from 12 o'clock (radial fill). |
| Tele/tele_judge_cell_border.png | 208x206 | 0.0769, 0.9272 | 0, 0 | 2 |  | R.drawTeleCells (per-cell shapes) | One cell dashed border. Pivot = top-left of the cell block. Fill alpha = 0.22 + 0.18*sin(t*(8 + p*22)) + p*0.3 (p = progress). The demo scrolls the dash at 40 px/s. |
| Tele/tele_judge_cell_fill.png | 171x171 | 0.0058, 0.9942 | 0, 0 | 2 |  | 〃 | One cell, inset 4, r 14. Pivot = top-left of the cell block. Fill alpha = 0.22 + 0.18*sin(t*(8 + p*22)) + p*0.3 (p = progress). The demo scrolls the dash at 40 px/s. |
| Tele/tele_judge_rune.png | 208x208 | 0.5, 0.5 | 0, 0 | 2 |  | R.drawTeleCells rune ring | Base radius 50 (rr = min(w, h, 2 cells)*0.32; scale rr/50). Rotates 1.5 rad/s at the block centre. |
| Tele/tele_net_3x2_border.png | 564x386 | 0.0319, 0.956 | 0, 0 | 2 |  | R.drawTeleCells (rect shape) | 3x2 dashed border. Pivot = top-left of the cell block. Fill alpha = 0.22 + 0.18*sin(t*(8 + p*22)) + p*0.3 (p = progress). The demo scrolls the dash at 40 px/s. |
| Tele/tele_net_3x2_fill.png | 525x349 | 0.0019, 0.9971 | 0, 0 | 2 |  | 〃 | 3x2 cells, inset 3, r 16. Pivot = top-left of the cell block. Fill alpha = 0.22 + 0.18*sin(t*(8 + p*22)) + p*0.3 (p = progress). The demo scrolls the dash at 40 px/s. |
| Tele/tele_net_arc.png | 272x272 | 0.5, 0.5 | 0, 0 | 4 |  | R.drawTeleCells countdown arc | Full countdown ring r 30, width 7; the demo shows the remaining (1 - p) clockwise from 12 o'clock (radial fill). |
| Tele/tele_net_cell_border.png | 208x206 | 0.0769, 0.9272 | 0, 0 | 2 |  | R.drawTeleCells (per-cell shapes) | One cell dashed border. Pivot = top-left of the cell block. Fill alpha = 0.22 + 0.18*sin(t*(8 + p*22)) + p*0.3 (p = progress). The demo scrolls the dash at 40 px/s. |
| Tele/tele_net_cell_fill.png | 171x171 | 0.0058, 0.9942 | 0, 0 | 2 |  | 〃 | One cell, inset 4, r 14. Pivot = top-left of the cell block. Fill alpha = 0.22 + 0.18*sin(t*(8 + p*22)) + p*0.3 (p = progress). The demo scrolls the dash at 40 px/s. |
| Tele/tele_net_rune.png | 208x208 | 0.5, 0.5 | 0, 0 | 2 |  | R.drawTeleCells rune ring | Base radius 50 (rr = min(w, h, 2 cells)*0.32; scale rr/50). Rotates 1.5 rad/s at the block centre. |
| Tele/tele_reap_1x4_border.png | 212x738 | 0.0849, 0.977 | 0, 0 | 2 |  | R.drawTeleCells (rect shape) | 1x4 dashed border. Pivot = top-left of the cell block. Fill alpha = 0.22 + 0.18*sin(t*(8 + p*22)) + p*0.3 (p = progress). The demo scrolls the dash at 40 px/s. |
| Tele/tele_reap_1x4_fill.png | 173x701 | 0.0058, 0.9986 | 0, 0 | 2 |  | 〃 | 1x4 cells, inset 3, r 16. Pivot = top-left of the cell block. Fill alpha = 0.22 + 0.18*sin(t*(8 + p*22)) + p*0.3 (p = progress). The demo scrolls the dash at 40 px/s. |
| Tele/tele_reap_arc.png | 272x272 | 0.5, 0.5 | 0, 0 | 4 |  | R.drawTeleCells countdown arc | Full countdown ring r 30, width 7; the demo shows the remaining (1 - p) clockwise from 12 o'clock (radial fill). |
| Tele/tele_reap_cell_border.png | 208x206 | 0.0769, 0.9272 | 0, 0 | 2 |  | R.drawTeleCells (per-cell shapes) | One cell dashed border. Pivot = top-left of the cell block. Fill alpha = 0.22 + 0.18*sin(t*(8 + p*22)) + p*0.3 (p = progress). The demo scrolls the dash at 40 px/s. |
| Tele/tele_reap_cell_fill.png | 171x171 | 0.0058, 0.9942 | 0, 0 | 2 |  | 〃 | One cell, inset 4, r 14. Pivot = top-left of the cell block. Fill alpha = 0.22 + 0.18*sin(t*(8 + p*22)) + p*0.3 (p = progress). The demo scrolls the dash at 40 px/s. |
| Tele/tele_reap_rune.png | 208x208 | 0.5, 0.5 | 0, 0 | 2 |  | R.drawTeleCells rune ring | Base radius 50 (rr = min(w, h, 2 cells)*0.32; scale rr/50). Rotates 1.5 rad/s at the block centre. |
| Tele/tele_rot_2x2_border.png | 388x386 | 0.0464, 0.956 | 0, 0 | 2 |  | R.drawTeleCells (rect shape) | 2x2 dashed border. Pivot = top-left of the cell block. Fill alpha = 0.22 + 0.18*sin(t*(8 + p*22)) + p*0.3 (p = progress). The demo scrolls the dash at 40 px/s. |
| Tele/tele_rot_2x2_fill.png | 349x349 | 0.0029, 0.9971 | 0, 0 | 2 |  | 〃 | 2x2 cells, inset 3, r 16. Pivot = top-left of the cell block. Fill alpha = 0.22 + 0.18*sin(t*(8 + p*22)) + p*0.3 (p = progress). The demo scrolls the dash at 40 px/s. |
| Tele/tele_rot_arc.png | 272x272 | 0.5, 0.5 | 0, 0 | 4 |  | R.drawTeleCells countdown arc | Full countdown ring r 30, width 7; the demo shows the remaining (1 - p) clockwise from 12 o'clock (radial fill). |
| Tele/tele_rot_cell_border.png | 208x206 | 0.0769, 0.9272 | 0, 0 | 2 |  | R.drawTeleCells (per-cell shapes) | One cell dashed border. Pivot = top-left of the cell block. Fill alpha = 0.22 + 0.18*sin(t*(8 + p*22)) + p*0.3 (p = progress). The demo scrolls the dash at 40 px/s. |
| Tele/tele_rot_cell_fill.png | 171x171 | 0.0058, 0.9942 | 0, 0 | 2 |  | 〃 | One cell, inset 4, r 14. Pivot = top-left of the cell block. Fill alpha = 0.22 + 0.18*sin(t*(8 + p*22)) + p*0.3 (p = progress). The demo scrolls the dash at 40 px/s. |
| Tele/tele_rot_rune.png | 208x208 | 0.5, 0.5 | 0, 0 | 2 |  | R.drawTeleCells rune ring | Base radius 50 (rr = min(w, h, 2 cells)*0.32; scale rr/50). Rotates 1.5 rad/s at the block centre. |
| Tele/tele_shard_arc.png | 272x272 | 0.5, 0.5 | 0, 0 | 4 |  | R.drawTeleCells countdown arc | Full countdown ring r 30, width 7; the demo shows the remaining (1 - p) clockwise from 12 o'clock (radial fill). |
| Tele/tele_shard_cell_border.png | 208x206 | 0.0769, 0.9272 | 0, 0 | 2 |  | R.drawTeleCells (per-cell shapes) | One cell dashed border. Pivot = top-left of the cell block. Fill alpha = 0.22 + 0.18*sin(t*(8 + p*22)) + p*0.3 (p = progress). The demo scrolls the dash at 40 px/s. |
| Tele/tele_shard_cell_fill.png | 171x171 | 0.0058, 0.9942 | 0, 0 | 2 |  | 〃 | One cell, inset 4, r 14. Pivot = top-left of the cell block. Fill alpha = 0.22 + 0.18*sin(t*(8 + p*22)) + p*0.3 (p = progress). The demo scrolls the dash at 40 px/s. |
| Tele/tele_shard_rune.png | 208x208 | 0.5, 0.5 | 0, 0 | 2 |  | R.drawTeleCells rune ring | Base radius 50 (rr = min(w, h, 2 cells)*0.32; scale rr/50). Rotates 1.5 rad/s at the block centre. |
| Tele/tele_slash_3x3_border.png | 564x562 | 0.0319, 0.9698 | 0, 0 | 2 |  | R.drawTeleCells (rect shape) | 3x3 dashed border. Pivot = top-left of the cell block. Fill alpha = 0.22 + 0.18*sin(t*(8 + p*22)) + p*0.3 (p = progress). The demo scrolls the dash at 40 px/s. |
| Tele/tele_slash_3x3_fill.png | 525x525 | 0.0019, 0.9981 | 0, 0 | 2 |  | 〃 | 3x3 cells, inset 3, r 16. Pivot = top-left of the cell block. Fill alpha = 0.22 + 0.18*sin(t*(8 + p*22)) + p*0.3 (p = progress). The demo scrolls the dash at 40 px/s. |
| Tele/tele_slash_arc.png | 272x272 | 0.5, 0.5 | 0, 0 | 4 |  | R.drawTeleCells countdown arc | Full countdown ring r 30, width 7; the demo shows the remaining (1 - p) clockwise from 12 o'clock (radial fill). |
| Tele/tele_slash_cell_border.png | 208x206 | 0.0769, 0.9272 | 0, 0 | 2 |  | R.drawTeleCells (per-cell shapes) | One cell dashed border. Pivot = top-left of the cell block. Fill alpha = 0.22 + 0.18*sin(t*(8 + p*22)) + p*0.3 (p = progress). The demo scrolls the dash at 40 px/s. |
| Tele/tele_slash_cell_fill.png | 171x171 | 0.0058, 0.9942 | 0, 0 | 2 |  | 〃 | One cell, inset 4, r 14. Pivot = top-left of the cell block. Fill alpha = 0.22 + 0.18*sin(t*(8 + p*22)) + p*0.3 (p = progress). The demo scrolls the dash at 40 px/s. |
| Tele/tele_slash_rune.png | 208x208 | 0.5, 0.5 | 0, 0 | 2 |  | R.drawTeleCells rune ring | Base radius 50 (rr = min(w, h, 2 cells)*0.32; scale rr/50). Rotates 1.5 rad/s at the block centre. |
| tongue_seg_fill.png | 188x188 | 0.5, 0.5 | 0, 0 | 2 |  | drawFloorLootFP tongue | Base r = 46. Scale r/46. |
| tongue_seg_outline.png | 200x200 | 0.5, 0.5 | 0, 0 | 2 |  | 〃 | Base r = 46 (+3 outline). Scale r/46. |
| twinkle.png | 36x100 | 0.5, 0.5 | 0, 0 | 4 |  | scenery.js lair gold twinkle | Base size s = 2 (scale = s/2). Colour baked (#fff3b0). |
| zone_base.png | 402x244 | 0.5, 0.5 | 0, 0 | 2 |  | R.drawZones | Fire zone pool at z.r = 100, a = 1 (scale z.r/100). Drawn flat on the floor (y squashed by 0.45). |
| zone_flame_0.png | 52x76 | 0.5, 0.0263 | 0, 0 | 4 |  | R.drawZones flame lick | Flame lick colour 0 (lick k uses k % 3), height 18; scale y = h/18 with h = 14 + 8*sin(12t + k*1.7). Pivot at the base. |
| zone_flame_1.png | 52x76 | 0.5, 0.0263 | 0, 0 | 4 |  | 〃 | Flame lick colour 1 (lick k uses k % 3), height 18; scale y = h/18 with h = 14 + 8*sin(12t + k*1.7). Pivot at the base. |
| zone_flame_2.png | 52x76 | 0.5, 0.0263 | 0, 0 | 4 |  | 〃 | Flame lick colour 2 (lick k uses k % 3), height 18; scale y = h/18 with h = 14 + 8*sin(12t + k*1.7). Pivot at the base. |

### Icons/ (123)

| file | px | pivot | at | k | 9s | drawn by | note |
|---|---|---|---|---|---|---|---|
| chapter_crypt.png | 256x256 | 0.5, 0.5 | 64, 64 | 2 |  | CFG.CHAPTERS icon | 🏰 U+1f3f0 |
| chapter_lair.png | 256x256 | 0.5, 0.5 | 64, 64 | 2 |  | 〃 | 🐉 U+1f409 |
| chapter_mine.png | 256x256 | 0.5, 0.5 | 64, 64 | 2 |  | 〃 | ⛏️ U+26cf-fe0f |
| chapter_tomb.png | 256x256 | 0.5, 0.5 | 64, 64 | 2 |  | 〃 | ⚰️ U+26b0-fe0f |
| enemy_archer.png | 256x256 | 0.5, 0.5 | 64, 64 | 2 |  | menu.js foeArt | Portrait fitted to the square like the bestiary card. Unknown = tint dark (#2a1c18) + "?". |
| enemy_bard.png | 256x256 | 0.5, 0.5 | 64, 64 | 2 |  | 〃 | 〃 |
| enemy_berserker.png | 256x256 | 0.5, 0.5 | 64, 64 | 2 |  | 〃 | 〃 |
| enemy_cleric.png | 256x256 | 0.5, 0.5 | 64, 64 | 2 |  | 〃 | 〃 |
| enemy_deathknight.png | 256x256 | 0.5, 0.5 | 64, 64 | 2 |  | 〃 | 〃 |
| enemy_driller.png | 256x256 | 0.5, 0.5 | 64, 64 | 2 |  | 〃 | 〃 |
| enemy_dwarfking.png | 256x256 | 0.5, 0.5 | 64, 64 | 2 |  | 〃 | 〃 |
| enemy_ghost.png | 256x256 | 0.5, 0.5 | 64, 64 | 2 |  | 〃 | 〃 |
| enemy_golem.png | 256x256 | 0.5, 0.5 | 64, 64 | 2 |  | 〃 | 〃 |
| enemy_gunner.png | 256x256 | 0.5, 0.5 | 64, 64 | 2 |  | 〃 | 〃 |
| enemy_hero.png | 256x256 | 0.5, 0.5 | 64, 64 | 2 |  | 〃 | 〃 |
| enemy_huntress.png | 256x256 | 0.5, 0.5 | 64, 64 | 2 |  | 〃 | 〃 |
| enemy_knight.png | 256x256 | 0.5, 0.5 | 64, 64 | 2 |  | 〃 | 〃 |
| enemy_lich.png | 256x256 | 0.5, 0.5 | 64, 64 | 2 |  | 〃 | 〃 |
| enemy_mage.png | 256x256 | 0.5, 0.5 | 64, 64 | 2 |  | 〃 | 〃 |
| enemy_miner.png | 256x256 | 0.5, 0.5 | 64, 64 | 2 |  | 〃 | 〃 |
| enemy_necro.png | 256x256 | 0.5, 0.5 | 64, 64 | 2 |  | 〃 | 〃 |
| enemy_ogre.png | 256x256 | 0.5, 0.5 | 64, 64 | 2 |  | 〃 | 〃 |
| enemy_paladin.png | 256x256 | 0.5, 0.5 | 64, 64 | 2 |  | 〃 | 〃 |
| enemy_plague.png | 256x256 | 0.5, 0.5 | 64, 64 | 2 |  | 〃 | 〃 |
| enemy_pyro.png | 256x256 | 0.5, 0.5 | 64, 64 | 2 |  | 〃 | 〃 |
| enemy_rider.png | 256x256 | 0.5, 0.5 | 64, 64 | 2 |  | 〃 | 〃 |
| enemy_sapper.png | 256x256 | 0.5, 0.5 | 64, 64 | 2 |  | 〃 | 〃 |
| enemy_shieldbearer.png | 256x256 | 0.5, 0.5 | 64, 64 | 2 |  | 〃 | 〃 |
| enemy_skeleton.png | 256x256 | 0.5, 0.5 | 64, 64 | 2 |  | 〃 | 〃 |
| enemy_slayer.png | 256x256 | 0.5, 0.5 | 64, 64 | 2 |  | 〃 | 〃 |
| enemy_thief.png | 256x256 | 0.5, 0.5 | 64, 64 | 2 |  | 〃 | 〃 |
| enemy_warrior.png | 256x256 | 0.5, 0.5 | 64, 64 | 2 |  | 〃 | 〃 |
| item_axe.png | 256x256 | 0.5, 0.5 | 64, 64 | 2 |  | item_art.js ITEM_ART | Picture of the 2x2 item, 53 px per cell, fitted to 106 px. |
| item_bell.png | 256x256 | 0.5, 0.5 | 64, 64 | 2 |  | 〃 | Picture of the 3x2 item, 35 px per cell, fitted to 106 px. |
| item_bomb.png | 256x256 | 0.5, 0.5 | 64, 64 | 2 |  | 〃 | Picture of the 1x1 item, 106 px per cell, fitted to 106 px. |
| item_bow.png | 256x256 | 0.5, 0.5 | 64, 64 | 2 |  | 〃 | Picture of the 1x2 item, turned 45 deg, 50 px per cell, fitted to 106 px. |
| item_candle.png | 256x256 | 0.5, 0.5 | 64, 64 | 2 |  | 〃 | Picture of the 1x2 item, 53 px per cell, fitted to 106 px. |
| item_coin.png | 256x256 | 0.5, 0.5 | 64, 64 | 2 |  | 〃 | Picture of the 1x1 item, 106 px per cell, fitted to 106 px. |
| item_dagger.png | 256x256 | 0.5, 0.5 | 64, 64 | 2 |  | 〃 | 〃 |
| item_fang.png | 256x256 | 0.5, 0.5 | 64, 64 | 2 |  | 〃 | 〃 |
| item_flame.png | 256x256 | 0.5, 0.5 | 64, 64 | 2 |  | 〃 | Picture of the 1x3 item, turned 45 deg, 37 px per cell, fitted to 106 px. |
| item_gem.png | 256x256 | 0.5, 0.5 | 64, 64 | 2 |  | 〃 | Picture of the 1x1 item, 106 px per cell, fitted to 106 px. |
| item_orb.png | 256x256 | 0.5, 0.5 | 64, 64 | 2 |  | 〃 | 〃 |
| item_pick.png | 256x256 | 0.5, 0.5 | 64, 64 | 2 |  | 〃 | Picture of the 2x2 item, 53 px per cell, fitted to 106 px. |
| item_potion.png | 256x256 | 0.5, 0.5 | 64, 64 | 2 |  | 〃 | Picture of the 1x1 item, 106 px per cell, fitted to 106 px. |
| item_pouch.png | 256x256 | 0.5, 0.5 | 64, 64 | 2 |  | 〃 | 〃 |
| item_scale.png | 256x256 | 0.5, 0.5 | 64, 64 | 2 |  | 〃 | Picture of the 2x1 item, 53 px per cell, fitted to 106 px. |
| item_shield.png | 256x256 | 0.5, 0.5 | 64, 64 | 2 |  | 〃 | Picture of the 2x2 item, 53 px per cell, fitted to 106 px. |
| item_skull.png | 256x256 | 0.5, 0.5 | 64, 64 | 2 |  | 〃 | Picture of the 1x1 item, 106 px per cell, fitted to 106 px. |
| item_sword.png | 256x256 | 0.5, 0.5 | 64, 64 | 2 |  | 〃 | Picture of the 1x3 item, turned 45 deg, 37 px per cell, fitted to 106 px. |
| item_target.png | 256x256 | 0.5, 0.5 | 64, 64 | 2 |  | 〃 | Picture of the 1x2 item, 53 px per cell, fitted to 106 px. |
| item_tnt.png | 256x256 | 0.5, 0.5 | 64, 64 | 2 |  | 〃 | Picture of the 2x1 item, 53 px per cell, fitted to 106 px. |
| item_tome.png | 256x256 | 0.5, 0.5 | 64, 64 | 2 |  | 〃 | 〃 |
| item_trident.png | 256x256 | 0.5, 0.5 | 64, 64 | 2 |  | 〃 | Picture of the 3x2 item, 35 px per cell, fitted to 106 px. |
| item_whet.png | 256x256 | 0.5, 0.5 | 64, 64 | 2 |  | 〃 | Picture of the 2x1 item, 53 px per cell, fitted to 106 px. |
| mut_acid.png | 256x256 | 0.5, 0.5 | 64, 64 | 2 |  | mutation_art.js MUTATION_ART | Picture fitted to 106 px like a 1x1 item. |
| mut_burp.png | 256x256 | 0.5, 0.5 | 64, 64 | 2 |  | 〃 | 〃 |
| mut_chew.png | 256x256 | 0.5, 0.5 | 64, 64 | 2 |  | 〃 | 〃 |
| mut_critdmg.png | 256x256 | 0.5, 0.5 | 64, 64 | 2 |  | 〃 | 〃 |
| mut_critrate.png | 256x256 | 0.5, 0.5 | 64, 64 | 2 |  | 〃 | 〃 |
| mut_greed.png | 256x256 | 0.5, 0.5 | 64, 64 | 2 |  | 〃 | 〃 |
| mut_grow.png | 256x256 | 0.5, 0.5 | 64, 64 | 2 |  | 〃 | 〃 |
| mut_gut.png | 256x256 | 0.5, 0.5 | 64, 64 | 2 |  | 〃 | 〃 |
| mut_hide.png | 256x256 | 0.5, 0.5 | 64, 64 | 2 |  | 〃 | 〃 |
| mut_magnet.png | 256x256 | 0.5, 0.5 | 64, 64 | 2 |  | 〃 | 〃 |
| mut_nap.png | 256x256 | 0.5, 0.5 | 64, 64 | 2 |  | 〃 | 〃 |
| mut_owl.png | 256x256 | 0.5, 0.5 | 64, 64 | 2 |  | 〃 | 〃 |
| mut_shark.png | 256x256 | 0.5, 0.5 | 64, 64 | 2 |  | 〃 | 〃 |
| mut_thorns.png | 256x256 | 0.5, 0.5 | 64, 64 | 2 |  | 〃 | 〃 |
| mut_tongue.png | 256x256 | 0.5, 0.5 | 64, 64 | 2 |  | 〃 | 〃 |
| quest_b12.png | 256x256 | 0.5, 0.5 | 64, 64 | 2 |  | CFG.QUESTS icon | 💀 U+1f480 |
| quest_b3.png | 256x256 | 0.5, 0.5 | 64, 64 | 2 |  | 〃 | 👑 U+1f451 |
| quest_e15.png | 256x256 | 0.5, 0.5 | 64, 64 | 2 |  | 〃 | 🌈 U+1f308 |
| quest_e3.png | 256x256 | 0.5, 0.5 | 64, 64 | 2 |  | 〃 | 🧬 U+1f9ec |
| quest_eat150.png | 256x256 | 0.5, 0.5 | 64, 64 | 2 |  | 〃 | 👅 U+1f445 |
| quest_hard1.png | 256x256 | 0.5, 0.5 | 64, 64 | 2 |  | 〃 | 😈 U+1f608 |
| quest_items.png | 256x256 | 0.5, 0.5 | 64, 64 | 2 |  | 〃 | 🎒 U+1f392 |
| quest_k100.png | 256x256 | 0.5, 0.5 | 64, 64 | 2 |  | 〃 | ⚔️ U+2694-fe0f |
| quest_k1000.png | 256x256 | 0.5, 0.5 | 64, 64 | 2 |  | 〃 | 🍖 U+1f356 |
| quest_lv12.png | 256x256 | 0.5, 0.5 | 64, 64 | 2 |  | 〃 | 👑 U+1f451 |
| quest_lv5.png | 256x256 | 0.5, 0.5 | 64, 64 | 2 |  | 〃 | U+265B as the vector crown, gold. |
| quest_m25.png | 256x256 | 0.5, 0.5 | 64, 64 | 2 |  | 〃 | ⭐ U+2b50 |
| quest_s30.png | 256x256 | 0.5, 0.5 | 64, 64 | 2 |  | 〃 | 🤮 U+1f92e |
| quest_wcrypt.png | 256x256 | 0.5, 0.5 | 64, 64 | 2 |  | 〃 | 🏰 U+1f3f0 |
| quest_wlair.png | 256x256 | 0.5, 0.5 | 64, 64 | 2 |  | 〃 | 🐉 U+1f409 |
| quest_wmine.png | 256x256 | 0.5, 0.5 | 64, 64 | 2 |  | 〃 | ⛏️ U+26cf-fe0f |
| quest_wtomb.png | 256x256 | 0.5, 0.5 | 64, 64 | 2 |  | 〃 | ⚰️ U+26b0-fe0f |
| talent_cells.png | 256x256 | 0.5, 0.5 | 64, 64 | 2 |  | talent_art.js TALENT_ART | Picture fitted to 106 px like a 1x1 item. |
| talent_critdmg.png | 256x256 | 0.5, 0.5 | 64, 64 | 2 |  | 〃 | 〃 |
| talent_critrate.png | 256x256 | 0.5, 0.5 | 64, 64 | 2 |  | 〃 | 〃 |
| talent_defense.png | 256x256 | 0.5, 0.5 | 64, 64 | 2 |  | 〃 | 〃 |
| talent_dmg.png | 256x256 | 0.5, 0.5 | 64, 64 | 2 |  | 〃 | 〃 |
| talent_dodge.png | 256x256 | 0.5, 0.5 | 64, 64 | 2 |  | 〃 | 〃 |
| talent_gift.png | 256x256 | 0.5, 0.5 | 64, 64 | 2 |  | 〃 | 〃 |
| talent_hp.png | 256x256 | 0.5, 0.5 | 64, 64 | 2 |  | 〃 | 〃 |
| talent_lifesteal.png | 256x256 | 0.5, 0.5 | 64, 64 | 2 |  | 〃 | 〃 |
| talent_magnet.png | 256x256 | 0.5, 0.5 | 64, 64 | 2 |  | 〃 | 〃 |
| talent_purse.png | 256x256 | 0.5, 0.5 | 64, 64 | 2 |  | 〃 | 〃 |
| talent_reroll.png | 256x256 | 0.5, 0.5 | 64, 64 | 2 |  | 〃 | 〃 |
| talent_spd.png | 256x256 | 0.5, 0.5 | 64, 64 | 2 |  | 〃 | 〃 |
| talent_tray.png | 256x256 | 0.5, 0.5 | 64, 64 | 2 |  | 〃 | 〃 |
| tele_burn.png | 256x256 | 0.5, 0.5 | 64, 64 | 2 |  | CFG.TELE icon | 🔥 U+1f525 |
| tele_curse.png | 256x256 | 0.5, 0.5 | 64, 64 | 2 |  | 〃 | 💀 U+1f480 |
| tele_drill.png | 256x256 | 0.5, 0.5 | 64, 64 | 2 |  | 〃 | ⛏️ U+26cf-fe0f |
| tele_hex.png | 256x256 | 0.5, 0.5 | 64, 64 | 2 |  | 〃 | 🌀 U+1f300 |
| tele_judge.png | 256x256 | 0.5, 0.5 | 64, 64 | 2 |  | 〃 | ⚖️ U+2696-fe0f |
| tele_net.png | 256x256 | 0.5, 0.5 | 64, 64 | 2 |  | 〃 | 🕸️ U+1f578-fe0f |
| tele_reap.png | 256x256 | 0.5, 0.5 | 64, 64 | 2 |  | 〃 | ⚰️ U+26b0-fe0f |
| tele_rot.png | 256x256 | 0.5, 0.5 | 64, 64 | 2 |  | 〃 | ☠️ U+2620-fe0f |
| tele_shard.png | 256x256 | 0.5, 0.5 | 64, 64 | 2 |  | 〃 | 💎 U+1f48e |
| tele_slash.png | 256x256 | 0.5, 0.5 | 64, 64 | 2 |  | 〃 | 💢 U+1f4a2 |
| ui_dice.png | 256x256 | 0.5, 0.5 | 64, 64 | 2 |  | UI emoji (index.html / menu.js / ui.js / render.js) | 🎲 U+1f3b2 |
| ui_lips.png | 256x256 | 0.5, 0.5 | 64, 64 | 2 |  | 〃 | 👄 U+1f444 |
| ui_lost.png | 256x256 | 0.5, 0.5 | 64, 64 | 2 |  | 〃 | 💸 U+1f4b8 |
| ui_pause.png | 256x256 | 0.5, 0.5 | 64, 64 | 2 |  | 〃 | ⏸️ U+23f8-fe0f |
| ui_rotate.png | 256x256 | 0.5, 0.5 | 64, 64 | 2 |  | 〃 | 🔄 U+1f504 |
| ui_sick.png | 256x256 | 0.5, 0.5 | 64, 64 | 2 |  | 〃 | ☠️ U+2620-fe0f |
| ui_spit.png | 256x256 | 0.5, 0.5 | 64, 64 | 2 |  | jobs_icons.js UI_DRAWN | Picture fitted to 106 px like a 1x1 item. |
| ui_stolen.png | 256x256 | 0.5, 0.5 | 64, 64 | 2 |  | UI emoji (index.html / menu.js / ui.js / render.js) | 🦹 U+1f9b9 |
| ui_tap.png | 256x256 | 0.5, 0.5 | 64, 64 | 2 |  | 〃 | 👆 U+1f446 |
| ui_unlock.png | 256x256 | 0.5, 0.5 | 64, 64 | 2 |  | 〃 | 🔓 U+1f513 |
| ui_xp.png | 256x256 | 0.5, 0.5 | 64, 64 | 2 |  | jobs_icons.js UI_DRAWN | Picture fitted to 106 px like a 1x1 item. |
| ui_yum.png | 256x256 | 0.5, 0.5 | 64, 64 | 2 |  | UI emoji (index.html / menu.js / ui.js / render.js) | 😋 U+1f60b |

### Items/ (66)

| file | px | pivot | at | k | 9s | drawn by | note |
|---|---|---|---|---|---|---|---|
| block_boost_1x1_1.png | 208x208 | 0.5, 0.5 | 44, 44 | 2 |  | jobs_items drawBlock | cells [[0,0]] (1x1), tile boost #d0559e. Used by coin, gem. |
| block_boost_1x2_11.png | 208x384 | 0.5, 0.5 | 44, 88 | 2 |  | 〃 | cells [[0,0],[0,1]] (1x2), tile boost #d0559e. Used by target, tome (turned 270), whet (turned 270). |
| block_defense_1x2_11.png | 208x384 | 0.5, 0.5 | 44, 88 | 2 |  | 〃 | cells [[0,0],[0,1]] (1x2), tile defense #2fae9a. Used by scale (turned 270). |
| block_defense_2x2_1111.png | 384x384 | 0.5, 0.5 | 88, 88 | 2 |  | 〃 | cells [[0,0],[1,0],[0,1],[1,1]] (2x2), tile defense #2fae9a. Used by shield. |
| block_explosion_1x1_1.png | 208x208 | 0.5, 0.5 | 44, 44 | 2 |  | 〃 | cells [[0,0]] (1x1), tile explosion #f08a2e. Used by bomb. |
| block_explosion_1x2_11.png | 208x384 | 0.5, 0.5 | 44, 88 | 2 |  | 〃 | cells [[0,0],[0,1]] (1x2), tile explosion #f08a2e. Used by tnt (turned 270). |
| block_heal_1x1_1.png | 208x208 | 0.5, 0.5 | 44, 44 | 2 |  | 〃 | cells [[0,0]] (1x1), tile heal #e06666. Used by potion. |
| block_heal_1x2_11.png | 208x384 | 0.5, 0.5 | 44, 88 | 2 |  | 〃 | cells [[0,0],[0,1]] (1x2), tile heal #e06666. Used by candle. |
| block_holy_2x3_011101.png | 384x560 | 0.5, 0.5 | 88, 132 | 2 |  | 〃 | cells [[0,1],[1,2],[1,1],[1,0]] (2x3), tile holy #e9e1c6. Used by bell (turned 90). |
| block_magic_1x1_1.png | 208x208 | 0.5, 0.5 | 44, 44 | 2 |  | 〃 | cells [[0,0]] (1x1), tile magic #9b6ad8. Used by orb, skull. |
| block_magic_1x3_111.png | 208x560 | 0.5, 0.5 | 44, 132 | 2 |  | 〃 | cells [[0,0],[0,1],[0,2]] (1x3), tile magic #9b6ad8. Used by flame. |
| block_melee_1x1_1.png | 208x208 | 0.5, 0.5 | 44, 44 | 2 |  | 〃 | cells [[0,0]] (1x1), tile melee #3d85c6. Used by fang, dagger. |
| block_melee_1x3_111.png | 208x560 | 0.5, 0.5 | 44, 132 | 2 |  | 〃 | cells [[0,0],[0,1],[0,2]] (1x3), tile melee #3d85c6. Used by sword. |
| block_melee_2x2_0111.png | 384x384 | 0.5, 0.5 | 88, 88 | 2 |  | 〃 | cells [[1,1],[0,1],[1,0]] (2x2), tile melee #3d85c6. Used by axe (turned 180), pick (turned 270). |
| block_ranged_1x2_11.png | 208x384 | 0.5, 0.5 | 44, 88 | 2 |  | 〃 | cells [[0,0],[0,1]] (1x2), tile ranged #5cb848. Used by bow. |
| block_ranged_2x3_011101.png | 384x560 | 0.5, 0.5 | 88, 132 | 2 |  | 〃 | cells [[1,0],[1,1],[1,2],[0,1]] (2x3), tile ranged #5cb848. Used by trident (turned 270). |
| block_resource_1x1_1.png | 208x208 | 0.5, 0.5 | 44, 44 | 2 |  | 〃 | cells [[0,0]] (1x1), tile resource #9c6438. Used by pouch. |
| evo_badge_4.png | 154x146 | 0.5, 0.4521 | 0, 0 | 4 |  | R.evoBadge | Base cs = 88 (r = 17.6). Without the aura-coloured blur. Pivot = badge centre = top-left of the first cell (top row, leftmost) + cs*0.22. |
| evo_badge_5.png | 154x146 | 0.5, 0.4521 | 0, 0 | 4 |  | 〃 | 〃 |
| item_axe_art.png | 384x384 | 0.5, 0.5 | 88, 88 | 2 |  | item_art.js ITEM_ART | Picture over the rotation-0 shape; the views turn it with the item. |
| item_bell_art.png | 560x384 | 0.5, 0.5 | 132, 88 | 2 |  | 〃 | 〃 |
| item_bomb_art.png | 208x208 | 0.5, 0.5 | 44, 44 | 2 |  | 〃 | 〃 |
| item_bow_art.png | 208x384 | 0.5, 0.5 | 44, 88 | 2 |  | 〃 | 〃 |
| item_candle_art.png | 208x384 | 0.5, 0.5 | 44, 88 | 2 |  | 〃 | 〃 |
| item_coin_art.png | 208x208 | 0.5, 0.5 | 44, 44 | 2 |  | 〃 | 〃 |
| item_dagger_art.png | 208x208 | 0.5, 0.5 | 44, 44 | 2 |  | 〃 | 〃 |
| item_fang_art.png | 208x208 | 0.5, 0.5 | 44, 44 | 2 |  | 〃 | 〃 |
| item_flame_art.png | 208x560 | 0.5, 0.5 | 44, 132 | 2 |  | 〃 | 〃 |
| item_gem_art.png | 208x208 | 0.5, 0.5 | 44, 44 | 2 |  | 〃 | 〃 |
| item_orb_art.png | 208x208 | 0.5, 0.5 | 44, 44 | 2 |  | 〃 | 〃 |
| item_pick_art.png | 384x384 | 0.5, 0.5 | 88, 88 | 2 |  | 〃 | 〃 |
| item_potion_art.png | 208x208 | 0.5, 0.5 | 44, 44 | 2 |  | 〃 | 〃 |
| item_pouch_art.png | 208x208 | 0.5, 0.5 | 44, 44 | 2 |  | 〃 | 〃 |
| item_scale_art.png | 384x208 | 0.5, 0.5 | 88, 44 | 2 |  | 〃 | 〃 |
| item_shield_art.png | 384x384 | 0.5, 0.5 | 88, 88 | 2 |  | 〃 | 〃 |
| item_skull_art.png | 208x208 | 0.5, 0.5 | 44, 44 | 2 |  | 〃 | 〃 |
| item_sword_art.png | 208x560 | 0.5, 0.5 | 44, 132 | 2 |  | 〃 | 〃 |
| item_target_art.png | 208x384 | 0.5, 0.5 | 44, 88 | 2 |  | 〃 | 〃 |
| item_tnt_art.png | 384x208 | 0.5, 0.5 | 88, 44 | 2 |  | 〃 | 〃 |
| item_tome_art.png | 384x208 | 0.5, 0.5 | 88, 44 | 2 |  | 〃 | 〃 |
| item_trident_art.png | 560x384 | 0.5, 0.5 | 132, 88 | 2 |  | 〃 | 〃 |
| item_whet_art.png | 384x208 | 0.5, 0.5 | 88, 44 | 2 |  | 〃 | 〃 |
| shape_1x1_1_glow.png | 222x222 | 0.5, 0.5 | 44, 44 | 2 |  | R.drawAura | White stroke cs*0.05 (the demo: cs*0.08) with blur cs*0.25 (the demo pulses blur 0.13-0.37 cs: pulse alpha/scale). Purple #c77dff at star 4, rainbow at 5, gold #f0c04e for merge glow. Used by fang, dagger, orb, potion, coin, gem, bomb, skull, pouch. |
| shape_1x1_1_ring.png | 178x178 | 0.5, 0.5 | 44, 44 | 2 |  | R.drawItem evo outline | White band from 2.5 px inside the edge to cs*0.035 outside (hides the block rim; the demo: cs*0.1). Used by fang, dagger, orb, potion, coin, gem, bomb, skull, pouch. |
| shape_1x1_1_stone.png | 164x164 | 0.5, 0.5 | 44, 44 | 2 |  | R.drawItem stun overlay | Timer pill + text are runtime. Used by fang, dagger, orb, potion, coin, gem, bomb, skull, pouch. |
| shape_1x1_1.png | 164x164 | 0.5, 0.5 | 44, 44 | 2 |  | jobs_items blockPath | White silhouette. Used by fang, dagger, orb, potion, coin, gem, bomb, skull, pouch. |
| shape_1x2_11_glow.png | 222x398 | 0.5, 0.5 | 44, 88 | 2 |  | R.drawAura | White stroke cs*0.05 (the demo: cs*0.08) with blur cs*0.25 (the demo pulses blur 0.13-0.37 cs: pulse alpha/scale). Purple #c77dff at star 4, rainbow at 5, gold #f0c04e for merge glow. Used by bow, target, tome (turned 270), whet (turned 270), tnt (turned 270), candle, scale (turned 270). |
| shape_1x2_11_ring.png | 178x354 | 0.5, 0.5 | 44, 88 | 2 |  | R.drawItem evo outline | White band from 2.5 px inside the edge to cs*0.035 outside (hides the block rim; the demo: cs*0.1). Used by bow, target, tome (turned 270), whet (turned 270), tnt (turned 270), candle, scale (turned 270). |
| shape_1x2_11_stone.png | 164x340 | 0.5, 0.5 | 44, 88 | 2 |  | R.drawItem stun overlay | Timer pill + text are runtime. Used by bow, target, tome (turned 270), whet (turned 270), tnt (turned 270), candle, scale (turned 270). |
| shape_1x2_11.png | 164x340 | 0.5, 0.5 | 44, 88 | 2 |  | jobs_items blockPath | White silhouette. Used by bow, target, tome (turned 270), whet (turned 270), tnt (turned 270), candle, scale (turned 270). |
| shape_1x3_111_glow.png | 222x574 | 0.5, 0.5 | 44, 132 | 2 |  | R.drawAura | White stroke cs*0.05 (the demo: cs*0.08) with blur cs*0.25 (the demo pulses blur 0.13-0.37 cs: pulse alpha/scale). Purple #c77dff at star 4, rainbow at 5, gold #f0c04e for merge glow. Used by sword, flame. |
| shape_1x3_111_ring.png | 178x530 | 0.5, 0.5 | 44, 132 | 2 |  | R.drawItem evo outline | White band from 2.5 px inside the edge to cs*0.035 outside (hides the block rim; the demo: cs*0.1). Used by sword, flame. |
| shape_1x3_111_stone.png | 164x516 | 0.5, 0.5 | 44, 132 | 2 |  | R.drawItem stun overlay | Timer pill + text are runtime. Used by sword, flame. |
| shape_1x3_111.png | 164x516 | 0.5, 0.5 | 44, 132 | 2 |  | jobs_items blockPath | White silhouette. Used by sword, flame. |
| shape_2x2_0111_glow.png | 398x398 | 0.5, 0.5 | 88, 88 | 2 |  | R.drawAura | White stroke cs*0.05 (the demo: cs*0.08) with blur cs*0.25 (the demo pulses blur 0.13-0.37 cs: pulse alpha/scale). Purple #c77dff at star 4, rainbow at 5, gold #f0c04e for merge glow. Used by axe (turned 180), pick (turned 270). |
| shape_2x2_0111_ring.png | 354x354 | 0.5, 0.5 | 88, 88 | 2 |  | R.drawItem evo outline | White band from 2.5 px inside the edge to cs*0.035 outside (hides the block rim; the demo: cs*0.1). Used by axe (turned 180), pick (turned 270). |
| shape_2x2_0111_stone.png | 340x340 | 0.5, 0.5 | 88, 88 | 2 |  | R.drawItem stun overlay | Timer pill + text are runtime. Used by axe (turned 180), pick (turned 270). |
| shape_2x2_0111.png | 340x340 | 0.5, 0.5 | 88, 88 | 2 |  | jobs_items blockPath | White silhouette. Used by axe (turned 180), pick (turned 270). |
| shape_2x2_1111_glow.png | 398x398 | 0.5, 0.5 | 88, 88 | 2 |  | R.drawAura | White stroke cs*0.05 (the demo: cs*0.08) with blur cs*0.25 (the demo pulses blur 0.13-0.37 cs: pulse alpha/scale). Purple #c77dff at star 4, rainbow at 5, gold #f0c04e for merge glow. Used by shield. |
| shape_2x2_1111_ring.png | 354x354 | 0.5, 0.5 | 88, 88 | 2 |  | R.drawItem evo outline | White band from 2.5 px inside the edge to cs*0.035 outside (hides the block rim; the demo: cs*0.1). Used by shield. |
| shape_2x2_1111_stone.png | 340x340 | 0.5, 0.5 | 88, 88 | 2 |  | R.drawItem stun overlay | Timer pill + text are runtime. Used by shield. |
| shape_2x2_1111.png | 340x340 | 0.5, 0.5 | 88, 88 | 2 |  | jobs_items blockPath | White silhouette. Used by shield. |
| shape_2x3_011101_glow.png | 398x574 | 0.5, 0.5 | 88, 132 | 2 |  | R.drawAura | White stroke cs*0.05 (the demo: cs*0.08) with blur cs*0.25 (the demo pulses blur 0.13-0.37 cs: pulse alpha/scale). Purple #c77dff at star 4, rainbow at 5, gold #f0c04e for merge glow. Used by trident (turned 270), bell (turned 90). |
| shape_2x3_011101_ring.png | 354x530 | 0.5, 0.5 | 88, 132 | 2 |  | R.drawItem evo outline | White band from 2.5 px inside the edge to cs*0.035 outside (hides the block rim; the demo: cs*0.1). Used by trident (turned 270), bell (turned 90). |
| shape_2x3_011101_stone.png | 340x516 | 0.5, 0.5 | 88, 132 | 2 |  | R.drawItem stun overlay | Timer pill + text are runtime. Used by trident (turned 270), bell (turned 90). |
| shape_2x3_011101.png | 340x516 | 0.5, 0.5 | 88, 132 | 2 |  | jobs_items blockPath | White silhouette. Used by trident (turned 270), bell (turned 90). |

### Menu/ (5)

| file | px | pivot | at | k | 9s | drawn by | note |
|---|---|---|---|---|---|---|---|
| menu_crypt.png | 1080x924 | 0, 1 | 0, 0 | 1.5 |  | render.js drawMenuScene (wood strip, painted corridor + flames; no showcase enemies) | Static frame (time 0.6). Locked chapter: dim with rgba(6,4,10,.72) over y hudH..viewBot, under menu_jaws. Baked at 1.5 px per logical px. |
| menu_jaws.png | 1080x984 | 0, 1 | 0, 0 | 1.5 |  | R.drawJaws at rest | Vignette, cheeks, tongue, both jaws and the rim, mouth at rest. Over menu_{chapter}. Baked at 1.5 px per logical px. |
| menu_lair.png | 1080x924 | 0, 1 | 0, 0 | 1.5 |  | render.js drawMenuScene (wood strip, painted corridor + flames; no showcase enemies) | Static frame (time 0.6). Locked chapter: dim with rgba(6,4,10,.72) over y hudH..viewBot, under menu_jaws. Baked at 1.5 px per logical px. |
| menu_mine.png | 1080x924 | 0, 1 | 0, 0 | 1.5 |  | 〃 | 〃 |
| menu_tomb.png | 1080x924 | 0, 1 | 0, 0 | 1.5 |  | 〃 | 〃 |

### Mimic/ (44)

| file | px | pivot | at | k | 9s | drawn by | note |
|---|---|---|---|---|---|---|---|
| belly_breathe.png | 1092x744 | 0.0018, 0.9973 | 88, 630 | 2 |  | jobs_mimic breathe glow | Warm glow over the board (the belly breathing). Alpha = breathe = 0.5 + 0.5*sin(1.6t). Same pivot as belly. |
| belly_hurt.png | 1098x750 | 0.0046, 0.9933 | 88, 630 | 2 |  | jobs_mimic darkBoard | Dark board under the cells, shadow under the top edge, ink. Pivot = top-left of the board (88, 630). Red, shown while hurtFlash > 0. |
| belly.png | 1098x750 | 0.0046, 0.9933 | 88, 630 | 2 |  | 〃 | Dark board under the cells, shadow under the top edge, ink. Pivot = top-left of the board (88, 630). |
| carpet_dungeon.png | 628x440 | 0, 1 | 46, 596 | 1 |  | R.buildBg carpet | The red carpet under the chest, cut from the full stage (its vignette and theme tint). A child of the chest; pivot = its top-left (46, 596). 1 px per logical px. |
| carpet_lair.png | 628x440 | 0, 1 | 46, 596 | 1 |  | 〃 | 〃 |
| carpet_mine.png | 628x440 | 0, 1 | 46, 596 | 1 |  | 〃 | 〃 |
| carpet_tomb.png | 628x440 | 0, 1 | 46, 596 | 1 |  | 〃 | 〃 |
| cell_locked.png | 173x173 | 0, 1 | 0, 0 | 2 |  | jobs_mimic cellTile + lock | Closed cell: a dark plank with a sunken lock. Pivot = cell top-left. |
| cell_plank.png | 173x173 | 0, 1 | 0, 0 | 2 |  | jobs_mimic cellTile (plank) | cell_locked without its lock: the plank under the unlock. Pivot = cell top-left. |
| chest_body_hurt.png | 1164x812 | 0.0052, 0.9926 | 72, 616 | 2 |  | jobs_mimic woodFrame | Light wooden frame, bevel, ink. Absolute: pivot = top-left of the chest (72, 616). Red wood, shown while hurtFlash > 0. |
| chest_body.png | 1164x812 | 0.0052, 0.9926 | 72, 616 | 2 |  | 〃 | Light wooden frame, bevel, ink. Absolute: pivot = top-left of the chest (72, 616). |
| chest_shadow.png | 658x84 | 0.5, 0.5 | 360, 1020 | 1 |  | R.drawMimic shadow | Floor shadow under the chest. Pivot = (360, 1020). |
| corner.png | 101x101 | 0.0495, 0.9505 | 0, 0 | 2 |  | jobs_mimic corner cap | Top-left gold cap round the frame's 26 px corner. Four copies: (72, 616) as is, (648, 616) flip X, (72, 1016) flip Y, (648, 1016) flip both. |
| eye_brow_angry.png | 146x86 | 0.5548, 0.0116 | 0, 0 | 2 |  | R.eye | Angry brow for the right eye (side = +1); mirror X for the left. |
| eye_brow.png | 146x86 | 0.5, 0.0116 | 0, 0 | 2 |  | 〃 | Brow. |
| eye_iris_angry.png | 64x64 | 0.5, 0.5 | 0, 0 | 2 |  | 〃 | Iris r 15; offset (eyeX*12, eyeY*7). |
| eye_iris.png | 64x64 | 0.5, 0.5 | 0, 0 | 2 |  | 〃 | 〃 |
| eye_lid.png | 140x104 | 0.5, 0.5 | 0, 0 | 2 |  | 〃 | Closed wooden lid, shown while blinking (0.14 s every 2.2-5 s). |
| eye_pupil.png | 22x52 | 0.5, 0.5 | 0, 0 | 2 |  | 〃 | Slit 4.5 x 12 (width + mouthOpen*1.5: scale X); with the iris offset. |
| eye_shine.png | 38x42 | 0.5789, 0.4286 | 0, 0 | 2 |  | 〃 | Two highlights; with the iris offset. |
| eye_socket_angry.png | 202x168 | 0.5, 0.5 | 0, 0 | 2 |  | 〃 | Glowing dark socket. |
| eye_socket.png | 180x144 | 0.5, 0.5 | 0, 0 | 2 |  | 〃 | 〃 |
| eye_white.png | 132x96 | 0.5, 0.5 | 0, 0 | 2 |  | 〃 | Eyeball with red veins. |
| gold_band_5.png | 128x18 | 0.0313, 0.7778 | 0, 0 | 2 | 9,0,9,0 | R.goldBand | Gold band of height 5, 9-slice horizontally (keep the height). Pivot = left end top (x, y of goldBand) + 2 px margin. |
| gold_band_6.png | 128x20 | 0.0313, 0.8 | 0, 0 | 2 | 10,0,10,0 | 〃 | Gold band of height 6, 9-slice horizontally (keep the height). Pivot = left end top (x, y of goldBand) + 2 px margin. |
| gold_band_8.png | 128x24 | 0.0313, 0.8333 | 0, 0 | 2 | 12,0,12,0 | 〃 | Gold band of height 8, 9-slice horizontally (keep the height). Pivot = left end top (x, y of goldBand) + 2 px margin. |
| jaw_lower.png | 1558x212 | 0.5, 0.2925 | 360, 0 | 2 |  | R.drawJaws lower jaw: gum + teeth | Pivot = (360, bot), bot = viewBot - close + open. Clip to the view rect (the gum runs to bot + 30). |
| jaw_upper_wood.png | 720x32 | 0.5, 1 | 360, 0 | 1 |  | R.drawJaws lid wood | Wood of the lid edge, gradient woodLo -> wood. Stretch vertically from y = hudH to top + 16 (top = hudH + close - open). Pivot = top centre. |
| jaw_upper.png | 1598x226 | 0.5, 0.9956 | 360, 0 | 2 |  | R.drawJaws upper jaw: goldBand + gum + teeth | Pivot = (360, top), top = hudH + close - open, close = jawClose()*jawSnap (95), open = mouthOpen*12. Clip to the view rect. |
| lock_body.png | 74x60 | 0.5, 0.5 | 44, 56.5 | 2 |  | jobs_mimic lockBody | cell_locked's lock body. Pivot = its centre, (44, 56.5) from the cell's top-left. |
| lock_plate.png | 108x94 | 0.5, 0.4362 | 0, 0 | 2 |  | R.lockPlate | Gold lock plate, pivot = keyhole centre. |
| lock_shackle.png | 64x52 | 0.8125, 0.2308 | 54, 46 | 2 |  | jobs_mimic lockShackle | cell_locked's shackle. Pivot = the foot of its right leg, (54, 46) from the cell's top-left. |
| rim.png | 1196x64 | 0.5, 0.8438 | 360, 616 | 2 |  | R.drawJaws lower wood rim | Wood rim (the belly frame's wood) + gold band joining the view to the chest. Pivot = (360, viewBot). Not clipped. |
| socket.png | 173x173 | 0, 1 | 0, 0 | 2 |  | jobs_mimic cellTile | Open belly cell: a sunken tan tile, the size of an item tile. Pivot = cell top-left (Combat.cellXY). |
| stage_bg_dungeon.png | 720x1280 | 0, 1 | 0, 0 | 1 |  | R.buildBg without the carpet | Full-frame stage behind the chest (slabs, side walls, vignette, theme tint; no carpet). Mostly covered; visible at the sides and around the tray. Pivot = frame top-left. 1 px per logical px. |
| stage_bg_lair.png | 720x1280 | 0, 1 | 0, 0 | 1 |  | 〃 | 〃 |
| stage_bg_mine.png | 720x1280 | 0, 1 | 0, 0 | 1 |  | 〃 | 〃 |
| stage_bg_tomb.png | 720x1280 | 0, 1 | 0, 0 | 1 |  | 〃 | 〃 |
| stat_bar.png | 376x144 | 0.5, 0.5 | 0, 0 | 2 | 72,64,72,64 | jobs_mimic woodFrame + darkBoard | Stats bar: wooden frame 160x44 r 14 round a dark board, drop shadow, 9-slice horizontally (keep the height; the borders hold the 14 px margin, the wood and the round ends). Pivot = centre. |
| tongue_big.png | 810x127 | 0.5, 0.4252 | 360, 0 | 2 |  | R.drawJaws tongue | Pivot = (360 + tw, bot), tw = sin(tongueT*2.2)*18, bot = viewBot - close + open. Drawn before the lower jaw. Clip to the view rect. |
| tray_slot_hot.png | 216x216 | 0.0185, 0.9815 | 0, 0 | 2 | 44,44,44,44 | jobs_mimic tray slot | Tray slot 104x104 (shrinks with more slots: 9-slice): a sunken dark tile. Pivot = slot top-left - 2 px margin. Drop target highlight. |
| tray_slot.png | 216x216 | 0.0185, 0.9815 | 0, 0 | 2 | 44,44,44,44 | 〃 | Tray slot 104x104 (shrinks with more slots: 9-slice): a sunken dark tile. Pivot = slot top-left - 2 px margin. |
| tray.png | 1440x404 | 0.5, 0.8812 | 360, 1120 | 2 | 96,104,96,144 | jobs_mimic woodFrame + darkBoard | Loot tray: wooden frame, dark well, 9-slice. Pivot = (360, 1120) (frame top centre). Plaque "LOOT" at (360, 1134) = Ui/ribbon_gold + text. |
| view_vignette.png | 720x532 | 0.5, 1 | 360, 84 | 1 |  | R.drawJaws mouth vignette + cheeks | Over the corridor, under the jaws. Pivot = (360, hudH). Baked at 1 px per logical px (gradients). |

### Ui/ (9)

| file | px | pivot | at | k | 9s | drawn by | note |
|---|---|---|---|---|---|---|---|
| box_fill.png | 136x136 | 0.0294, 0.9706 | 0, 0 | 2 | 36,36,36,36 | jobs_ui box | White rounded box r 12, 9-slice. Tinted in the info card: the item slot (dark, toward the type colour) and the band (white, 8 %). |
| box_frame.png | 136x136 | 0.0294, 0.9706 | 0, 0 | 2 | 36,36,36,36 | jobs_ui box frame | White 3 px frame r 12 over Ui/box_fill, 9-slice. Tint: the item type colour (the info card slot). |
| merge_tag.png | 272x136 | 0.1324, 0.7353 | 0, 0 | 2 | 68,68,68,68 | R.mergeTag | Merge / evolve tag 100 x 32 with gold glow, 9-slice (width = text + 24). Text: TMP over it (Afacad Flux). |
| panel_fill.png | 328x248 | 0.0122, 0.9839 | 0, 0 | 2 | 52,52,52,52 | R.panel fill | Dark panel with the inner highlight line, 9-slice. Drop shadow = Ui/soft_shadow. |
| panel_frame.png | 328x248 | 0.0122, 0.9839 | 0, 0 | 2 | 52,52,52,52 | R.panel border | White 3 px frame r 20, 9-slice. Tint: gold #f0c04e, item type colour, aura colour. |
| panel_wash.png | 328x248 | 0.0122, 0.9839 | 0, 0 | 2 | 52,52,52,52 | jobs_ui panel wash | White panel r 20 over Ui/panel_fill, alpha 1 at the top fading to .25 at the bottom, 9-slice. Tint: the item type colour. |
| ribbon_gold.png | 360x136 | 0.5, 0.6029 | 0, 0 | 2 | 168,0,168,0 | jobs_ui plaque | Gold plaque with side tabs, bevel and dark ink, 9-slice horizontally (the borders hold the rounded ends). Pivot = centre. Text: TMP over it, dark brown. |
| soft_shadow.png | 416x336 | 0.1154, 0.8571 | 0, 0 | 2 | 96,96,96,96 | R.panel shadow | Blurred black rounded rect (blur 20), 9-slice; place 24 px outside the panel and 8 px lower. |
| stat_arrow.png | 56x64 | 0.5, 0.5 | 0, 0 | 2 |  | jobs_ui stat arrow | Chunky up arrow 18 x 22, white with a grey lower half and dark ink, for the stats bar: tinted green (up) or red with flipY (down). Pivot = centre. |

