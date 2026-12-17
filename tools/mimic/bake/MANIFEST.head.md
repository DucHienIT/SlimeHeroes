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
camX = 0, bob = 0, overscanned 40 px left/right (pan) and 8 px top/bottom (bob). The torch flames
(`torch_flame_{theme}_{0..6}`) were removed on 2026-12-16 with the painted dungeons (the chapters are outdoor
roads now, docs/Mimic/field-view.md). Torch glows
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
`menu_jaws` = drawMenuScene's mouth at rest. The chapter pictures under it (`menu_{chapter}`: wood strip +
corridor) were removed on 2026-12-16: the Play page shows the painted `Menu/stage_{chapter}` (tools/mimic/road/stages.py).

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
