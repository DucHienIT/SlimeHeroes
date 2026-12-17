# The field view (third person, the slime at the corridor's near end)

Everything between the HUD's top bar and the stats strip: the corridor, foes, shots, fire pools, floor loot, field
effects, the slime hero, and floating texts. It ports `render.js` draw()'s field half (drawCorridor, drawEnemiesFP,
drawProjsFP, drawFxFP, drawZonesFP, drawFloorLootFP, drawTexts) and `scenery.js`.

**Third person since 2026-12-15** (the user's call, with the move from the Mimic to a slime hero; concept
`GPTImage/ui_concept/img_sl2_fight.png`). The demo was first person, the corridor seen through the Mimic's teeth; the
projection, the corridor pictures, the foes and the sim are unchanged, the camera simply stands behind the slime: the
jaws that framed the view (`JawsView`: vignette, upper and lower jaw, lid wood, big tongue, blood streaks) are gone and
the slime stands on the view's bottom edge in their place (see "The slime" below). The tongue that reached for floor
loot (`TongueView`, `LootLayer`'s tongues) went with it; it had taken no loot since 2026-12-14.

| | |
|---|---|
| Prefab | `Prefabs/Battle/FieldView.prefab`, instanced under the shaken `World` root in `Gameplay.unity` |
| Code | `Scripts/Battle/` (root `FieldView`, one LateUpdate drives every layer, `[DefaultExecutionOrder(100)]`) |
| Parts | `Prefabs/Battle/Parts/`. **Entities** (logic + view on one prefab, pooled by the battle managers): FoeView (`Enemy`, EnemyManager), ShotView (`Projectile`, BattleManager), ZoneView (`Zone`, BattleManager), LootView (`FloorLoot`, LootManager). **View-only**, pooled by their layer: FloatText, Spark, ChompView, BlastView, Slash, Bolt, Beam. The slime is the prefab's own `Slime` child (`SlimeView`), not a part |
| Data | `Prefabs/Battle/Data/`: FoeArt (67 foe types: sprites, glow colours; the crocs' `Burrow` frames are a water ripple, the Zombie's and the Ghoul King's the miner's mound; the Pixie, the Grave Crow, the Vampire Bat and the Gargoyle hover like the Dragon Rider; the Vampire Bat flaps its own wings like the rider, faster and wider (`FoeArt.WingFreq` / `WingFlap`, 0 = FoeView's `_wingFreq` / `_wingFlap`, 2026-12-10); the Zombie lies in its grave and the Vampire Lord in his coffin before they rise, `Bones`), CorridorTheme_{dungeon,mine,tomb,lair,glacier,swamp,forest,graveyard,castle} (animated corridor bits from `tools/mimic/bake/out/tables/`; glacier, swamp, forest, graveyard and castle are dungeon's copied, each with its own picture and colours, 2026-12-08 to 2026-12-10; the torch flames went with the road pictures, 2026-12-16), FieldLabels (the text of every `FloatKind`, English), CorridorMesh |
| Shaders | `Assets/_Mimic/Shaders/`: FieldSprite (clips to the view rect), CorridorPan (per-vertex pan; the walk's zoom, mirror and soft edge), SpriteAdditive (shared) |
| Editing | The prefabs and data assets are edited by hand (the field builder and its `FieldSnapshot` preview were retired on 2026-10-29). A new foe type needs its `FoeArt` entry added to `FoeArtTable` |

## The slime

`FieldView/Slime` (`SlimeView`, ticked by `FieldView` where the jaws were, in `SortingBand.Hero` 1000-1002: shadow,
body, fire belch; under the items floating over it and what leaves them, `ItemShots` 1050-1099, 2026-12-16) is the hero seen from behind: `Art/Slime/slime_back.png` (the menu's `hero_slime_back.png`, cut
from the concept, split by `tools/mimic/slime/build_slime.py` into the body, pivoted on its feet, and its floor shadow
`slime_shadow.png`). It stands with its feet on (360, `Fpv.ViewBot` 616), `_size` 0.48 (about 162 x 95 px), over the
foes: a foe at the mouth line (its feet at y 562) stands just behind it. It draws with the field's `FieldSprite`
material, so it is clipped by the view like the rest (its shadow's lower half is under the stats strip). Every motion
is a squash about its feet (`Slime/Pivot`), the jelly keeping its volume (`_widthGive` 0.6 of a stretch goes into its
width the other way); all the numbers are on the prefab:

- **Breathing** on the sim clock (`_breathe` 3% at `_breatheFreq` 2.4 rad/s), so a pause stops it.
- **A shot or a swallow** (`run.MouthOpen`, which used to open the jaws): it pops up, `_popStretch` 0.12 a unit, at
  most `_popMax`. The shots still leave from under the view's bottom (the sim's `MouthGapY`), so they rise out of it.
- **A hit** (`run.HurtFlash`, 0.25 s): it squashes flat (`_hitSquash` 0.18) and flushes red (`_hurt`); the belly's
  board flushes with it (`ChestView`). **A bite** of an item (`FieldFx.Bite`, the demo's `jawClose`): `_biteSquash`.
- **Hops** on the walk to the next tunnel and on a run's arrival (the walk's share `walk` and `FieldView._walkHops`
  3): its feet rise up to `_hopHeight` 40 px, it stretches in the air and lands squashed (`_landSquash`), its shadow
  shrinking to `_airShadow` 0.6 at the top. The view's own dip at each hop (`_walkDip`) is kept.
- **Fire belch** (the Fire Burp mutation, `FxKind.Burp`): the demo's `burp` sprite over its top (`_burpRise` 60 px),
  fading over `_burpLife` 0.5 s.
- **Down the screen for the fight** (the user's call, 2026-12-16: "our main character here", a circle drawn round the
  items under it): as the items fly out at FIGHT it comes down `BellyFrame.FightDrop` 390 px (`BellyFrame.HeroDrop`, the
  fight's eased share of it, `FieldFrame.Drop`), its feet at about 1006 on a 9:16 screen, in a hop (`jump`, the sine of
  that share, rising like a walk's hop), growing to `BellyFrame.HeroGrow` 1.6 x its size (about 260 x 152 px: "bigger",
  the same day; nearer the camera; `HeroScale`, SlimeView's `grow`: body, shadow, hop and belch), and goes back up as
  they fly home. It takes the sim's `DeployTime` 0.5 s, before the walk to the next tunnel ([sim.md](sim.md)). A foe
  biting it stands behind its body now. The items float in a half ring over it
  ([belly-and-input.md](belly-and-input.md), the top section). **The floor is drawn longer with it**, so the foes walk on
  down to it: `FpvProjection.Project` adds the drop to a floor point's screen y, none at the gate, all of it at the
  mouth line and past it, eased in between by its depth's share of the way to the power `Rules.Fpv.DropCurve` 1.5 (the
  far floor kept nearer the picture, the near end stretched most). View only, and nothing else of the projection
  moves (x, the sprite scale K): the sim's floor, distances and speeds are the same, so a foe crosses the longer way
  in the same time (on the screen about 2.4x quicker on average, about 3x over the last stretch to the slime) at the
  size it had at the mouth before. Every
  layer projects through `FieldFrame` / `FpvEye.Drop` (foes, shots, zones, floor loot, fx, the texts' mouth band,
  `BellyView`'s dashes and tele lines). An item's shot starts straight from the item up to where the sim will have it
  (`ShotView.FromItem`), not down to the sim's start under the slime.

The HUD's speech bubble points at it and goes down with it (`HudSpeech`, [hud-and-scene.md](hud-and-scene.md)), and
the item info card keeps clear of it (`ItemInfoCard.OverHero` 100 px over `ViewBot`; prep only).

## The floor under the slime and the items behind it (2026-12-15)

The user's call, after a reference video: at FIGHT the belly's board and the loot go and the items fly out to float
behind the slime and fight from there ([belly-and-input.md](belly-and-input.md), the top section). Behind the slime, in
this camera, is the floor nearer the camera: the corridor goes on down the whole screen for it (the user's choice over a
dark ground).

- **The clip** reaches the screen's bottom now (`FieldView.Clip`: `BellyFrame.Bottom`; `Fpv.ViewBot` before), in every
  phase. Between waves the belly's board and the shelf cover the floor under the field; the slime's shadow shows whole.
- **The floor under the slime** is the road map's own since 2026-12-16: `Corridor/Ground` (the `RoadGround` shader,
  "Road maps walk on along the road" below), from the crest down past the screen's bottom, walking on with the road.
  It shows as lit in every phase (the floor here was dimmed between waves under the belly until 2026-12-16, the
  user's call: "the background need not darken when the bag is up"). From 2026-12-15 it was **the near floor**: a
  sprite per theme (`Art/Corridor/Near/near_{theme}.png`, the picture's floor painted on downward with gpt-image,
  1200 x 1650 over logical x -40..760, y 600..1700, [art-and-audio.md](art-and-audio.md)) drawn at `_nearTop` 600 in
  its tunnel's pose. The sprites, `CorridorTheme._near`, `Corridor/Near` / `NearNext` and their code were removed on
  2026-12-16 once every chapter had the scrolling floor: a theme without props (the zoom walk) has nothing under its
  picture's bottom now.
- **The items** float in a half ring over the slime (under its feet until 2026-12-16; see "The slime"), over the
  floor (the belly's bands draw over the field's). Their shots leave from them (`ShotView.FromItem`, `Projectile.From`), a
  chain's first bolt too (`FieldFx`, `Live.From`), and a thrown or striking item flies out to the foe and back itself
  (see belly-and-input.md). The shots' pictures are drawn in the field's band, under the floating items.
- **Spat items** (below, "Spat items fly the arc") are gone: nothing is spat since 2026-12-15 (`ProjKind.Spit`,
  `ShotView.FlySpitCurve`, `SpitMouth` / `SpitControl` removed).

## How it works

- **Placement:** `FpvProjection.Project(rules, x, y, eye.CamX, eye.Bob, eye.Drop)` → `LogicalFrame.ToWorld` (the drop:
  the fight's longer floor, "The slime" above; `Unproject` went with the spit aim). Sprite scale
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
  body 309, then burn and poison, stun stars, carried item, flee mark and HP bar (310-318). The slow (chill) ring lies on the floor
  under the body (not over it as in the demo, where its back arc cut across the boots and its fill tinted them).
- **The item set's statuses on a foe** (2026-12-15, [belly-and-input.md](belly-and-input.md) "The item set"): a small
  flame (`Fx/zone_flame_0`) rises up one side while it burns (`_burn`, the old bleed drop's slot), a green dot
  (`Fx/dot` in `_poisonColor`) up the other while poisoned (`_poison`), its body is tinted `_frozenTint` while frozen and
  flickers to `_shockTint` at `_shockFreq` while shocked (`FoeView.BodyTint`). A freeze floats "frozen!"
  (`FloatKind.Frozen`); a burn that spreads from a dying foe draws a beam to the next one (`Tint.Burn`).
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
- **The eye:** the camera stands still behind the slime: no sideways pan, in a fight or between waves (the user's
  call, 2026-12-16: "no need to move the camera back and forth as in the Mimic days"). Until then camX followed the
  nearest live foe through the gate (demo `camFollow` 0.25, clamped ±30, lerped) with an idle sway of 15 px when none
  was; `FieldView.Look`, its five fields and `Rules.Fpv.CamFollow` went with it. Only the head bob is left
  (`_bobAmp` 3 px at `_bobFreq` 1.6) and a walk's dips. `FieldView` writes camX 0, the bob and the fight's drop to the
  shared `FpvEye` every frame; the belly's dashes, the hex lines and the floor pick read them. The pan stays a
  parameter of the projection, the corridor mesh and the ground shader (`FpvProjection.Project`, `CorridorPan`,
  `RoadGround`'s `_CamX`), always 0.
- **The corridor** is a mesh of the demo's own floor / wall / ceiling quads, with each vertex's depth factor
  `s` in uv1. `CorridorPan` shifts every vertex by `-camX·kx·s`, which reproduces drawCorridor's parallax
  exactly (this answered PORT_PLAN's corridor-pan question). Twinkles, embers and motes
  are sprites that pan by their own `s`.
- **Every chapter is a road** (2026-12-16, the user's call: "instead of inside the vampire's castle, we are on the
  road outside, seeing it"). Each picture (`Art/Corridor/corridor_{theme}.png`, still named so) is an outdoor road
  running from the bottom edge to the chapter's landmark, whose dark entrance stands where the road ends, so the foes
  walk out of it: the ruin of the Ancient Dungeon with an adventurers' camp, the mine's timber mouth with the rails
  running into it, the Necropolis temple-tomb between mausoleums, the dragon-head mountain of the lair, the ice cave
  of Frostfang under a far ice palace, the swamp's totem gate and stilt village, the Elder Tree's root arch, the open
  iron gate of Gravemoor, the vampire castle's gate under the moon. Drawn by gpt-image (preset `road_map`) as an edit
  of the chapter's old corridor, so the road lies on the sim's floor (as wide as the picture at the mouth line, about
  logical x 241..479 at the gate line) and the entrance near the old gate; the user picked one of 2-4 variants a
  chapter (drafts and review sheets in `GPTImage/road_map/`). No torches: the torch flames (`CorridorTheme._torches` /
  `_flames`, the `torch_flame_{theme}_*` sprites, `Corridor/Flame0-3`) were removed on 2026-12-16. `_gate` was measured
  again on each (the entrance's middle across, 40% down it), 20 to 72 px lower than the corridors' (dungeon 358,228;
  mine 360,262; tomb 360,223; lair 358,217; glacier 357,245; swamp 360,244; forest 360,270; graveyard 355,233; castle
  360,231). Dungeon's and forest's first picks had come back from the proxy in portrait and were squashed into the
  frame; they were drawn again in landscape from the same design the same day (`road_{dungeon,forest}_fix_2`). The bake's copies (`tools/mimic/bake/source/corridor/`, the first four themes) were replaced with them.
- **The simple maps** (2026-12-16, the user's call with a reference screenshot of a casual battler: "our maps are too
  complex and do not fit, I want the game's art style as simple as this picture"). Every road map was drawn again in a
  simple flat cartoon style: thin darker outlines, flat fills with one shade, round puffy trees, plain dirt, a wooden
  fence along the path, few objects (gpt-image preset `map_simple`, the reference in
  `.claude/gpt-image/refs/map_simple/`). Chapter 1 first, as an edit of a game screenshot (so the camera and the path
  stayed the game's), then "a little more detail"; the user picked `GPTImage/map_simple/simple_ch1_detail_2.png`, and
  every other chapter is an edit of that pick changing only its theme (`tools/mimic/road/simple.py`; picks: mine v2,
  tomb v2, lair v1, glacier v2, swamp v2, forest v2, graveyard v1, castle v1, the ones I proposed: "cứ theo bạn đề
  xuất"). Each pick was then split into what the walk needs (`tools/mimic/road/simple_art.py`, installed by
  `simple_install.py`): the far picture, the two ground tiles, the props, the fence post and its rails, the menu's
  stage. No crosses or religious symbols (the first graveyard and tomb drafts had them on tombstones; drawn again).
- **The corridor pictures before the roads** (2026-11-03 to 2026-12-15): chapter 1 was the user's picture, chapters
  2-4 drawn by ChatGPT from it with everything at the same spots, with torch holders whose flames were the painted
  flame sprites flickering through 7 baked frames (`CORRIDOR_TORCHES` in the bake = `_torches`); forest, glacier,
  swamp and graveyard had no torches. The lair's lava overlay, gold twinkles and embers belonged to the demo's drawn
  decor and were dropped with it.
- **Walk to the next tunnel** (2026-11-03, the user's call: the Mimic moves through different tunnels, one per
  wave). At the FIGHT press of every wave after the first, the sim holds the wave for `WalkTime` 1.8 s
  (`RunManager.WalkT`, [sim.md](sim.md)); `FieldView` turns it into `walk` 0..1. Since 2026-12-16 it starts only once
  the slime's way into the fight is done (`RunManager.DeployT`, 0.5 s: the slime coming down the screen, its items
  flying out; "The slime"); until then the tunnel left stands whole (`walk` 0) and the slime takes no walk hop. The
  whole screen zooms now: the corridor material's `_ClipRect` reaches past any
  screen's bottom (it stopped at `ViewBot` 616, so a zoomed picture's lower part was cut off and the dark showed
  between it and the near floor of the time). The tunnel the Mimic stands in is
  derived from the run (`FieldView.Tunnel`: the wave being fought, or after a won wave the one it was fought in), so
  resume needs nothing saved. Every odd tunnel is the chapter's picture mirrored (`_Flip` in `CorridorPan` flips the
  uv; the mesh is symmetric, twinkles and embers take x → 720 − x). The walk itself:
  - **Road maps walk on along the road** (2026-12-16, the user's calls: "like an adventure: the road and what is far
    away stay the same, only the scenery on both sides changes, as if walking on", then with a reference GIF of a
    first-person walk down a forest road: "no fades, walk on along the road like the gif", "nothing may look broken",
    then a second GIF: "the transition and the map design exactly like the gif": a narrow path through a meadow to
    the horizon, a wall of trees far out on both sides with the far land showing between them, a few bushes by the
    path, an even walking pace; castle first, then all nine chapters the same day: "ok, do all the other chapters").
    A theme with `CorridorTheme._props` and ground tiles is a road map; its walk never zooms, mirrors or fades, it
    walks on (the zoom cross-fade below is left for a theme without them; none has none now):
    - **The picture** keeps only what is far: the sky, the landmark small on the horizon, the far land
      (`GPTImage/road_map/road_<theme>_far_base[_2].png`, an edit of the chapter's approved road picture: the ruin, the
      mine's mountain, the temple-tomb, the dragon-head volcano, the ice cave, the totem gate, the Elder Tree, the
      graveyard gate, the castle on its hill; each horizon on the crest, within ~25 px). It is a backdrop at an
      endless distance: it never moves but for the bob. The simple maps' (`GPTImage/map_simple/simple_far_<theme>.png`)
      are their pick with everything near painted out, mapped from the pick's space (logical x -39..759, y 84..1280 at
      1024 / 798 px a logical px) into the corridor box (`simple_install.py far`), moved up so the path's far end is on
      y 288: the edits put it 7 to 39 px under the crest, where the floor would have hidden the landmark's foot.
    - **The floor** from the crest down past the screen's bottom is `Corridor/Ground` (the built-in quad over
      `_groundRect`, sorting `Corridor + 45`), shader `Mimic/RoadGround`: per pixel, the point of the floor under it
      in the ground's camera, read from two seamless top-down tiles (`Art/Corridor/Ground/{theme}_road` / `_side`,
      `RoadTile` 270 / `SideTile` 360 sim units each), road within `CorridorTheme._roadHalf` of the middle (148 since
      the simple maps, measured on their paths; 130 before), scrolled by the walked distance. Its edge is crisp
      (`_edgeSoft` 3; 8 for the painted maps, 22 blurred it near the slime) with a thin darker line (`_edgeDark` 0.25)
      and wobbles in and out like the drawn grass fringe (`_edgeWave` 5 sim units at 0.08 radians a depth unit, two
      sines, the sides out of step). Hazed toward the crest (`GroundHaze`, alpha 0.3 for the simple maps, from
      `_hazeFrom` 0.45 of the crest's depth) and a little darker toward the bottom and sides (`_groundVignette` 800 ->
      1700 by 0.08, sides 0.05; 0.2 / 0.14 for the painted maps). The quad starts at y 230 (270 before) so the fence's
      tops near the crest are drawn.
    - **The ground's camera** (`CorridorView.RoadCamera`): the sim floor's vanishing point (360, H0 + bob) and its lines
      across (so the road lies where the painted one did and props stand where foes' x would put them), depth
      `_groundDepth` 3 times the sim's (`z = 3 * F * Hgt / (Y - horizon)`): with the sim's own depth a stone right
      in front of the slime was drawn 3x as tall as wide and blurred ("vỡ hình"); at 3 it is about 1.4x. The crest is
      the gate line (y 289 + bob), where the painted road meets the landmark.
    - **The props** (`Art/Corridor/Props/{theme}/`, gpt-image preset `road_props`) stand on that floor in that camera,
      so they go past with it, in two lanes a side (`Prop.Lane`): 0 the things by the path (four a chapter: bushes,
      rocks, mushrooms, bones...; 35-70 px tall where s = 1, 30-300 sim units out from the path's edge), 1 the tree
      line (four a chapter: trees, rock spires, crystals, pillars, totems...; 150-360 px, 320-800 out, so the far land
      shows between the two walls). Prop k
      of a lane and side at road distance (k ± `_propJitter` 0.3) x `_laneGap` (150 by the path, 110 the trees), at
      depth (that - walked); which of the lane's props, how far out and whether it is mirrored come from a hash of (k,
      side, lane), so a tunnel always shows the same ones and resume needs nothing saved. Fewer kinds read better: a
      first try with lamp posts, gargoyles, coffins, candelabras, walls and fences by the path was cluttered. Sized by the lateral scale at their depth (`Prop.Height`, logical px where it is the
      sim's s = 1). **No fade:** beyond the crest a prop rises from behind it over `_riseDepth` 600 (drawn under the
      floor, `Corridor + 10..39`, its base below the crest line by the share left); nearer, it stands on the floor over
      its shadow (`CorridorAnimated + 11..49` far to near, so always under the foes; shadows `+ 10`, `Fx/enemy_shadow`,
      `_propShadowWidth` 0.7, alpha 0.6); it is dropped once it has slid out past the screen's side or nearer than
      `_propNear` 150. Pool `Corridor/Props/Prop00-159`, `Corridor/PropShadows/Shadow00-159` (160 since the fence's
      posts share it, 96 before; a lane's far props are dropped first if it ever runs out). The simple maps' props
      (preset `props_simple`): two or three tall kinds and three to five small ones a chapter, the small ones outside
      the fence (`Out` 90..320), the tall ones past them. A lane picks evenly by the hash, so a kind that should be
      seen more is listed more than once in `_props` (the dungeon's green tree 4 times to one orange and one yellow,
      as in the pick; most chapters' main tree twice). A theme's props pack into its own atlas, `Props_{theme}`, the
      small ones shipped at 128-512 ([art-and-audio.md](art-and-audio.md) "The road props' atlases"): the ~60 props on
      screen draw in two batches, behind the crest and on the ground. A new prop in `_props` needs **Apply Texture
      Overrides** to be packed (else it is a draw call of its own); `Stand` sizes it by `rect / pixelsPerUnit`.
    - **The fence** (the simple maps, 2026-12-16) runs along both sides of the path, `CorridorTheme._fenceOut` 60 sim
      units outside its edge. Its posts (`_fencePost`, one sprite a chapter, `_fencePostHeight` like a prop's Height)
      are a lane of their own in `DrawProps`: every `_fenceGap` 120 exactly, never mirrored, rising at the crest and
      sorted with the props. Its rails are not sprites: `RoadGround` draws them on the fence's upright plane on each
      side (per pixel: the depth where the ray meets the plane x = 360 ± (roadHalf + fenceOut), the height up it), read
      from `_fenceRails` (`Art/Corridor/Ground/{theme}_fence.png`, 512 x 128: one gap between posts across, the ground
      up to `_fenceHeight` at the top; repeat across, clamped up, aniso 16), so they run off in perspective, scroll
      with the walk and stay aligned with the posts (u = (z + walked) / gap). Drawn with the floor, under every prop:
      a prop further out than the rails can only overlap them where it stands far higher on the screen, which the
      lanes' spacing keeps from happening. `simple_install.py` draws the rails in the post's own colours: a round log
      (dungeon, 0.30..0.68 of the height: the pick's log is about 38% of the post), two planks (mine, forest), a plank
      under snow (glacier), a low stone wall (tomb), a sagging rope (swamp), iron pickets with spear tips (graveyard,
      castle); the lair's fence is bones only (no rails).
    - **A walk** moves the eyes `_walkLength` 1100 further at an even pace (`Even`: speeding up over the first
      `_walkRamp` 0.15 of it, slowing down over the last): the floor streams toward the slime, the trees rise at the
      crest and slide out at the sides, the bushes go past close. A run's arrival walks in from tunnel −1 the same way
      while the picture, the floor and the props come out of the dark (`_Shade`). The foes still walk the whole sim
      floor, so on the grass as well as on the path.
    - The menu's stage picture is the same scene painted whole ([ui.md](ui.md) "Play tab: the stage"); for the
      simple maps, the pick itself moved down so its door is at (0.5, 0.42), the sky painted on above it.
  - **A zoom cross-fade** since 2026-12-16 (the user's call: "the change between backgrounds looks cut and
    overlapping"). Until then the next tunnel grew out of the gate as a small framed room (zoomed by 1/8 up to 1,
    soft-edged) while the picture zoomed x8 into it; once the whole screen was corridor its hard-edged near floor and
    the old archway's dark rims round it read as cut. Now the tunnel left pushes in toward its gate,
    `CorridorTheme._gate` (the middle of the dark archway, measured by hand per theme), exponentially to `_walkZoom`
    1.8 with smoothstep easing; the next tunnel (a second mesh, `Corridor/Next`, sorting 103, over the tunnel left;
    their near floors went with them until 2026-12-16) fades in over it between `_walkCross` 0.4 and
    0.6 of the walk (about 0.35 s) at `_walkFrom` 0.94 of its size and goes on pushing in about its own gate to its
    own size by the walk's end, so the way only ever goes forward (for a few hours it came in at 1.6 x and settled
    down: the room drew away and the user saw the slime walking backward). At 0.94 the pictures
    still have about 16 px to spare round the view (40 at their own size; the gates stand within 10 px of the middle),
    so no edge shows; only the short fade shows both.
  - Twinkles and embers fade out with the old tunnel by halfway and back in with the
    new one.
  - The view dips `_walkDip` 12 px at each of `_walkHops` 3 hops
    (`FieldView._walkHops`, strongest halfway), the slime hopping with them (see "The slime"). The zoom is applied
    before the pan and bob in the shader and in `CorridorView.Place`, so neither is magnified.
  - **A run starts with the same walk out of the dark** (2026-11-03, the other half of the PLAY dive, see
    [ui.md](ui.md)). When the phase goes to Prep from Menu or Over (PLAY, the resume popup's Continue; the game-over screen has no Play again since 2026-11-05), `FieldView.Arrive`
    plays a view-only walk over `_arriveTime` 1.1 s from tunnel −1: the tunnel left is drawn black (`_Shade` 0 in
    `CorridorPan`), so the run's tunnel fades in out of the dark (with the cross-fade above),
    and the slime hops in with
    the walk's hops (until 2026-12-15 the jaws started shut here and opened by 0.45 of it). Leaving Prep before it
    ends (a quick FIGHT) cuts it short. The hops are the walk's. Meanwhile `MimicGameManager.Arriving` is
    true, and the HUD's FIGHT waits for it ([hud-and-scene.md](hud-and-scene.md)).
  - New corridor art for a theme needs its `_gate` set (and its menu stage picture painted again,
    [art-and-audio.md](art-and-audio.md)). Real variety beyond the mirror needs more painted pictures per chapter
    (same spots).
  - The walk zooms about the gate down to 0.94 of the picture's size, which lifts its top edge by 6% of the gate's
    height over it: with the road gates (up to y 270) that is up to 12 px, past the picture's 8 px over the field's
    top, for the moment the next tunnel fades in (the tunnel left still covers it then).
- **No light halos** (user's call, 2026-10-30: too bright, not needed). The demo's additive torch halos (every
  theme) and the mine's crystal glows were dropped from `CorridorView`, `CorridorTheme` and the prefab (the
  torch flames went too, with the road pictures, 2026-12-16). The bake tables still carry the glow data; nothing reads it.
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
  the aim's screen curve, a quadratic from the slime's feet (`ViewBot`, so it rises out of the slime) pulled up `SpitArcLift` 120 px over the
  landing point (`SpitMouth` / `SpitControl`, which `DragView` draws while aiming). So the item leaves the slime at once,
  rises, and drops into the middle of the landing ellipse (`DragView` keeps it on the floor until then, see
  [belly-and-input.md](belly-and-input.md) "Touch"). Its size is its floor spot's `K` (held at the mouth line's while
  it is still under the slime): about 80 px leaving it, 30-40 px landing. The trail turns with the curve.
- **The field keeps the demo's size on every screen** (the user's call, 2026-11-03): the corridor's picture ends at
  `Fpv.ViewBot` 616; under it, the road's floor (above) goes on to the screen's bottom. Only the belly below it moves and
  scales with the screen ([belly-and-input.md](belly-and-input.md) "Size").
- **Floats:** `FpvProjection.TextPos` puts a point past the mouth line in the mouth band (146 px over `ViewBot`, the
  demo's 470). The demo also read a point past its view bottom as a belly point; the belly is not at the demo's place
  any more, so belly floats say so instead (`Feedback.BellyFloat`, `FxEvent.OnBelly`) and are drawn where they are.
- **No word shouts over the foes** (the user's call, 2026-11-11: unreadable in the crowd). A `FieldLabels` row with
  `Hidden` ticked is never drawn: EXECUTE!, -armor, rising..., NOT DEAD YET!, BOOM!, BOOM!!, surfaced!, ENRAGED!,
  spell broken, ARROW RAIN!. Numbers stay, and so do blocked / dodge! (mouth band) and stoned! / stuck! (belly).
  Damage numbers are bigger than the demo's: Damage 32 (42 big), DotDamage 27, Crit 36 / 46.
- **An item's damage number is in its type's colour** (2026-12-16, the user's call, after a reference where each
  source's numbers had their own colour): every hit an item deals carries the item (`HitOpts.From`, set by
  `ItemFiring.HitOptsOf` and so by every shot, chain, bite, ring and blast of it, the Shield Burst's and the Phoenix
  Tear's too), and `DamageSystem.Hit` floats its number with `Tint.ItemType` and the item (`Feedback.Float(.., item)`,
  `FxEvent.ItemDef`), which `MimicPalette.Resolve` turns into `ItemTypeText(type)`: `_itemTypeTexts`, one per type in
  `ItemTags` order, lighter than the type's colour (`MimicPalette.ItemType`) so it reads over the floor and the foes (Warrior red
  `#ff6b5e`, Ranger green `#7dea4f`, Mage purple `#c08cff`, Guardian blue `#5cc2ff`, Healer pink `#ff74c4`, Treasure
  gold `#ffc04a`; `MimicCatalogBuilder.TypeTextHex`). A crit is in its item's colour too, only bigger (Crit 36 / 46;
  gold before). Numbers no item dealt (thorns, a reflect, the fire belch, a sapper's blast) and the burn and poison
  ticks (`DotDamage`, in their status's colour) are as before.
- **No float under 20 px** (2026-12-03, [ui.md](ui.md) "Nothing under 20 px"): a float over a foe is drawn at
  x0.75-1.25 of its `Size` (`TextPos`), so every field row is at least 27 (DotDamage, EnemyHeal and the hidden
  ones); the mouth band and belly rows draw at x1 and are at least 20 (blocked 20).

## Verified in Play mode (2026-10-29)

All four themes (dungeon, mine, tomb, lair) with their decorations, torches, lava cracks and dragon skull
(the torch halos and crystal glows seen then were removed on 2026-10-30, the gate mist on 2026-12-11). Foes with walk frames, hit flash and HP bars. Boss glow (Crystal Golem). Burrowed miners. Bone
piles with mist (skeleton revive). Dragon rider wings, enrage glow, bard aura ring. Enemy arrows,
fireball blast ring, thrown picks, damage and hurt floats. The jaws (replaced by the slime on 2026-12-15; the slime
was checked in offline renders, `Tools ▸ Mimic ▸ Fight Snapshot`, not yet in Play mode).

## Known gaps

- The road pictures (2026-12-16) were checked in `Fight Snapshot` renders (a fight in each of the nine chapters, the
  castle's walk to wave 2), not yet in Play mode; the menu's stage pictures not on the menu itself.
- Not yet seen on screen: fire pools, the slime's burp, phased ghost alpha,
  the coin icon on the coins float. (The carried item and its "!!" were reworked on 2026-11-13 without a check on
  screen: it shows once the item's flight up from the belly lands, pops in, and its glow throbs while held;
  `FoeView.CarryPoint` / `CarryBox` are where that flight ends. See [belly-and-input.md](belly-and-input.md)
  "Thefts".)
- Slash lasts 0.3 s for both execute and splash (the demo uses 0.25 for splash). The event can't tell
  the two apart.
- Upright scenery (gold piles, coffins, minecart) shears slightly under the pan. At the extreme bottom corners
  at full pan, the corridor UVs pass the 40 px overscan (hidden under the teeth).
- FieldView draws in every phase, menu included. It assumes its root sits at the World origin, unscaled.
