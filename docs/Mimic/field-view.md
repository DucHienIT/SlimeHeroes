# The field view (first person, above the jaws)

Everything between the HUD bar and the lower jaw: the corridor, foes, shots, fire pools, floor loot and the
tongue, field effects, the jaws themselves, and floating texts. It ports `render.js` draw()'s field half
(drawCorridor, drawEnemiesFP, drawProjsFP, drawFxFP, drawZonesFP, drawFloorLootFP, drawJaws, drawTexts)
and `scenery.js`.

| | |
|---|---|
| Prefab | `Prefabs/Battle/FieldView.prefab`, instanced under the shaken `World` root in `Gameplay.unity` |
| Code | `Scripts/Battle/` (root `FieldView`, one LateUpdate drives every layer, `[DefaultExecutionOrder(100)]`) |
| Parts | `Prefabs/Battle/Parts/`. **Entities** (logic + view on one prefab, pooled by the battle managers): FoeView (`Enemy`, EnemyManager), ShotView (`Projectile`, BattleManager), ZoneView (`Zone`, BattleManager), LootView (`FloorLoot`, LootManager). **View-only**, pooled by their layer: TongueView, FloatText, Spark, ChompView, BlastView, Slash, Bolt, Beam |
| Data | `Prefabs/Battle/Data/`: FoeArt (67 foe types: sprites, glow colours; the crocs' `Burrow` frames are a water ripple, the Zombie's and the Ghoul King's the miner's mound; the Pixie, the Grave Crow, the Vampire Bat and the Gargoyle hover like the Dragon Rider; the Vampire Bat flaps its own wings like the rider, faster and wider (`FoeArt.WingFreq` / `WingFlap`, 0 = FoeView's `_wingFreq` / `_wingFlap`, 2026-12-10); the Zombie lies in its grave and the Vampire Lord in his coffin before they rise, `Bones`), CorridorTheme_{dungeon,mine,tomb,lair,glacier,swamp,forest,graveyard,castle} (animated corridor bits from `tools/mimic/bake/out/tables/`; glacier, swamp, forest, graveyard and castle are dungeon's copied, each with its own picture, flames and colours, 2026-12-08 to 2026-12-10; graveyard has no flames since 2026-12-11), FieldLabels (the text of every `FloatKind`, English), CorridorMesh |
| Shaders | `Assets/_Mimic/Shaders/`: FieldSprite (clips to the view rect), CorridorPan (per-vertex pan; the walk's zoom, mirror and soft edge), SpriteAdditive (shared) |
| Editing | The prefabs and data assets are edited by hand (the field builder and its `FieldSnapshot` preview were retired on 2026-10-29). A new foe type needs its `FoeArt` entry added to `FoeArtTable` |

## How it works

- **Placement:** `FpvProjection.Project(rules, x, y, eye.CamX, eye.Bob)` → `LogicalFrame.ToWorld`. Sprite scale
  is the projection's `K` (× `Layout.EnemyDraw` for foes). Inside `SortingBand.Field` the depth decides the order.
- **Foes are drawn ×2.25** (the user's calls: ×1.5 on 2026-11-05, ×1.5 again on 2026-11-12, still small on a
  phone): `FoeView._size` on the FoeView prefab scales the whole
  foe (body, shadow, glow, wings, HP bar, status) about its feet point through `FieldSpace.Stand(..., size)`.
  View only: the sim's hit radius `Def.R`, the spacing between foes and the floats keep the demo's numbers, and
  the aura ring is divided back by `_size` so it still shows the aura's real reach. `Layout.EnemyDraw` is not
  the knob for this: it only places the parts, the baked body sprites ignore it. At ×2.25 the four biggest bosses
  (Crystal Golem, Drill King, Death Knight, Dragonslayer) standing at the mouth reach y 68-81, just over the field's
  top (84, the HUD bar): the top of the head is cut by up to ~16 px; every common foe stays inside.
- **The walk** (demo drawEnemy): the legs go `StepA` / idle / `StepB` on `sin(WalkT * _walkFreq)` (past
  `_stepThreshold`), and the body rises `|sin| * _walkBob` px between footfalls. Each look in `FoeArt` (`Normal`,
  `Enraged`) has its own gait, `Cadence` and `Bob`, as shares of those two (1 = the demo's; every foe but the golem).
  The Crystal Golem's shell takes slow, heavy steps (0.55, x2: a step every 0.63 s instead of 0.35 s, the body dipping
  as far for its size as a warrior's), its broken form, which charges at x1.7 speed, quicker ones (0.85, x1.6) (the
  user's call, 2026-11-13: the golem slid along with no steps). The step phase jumps when the look changes, hidden
  by the new picture. The demo drew the golem as a form without legs; its painted picture has legs, so the bake
  gives it step frames too ([art-and-audio.md](art-and-audio.md)); only the ghost has none (it floats).
- **A foe casting a hex shows it** (the user's call, 2026-11-11; not in the demo). `FoeLayer` hands each foe the hex
  of its own still waiting on the belly (`CastBy`: the one landing first), and `FoeView.ShowCast` draws the hex's rune
  ring (`CastRune`, the belly's `tele_<id>_rune` through `FoeLayer._hexArt` = `BellyArt`) turning behind its body,
  `_castRuneSize` 1.5 x its radius, in a glow of the hex's colour (`CastGlow`, `glow_linear`, `MimicPalette.Hex`).
  It opens at the cast, pulses faster as the hex runs out and flares out in the hex's last `HexView.ReleaseTime` as
  the spell leaves for the belly; `FoeView.CastPoint` (the body centre, screen px) is where the belly's tele line and
  orb start. The whole sequence: [belly-and-input.md](belly-and-input.md) "Hexes". Order inside the foe: shadow 300,
  aura ring 301, slow ring 302, boss / enrage glow 303, cast glow 304, cast rune 305, aura arc 306, wings 307-308,
  body 309, then bleed, stun stars, carried item, flee mark and HP bar (310-318). The slow ring lies on the floor
  under the body (not over it as in the demo, where its back arc cut across the boots and its fill tinted them).
- **A foe's HP bar is always red** (`_hpFillColor`; the user's call, 2026-12-10). The demo filled it light blue for a
  foe with armor, which players read as a shield layer to break before the HP. Armor still takes its points off every
  hit (`DamageSystem.Hit`); only the colour is gone.
- **The HP bar's height** is the same share of the radius for every foe (`FoeView._hpRise`, 1.55 r over the body
  centre), so it lies across the top of most heads, over a hat or a helmet. `FoeArt.HpLift` (a share of r) lifts it
  for one foe: the croc (0.5) has no hat and its eyes sit at the top of its head, so the bar covered them (the user's
  call, 2026-12-14). At 0.5 the bar clears the head in all three walk frames.
- **Floor loot is drawn ×2** (the user's call, 2026-11-10: a dropped item read too small): `LootView._size` on the
  LootView prefab scales glow, rays, picture, stars, lift and bob about the floor point the same way. View only: the
  tongue's reach and the floor pick radius keep their numbers.
- **The win's Equipment on the field** (2026-12-09, the user's call; the sim: [sim.md](sim.md) "The run's last wave
  drops no item"). `LootLayer` draws `BattleManager.Gear` after the floor items, each with the same LootView
  (`ShowGear`): the module's icon (`EquipmentService.LoadIcon`, cached by id), `_gearIconSize` 46 px wide, over the
  gold rays and a `RarityGlow` child (`glow_linear`, x0.8, tinted by the module's rarity colour,
  `EquipmentManager.Look`) in place of the gold glow, with the sub-tier stars (Epic1 = 1, ...). Each is thrown from
  where the last foe fell to its place in the row, `_gearThrowTime` 0.45 s over a `_gearThrowArc` 70 px arc, the next
  `_gearThrowStep` 0.2 s later; the rays and glow fade in on the way, then it bobs as loot does. No sound of its own.
- **The eye:** camX follows the nearest live foe (demo `camFollow`, ±60, lerped) with an idle sway, plus a
  head bob. Both are written to the shared `FpvEye` every frame; the belly's spit aim reads them, and the hex lines
  when the caster has no view to read.
- **The corridor** is a mesh of the demo's own floor / wall / ceiling quads, with each vertex's depth factor
  `s` in uv1. `CorridorPan` shifts every vertex by `-camX·kx·s`, which reproduces drawCorridor's parallax
  exactly (this answered PORT_PLAN's corridor-pan question). Torch flames, twinkles, embers and motes
  are sprites that pan by their own `s`.
- **The corridor pictures are painted** (2026-11-03): chapter 1 is the user's picture, chapters 2-4 were drawn
  by ChatGPT from it with everything at the same spots, all with empty torch holders
  (`tools/mimic/bake/source/corridor/`, baked by `jobs_corridor.js`). Each theme has two torches, at the
  holders' cups (`CORRIDOR_TORCHES` in the bake = `_torches` in `CorridorTheme_{theme}`, edited by hand), and
  their flames are the painted flame sprites, flickering through 7 baked frames. The lair's lava overlay,
  gold twinkles and embers belonged to the demo's drawn decor and were dropped with it. The menu's chapter
  pictures use the same painted corridor and flames, so the menu matches the fight.
- **Walk to the next tunnel** (2026-11-03, the user's call: the Mimic moves through different tunnels, one per
  wave). At the FIGHT press of every wave after the first, the sim holds the wave for `WalkTime` 1.8 s
  (`RunManager.WalkT`, [sim.md](sim.md)); `FieldView` turns it into `walk` 0..1. The tunnel the Mimic stands in is
  derived from the run (`FieldView.Tunnel`: the wave being fought, or after a won wave the one it was fought in), so
  resume needs nothing saved. Every odd tunnel is the chapter's picture mirrored (`_Flip` in `CorridorPan` flips the
  uv; the mesh is symmetric, flames and twinkles take x → 720 − x and `flipX`). The walk itself:
  - The picture zooms into its gate, `CorridorTheme._gate` (the middle of the dark archway, measured by hand per
    theme), exponentially to `_walkZoom` 8 with smoothstep easing. The next tunnel is a second mesh, `Corridor/Next`
    (sorting 102, over Picture and Lava, under every sprite), zoomed by `zoom / _walkZoom` about the same point: it
    starts small inside the gate and lands at scale 1 exactly when the walk ends, so the switch has no seam.
    At ×1/8 it fits inside every archway (the narrowest is ~110 px wide), so it reads as a lit room through the door.
  - The next tunnel fades in over the first `_walkFadeIn` 0.25 of the walk, with soft edges (`_Edge` in uv,
    `_walkEdge` 0.12 × 0.15) sharpened away between `_walkSharpen` 0.55 and 0.95. While it is still smaller
    than the view its rim shows the old archway's dark inside (mostly a band under the lower teeth).
  - Torches: flames 0..n-1 go with the tunnel being left, n..2n-1 with the next one (the prefab has 4 for 2
    torches), same flicker phases, so they hand over without a jump. Twinkles and embers fade out with
    the old tunnel by halfway and back in with the new one.
  - The eyes look straight ahead (camX → 0) and the view dips `_walkDip` 12 px at each of `_walkHops` 3 hops
    (`FieldView._walkHops`, strongest halfway). The zoom is applied before the pan and bob in the shader and in
    `CorridorView.Place`, so neither is magnified.
  - **A run starts with the same walk out of the dark** (2026-11-03, the other half of the PLAY dive, see
    [ui.md](ui.md)). When the phase goes to Prep from Menu or Over (PLAY, the resume popup's Continue; the game-over screen has no Play again since 2026-11-05), `FieldView.Arrive`
    plays a view-only walk over `_arriveTime` 1.1 s from tunnel −1: the tunnel left is drawn black (`_Shade` 0 in
    `CorridorPan`), so the run's tunnel grows out of the dark; its flames come with it. The jaws start shut
    (as at the top of a bite) and are open by `_arriveJawOpen` 0.45 of it. Leaving Prep before it ends (a quick
    FIGHT) cuts it short. The hops and the straight look are the walk's. Meanwhile `MimicGameManager.Arriving` is
    true, and the HUD's wave preview and FIGHT wait for it ([hud-and-scene.md](hud-and-scene.md)).
  - **Forest, glacier and swamp have no torches** (2026-12-09, the user's call): ChatGPT pictures drawn over
    dungeon's layout so the opening sits on the same `_gate`; forest is outdoors (a stone path into a hollow of giant
    tree roots), glacier a natural ice cave lit by glowing crystals, swamp outdoors (open mossy mud, murky puddles
    and lily pads up to a tunnel of mangroves and hanging moss). Their `CorridorTheme_{forest,glacier,swamp}` have empty
    `_torches` and `_flames`, so `CorridorView` shows no flame; their `torch_flame_*` sprites were deleted (with
    their lines in the Field atlas and `art_pivots.json`), and `menu_{forest,glacier,swamp}.png` were rebuilt
    from the new pictures with no flames.
  - **Graveyard has no torches either** (2026-12-11, the user's call): its picture was redrawn outdoors (a
    moonlit graveyard, a flagstone path up to a crypt doorway on the same `_gate`, tombstones with skulls, moons and
    rings and no crosses, dead trees, an iron fence), brightened a little; `_torches` / `_flames` emptied, its
    `torch_flame_graveyard_*` deleted the same way. **Castle** was redrawn the same day on dungeon's layout as a
    gothic vampire hall (pointed arch, rose window, gargoyles, candelabras, coffins with a rose and a bat, no
    crosses), with the empty torch holders kept at the same spots, so its torches and flames stay. Both menu
    pictures were rebuilt.
  - New corridor art for a theme needs its `_gate` set. Real variety beyond the mirror needs more painted
    pictures per chapter (same spots).
- **No light halos** (user's call, 2026-10-30: too bright, not needed). The demo's additive torch halos (every
  theme) and the mine's crystal glows were dropped from `CorridorView`, `CorridorTheme` and the prefab. Only
  the flames are left on the torches. The bake tables still carry the glow data; nothing reads it.
- **No gate mist** (user's call, 2026-12-11). The demo's three faint ellipses at the foot of the gate, tinted by
  the theme's mist colour (green in the swamp, a pale band around the foes walking in), were dropped from
  `CorridorView`, `CorridorTheme`, the 9 theme assets and the prefab (`Corridor/Mist0-2`). The bake tables
  (`corridor_{theme}.json`) still list the spots; nothing reads them.
- ⚠️ **Clipping is in the shader, not a SpriteMask.** A SpriteMask plus SortingGroups hid every other foe
  (stencil versus group order). `FieldView` sets the global `_FieldClip` from its own transform every frame,
  so the clip follows the screen shake.
- The pooled entities stand under the layer that draws them (EnemyManager `_root` = Foes, BattleManager
  `_shotRoot` / `_zoneRoot` = Shots / Zones, LootManager `_root` = Loot; wired in the scene). Each layer only
  orders its live entities by depth and calls their own view (`e.View.Show`). A foe view rebinds its art when
  its `Enemy` was reused for a new foe (`BoundUid`).
- **Floor loot between waves:** in the prep phase `LootLayer` hides the first 20 floor items (the belly's shelf
  shows them big, [belly-and-input.md](belly-and-input.md) "The shelf") and any held by a finger
  (`LootView.Hide`). Only leftovers past the shelf's capacity still stand in the corridor.
- Feedback handled: Burst, Chomp, Slash, Blast, Bolt, Beam, Burp, Float. Colours come from `MimicPalette.Resolve`.
- **Spat items fly the arc they were aimed along** (the user's call, 2026-11-09; the demo flew them straight along the
  floor, 40 px up). The sim is unchanged: the shot still runs straight over the floor from `(W/2, MouthGapY)` (kept in
  `Projectile.StartX / StartY`) to its landing point. `ShotView.FlySpitCurve` turns the share of that way into a point on
  the aim's screen curve, a quadratic from the middle of the jaws (`ViewBot`) pulled up `SpitArcLift` 120 px over the
  landing point (`SpitMouth` / `SpitControl`, which `DragView` draws while aiming). So the item leaves the jaws at once,
  rises, and drops into the middle of the landing ellipse (`DragView` keeps it on the floor until then, see
  [belly-and-input.md](belly-and-input.md) "Touch"). Its size is its floor spot's `K` (held at the mouth line's while
  it is still under the jaws): about 80 px leaving the mouth, 30-40 px landing. The trail turns with the curve.
- **The field keeps the demo's size on every screen** (the user's call, 2026-11-03): the view ends at `Fpv.ViewBot`
  616. Only the belly below it moves and scales with the screen ([belly-and-input.md](belly-and-input.md) "Size"),
  so the wood rim under the lower jaw is the chest's now (`BellyView`'s `Chest/Rim`), not a child of `Jaws`.
- **Floats:** `FpvProjection.TextPos` puts a point past the mouth line in the mouth band (146 px over `ViewBot`, the
  demo's 470). The demo also read a point past its view bottom as a belly point; the belly is not at the demo's place
  any more, so belly floats say so instead (`Feedback.BellyFloat`, `FxEvent.OnBelly`) and are drawn where they are.
- **No word shouts over the foes** (the user's call, 2026-11-11: unreadable in the crowd). A `FieldLabels` row with
  `Hidden` ticked is never drawn: EXECUTE!, -armor, rising..., NOT DEAD YET!, BOOM!, BOOM!!, surfaced!, ENRAGED!,
  spell broken, ARROW RAIN!. Numbers stay, and so do blocked / dodge! (mouth band) and stoned! / stuck! (belly).
  Damage numbers are bigger than the demo's: Damage 32 (42 big), DotDamage 27, Crit 36 / 46.
- **No float under 20 px** (2026-12-03, [ui.md](ui.md) "Nothing under 20 px"): a float over a foe is drawn at
  x0.75-1.25 of its `Size` (`TextPos`), so every field row is at least 27 (DotDamage, EnemyHeal and the hidden
  ones); the mouth band and belly rows draw at x1 and are at least 20 (blocked 20).

## Verified in Play mode (2026-10-29)

All four themes (dungeon, mine, tomb, lair) with their decorations, torches, lava cracks and dragon skull
(the torch halos and crystal glows seen then were removed on 2026-10-30, the gate mist on 2026-12-11). Foes with walk frames, hit flash and HP bars. Boss glow (Crystal Golem). Burrowed miners. Bone
piles with mist (skeleton revive). Dragon rider wings, enrage glow, bard aura ring. Enemy arrows,
fireball blast ring, thrown picks, damage and hurt floats. The jaws.

## Known gaps

- Not yet seen on screen: fire pools, the tongue tube, burp, the hurt blood streaks, phased ghost alpha,
  the coin icon on the coins float. (The carried item and its "!!" were reworked on 2026-11-13 without a check on
  screen: it shows once the item's flight up from the belly lands, pops in, and its glow throbs while held;
  `FoeView.CarryPoint` / `CarryBox` are where that flight ends. See [belly-and-input.md](belly-and-input.md)
  "Thefts".)
- Slash lasts 0.3 s for both execute and splash (the demo uses 0.25 for splash). The event can't tell
  the two apart.
- Upright scenery (gold piles, coffins, minecart) shears slightly under the pan. At the extreme bottom corners
  at full pan, the corridor UVs pass the 40 px overscan (hidden under the teeth).
- FieldView draws in every phase, menu included. It assumes its root sits at the World origin, unscaled.
