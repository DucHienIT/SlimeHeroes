# Menu and overlays (UI)

Everything outside the battle view: the out-of-run menu, the in-run overlays (reward cards, game
over, pause), the popups and the menu toast. It is a port of the demo's `js/menu.js`, `js/ui.js`
(the overlays only) and `css/style.css`, with the **old ColorTD menu's layout and flow** for the
menu pages (2026-10-29, the user's call: Mimic art, old UX; see "The old menu's UX" below). The
in-battle HUD, toasts, banner, speech bubble and item card are not here; they belong to the HUD and
the belly view.

## Where things are

| | |
|---|---|
| Prefab | `Assets/_Mimic/Prefabs/UI/UIRoot.prefab`: one Screen Space Overlay canvas (sorting order 100, above the HUD at 10), with the meta managers on its root |
| Scripts | `Scripts/UI/`: `UIManager`, `MainMenu/` (screen, tabs, pages), `Intro/` (the first-launch comic), `Popup/` (overlays + dialogs), `HUD/`, `Common/` (helpers) |
| Editing | `UIRoot.prefab` is edited by hand in prefab mode (the UI builder was retired on 2026-10-29) |
| Art | **Our "Slime jelly" skin** (`Art/Ui/Skin/`, 2026-12-15, see "Look"): every frame, button, tab, ribbon, bar, built on the **Layer Lab GUI Pro-FantasyHero** pieces (`Assets/Layer Lab/GUI Pro-FantasyHero/`, third-party, never edited), which still give the chests and most `ui_*` icons. Ours: `Art/Icons/` (content icons + the `ui_*` emoji the pack has no match for), `Art/Menu/` (chapter pictures, jaws), `Art/Intro/` (the intro comic, framed by `tools/mimic/intro/make_intro.py`) |
| Tables | `Prefabs/UI/UiArt.asset` (chapter pictures; the item blocks and pictures through the belly's `BellyArt`), `Data/IconCatalog.asset` and `Data/MimicPalette.asset` (shared) |
| Text styles | `Prefabs/UI/MimicTextStyles.asset`: `<style=hi>` yellow `#FBDB3F`, `<style=good>` green, `<style=evo>` lilac |
| Fonts | Nunito (OFL, `Art/Fonts/`, since 2026-12-15: the approved slime concept's rounded type): `Nunito-Black SDF` + `_OutlineDark.mat` (titles, headers, button labels, the Play page), `Nunito-ExtraBold SDF` + `_OutlineDark.mat` (light labels on dark), `Nunito-ExtraBold SDF` plain (body, dark text). Static ASCII atlases, 2048x1024, sampled at 72 with padding 20 (room for the dark rim). The `.ttf`s in `Art/Fonts/` are **Nunito with its ink traps filled** (`tools/mimic/skin/close_font.py`: each glyph morphologically closed, radius 22 font units, 60 for the arch-on-stem letters n m h u r b d p q; the bake's `tools/mimic/bake/vendor/` copies stay the originals): under a dark rim the traps showed as dark wedges at every arch, and the concept's lettering has none. The `_OutlineDark` material draws the rim as the **underlay** (`#12303A`, dilate 0.5, offset y −0.2 so it is a touch heavier below, the concept's small drop shadow), `_FaceDilate` 0.05, no TMP outline: a TMP outline straddles the glyph edge and thins the face. The pack's Germania One / Afacad Flux stay in the pack, unused by the UI; the field's float texts (`FloatText`, `FoeView`, `FieldText.mat`) still use Afacad Flux. `TMP Settings` default = Afacad Flux |

## How it runs

`UIManager` (the old game's UIManager hub) sits on the prefab root together with the **meta managers**
(old UIRoot style, wired inside the prefab):

| Manager | Owns |
|---|---|
| `SaveManager` | the one `SaveFile` (JSON in PlayerPrefs via `SaveStore`; in the Editor under a key of the checkout's own, hud-and-scene.md "Each checkout has its own save"), loaded on first use; `Write` |
| `WalletManager` | coins (named apart from the legacy `MyAssets` CoinsManager) |
| `AccountManager` | the unlock news queue (the account level and its XP went on 2026-12-16, the user's call) |
| `ChapterManager` | bests per chapter and mode, unlocks, Nightmare, wave / win rewards, the selected chapter, run count |
| `ChestManager` | chapter chests (`StateOf`, `TryOpen`) |
| `CollectionManager` | the Encyclopedia's records: foes met, items' best star, their rewards (items: `ItemStarsUnpaid`, `CollectItem`, `CollectAllItems`; foes: `FoeUnpaid`, `CollectFoe`, `CollectAllFoes`) |
| `RuneManager` | the runes (2026-12-15): the Rune tab's unlock, the bag, buying, fusing, the slots, what a run gets (`Bonus`); see [runes.md](runes.md) |
| `SkillTreeManager` | the skill tree (2026-12-15): its one line of nodes, unlocking the next for coins, the skills' levels, what a run gets (`Bonus`), the tab's reveal; see [skill-tree.md](skill-tree.md) |

The root also holds `TutorialManager`, the first-run guide, which draws on `UIRoot/Tutorial` (its own canvas, sorted
above the popups): see [tutorial.md](tutorial.md).

A player action on a manager saves at once and raises that manager's `Changed`; what a run pays in (coins,
stats, bests) only changes the document, and the run saves itself through `MimicGameManager`. `UIManager`
listens to every manager's `Changed` and redraws the open menu.

`UIManager` has one scene reference, `_game` (MimicGameManager), and `MimicGameManager` has `_ui` back (both wired on
the scene instances). In `Start` (after `MimicGameManager.Awake` has built the run) it builds a
`UiContext` (game, managers, icons, art, palette, popups, toast), initialises every part, and follows the
game:

- `MimicGameManager.StateChanged` drives `Sync`: phase Menu opens the menu (not while a new player's intro
  plays), Reward shows the cards, Over shows the result panel. This is the demo's `UI.syncState`.
- `MimicGameManager.PauseChanged` shows or hides the pause panel.

Run actions are `MimicGameManager` calls (`StartRun`, `ContinueRun`, `PickReward`, `QuitToMenu`,
`Resume`); meta actions go straight to the manager, as the old menu did (`Ctx.Chests.TryOpen`,
`Ctx.Collection.CollectItem`, `Ctx.Chapters.Select`, `Ctx.Account.DropNews`). (Talents, Equipment, the Daily Quests,
the Daily Login, the AFK Patrol and the Tower went on 2026-12-15.)

### Menu

`MenuScreen` holds the top bar, the tab bar's five tabs (`MenuScreen.Tab`: Encyclopedia, Rune, Play, Skill Tree,
Quests, in bar order) and a `MenuPage` for each tab that has one (`MenuScreen._pages`: Encyclopedia, Rune, Play, Skill
Tree). Quests has no page yet: it is a coming-soon tab (see "Locks and red dots"). The Rune page and its popup are in
[runes.md](runes.md), the Skill Tree page in [skill-tree.md](skill-tree.md). It also holds the
menu state the demo keeps in `Menu`: the chosen chapter, the wanted mode (`Hard` is only true once Nightmare is open
for that chapter), the tab, and the chapter filter of the Enemies page. A tab switch fades the new page in (0.18 s,
`MenuPage.Show`) and slides it in from the old tab's side; opening the menu shows the Play page at once (its pieces then come in: see
"Motion" below).

**Feature unlocks** (the designer's unlock table, 2026-12-04). "Beating chapter N" is its first Normal win, not the
next chapter opening (that is its wave 5).

| Feature | Opens | How it is told | Where |
|---|---|---|---|
| Encyclopedia | after the second run | "Encyclopedia unlocked!" reveal | `TutorialRuntime.EncyclopediaShut` (tutorial.md) |
| Nightmare | beating chapter 5 | the skull's reveal onto the Nightmare toggle | `Rules.Meta.HardChapter` 5 |
| Skill Tree | beating chapter 1, either mode (2026-12-16; with the Encyclopedia after the second run before) | "Skill Tree unlocked!" reveal onto the tab, then the guide's Skill Tree lesson | `SkillTree.asset` `OpenChapter` 1 + `MetaSave.SkillTreeShown` ([skill-tree.md](skill-tree.md)) |
| Rune | after the second run (2026-12-16; beating chapter 2 before) | "Rune unlocked!" reveal onto the tab (after the Encyclopedia's), a gift rune, then the guide's Rune lesson | `Runes.asset` `OpenRuns` 2 ([runes.md](runes.md)) |
| Rune slots 3-6 | beating chapters 3, 5, 7, 9 (two open from the start; account levels 5, 8, 12, 16 until the level went) | the slot's lock shows "Ch N" | `Runes.asset` slot chapters |

A save past the first-run guide (or that skipped it) has the Encyclopedia open. Before the table: Nightmare after
chapter 4, the Encyclopedia always open. The Enemies half of the Encyclopedia opened at account level 2 until the
level went (2026-12-16): it is open with the Encyclopedia. The Skill Tree's and the Rune tab's lessons are the
first-run guide's ([tutorial.md](tutorial.md) "Feature lessons").
(Equipment, Talents, the Daily Login, the Daily Quests, the AFK rewards and the Modes / Tower had rows here until they
went, 2026-12-15.)

- **Locks and red dots.** The Encyclopedia tab is shut until the first-run guide reveals it
  (`TutorialRuntime.EncyclopediaShut`, see tutorial.md; it was always open until 2026-12-04). A locked tab shows its
  lock alone and a tap toasts `MenuScreen.LockText`: "Encyclopedia opens after your second run". The Rune tab (in
  Equipment's old slot) is shut until the second run is played and its reveal lands (`MenuScreen.RuneShut`; "Rune
  opens after your second run"). The Skill Tree tab (in Talents' old slot) is shut until chapter 1 is won and its
  own reveal lands (`MenuScreen.SkillShut`; "Skill Tree opens after beating Chapter 1"). **Coming-soon tabs** (the user's call,
  2026-12-15): a tab with no page in `MenuScreen._pages` (Quests; the bar keeps its five slots in the old order) always
  shows locked, and a tap toasts that it is coming soon. The badges: a "!" on the Encyclopedia
  while `EncyclopediaPage.HasNews` (an item or a foe with coins waiting; `MenuTab._badgeMark` shows it instead of a
  count), a "!" on Rune while `RuneManager.HasNews` (a fuse, a better rune, or a free slot to fill), a "!" on Skill
  Tree while the next node can be paid for (`SkillTreeManager.HasNews`), the chests ready on Play
  (`ChestManager.ReadyCount()`).
- **Labels on the selected tab only** (2026-11-10, the user's call). `MenuTab._labelOnlyOn` on the bar's tabs:
  the selected tab keeps its icon on top and pops its label in under it (`UiTween.Pop`, 2 × `_moveTime`); the
  others hide the label and drop the icon to the middle of the tab (`_iconOffY` −21), moving with the raise. A
  locked tab shows only its lock; a tap toasts how it opens. The Encyclopedia's Items | Enemies switch keeps
  its labels (`_labelOnlyOn` off). **Bigger icons and text** (2026-11-12, the user's call): the icons are 68 px
  (were 46); the selected one grows to `_iconOnScale` 1.45 and **sticks out over the tab's top edge** (its prefab
  place, top-pivoted at y +40, so ~56 px above the bar with the body's 16 px raise), both with OutBack over
  `_moveTime` 0.16 s. The tab bar draws after the menu's `Frame`, so the icon covers the page's bottom edge; the
  icons take no raycasts, so that part never steals a tap. The label: TMP 36 auto-sized 22-36 in a rect 12 px in
  from each side of the tab, 48 tall at y 6 (under 48 the auto-size shrinks even "Play"). The selected
  frame's rim takes ~6 px a side, so a wider rect lets the text sit on the rim, which reads as overflowing (the
  user's report, same day). `TabBar/Tabs` is a HorizontalLayoutGroup with force-expand (spacing −3): the five tabs
  share the bar's width (Encyclopedia's label auto-sizes to ~23 there).
- **No "NEW" marks** in the Encyclopedia any more: an item's or a foe's red "!" is its coins waiting ("Item rewards",
  "Foe rewards" below). Items lost their NEW mark on 2026-11-04, foes on 2026-12-10 (the user's call: the Enemies pay
  coins too); `MetaSave.Fresh`, which kept the marks, went with it.
- **Unlock news.** 0.45 s after the menu opens (once its opening popup is done, `MenuScreen.GreetSteps`: the resume
  popup, the only one), `MenuScreen.NextNews` plays the queued news (`AccountManager.NewsAt` / `DropNews`) one at a
  time, 0.25 s apart, among those it can show now. The only news queued is a chapter's Nightmare (since 2026-11-14,
  the user's call: nothing said Nightmare had opened; below). Any other an older save holds (`NewsKind.Feature`: the
  Quests', the AFK rewards', the Modes'; a chapter's; a foe's) is dropped unshown (`MenuScreen.Kept`). (The Enemies
  page had a reveal, the `tab_foe` icon flying onto the Encyclopedia tab, until 2026-11-13: the Enemies open at
  the Encyclopedia with no reveal.) It plays `FeatureReveal` (UIRoot/FeatureReveal, 2026-11-10, the user's call: the
  old Route Raid unlock instead of the UNLOCKED popup with Later / Show me): the screen dims (0.8), the icon (160 px)
  pops up in the middle with its caption under it, holds 0.9 s, then flies an arc (147 px bulge) onto its target,
  shrinking to it; the target hops (punch 0.25) and the dim goes. It jumps nowhere. The first-run guide plays the same
  reveal with the Encyclopedia tab's own icon ("Encyclopedia unlocked!") onto that tab (`MenuScreen.RevealTab`, see
  tutorial.md); the tab stays locked until the icon lands (`MenuScreen._revealing`).
  The target is measured as the icon leaves the middle, since the tab bar may still be sliding in when it starts. The dim takes every tap from the first frame;
  the sequence starts on the first frame with a delta under 0.1 s. A new chapter gets no reveal: the fight's toast says it
  (the result panel shows no chapter tile, the user's call, 2026-12-07); chapter news left in older saves is dropped unshown.
- **Nightmare opens after chapter 5** (the unlock table, 2026-12-04; chapter 4 from 2026-11-20, the user's call). The
  first Normal win of chapter `Rules.Meta.HardChapter` (5; 4 before; `ChapterManager.HardGate`) opens Nightmare on
  **every** chapter, the loops too
  (`ChapterManager.HardOpen`: the gate's Normal wins, not the chapter's own). Until then a tap on the locked toggle
  toasts "Nightmare unlocks after beating Chapter 5" (`PlayPage.NightmareShut`, from the gate's place). Chapter 5's win is the one that says
  it (`ChapterManager.OpensHard`), so the reveal below plays on chapter 5's toggle, and while it waits or flies every
  chapter's toggle keeps its lock (`MenuScreen.HardHeld`). The guided run no longer opens a Nightmare, so the guide's
  hold below has nothing to hold. **The gate is a chapter number, not a chapter** (the user's call,
  2026-12-08; an id before, `crypt_2`): chapters put in before the loops move the ids along, chapter 5 stays chapter 5.
  `HardChapter` 0 brings back the demo's rule: each chapter's first Normal win opens
  its own Nightmare (the rest of this bullet and the next). **A save keeps the Nightmare it had when the gate moves**
  (2026-12-08, for chapters 5 and 6: the `crypt_2` a save beat as chapter 5 becomes chapter 7):
  with a gate, `HardOpen` is also true after a Normal win of any chapter **after** the gate, or once the save has any
  Nightmare record; `OpensHard` follows (a later chapter's first win opens it and says so, when nothing had opened it).
  A save from between 2026-11-20 and 2026-12-04 that opened Nightmare with chapter 4 and never played it has it shut
  until it wins chapter 5 or later; a reveal still queued for chapter 4 is dropped unshown (`MenuScreen.Kept`).
  `MetaEconomyTests.NightmareStaysOpenPastTheGate`.
- **Nightmare's reveal** (2026-11-14, the user's call). A chapter's first Normal win opens its Nightmare, but **only
  the save's first one is said** (2026-11-16, the user's call: winning chapter 4 showed the reveal again; it plays once,
  in the guide): `RunManager.AnnouncesHard` (the result panel's "Nightmare NEW" tile too) is set when no chapter's
  Nightmare was open yet (`ChapterManager.AnyHardOpen`), or while the first-run guide still holds the reveal
  (`TutorialRuntime.HoldsNightmare`: its second run winning chapter 2 too), and queues `NewsKind.Hard` with the
  chapter id. Any later chapter's Nightmare opens with no tile and no reveal: its toggle is simply open. **Several waiting play as one,
  the furthest chapter's** (2026-11-15, the user's call: the guide's second run winning chapter 2 too showed chapter
  1's reveal, then chapter 2's, which was wrong): `MenuScreen.FurthestHard` picks it, and the others are dropped as it
  starts (`DropHardNews`; their Nightmares are open, with no reveal). The menu opens on that chapter
  (not on the next one `SelectAfterWin` picked) and `FeatureReveal` plays: the red skull (`ui_nightmare`) pops up with
  "Nightmare unlocked!", flies onto the Nightmare toggle's lock and the toggle half hops; as it lands the lock becomes
  the skull and Nightmare is picked (`MenuScreen.Select(chapter, true)`, saved), so PLAY goes purple. Till then the
  toggle shows the lock (`MenuScreen.HardHeld`: the news queued or in flight; `HardOpen` is false). It plays on the
  Play tab only, and **not before the first-run guide's second run is played** (`TutorialRuntime.HoldsNightmare`):
  the guided run's win opens chapter 1's Nightmare, and its reveal would put the guide's second run in Nightmare. It waits in the queue instead (the guide's `MenuReady` asks
  `MenuScreen.NewsWaiting`, which leaves it out), and the menu opening after the second run plays it, on its chapter,
  before the guide's Encyclopedia reveal (2026-11-14, the user's call; it used to wait for the whole guide). A tap
  on the held toggle meanwhile toasts "Nightmare opens after your second run" (in the guide)
  or does nothing (the menu has just opened, the reveal is coming). A Nightmare news from a save older than
  2026-11-09 plays too: its Nightmare is open.
- **The Encyclopedia** (2026-11-04, the user's wireframe and calls: Items and Enemies together in one page, on the
  tab where the Bestiary was). The tab: `ItemIcon_Book_2_Brown`, label Encyclopedia, a "!" badge; locked until the
  first-run guide reveals it after the second run (the unlock table, 2026-12-04). `EncyclopediaPage` (a `MenuPage` holding two) has, in order: `ItemsPage` (`CollectionPage`),
  `EnemiesPage` (`BestiaryPage`: the demo's Bestiary, no tab of its own any more), `Switch`, `CoinBurst`. The two
  pages keep their own ground and list but no ribbon: `Switch` takes the ribbon's place (y −136, 480x68), the Play
  page's mode toggle with two halves (`menu_toggle_track`, the lit half `menu_toggle_on`, the slime skin since
  2026-12-16; a purple button plate on a dark frame before), each a `MenuTab` (`_raise` 0): the lit half with white
  text, the other a muted label; bag / skull icon, a red count (Items = items with coins waiting, Enemies = foes
  with coins waiting); both open (Enemies showed a lock and "Lv N" until the account level went, 2026-12-16). A switch slides the new
  page in from its side (48 px, 0.28 s, the menu's tab numbers) and cascades its cards. The tab opens on the half
  it was left on, or on Enemies when only Enemies has news. (Cuts the same day: a book on the Play page opening a full-screen overlay with its
  own Items | Enemies bar and BACK, then the book in the tab bar opening that overlay; the user wanted it a plain
  page.) The Enemies page's chapter filter chips (`ChipBar`) read "All", then the chapter's number alone, no icon (2026-12-14,
  the user's call: nine "Chapter N" chips ran off the row); the sections below keep "Chapter N". A chip is the toggle's
  lit pill (`menu_toggle_on`), white when picked and tinted `#4F8E92` when not (`Chip._bgOn / _bgOff`; its `Ring` is
  off). Collect All (both pages) is the basic popups' lime pill (`popup_btn_lime`, 360 x 88, "Collect All" + coin +
  total at 36) since 2026-12-16.
- **Collectible cards** (2026-12-16, the user's calls: "change the UI / UX of the item and enemy info", then "change it
  completely, it must not look like the old Mimic"; picked among a showcase page, a full-screen detail page and flip
  cards). Items and enemies are trading cards, on the pages (`ItemCard`, `BookTile`) and in the big card that shows
  one (`ItemDialog`, `FoeDialog`, both `CardDialog`s). A card's rim (`card_frame`, sliced) and art window
  (`card_window`, a grey spotlight, simple) are drawn in greys and tinted: an item in its type colour
  (`MimicPalette.ItemType(def.Type)`, the item type colours), an enemy slate `#7FA3BC`, a boss gold `#F2B53A`; the
  window is that colour washed toward white (`_windowWash`, `_windowMix`: items 0.5, enemies 0.3) so the picture
  stands out. The name sits on a dark pill on the card's foot (`card_banner`). A card not found / met yet lies **face
  down** (`card_back`: the skin's teal, a lattice, a round seal with a lock or a "?"). The sprites are drawn by
  `tools/mimic/skin/build_skin.py` (`card_*` in `CUSTOM`), with the flip mark (`card_flip`).
  **The big card** (`Dialogs/Item/Card`, `Dialogs/Foe/Card`, 580 x 800, 20 px over the middle; the dialog's
  `Panel`): a tap on a page's card (with no coins waiting) opens it, **flying out of the tapped card** (from its place
  and size to the middle, `_flyTime` 0.34 s, OutBack). Its **front** is the picture: the item (its picture alone, the
  block off, 440 x 340) on a glow, or the enemy (470 x 450), in the window; top left the item's tags / the BOSS tag,
  top right the best stars; the name (46, auto to 28) on the banner. **A tap on the card flips it** (`SwipeArea.Clicked`):
  it squeezes to its edge, lifted 6 %, turns to the other face and opens again (`_flipHalf` 0.13 s each way,
  `UiSfx.Tab`). Its **back** is the numbers on a dark plate (`popup_well`), centred: the name (40), then the item's
  or the enemy's rows ("The item card" / "The enemy card" below). The round flip mark (`menu_round` + `card_flip`) sits
  on the card's bottom-right corner, hidden on a face-down card, which does not flip. **A swipe across the card, or the
  round arrows beside it** (`Prev` / `Next`, the Play page's chapter arrows, x ±322), deal the previous / next card of
  the page's own order (the Items page's order; the Enemies page's tiles under the chapter filter), wrapping round:
  the card slides 420 px out the other way tilting 9 deg as it fades (`_dealOut` 0.14 s), the new one slides in from the
  far side straightening (`_dealIn` 0.22 s), **on the same face** (reading the backs, the next card shows its back).
  With one entry the arrows hide. The X (`Close`, the basic popups' round red one) sits on the card's top-right
  corner. A card with coins waiting on the page still collects them first; the big card only shows. (Earlier the same
  day these were basic popups paging with the same arrows, `BrowseDialog`; before, the item popup and enemy popup of
  2026-12-03.)
- **Item rewards** (2026-11-04, the user's call): every star an item reaches pays `MetaRules.ItemStarCoins` (10)
  once: found = star 1, and each new best star merged later (a jump from 1 to 3 owes 2 stars). Nothing is paid
  until collected: `MetaSave.ItemsPaid` keeps the stars paid per item, `CollectionManager.ItemStarsUnpaid` is the
  rest (saves from before it owe every star already reached). A card with coins waiting wears a red "!"
  (`ItemCard/Reward`); a tap on it collects them (the coin burst fans up from the card), a tap on a card with
  nothing waiting opens its popup. **Collect All** (green, "Collect All" + coin + total, floating over the list's
  foot just above the tab bar; the list has 130 px of bottom padding for it) shows only while something waits, and takes everything.
  `ItemStarCoins` is the port's own (not in the demo; `export_config.js` writes it so a re-import keeps it).
- **Foe rewards** (2026-12-10, the user's call: "the Enemies collect coins too, not only the items"): every foe met
  pays `MetaRules.FoeCoins` (10, a boss the same) once, kills add nothing. The Enemies page works as the Items page:
  `MetaSave.FoesPaid` keeps the foes paid, `CollectionManager.FoeUnpaid` is met and not paid (a save from before
  owes every foe it has met); a tile with coins waiting wears the item cards' red "!" (`Tile/Reward`, top-right,
  8 px out: the grid's gap is 10), and a tap collects it (the coin burst from the tile), else opens the big card;
  the page has its own **Collect All** (`EnemiesPage/CollectAll`, a copy of the Items page's; the list's bottom
  padding 130 as there). The tile's NEW tag went, and BOSS moved to its top-left corner to leave the "!" its place.
  `FoeCoins` is the port's own too (not in the demo, not in `export_config.js`).
- **Play tab.** The chapter picture is its stage (`stage_{chapter}`, "Play tab: the stage" below; the old corridor
  pictures `menu_{chapter}` under `menu_jaws` were removed on 2026-12-16, the hidden `Jaws` and `menu_jaws` itself on 2026-12-17), with a dim layer when locked. Swipe or the arrows change chapter, **between open chapters
  only** (2026-11-10, the user's call): an arrow or a swipe toward a locked chapter toasts how to open it
  (`PlayPage.Go`), so the locked view (dim, lock box, LOCKED) is only a fallback. The arrows (`Prev` / `Next`, a
  96x110 hit area at x 2 / 622, centre y 451): `Plate`, `Button_Border_Circle_H67_White_Bg` 76x80 in `#151428`
  85 %, its `Edge` (`..._White_Border`) in `#A99BD0`, under the white `Chevron` (`Icon_Arrow_03_Prev`, 44 tall,
  nudged 2 px toward its point). There is no arrow where there is no chapter; one toward a locked chapter is at
  `_disabledArrowAlpha` 0.4 (the user found the bare chevron hard to see on the picture). **No red "!" on the
  arrows** any more: from 2026-11-12 to 2026-11-26 a `Badge` on each said a chapter that way had a chest ready (a
  chapter left behind with chest rewards unclaimed had to say so); since the chest popup lists every chapter and
  both modes, the Chests button's count says it (the user's call, 2026-11-26). **After chapter 4 the chapters loop** (chapter 5
  "Ancient Dungeon II" and on, the replayed chapter's picture; see [sim.md](sim.md)); the arrows walk them like the others. PLAY starts a run (no How to play popup before the first one: it
  was dropped on 2026-11-04, the user's call). The button is always PLAY (LOCKED on a locked chapter); there is
  no CONTINUE and no Restart square beside it since 2026-11-11 (the user's call): a saved run is offered in the
  **resume popup** instead (below). PLAY pressed while a run is still saved (before the popup came up) opens
  that popup rather than writing over the run. Nothing sits under the button (2026-10-30, the user's call: no
  "Start over", no "Continue your Chapter N run" link). **A win moves the menu on** (2026-11-10, the user's call): `ChapterManager.SelectAfterWin`
  (from `RunManager.GameOver`) sets the selected chapter to the next one: a Normal win opens its Normal, a
  Nightmare win its Nightmare when that is open, else its Normal; after the last chapter the menu stays on it. A win
  that opened the chapter's Nightmare is the exception once its reveal plays: the menu shows that chapter, in
  Nightmare ("Nightmare's reveal" above). A loss or Home leaves the chapter played selected. **Back on Play
  from another tab, the latest open chapter shows** (2026-11-12, the user's call: an old chapter browsed to does not
  stay; `MenuScreen.OnTab`, `LastUnlocked`, the mode wanted kept); the menu opening still shows the run's or the
  selected chapter. **The selected chapter is saved by id** (`MetaSave.SelectedChapterId`, `ChapterManager.Select` /
  `Remember`; 2026-12-08: new chapters went in before the loops and moved every index after them). A save from before
  holds only an index, read in the order of then (`ChapterManager.LegacyId`: the four authored chapters, then their
  loops; 4 = `crypt_2`). **A chapter the save has a record of stays open** (`ChapterManager.Unlocked`), whatever opens
  it now: a loop chapter played before 2026-12-08 now follows chapter 6. `LegacySelectedIndexMeansTheChapterOfThen`,
  `PlayedChapterStaysOpen`. The page has no horde line, blurb or record line: the chest popup's bar
  shows the record (the chapter's unlock popup, which showed the blurb and reward multiplier, was dropped on
  2026-11-09).
- **Resume popup** (`ResumeDialog`, `Dialogs/Resume`, 2026-11-11, the user's call: "if the player closes the app
  suddenly, ask on return whether to continue", after a reference screenshot, in place of the Play page's
  CONTINUE). Only an app closed mid-run leaves a run saved (`SaveFile.Run`: Home and game over drop it), so it
  comes up as the menu opens after a relaunch. `MenuScreen.Open` puts the menu on the run's chapter and mode, and
  `_newsDelay` (0.45 s) later `MenuScreen.Greet` asks `PlayPage.OfferResume`; the unlock news wait for it. The
  dialog is a basic popup (see "Basic popups" below; 2026-12-15): "Continue your run?" in the title band, the happy
  slime, the run on a dark pill ("Chapter 4   Wave 2/10", the wave in gold; "Chapter 4 Nightmare ..." in Nightmare),
  then **Abandon** (red, left) and **Continue** (lime, the main action, right and 1.35x wider). It is modal (`UiDialog.Modal`): no
  X, and a tap on the backdrop does nothing. Continue goes into the run through the same dive as PLAY
  (`MimicGameManager.ContinueRun`); Abandon drops the save (`MimicGameManager.AbandonSavedRun`; coins were
  paid as they came), leaves the menu with PLAY, and lets the news play. The first-run guide waits while a run
  is saved on the open menu (`MenuScreen.ResumePending`).
- **PLAY: the slime hops into the run** (2026-12-15, the user's call: no more jaws when a fight starts; the Mimic's
  lunge and bite, 2026-11-03, are in git before that). `PlayPage.Dive` (and `IntroComic`'s end) hands the run start to
  `DiveCurtain` (UIRoot `Dive`, right over `Menu`, so it outlives the menu closing), with the chapter's stage picture
  (`UiArt.Stage`, the page's own). Its `Frame` (a `FrameRect`, like `ToastFrame`) holds `Mouth`: `View` (the whole
  frame, no mask) with `Scene`, the copy of the page's picture, and `Hero`, the copy of the page's slime
  (`hero_slime_back`). At each play `LayOver` puts them exactly over the page's own (`_pageScene` = `PlayPage/.../Scene`,
  `_pageHero` = the page's `Slime`, by their world corners), so the page can move them freely; with the page not up they
  keep their authored place (the page's at 9:16). `Black` is a full-screen black under it. In unscaled time:
  - the copy and the black come up (`_coverTime` 0.12 s, the black in twice that), so the page's titles, buttons, top
    bar and tab bar vanish under them;
  - **crouch** (`_crouchTime` 0.12 s): the slime squashes to `_crouch` (x1.12, y0.82);
  - **hop** (`_hopTime` 0.5 s, `sfx_place` as it leaves the floor): the slime's feet fly to the corridor's far end
    (`_gate` (0.5, 0.42) of the picture) on an arc `_hopHeight` 60 px over the straight way, shrinking to `_hopEndScale`
    0.12, while the picture zooms x`_lungeZoom` 2.2 about that same point (eased in);
  - the copy fades to black (`_darkTime` 0.18 s), the run starts in the dark (`StartRun`, or `ContinueRun` from the
    resume popup; a failed resume shows its toast on the menu), then the black lifts over `_revealTime` 0.4 s on the
    field's arrival, where the slime hops into its tunnel ([field-view.md](field-view.md)). Nothing shakes.
  The black takes the taps the whole time, and a second PLAY while it plays does nothing.
- **Play tab: the stage** (2026-12-15, the user's call with the move to a Slime hero, the approved concept "A,
  full-screen stage", `GPTImage/ui_concept/img_sl2_stage.png`). It overrides the older layout below where they differ:
  Every place, size and colour below was measured on the concept (1080 wide, x2/3 for the 720 canvas); the pieces
  are the skin's `menu_*` sprites (`build_skin.py` `CUSTOM`, drawn at 2x, sliced at multiplier 1), the icons the
  concept's own, cut out and redrawn on transparent by gpt-image (scratch `ref_art.py`, drafts in `GPTImage/ref_art/`).
  - **The picture fills the page and runs on under the tab bar**: `Stage` (a holder stretched over the page, 150
    below its foot) holds `Scene` / `SceneOld`, each with an `AspectRatioFitter` (EnvelopeParent, 1080/1620), so on
    any height the corridor shows round the inset tab panel too; the page's `RectMask2D` reaches 150 below
    (`padding.y` −150) for it. It draws `UiArt.Stage(chapter)`: `Art/Menu/stage_{chapter}.png` (1080x1620). **Since
    2026-12-16 it is the chapter's road** ([field-view.md](field-view.md) "Road maps walk on along the road"): the
    field's far picture (the landmark small on the horizon) painted on upward (sky) and downward (the path) by
    gpt-image, with the chapter's tree line and small things along the path as in the field, its landmark's door at
    (0.5, 0.42), where `DiveCurtain._gate` dives ([art-and-audio.md](art-and-audio.md) "the menu's stage pictures",
    `tools/mimic/road/stages.py`); empty, no foes. Since the simple maps (the same day, later), the chapter's picked
    simple map itself, moved down so its door is at (0.5, 0.42) and the sky painted on above it
    (`tools/mimic/road/simple_art.py stage`, [art-and-audio.md](art-and-audio.md) "the simple maps").
    (Before, from 2026-12-15: an indoor corridor per chapter, the concept's own for chapter 1.) `ArtTables ▸ Refresh UiArt` lists them as `stage_{chapter}`;
    every chapter needs one (the `menu_{chapter}` fallback was removed on 2026-12-16; `UiArt.Stage` warns). `LockedDim` covers the whole page.
  - **Off:** `TopBand`, `Below` and `Lower`
    (its layout groups; its buttons moved out, see next).
  - **The slime** (`Slime`, `Art/Menu/hero_slime_back.png`, the concept's dome with its ground shadow, 760x456 =
    2x): 380x228, bottom-centred 203 over the page's foot, 6 left of centre, under `LockedDim`.
  - **PLAY** (`Start`): 517x151, bottom-centred 37 over the page's foot, `menu_play` (the concept's lime pill: 3.3 px
    outline, pale top band, darker lip, the gloss at its top left), `menu_play_hard` (purple, Nightmare) and
    `menu_play_locked` (grey) through `_startNormal` / `_startHard` / `_startLocked`; label Nunito Black 56 white.
  - **Mode toggle** (`Mode`, 431x63, 150 down): `menu_toggle_track` with the lit half on `menu_toggle_on` (mint,
    both modes); Normal 222 wide, Nightmare 209; labels Nunito Black 27 white. The Nightmare half keeps its skull /
    lock (the concept has none: the lock says how to open it).
  - **Titles**: CHAPTER N (223 down, Nunito Black 30, spacing 20) and the name (275 down, 470 wide, auto-sized 30-50,
    so the long names stay off the arrows). **Arrows** at 82 / 638, 274 down: `menu_round` 64 + `menu_chevron` 30x34
    (the left one mirrored); the old `Edge` is off.
  - **Chests** (the one round side button), centred 97 in from the right and 413 down, 152 round: `menu_round`, the
    chest 80x66 near its top, the red count on the chest's corner, and "Chests" over "opened/3" (`PlayPage` writes the
    chapter's opened count). The concept's other round buttons (Daily Login, AFK Rewards / Patrol, Modes) went with
    those features (2026-12-15).
  - **Top bar** (`Frame/TopBar`, every menu page): a strip the frame's width, 24 in from each side, 74 high, 21 down,
    no plate of its own (2026-12-17, the user's call: coins top left, settings top right). `Coins` sits on the left:
    its own `menu_bar` pill (outline, light rim top and bottom), 170x74, the coin 42 at 12 in, the count centred in
    the rest. `Settings` sits on the right: the concept's gear on its dark disc (`icon_gear`), 74. (Until then both
    shared one centred 258-wide `menu_bar` pill with a `Divider` between them; before 2026-12-16 the `Level` badge,
    crown and XP bar were in it too, 650 wide, 35 in from the left.)
  - **Tab bar** (`Menu/TabBar`, 150 tall, so `FrameRect._bottomGap` 150): an inset panel, `Bg` = `menu_tabbar` 23 in
    from the sides and 17 up, with four `Sep` lines (`menu_line`, `#0E4B52`) between the five tabs. A tab has no plate
    of its own; the selected one's `OnFrame` is the raised mint tile `menu_tab_on`, 4 in from each side and 6 above the
    panel (`MenuTab._raise` 0). Icon 76 at 46 down, label under it on every tab (`_labelOnlyOn` off, Nunito Black
    20-25, white on and off). Icons: the concept's book (Encyclopedia), swords (Play) and scroll (Quests), and
    `icon_tab_rune` / `icon_tab_tree`, drawn in their style for Rune and Skill Tree. Round the panel shows the page
    under it (the corridor on Play, `Menu/Backdrop` elsewhere).
  - **The PLAY dive** (`DiveCurtain`, below) was redone for the slime on 2026-12-15: the stage picture and the slime,
    no jaws.
- **Play tab layout: one centre axis, little on it** (2026-10-30, the user's call: the menu had too
  many things and too much decor; reordered on 2026-11-03 after the user's wireframe). Top to bottom:
  - **The mode row**, between the top bar and the jaws, on the navy `TopBand` (160 tall: it also covers the
    picture's baked wood strip). The Normal / Nightmare toggle (`Mode`, 420x56, two equal halves) is always
    there: an edged frame (`#3E345C` edge, `Fill` `#151428`), the lit half a button plate (yellow Normal,
    purple Nightmare), the other a bare muted label (`#A99BD0`). Until Nightmare is open for the chapter (and
    its reveal has landed, `MenuScreen.HardOpen`) its half wears a lock (`Row/Lock`, `PictoIcon_Lock`) instead of
    the skull (`Row/Skull`), and a tap on it toasts how to open it ("Nightmare unlocks after beating Chapter 5",
    above "Nightmare's reveal"; with no gate, win the chapter on Normal). The reveal's skull
    lands on that lock (`PlayPage.NightmareIcon`) and the half hops (`PlayPage.NightmareButton`). The toggle
    has no red "!" since 2026-11-26 (it had one on the other mode's half from 2026-11-20, for that mode's chests;
    removed with the arrows', the user's call). The chests' way is the Play tab's count (both modes, the
    Nightmare ones only where Nightmare is open, `ChestManager.ReadyCount()`) → the Chests button (the same count)
    → its popup, which opens on the mode and chapter that have one (its own tabs keep their "!").
  - **The picture**, 76 px lower than the page top (it used to start right under the top bar): CHAPTER N, the
    name (no icon), the picture with its arrows (no page dots, no NIGHTMARE tag: the toggle and the purple PLAY
    say it). The dive's copy moves with it (see above).
  - **Under the jaws** `Lower` stretches to the tab bar as a vertical layout: `SpaceTop`, `Track` (a horizontal
    layout, 20 apart, centred; it held the **Chests** button, which the stage moved out), `SpaceMid`, `Action` (PLAY,
    moved out too), `SpaceBottom`, the three spacers sharing the free height.
  - **Chests** (the stage's round side button now): the chest (112x84, 14 over the button's top) with "Chapter Chests" under it, gold while a chest is ready in any
    open chapter, either mode (since 2026-11-26, when the popup came to list every chapter; before, the shown
    chapter only), when the chest also bobs and the red badge on its corner counts them (`ChestManager.ReadyCount()`,
    the Play tab's number). The badge (`Art/Badge`, `Alert_Diamond_Single_Red`) is 44x46 (52x54 until the plates of
    2026-12-07), centred 2 / 10 in from the art's top-right corner so it sits on the lid; its `Count` is 24 auto-sized down to 12 in a 30x32 box in the
    diamond's middle, so three digits shrink (19) instead of spilling (2026-11-26, the user's call: at 30x32 with an
    18 count it was too small and "122" overflowed its red; the pack's bigger `Badge_Value_01_Red` star, tried the
    same day, was too big); the open-chest art once the shown chapter's own are all opened; no card frame and no
    "Chests 1/3" pill since the wireframe; the wave track and the counts are in the chest popup).
- **Chapter chests popup** (`ChestDialog`). It shows **every chapter's chests**, not the shown chapter's alone
  (2026-11-26, the user's call, after Route Raid's stage chest popup, `StageChestPopupUI` in git before `bd7f4d84`).
  **A basic popup since 2026-12-17** (the user's call, with a screenshot: "sửa luôn UX cho popup này"; until then
  Route Raid's layout in the FantasyHero box: chapter rows of three chests, each over a "Wave N" line and its own
  yellow OPEN / coins / Claimed button, on a tapered bar with diamond markers). `Dialogs/Chests/Panel` is a clone of
  the Confirm popup's panel, 640 wide (padding 24 / 96 + 16 / 28, spacing 14), centred. Top to bottom:
  - the title band "Chapter Chests" and its red X (`Close`, a clone of Settings');
  - the **mode toggle** (`Mode/Toggle`, a clone of the Play page's `Mode`: `menu_toggle_track`, the lit half
    `menu_toggle_on`, skull or lock; its labels take the Play page's colours), with the red "!" (`Badge`) on the other
    mode's half while it has a chest ready;
  - the **list** (`List`, a `ScrollRect`: `Viewport` with a `RectMask2D`, `Content` a vertical layout, 12 apart, 6 of
    padding for the glow). One row (`ChestRow`, copies of the authored `Row`, `UiRows`) per chapter that has one in that
    mode: Normal, every open chapter; Nightmare, every open chapter whose Nightmare is open and shown open (not while its
    reveal is still to land, `MenuScreen.HardHeld`). Locked chapters have no row. The list is as tall as its rows
    between `_minListHeight` 208 (one row) and `_maxListHeight` 520 (two and a half: the half row says it scrolls),
    `ChestDialog.FitList` setting the `List`'s `LayoutElement`;
  - **Open all** (`Buttons/OpenAll`, a 400-wide pill): lime "Open all (N)" while N chests of the mode are ready, in any
    chapter; grey (`popup_btn_grey`, not pressable) "Open all" while none is.
  - **It opens** on the Play page's mode, or the other one when only that one has a chest ready, and scrolls
    (instantly, the row centred as near as the ends allow) to the Play page's chapter when it has a chest
    ready, else to the first chapter that has one, else to the Play page's chapter (the latest row when that
    one has none in the mode). A tab switches the list and scrolls the same way; a tap on a locked Nightmare
    tab toasts how to open it (`PlayPage.NightmareShut`, the toggle's words).
  - **A row** (196 tall): a dark card (`Fill`, `popup_well`), its gold `Glow` while a chest of the chapter is ready,
    "Chapter N - Name" on its top left (26, auto-sized down to 20; gold while one is ready), and the `Track`: a jelly
    bar (`Bar`, `menu_xp_track`, its `Fill` `menu_xp_fill` in an `Area` inset 3 px) with **the chests standing on it**,
    one per chest (`ChestNode`, at `ChestManager.ChestWave`: the rules' 3 / 6 / 10, or the same shares of a shorter
    chapter's waves, 1 / 3 / 5 on chapter 1's 5 waves) in equal columns (`Track/Columns`, a horizontal layout), each
    with its label under the bar. The bar is drawn to the columns, not to wave scale (`ChestRow.TrackFill`): wave 0 at
    the left end, each chest's wave under that chest, the last wave at the right end, so the fill always meets the
    chest it has reached.
  - **A chest is its own button** (the column: a see-through `Image`, a `Button` and `UiPress`; no OPEN button under
    it). **Ready**: the gold chest (`Chest_Gold_Effect`) bobs on a gold glow (`glow_torch`) and its label says "Open!"
    in gold; a tap opens **every ready chest of its chapter** (2026-11-26, the user's call, as Route Raid's
    `TryClaimAll`: three taps to clear one chapter were too many). **Locked**: the wooden chest and "Wave N"; a tap
    toasts "Clear wave N to open" (`_lockedWords`, the denied sound). **Opened**: the open chest at 55 % with a check
    on its corner and "Wave N"; a tap does nothing. The coins a chest holds are no longer written on it.
  - **Opening** (a ready chest or Open all): `ChestManager.TryOpenAll` pays each chapter's ready chests together (one
    wallet add, one save); the opened chests pop in turn (`_openPop` 0.28 s, the Play page's `_popTime`,
    `_openStagger` 0.08 s apart, from 0.8), the rows, the tabs' badges and Open all redraw, and the **rewards popup**
    shows all the coins of that tap over this one ("Rewards popup" below; 2026-12-07, the user's call: the coins burst
    from the chest tapped before, `CoinBurst`, now gone with the nodes' `BurstAnchor`).
- **Rewards popup** (`RewardsDialog`, `Dialogs/Rewards`; 2026-12-02, the user's call: a claim closed at once and
  the player could not tell what came in; laid out after the pack's `PopupDimmed_RewardItems`): no box, over the
  shared dim (its own `Dim`, no raycast, was alpha 0.7 from 2026-12-03, when the user found the shared one too light
  with no box on it; 0 since the shared dim went near black on 2026-12-15), the pack's `Title_Ribbon_02_Red` "Congratulations", its `Title_LineDivider_03` "Rewards" and a 4-column grid
  of `GainChip` tiles: coins (`ShowOver(coins)`; XP too until the account level went, 2026-12-16). **The chapter chests show it** (2026-12-07, the user's call,
  after a reference shot of a "Rewards" popup over the popup that paid; the Encyclopedia's rewards keep their coin
  burst). It opens **over** the chests popup (`ShowOver` → `UiDialogs.OpenOver`): the popup that paid stays where it
  is, the shared `Backdrop` moves up between the two (so it is dimmed like the menu and a tap on it goes to the
  rewards), and it is back, with its own callback, when the rewards close (the backdrop goes back to the first
  child). With no popup up it opens on its own. It plays `ui_collect_coin`, drops the ribbon in and pops the tiles
  one by one. Taps go nowhere until the last tile is in (`Modal`); then a tap anywhere closes it, and it closes
  itself after `_hold` (no TAP TO CONTINUE). Its CanvasGroup lets taps on the tiles through to the backdrop.
  (The Daily Login, the AFK rewards and the daily quests' chests showed it too, with Equipment and blueprint tiles,
  until 2026-12-15.)
- **Top bar** (`MenuTopBar`): the coins show the wallet and open nothing (runes and skills are what they buy, on their
  pages); the settings button opens the Settings popup. (The level badge opened the Level popup, `LevelDialog`, until
  the account level went on 2026-12-16.)
- **Settings popup** (`SettingsDialog`): the Sound effects, Music and Vibration switches, nothing
  else (2026-10-30, the user's call). A basic popup (2026-12-15, "Basic popups" below): "Settings" in the title
  band, the round X, then the three rows, each a dark inset card (`popup_well`, 108 high: the row's own `Image`, which
  takes the taps, so the whole row is the button) with a white 60 px pictogram, the label (Nunito Black 38, white on
  the dark rim) and the switch on the right, 155x70 (its `ON` / `OFF` faces at scale 1.2 so the knob x on `UiSwitch`
  stays valid, the `Bg` slice at ppu 1.39 to keep its border in step). (Until then: the box, a 420-wide "Settings"
  ribbon, frameless rows.) There is no erase-data button (in the editor: Edit ▸ Clear All PlayerPrefs).
- **Strings derived from data.** `MenuData` builds the per-chapter foe lists, the item order and the
  chapters a foe appears in. `FoeNotes` writes the Bestiary trait lines from `EnemyDef` (port of
  `traits()`). If a foe gains a new flag, add its line there. The burrow line names neither ground nor water (the
  miner digs, chapter 6's crocs swim; 2026-12-08): "Moves out of sight (cannot be hit) and surfaces halfway", or "close
  to your mouth" past half the way (`EnemyDef.Burrow` > 0.5). A foe that dodges (chapter 7's elves): "Dodges 15% of item
  hits (blasts always hit)". A foe that drinks blood (2026-12-10, chapter 9's vampires): "Drinks your blood: heals 50% of
  the damage it deals you". A foe that gets back up (2026-12-09, chapter 8's Holy rule): "Gets back up once with 40% HP,
  unless a Holy item finishes it".

### First-launch intro

A new player (never started a run: `SaveFile.Runs` 0, `IntroComic.ForNewPlayer`) gets a motion comic instead of
the menu. Since 2026-12-16 (the user's story and reference GIF, replacing the Mimic comic of 2026-11-04): an ordinary
slime, alone and bullied, dreams of a crown; a holy light, a goddess, her touch; its belly becomes the power-up grid
(the bag); it sets out on the road to the crown castle, and the crown lands on its head. Then it goes straight into
the first run: the Play page's dive (`DiveCurtain`, on chapter 1's picture), chapter 1 Normal. Killing the app
mid-intro shows it again next time (a run is only counted and saved as it starts). `UIManager.Start` plays it; `Sync`
opens no menu while it plays.

- **Where.** `UIRoot/Intro` (`IntroComic`), right above `Menu` and under `Dive` and `Dialogs`, so the dive plays
  over it. `Ground` (opaque, the reference's dark maroon, the tap target: a tap cuts the current hold short), `Stage`
  (fades in from the ground): `Backs` (two blurred copies of the current panel, envelope-fitted to the screen,
  cross-faded, alpha `_backAlpha` 0.2: the beat's colour washed over the ground), `Frame` (a `FrameRect`, the 720x1280
  view) > `Camera` > `Content` (moved and scaled so a shot fits the view) > `Pages` (the `IntroLayout`) and `Panels`;
  `Frame/Skip` (purple, top right: straight to the dive); `Flash`.
- **Built like the reference's manga** (2026-12-16, the user's calls: "dựng giống kiểu manga như trong gif", then
  "chưa có effect, bố cục chưa được như gif"): three pages, each starting at the top of the view; the first panel of a
  page (`IntroPanel._newPage`) sends the panels before it off (`Leave`: fade, shrink to x0.94, `_leaveTime`), then the
  camera is simply on the new page. Panels butt against each other with thin dark gutters and a thin black ink line,
  sharp corners; wide panels run past the screen's sides (bleed) with slanted cuts, inset panels sit a little tilted.
  **Page 1** as the reference's first page: two panels side by side on top (alone in the dungeon; the kick, cut close
  on the boot and the slime flying), the dream wide across the middle, and the holy light, a tall panel running off
  the bottom that the camera scrolls down to (shot `Shot4`) before it slams in. **Page 2**: the goddess and her touch
  (two portrait cards tilted opposite ways), the belly grid, the road (bleeds off the bottom; its picture slides from
  the slime to the castle). **Page 3**: the splash; the crown falls into it from the dark above. A band at the top is
  left to SKIP. It ends as the reference does: the camera pushes in on the crowned slime and the screen glows to
  white (`_whiteOutColor`, `_whiteOut` 0.8 s), and the dive starts over the white.
- **A panel** (`IntroPanel`): a root at its slot (`CanvasGroup`, entrance) > `Art` (its shape, `intro_p{N}_shape`, a
  Mask not drawn) > `Picture` (the picture, its lights and light bits on it), then `Line` (its ink line,
  `intro_p{N}_line`, over the picture), then its effect and sticker bits, free to stick out of the panel. Once it has
  landed the Picture moves inside the shape over the hold, a camera inside the panel: it pushes in (`_push`, over
  twice the hold) and/or slides (`_scroll` px, over the hold: the road). The page itself stays still (`_drift` 0).
- **A beat per panel**, in story order: a new page clears the old, or the camera moves to the panel's shot
  (`_moveTime`: the opening close-up, the scroll down to the holy light, the end), the panel comes in (`_inTime`: Fade,
  Slide from the right, SlideLeft, Drop from above, Rise from below, Pop, Slam; `_tilt` degrees more than its slot,
  settling with an OutBack), and lands: its sound, a screen flash (its `_flash` colour; alpha 0 = none), its blur
  behind; its **lights** and **bits** start on their own delays. Over its `_hold` the camera pans to the beat's Pan
  (beat 1: from the slime close up out to the page). **Nothing shakes** (the project's rule): a strong moment is a
  flash, a burst, a sound, light.
  - **Lights** (`IntroLight`): `intro_glow` tinted in the prefab, on the Picture (inside the shape, moving with it),
    pulsing, or flickering for the torch. The art is flat, as in the reference: the glows are the panels' light.
  - **Bits** (`IntroBit`): a **Pop** (a sticker or effect) is hidden until it pops in (OutBack), or falls from `_drop`
    px and lands with one `_bump`; then it may drift (`_move` over `_moveTime`: a tear falls, smoke rises, sparkles
    fall through the light), breathe, turn (`_spin`) and fade out after `_life` (POW!, the impact star, the speed
    lines). A **Burst** (`Fx/ring_glow`, the light burst, the electric ring, and the **impact**: `Fx/square` over the
    whole shape, the panel going white as it lands, a manga impact frame) grows from `_from` while it fades out, once.
    The big bursts are many times a panel's size, so they flood the screen as the reference's explosions do.
  - The beats: 1 Fade, the camera opens close on the slime and pulls back to the page, a tear falls; 2 Slam, `hurt`,
    impact, an impact star and dust at the boot, POW! bursts over the panel's edge, the torch flickers; 3 SlideLeft,
    the dream glows, twinkles; 4 the camera scrolls down, Slam, `bell`, impact, a light burst floods the screen, gold
    flash, speed lines close in on the slime, rays turn in the cloud hole, sparkles fall down the beam, "!?" pops
    (`ui_popup`); 5 (page 2) SlideLeft, `heal`, the halo, twinkles; 6 Slide, `ui_upgrade`, impact, a light burst at
    the fingertip, a golden swirl turns round the slime, a ring and a turning sparkle; 7 Slam, `card_revealed`,
    impact, a cyan electric ring bursts over the page, three stars pop onto the cells (`place`), an electric ring keeps
    turning round the grid; 8 Rise, `wave`, the road slides by to the castle, its crown glints; 9 (page 3) Rise,
    impact, gold flash, speed lines, the crown falls on the slime's head (`evolve`) with an impact star, a light burst,
    a ring and rays turning behind it, twinkles; then the push-in and the white-out. About 29 s untouched.
- **The layout** (`IntroLayout` on `Pages`): empty RectTransforms under `Content` (anchored top-left, logical px of
  the view, so they are rects to drag in the Scene view): a slot per panel (its box and tilt), a shot per beat (fitted
  inside the view; the same rect again = the camera stays: `Page`), a pan per beat (optional: `Pan1` is `Page`) and
  `End`. `tools/mimic/intro/make_intro.py` computed them (and every light and bit) from the pictures; once in the
  prefab, the prefab is the truth.
- **Tools ▸ Mimic ▸ Intro ▸ Play Now** plays it from the menu in Play mode and fades back to the menu, no run.
  To see the real first launch: Edit ▸ Clear All PlayerPrefs, then Play. (The old comic's three layouts, Page /
  Webtoon / One Panel, and their menu went with it on 2026-12-16.)
- **Scaled time**, unlike the other overlays: it runs on the menu (never paused) and its first beat starts on the
  game's first frames, where an unscaled DOTween tick can be seconds long (the first-frame hitch).
- **Music** (2026-11-11, the user's call): `_music` (`bgm_intro`) plays from the first beat in place of the game's
  track, on the game's own music source (AudioManager's looping AudioSource, so the Music switch mutes it too); it
  fades out under the dive (`_musicOut`; Play Now: `_outTime`), and the game's track (`bgm_battle`) starts over as
  the run starts in the dark.
- **Art**: [art-and-audio.md](art-and-audio.md), "The intro comic". `IntroPrefabTests` checks the wiring.

### The old menu's UX (Items, page frame)

Taken from the deleted ColorTD menu (`git show 18efe2ed:Assets/_TDColor/...`: `UnitsPageUI`, `PageHeader`), drawn
with the FantasyHero pack (see "Look"). (The Talents page, its DRAW / DRAW X10 and its reveal, ported from the same
menu, went on 2026-12-15.)

- **Page frame.** A list page is a flat navy ground (no icon pattern), its title on a
  `Title_Ribbon_02_Purple` banner (the old `PageHeader`; the Encyclopedia's two pages have the Items | Enemies
  switch in its place), then the page body down to the tab bar.
- **Items, an album** (the Encyclopedia's Items page since 2026-11-04; cards since 2026-12-16, the old menu's Units
  page with UNLOCKED over TO BE UNLOCKED before). One grid (`Cards/Grid`, 3 columns of 204 x 280, gaps 14 x 16) in the
  demo's item order (chapter, then rarity), each item where it belongs, face up once gobbled and face down before
  ("Collectible cards" above). A face-up `ItemCard`: the best stars along the top (24), the item's picture alone
  (`ItemArt`, block off, 170 x 132) in the window, EVOLVED over the banner for an evolved item (whose card takes the
  evolution's name, `CollectionPage.NameAt`), the name (24, auto to 20) on the banner. Face down: the lock on the
  seal and the chapter it drops in on the banner. (`ItemArt`: two preserve-aspect Images, centred over one rect; each
  sprite is baked once, so each Image is turned on its own, its sides swapped on a quarter turn.) **Rarity is hidden since
  2026-11-09** (the user's call: items are not told apart by rarity for now): `CollectionPage._showRarity` is off,
  so a card has no rarity tag (only EVOLVED shows), and `ItemDialog` drops its rarity text from its `SubRow`. Tick it
  to bring them back (the rare / epic frame colours went with the cards); the page's order and the drop weights still
  go by rarity. The shadow of an item not found that still shows (an enemy's drops) is the sprite tinted pure black
  (2026-11-04): an Image tint multiplies, so any other colour lets the sprite's detail through. A card opens the big
  card (or first collects its coins: "Item rewards" above). Items have no level to buy: the old page's UPGRADE was
  left out on purpose (it would change the demo's balance).
- **The item card** (`Dialogs/Item`, `ItemDialog`; "Collectible cards" above for the card itself). Its front: the
  item on a soft glow (`Image_Glow_Circle_03`), its tags top left (`SubRow`: pills in their colours, 26), its best
  stars top right (`Best`, 30 on a dark pill). Its back (`Card/Back/Content`): the name, what it does (26, white with
  the dark rim), its key numbers as up to three `ItemStatBox`es on dark wells (icon + number over a label, 152 x 104):
  Damage or Heal / Shield, then Cooldown, then Armor, Coins per wave, or a booster's Damage / Speed boost; the Bomb,
  with none of these, shows its Blast damage (the spit). The numbers are the item's own at one star
  (`ItemDef.At(..., 1)`), before mutations and its neighbours' buffs. No "damage x1.85" a star any more
  (the user's call): only the two evolutions keep a row (`Evos/Evo0`, `Evo1`, `TierRow`: stars, "Evolves: name", its
  line), then where it drops. A row reached (the item's best star is at least its star) and one not reached look
  apart at a glance (the user's call, 2026-12-03: a row only dimmed read the same): reached, a lit purple fill in a
  3-px gold ring (`Border`, the fill's sprite 3 px bigger behind it), gold stars, the name in the evo style and a green
  check (`Mark/Check`); not reached, a dark fill (`TierRow._fillOff` `#0F5F64`, the well's teal), grey stars (`ItemIcon_Star_Disable`), grey name and line and a lock
  (`Mark/Lock`). Not owned yet: the card face down, "Drops in Chapter N" (or "Starting kit") on its banner. The
  dialog has its own `Dim` (first child, `#082326` at 0.3, no raycast: a tap still reaches the
  backdrop) over the dialogs' shared backdrop (0.975), which alone let the menu show through (the user's call,
  2026-12-03); together about 16 % of the menu's brightness is left (blending is linear; 0.97, about 10 %, was too
  dark). It was 0.92 over a 0.78 backdrop until the backdrop went near black (2026-12-15), the same 16 %.
- **The enemy card** (`Dialogs/Foe`, `FoeDialog`). Its front: the enemy, the BOSS tag (the page tile's, x1.5) top
  left for a boss. Its back: the name, `Sub` ("Killed N", the number gold), the four numbers in two rows of two
  (`Stats`, a grid of 236 x 84: `Hp`, `Attack`, `Speed`, `Armor`), each a dark well with an icon and the number (32,
  white) over a label (22, auto down to 20): `ItemIcon_Skill_Health`, the sword (`FoeDialog._attackIcon`; a healer's
  heal with `_healIcon`, the heart, "+15" over "healing / 2.4s"), `ItemIcon_Energy_Blue` for speed,
  `ItemIcon_Skill_Defense`. Then the trait lines (`FoeNotes`, 22) on dark wells, then `Drops`: "Drops" over a row of
  the items' pictures, each on its own well (70; the picture alone at x0.78; the shadow and "?" for an item not found
  yet). A boss's intro line is not shown (its traits say what it does). Not met yet: the card face down, "Appears in
  Chapter N" on its banner.
- **Enemies, the same cards** (2026-12-16; framed tiles before): `BookTile`s in 4 columns of 156 x 214 (gaps 10 x 12)
  under each chapter's title: the portrait (134 x 128) in the window, BOSS top left on a boss, the name on the banner
  (2 lines at most, auto to 20); not met yet, face down with a "?" on the seal (no BOSS tag: it would give away what is
  coming).

### Overlays and popups

- `UiOverlay` is the shared base: a dim layer, a centred 660-wide panel that sizes to its content,
  and a fade/pop on show.
- **Game over** (`GameOverOverlay`): **a basic popup with the slime on it since 2026-12-17** (the user's call, with a
  screenshot: "sửa luôn UX cho popup này", it read as the old game). Until then (2026-10-30 to 2026-12-17) it was the
  pack's `Play_Result_Victory` / `_Defeat` with no box (a crown ribbon emblem on gold rays, a REWARDS head over reward
  tiles that named themselves on a tap in a `TipBubble`, a STATS head over a 4 x 2 icon grid, an orange HOME), because a
  boxed popup "did not read as a result screen" (the user, 2026-10-30): the slime sitting on the box and the numbers
  counting up are what make this one read as a result. `GameOver/Panel` is a clone of the Confirm popup's panel, 620
  wide (padding 28 / 96 + 18 / 30, spacing 16), centred 84 below the middle (room for the slime over it), on an
  opaque dim (`#050D10` 0.97: at 96 % the fight still showed through, 2026-11-04). The box's own picture is its first
  child (`Bg`) so that `Glow` can draw under it. Top to bottom:
  - **the slime** (`Hero`, 336 x 210, its foot 18 px into the title band): `popup_slime_happy` on a win,
    `popup_slime_worried` on a loss (`_winSlime` / `_loseSlime`), on a soft breathing light under the box (`Glow`,
    `glow_torch` 560, `_winGlow` gold / `_loseGlow` grey-blue);
  - the title band, "Victory!" or "Defeated" (`_winTitle` / `_loseTitle`);
  - where the run ended on a dark pill (`Info`, `popup_well`, the text auto-sized 20-28): "Chapter 1 - Ancient Dungeon"
    on a win, "Chapter 1 - Wave 3/10" on a loss (" - Nightmare" after the chapter in Nightmare);
  - what it earned, as **labelled rows** (no tap needed to say what a tile is): `Coins` (a dark row, the coin 72 and
    "+81" in gold, Nunito Black 58), and `Nightmare` ("Nightmare unlocked!" by the skull, purple) when this win opened
    Nightmare (`RunManager.AnnouncesHard`). A chapter opened by this run gets no row (2026-12-07: the fight's toast
    says it);
  - the run's numbers in a dark card (`Stats`, a two-column grid of 255 x 48 rows): the icon, the name (24, muted) and
    the number on the right (Nunito Black 30). In `_statValues` order: Kills, Looted (`RunStats.Eaten`, the dropped
    items picked up; `ItemIcon_Bag`), Damage (`RunStats.Dmg`, auto-size 20-30; `ItemIcon_Skill_Damage`), Bosses,
    Merges, Evolves, Stolen, Lost. Until 2026-12-17 the second and third were the Mimic's "Gobbled" (meat) and
    "Spits" (0 since spitting went);
  - **Home** (`Buttons/Home`, a lime pill 380 wide), alone (2026-11-05, the user's call; MENU / PLAY AGAIN are gone),
    there from the start (2026-12-03, the user's call: it no longer waits 2 s). The x2 COINS button went with the ads.
  On show (once per show, not on every `Refresh`) the slime lands from x0.5 (`_heroFrom`, OutBack over `_popTime`
  0.35 s), its light breathes (x1.08 over `_glowBreathe` 1.6 s), and the coins and then each number count up from 0
  (`_countTime` 0.8 s, the coins `_countDelay` 0.25 s in, each number `_statStep` 0.05 s after the one before). Its
  sound is the run's own `win` / `lose`.
- **Reward** (`RewardOverlay`): **a basic popup since 2026-12-16** (the user's call: "Ui roguelike đang lỗi", then "đổi
  UI là phải đổi cả UX cho khác game cũ"; from 2026-11-02 it was the pack's `Play_Choice_Skill`, three `FlagFrame_01`
  flags side by side, whose narrow tag broke "MUTATION" in two and whose white text on the yellow MERGE flag did not
  read). `Reward/Panel` is a clone of the Confirm popup's panel, 660 wide (padding 24 / 96 + 18 / 30, spacing 16), centred,
  **with no box since 2026-12-17** (the user's call: "không cần frame to đùng phía sau"; the box's image, its three skin
  layers and the title band's image are gone, so the rows sit on the dim): the title ("Pick a reward!", Nunito Black
  `OutlineDark` 52, still in the 96-high `Head`; the Mimic's "Burp... so full!" until 2026-12-17), what the wave gave on a dark pill (`Info/Pill`, `popup_well`; `_sub`: "Wave 1
  cleared! +1 belly cell, +10% HP", 26), then `Cards`, a vertical layout of the three cards as **wide rows** (612 x 150,
  spacing 16; a set of fewer than three just shows fewer rows), and the eye under them. The dim is `#050D10` at 0.9.
  A card (`RewardCardView`): `Body/Card` (`draft_card_<kind>`: a dark face inside a rim in the kind's colour), `Slot` at
  the left (`draft_slot_<kind>`, a jelly square 118, the icon 92 on it, an item's stars 36 or a mutation's level gems or
  "Lv N" on its foot), the name (Nunito Black 32, auto down to 22, one line) and what it does (ExtraBold 24, auto down to
  20, up to three lines) on the dark face at the right, and the kind's pill (`Tag`, `draft_tag_<kind>`, 36 high, sized to
  its word, no wrap) on the card's top edge at the right. **Coloured by kind** (`RewardCardView._item / _mutation /
  _owned`, each a card, slot and tag sprite; the user's call, 2026-11-11): ITEM green, MUTATION blue, and an item card
  with a twin in the belly (`RewardCard.Owned`: an owned copy, or a new item that happens to match one) is a MERGE card
  in orange; taken, it merges at once. No twin, it says ITEM (bug 54, 2026-11-12). The sprites are drawn by
  `tools/mimic/skin/build_skin.py` (`draft_*` in `CUSTOM`). No item shape cells: they read as stray squares (the user's
  call). `Rules > Reward.ItemCards` is 1 (one item card, two mutation cards; see [designer.md](designer.md)).
  **A tap on a card takes it** (the pack's select-then-confirm was tried and dropped, the user's call); the card shrinks
  while pressed (`UiPress`) and pops in when dealt. An item card's item then **flies out of the card's picture** onto
  the shelf under the belly as the overlay goes (2026-12-09, the user's call; `_frame` is `UIRoot/ToastFrame`, read to
  turn the picture's place into logical px; see [belly-and-input.md](belly-and-input.md) "A reward card's item flies
  in"). Each set is dealt once (`RunManager.DealCount`); REROLL and GET ALL went with the ads on 2026-12-15.
  **The eye** (`Panel/Peek`, 2026-11-12, the user's call: Route Raid's "eye", to look the board over before picking): a
  round teal button (`menu_round`, 100) 18 px under the panel with the white `Pictoicon_View`. It is a `PeekButton`, not
  a Button: **held**, the overlay's group (dim, panel, cards) fades to nothing over `_peekFade` 0.18 s and stops taking
  taps (`interactable` off; the dim still swallows them), so the belly, the field and the HUD show; let go (or the
  finger slides off and lifts, or the overlay goes) and it fades back. The eye keeps showing: its own `CanvasGroup`
  ignores the overlay's. It sinks to 0.88 while held.
- **Pause** (`PauseOverlay`): **a basic popup since 2026-12-16** (the user's call, same day as the reward's; from
  2026-11-05 it was a bare full-screen layout after a reference: a big title, the mutations, three icon-only plates and
  a big arrow). `Pause/Panel` is a clone of the Confirm popup's panel, 600 wide, centred, on a `#050D10` 0.94 dim. Top
  to bottom:
  - the title band "Paused" and its red X (`Close`, a clone of Settings'): the X **resumes**, as Resume does;
  - where the run is on a dark pill (`Info/Pill/Text`, `_info`): "Chapter 1   Wave 2/10" (" Nightmare" after the
    chapter in Nightmare), worded as the resume popup's;
  - `Mutations`, a dark card (`popup_well`): the head "Mutations", `Grid` (5 columns of 96 x 124, centred), `Empty`
    ("None yet", when the run has none) and `Detail` (the name in yellow, the description). One `MutationTile` per
    mutation with a level above 0, in the data's order (`Grid/Tile` is the template): the `mut_*` icon on its frame,
    its level as the reward card's gems under it (a slot per level up to `Max`, "Lv N" when `Max` is over four: Nap).
    Nothing is picked on open; a tap rings a tile (yellow, `Selected`) and shows its name and line in `Detail`, a
    second tap hides them. A run takes at most 9 rewards (one per wave but the last), so the grid never passes two rows;
  - two labelled switch rows cloned from Settings (`UiSwitch`, 92 high): **Sound** (all sound: `SfxOn` and `MusicOn` go
    off and on together and the music mutes at once, 2026-11-20 feedback; it reads on while either is on, Settings
    still keeps them apart) and **Vibration** (`GameSettings.HapticOn`);
  - `Buttons`: **Quit** (red, left) and **Resume** (lime, 1.35x, right: the answer the game hopes for, as in every
    basic popup). Quit drops the run (back to the menu, nothing is left to continue: the user's call, 2026-11-05;
    `RunManager.Quit` clears `File.Run`; coins were paid wave by wave) and **asks first** (2026-11-12,
    feedback): the `ConfirmDialog` ("Quit?" over the worried slime, "Your current progress will be lost.", a red Quit
    left of a green Cancel) opens over the pause (`Dialogs` sits after `Pause` in UIRoot); Cancel or a tap outside
    closes it and the game stays paused, Esc resumes and drops it (`UIManager.OnPause`).
- `UiDialogs` is the popup layer: one dialog at a time, tap outside to close (not a modal one: the resume
  popup), and an optional callback when it closes. Leaving the menu closes any popup without
  running its callback. Its `Backdrop` is near black (`#050D10` at 0.975, about 19 % of the menu's brightness
  left in linear blending; 0.78 teal until 2026-12-15, when the menu read too clearly behind a popup).
- **Basic popups** (2026-12-15, the user's call: "fix the UX / UI of the basic popups"; laid out after a concept drawn
  with gpt-image in the slime skin, `GPTImage/ui_popup/img_pop_settings|quit|resume.png`): **Confirm**, **Resume**,
  **Settings** (and **Level**, until it went with the account level on 2026-12-16) share one look. Every piece is the skin's (`tools/mimic/skin/build_skin.py`, the `popup_*`
  entries of `CUSTOM` and `PICTURES`):
  - the **panel** 600 wide, the box's layers kept, its face a brighter teal `#19ADA6` (rim `#6ADCD4`) than the
    menu's chrome, so it stands out; padding 96 + 14-22 on top, 28 at the sides, 30 below;
  - a **title band** across its top (`Panel/Head`, ignore-layout, 96 high, `popup_head`: the box's own corners and
    outline, a darker teal `#0F7276`, a light rim and a gloss at the top left, closed by an outline-coloured line). The
    title moved into it (the dialogs' `_title` references are unchanged): Nunito Black 52 auto-sized down to 30, white
    on the dark rim, 84 px clear of a side with the X;
  - the **X** (`popup_close` red jelly disc 72 + `popup_x` white cross), centred 40 in and 26 down from the top-right
    corner, sticking out of the band; every other popup's X (Chests, Foe, Item) wears the same two sprites at
    its own size;
  - a **picture** under the band where there is a question: the slime, worried for a danger confirm
    (`popup_slime_worried`, with a sweat drop), happy otherwise and on the resume (`popup_slime_happy`); 140 high.
    Painted with gpt-image (preset `ui_slime`, cut from the concept and redrawn on transparent), installed with
    `build_skin.py --picture`;
  - body text Nunito ExtraBold 30 white on the dark rim, info and rows on **dark inset cards** (`popup_well`);
  - **chunky pill buttons**, 92 high, labels Nunito Black 40: `popup_btn_red` (Quit, Abandon), `popup_btn_green`
    (Cancel), `popup_btn_lime` (Continue, a plain OK). **The answer the game hopes for is on the right**: a danger
    confirm puts its red OK left of Cancel, a plain one its lime OK right of it (`ConfirmDialog.Show` moves `Ok`);
    the buttons share the row by their flexible width (same base width), the resume's Continue 1.35x.
  (The Level popup, a fourth basic popup, went with the account level on 2026-12-16.)
  The run's reward draft and pause share this look too (2026-12-16, above; the draft lost its box and band on
  2026-12-17 and keeps the title, pill and rows), and the Encyclopedia's
  big cards borrow its X and dark wells ("Collectible cards"). The chapter chests and the game over joined them on
  2026-12-17 (above), and the HUD's new-item popup (`HudNewItem`, [hud-and-scene.md](hud-and-scene.md)) is one too,
  as is the item info card a held item shows in a run (the same day; world sprites, its own `info_*` skin pieces:
  [belly-and-input.md](belly-and-input.md) "The item info card").
  The other content popups (Rune, Rewards) keep their own layout and the menu-teal box.
- **Every tween** is `SetUpdate(true)` (MimicGameManager sets `Time.timeScale = 0` while paused) and
  `SetLink(gameObject)`.

### Motion

Added on 2026-11-04 (the user's call: "animation for the UIs, the main menu above all"). Every number is on the
prefab.

- **Pieces coming in** (`Common/UiEnter`, on the piece itself): it slides in from `_offset` and / or grows from
  `_fromScale` after `_delay` (`_time`, `_ease`). A slid piece must not be placed by a layout group (its rest is
  read once, from the prefab); a layout child only grows, about its middle (their pivots were moved to the middle
  with their places kept). `Play` hides it at its start at once and starts the motion on the next frame with an
  unscaled delta under 0.1 s: a tween built in the first frames after a load gets that long tick in one go. Hidden
  mid-way (`OnDisable`), it goes back to rest.
  - Menu opening (`MenuScreen._enter`): the top bar drops in (from +110), the tab bar rises (from −140, 0.05 s
    later), both 0.4 s OutCubic.
  - Each time a page shows (`MenuPage._enter`, after its first Refresh, `MenuPage.Enter`): Play: Mode, Kicker,
    Name, Chests, Start grow from nothing, 0.08 / 0.14 / 0.18 / 0.26 / 0.34 s in, OutBack; the list pages: the
    header ribbon.
  - The Encyclopedia: its switch grows in as the page shows (as the list pages' ribbons), then the shown half's
    cards cascade (`MenuPage.OnEnter`). Collect All pops as it comes on (`CollectionPage._popTime` 0.28 s).
- **Cards one by one** (`MenuPage.Cascade`, each list page lists its shown cards: tiles, item cards): each grows from nothing (`UiTween.Pop`, OutBack) over `_cascadeTime` 0.28 s, `_cascadeStep` 0.03 s
  apart, the first `_cascadeMax` 15 only.
- **Tab switch**: the page slides in from `MenuScreen._pageSlide` 48 px on the old tab's side over `_pageSlideTime`
  0.28 s, while it fades in.
- **Chapter carousel** (`PlayPage.SlideIn`): the picture left (`SceneOld`, a copy of `Scene`, shown only while it
  slides) goes out to the side the finger went while the new one comes in from the other, `_slide` 720 px over
  `_slideTime` 0.38 s OutCubic, behind the teeth; the locked dim and the lock box come with the new one
  (`_slideWith`); the kicker and the name pop again (`_titleEnter`). A `RectMask2D` on `PlayPage` keeps the pictures
  inside the frame on wide screens.
- **PLAY streak** (`Start/Shine`, `UiLoop` kind `Sweep`): `Image_Glow_Oval_01` white 55 %, 230x54 tilted
  70°, crosses the button (x −300 → +300) in 0.75 s every 3.2 s, clipped by a `RectMask2D` on `Start`; not on LOCKED.
- **Coins** (`MenuTopBar`): a total that changes while the menu is up (a chest, an Encyclopedia reward) counts to the new
  one over `_countTime` 0.6 s while the coin punches (`_coinPunch` 0.35); the menu opening shows it as it is.
- **Pops as things come on** (`UiTween.Pop`): a tab badge (`MenuTab._badgeTime` 0.3 s), the selected tab's label
  (0.24 s), the Play page's chest badge
  and the lit mode plate (from 0.8) on a switch (`PlayPage._popTime` 0.28 s).
- **Reward deal** (`RewardOverlay`): a new set (the overlay showing) pops in card by card: each card's
  `Body` (the root keeps its slot and its tap) from nothing, `_dealDelay` 0.1 s, `_dealStep` 0.09 s apart, over
  `_dealTime` 0.34 s. A picked item card's item flies from the card into its place (0.6 s, a bow, a pop as it lands;
  [belly-and-input.md](belly-and-input.md)).
- Already there before: the popups' fade and pop (`UiDialogs`, `UiOverlay`), the tab's raise, `UiPress`, the
  chest bob and OPEN pulse (`UiLoop`), the coin burst, the game-over slime and count-up, the PLAY
  dive, the menu toast.

## Layout

The menu pages and the toast sit in a 720-wide frame placed by `FrameRect` (Core / FX / Utils), the same
frame as the battle view, so the demo's CSS pixel values work as they are. **The menu's frame is
stretched** (`FrameRect._stretched`): its top is the battle frame's, its bottom is the top of the tab
bar (`_bottomGap` 110, the `TabBar` height), so on screens taller than 9:16 the pages grow instead of leaving a band. Lay
page content out from the top; anything bottom-anchored (the list scroll views)
sits on the tab bar, and Play's lower area fills the height down to it (see "Play tab layout"). **The tab bar is not in that frame:** it hangs off the `Menu`
root, on the screen bottom. The toast's frame (`ToastFrame`) is stretched too, with `_bottomGap` 0 (down to the
screen bottom), and the toast is anchored on its centre, so it shows in the middle of the screen (the user's call,
2026-11-06; it was under the top bar). Its text is 34 (2026-11-10, the user's call: bigger, clearer motion): it
comes up `_slide` 36 from below while growing from `_popFrom` 0.5 (`_popTime` 0.35 s, OutBack) and fading in
(`_fadeTime` 0.18 s); a bad toast (red edge) then shakes sideways (`_shake` 16 px, `_shakeTime` 0.4 s); it holds
`_hold` 2.2 s and leaves upward, fading. Overlays and popups are centred on the whole screen.

Lists are built from one inactive template child per list (`UiRows<T>`). Rows are cloned when first
needed and only hidden after that. This covers tiles, item cards, chest rows, chips, pips, reward
cards, gain chips and trait lines.

## Look

The UI was a **reskin onto Layer Lab GUI Pro-FantasyHero** (2026-10-30, the user's call), and since
2026-12-15 it wears our own **"Slime jelly" skin** (the user's call, with the move to a Slime hero; concept
`GPTImage/ui_concept/img_sl2_stage.png`, kept as the gpt-image reference `.claude/gpt-image/refs/ui_slime/`):
flat rounded jelly shapes, a thin dark outline `#12303A`, one soft highlight along the top, a darker lip along
the bottom, no ornaments; teal chrome, mint for "selected", lime for the main button. The layout, the prefab
structure and the scripts did not change: every pack chrome sprite the UI used has a redrawn twin of the same
size and 9-slice border, `Art/Ui/Skin/skin_<pack name>.png`, and the references were switched to it.

- **How the skin is made** (`tools/mimic/skin/`): `build_skin.py` draws the chrome in code (its `SPEC` table:
  pack sprite → shape and colour), at 2x the pack's pixels and imported at PPU 200, so a piece draws at the pack
  sprite's size with sharper edges; `PAINTED` lists the illustrated pieces drawn with gpt-image (preset
  `ui_slime`: the result banners, the tutorial hand), installed with `--install`. Each skin sprite's GUID is
  derived from its pack name, so a rebuild keeps every reference. `swap_refs.py` points the game's YAML under
  `Assets/_Mimic` at the skin (`--revert` points it back at the pack); `recolor.py` turned the navy tints teal.
  The skin's `.meta` is the source of its import settings: `MimicArtPostprocessor` leaves `Ui/Skin/` out of
  `art_pivots.json`, and `TextureOverrides` ships it as drawn (no downsizing).
- **The layers stay.** Pieces the prefabs tint (`Bg`, `SkinBorder`, `SkinInner`) are white in the skin, so the
  prefab tints still colour them; coloured pieces (buttons by colour, tabs, switch, badges, flags, medals,
  stars, the gem) carry their colour. The pack's ornaments (`SkinDeco` side notches, the popup's corner diamonds
  and `SkinTop` diamond, deco lines) are empty sprites in the skin: the objects stay, they draw nothing.
- **Second pass: the concept's own rules** (2026-12-15, the user: the first pass did not look like the approved
  picture). Measured on the concept: every piece has a **3.3 px dark outline** (`#12303A`), a **light rim** inside it
  along the top, buttons a **pale top band, a darker lip and a gloss** at the top left, and **all text is white
  Nunito with a dark outline and a small drop shadow**.
  - Widths are canvas px, not sprite px: `build_skin.py` reads, for each pack sprite, the median
    `pixelsPerUnitMultiplier` of the Images that show it (`instance_muls`; pack width / rect width for a Simple one;
    `CODE_SET_MULS` for a sprite only code swaps in), so the outline comes out 3.3 px wherever it is drawn. A
    prefab change to a multiplier wants a rebuild.
  - A frame's **Border layer is now the outline** (a ring 3.3 px wide) and `restyle.py` tints every teal Border
    layer `#12303A`; other tints (a yellow selection ring) stay. **InnerBorder layers are the top rim** (white,
    fading down the sides, tinted as before).
  - `restyle.py` also moved the fonts (Afacad Flux → Nunito ExtraBold, Germania One → Nunito Black, see "Where things
    are") and turned the titles' yellow and cream white. Every text in a button is Nunito Black `_OutlineDark`
    white, a pictogram on a button `#12303A`; popup faces `#1D7F81` (the concept's bar teal, was `#216971`).
  - **No orange** (not in the concept's palette): GameOver's Home is lime (`popup_btn_lime` since 2026-12-17). (Pause's lime Resume and mint
    toggle plates went on 2026-12-16, when the pause became a basic popup.)
- **Button colours** keep their pack names: `_Yellow` is the lime main button, `_Green` a mint green
  (`#35C98F`), `_Mint` aqua, `_Gary` / `_Gray` grey (disabled only), the rest as named. Button labels are white
  with the dark outline (the dark green `#2D5711` label went with the second pass).
- **The fight's own pieces are not pack twins** (2026-12-15, the third-person fight): the slime, its jelly board and
  slots, and the teal tray / shelf / stats strip are `Art/Slime/`, painted with gpt-image (preset `fight_slime`) and cut
  by `tools/mimic/slime/build_slime.py` ([art-and-audio.md](art-and-audio.md) "The slime fight's sprites"). The HUD's
  top bar is two rows of the skin's `menu_bar` pills and `menu_round` buttons ([hud-and-scene.md](hud-and-scene.md)).
- **Kept from the pack:** the white lines and glows that take any tint (`Title_LineTopBottom_03_Line`,
  `ToastMessage_01_Line`, `ItemFrame_Square_02_White_Glow` / `_Gradient`, `BaseFrame_Border_Rectangle_H60_InnerGlow`,
  the `Demo_Image` rays and glows) and the white pictograms (see "Icons" below).

The pack is laid out for a 1080-wide canvas; ours is 720, so its 9-slices run at `pixelsPerUnitMultiplier` 1.5
(corners at 2/3) and its prefab sizes scale by 2/3. A thinner piece raises the multiplier to keep its border
inside. The table below names the pack sprite each piece was built on; the skin's twin is `skin_<that name>`.

| Piece | Pack art (`ResourcesData/Sptites/`), drawn by its `skin_` twin |
|---|---|
| Game over | `Title_Result_Victory` / `_Defeat`, `Image_Glow_Circle_03`, `Effect_Lihgt_02`, `Title_LineDivider_03_*`; tiles `ItemFrame_Square_02_White_*` + `Label_Grade_TaperedRight_01_*` (no panel box; see "Overlays and popups") |
| Wave preview (HUD, prep) | `Title_LineTopBottom_03_Bg` / `_Line` / `_CenterBg_Navy` + `_CenterIcon_1` (boss: `_CenterBg_Red` + `_CenterIcon_2`), the pack's `Play_UI_Action` wave title, no box ([hud-and-scene.md](hud-and-scene.md)) |
| Panels (overlays, dialogs) | `Popup_Box_Bg` `#2B2242` + `SkinDeco` (`Popup_Box_Deco1`), `SkinInner`, `SkinBorder`, `SkinTop` (the diamond) as ignore-layout children |
| Basic popups (Confirm, Resume, Settings) | the skin's own `popup_head` title band, `popup_well` cards, `popup_btn_red` / `_green` / `_lime` pills and the slime pictures (see "Basic popups") on the box above |
| Close | the skin's own `popup_close` + `popup_x` (2026-12-15; the pack's `Button_Convex_Circle_02_Red` + `Icon_Close_02` before) |
| Buttons | `Button_01_Mian_s_Bg_*` under 80 px, `_l_Bg_*` above; `SkinDeco` child = the side notches, white 50 % so a script's sprite swap keeps it right. **Grey means disabled** (2026-11-12, the user's call): a grey plate only for a button that is off, locked or has nothing to do (a locked chapter, a switched-off toggle), never for a live one such as Cancel (green) |
| Secondary rows (Show other cards, the chest popup's `Idle` pill) | `Button_Border_Rectangle_H35_White_Bg` + `_Border` |
| Pause | a basic popup (2026-12-16): `popup_*` panel pieces, Settings' switch rows, `popup_btn_red` / `_lime` (see "Overlays and popups") |
| List rows, blurb, chest popup rows | `ListFrame_01_Bg` / `_Border` (+ `SkinInner` white 12 %) on the old `Fill` / `Ring` |
| Reward cards | rows (2026-12-16): `draft_card_*` / `draft_slot_*` / `draft_tag_*` (green, blue, orange; `build_skin.py` `CUSTOM`), `Grade_Star` / `Grade_Gem_Bg` + `Grade_Gem_Purple` |
| Encyclopedia cards (items, enemies) | `card_frame`, `card_window`, `card_banner`, `card_back` (the skin's own, 2026-12-16) |
| Filter chips | `Tab_Middle_02_Bg` / `_Border` |
| Tags (NEW, rarity, BOSS, NIGHTMARE), name pills | `Label_Grade_Rectangle_01`, `Label_Grade_Tapered_01` / `_02` |
| Tab bar | the skin's own `menu_tabbar` panel + `menu_tab_on` tile (see "Play tab: the stage"; the pack's flush `Tab_BottomFlush_01` tabs are no longer used there) |
| Top bar | one `menu_bar` pill (see "Play tab: the stage"); the pack's `ResourceBar_01_White_Bg` pills are gone from it |
| Page titles, section ribbons | `Title_Ribbon_02_Purple` |
| Bars | thin: `Slider_Wave_01_bg` / `_border`; thick: `Slider_Border_Tapered_01_Bg` / `_Fill_*` / `_Border` (`SkinBorder` over the fill). The fill sits in a `Clip` child (the track sprite with a `Mask`, graphic hidden), as the pack's `Bg_Mask`: the fill's square left end must be cut to the tapered cap or it pokes out of it. The clip is inset 3 / 2 px (sides / top-bottom) inside the border ring: the stencil counts the track's soft outer edge as inside, so a full-size clip still bleeds fill past the outline. Border, text and ticks stay outside the clip |
| Switch | the pack's `Switch_01` at x0.6: `Switch_01_Bg`, then an `ON` face (`Switch_01_Fill_On_Green`, "ON", knob right) and an `OFF` face (`Switch_01_Fill_Off` dark, "OFF", knob left). `UiSwitch` shows one face and slides its knob in from the other side; the knob is the face's last child so it covers the word while it slides |
| Chapter chests | `Icon_Chest/128/Chest_Wood`, `Chest_Gold_Effect` (ready), `Chest_Wood_Open` |
| Page grounds | flat navy (`#2A2342`, Play `#241D3A`), no pattern (the pack's icon pattern was dropped as clutter) |

- **Icons.** `IconCatalog`'s `ui_*` keys point at the pack (`MimicCatalogBuilder.PackIcons`, which
  **Tools ▸ Mimic ▸ Build Catalogs** keeps), or at a pack icon's slime-skin twin when there is one (`SkinOr`).
  The skin (2026-12-15) repainted the pack's illustrated UI icons with gpt-image in the flat jelly style (chests,
  coin, crowns, bag, swords, book, cards, scroll, skulls, shield, heart, timer, ticket, gift, medal, trophy...;
  `build_skin.py` `PAINTED`, one painting per subject installed into each size the pack ships) and turned the
  lavender ones (arrows, back, home, locks, gear, trash, help) teal in code (`RECOLOR`). The white pictograms
  (`Pictoicon_*`), the green check and the pale cross stay the pack's. The emoji the pack has no match for stay baked: dice,
  lips, lost, pause, rotate, sick, spit, stolen, tap, unlock, xp, yum. The HUD's pause button draws two
  bars (`Pause/Icon/BarL`, `BarR`) instead of the pause emoji.
- **Dims are blended in linear space** (the project is Linear): a black layer at alpha 0.9 still leaves
  the fight at about a third of its brightness, which reads as a weak dim. Even 0.96 leaves the bright
  parts of the fight visible, so the game-over dim is near opaque (0.97); a dim under an
  opaque popup can stay lighter. A preview over a flat
  colour hides this: check a dim over a busy picture.
- **Colours** (2026-12-15, the slime skin; `recolor.py` moved every navy / lavender tint of the pack to teal,
  saturated purples kept): grounds and panels teal `#184449` / `#1D7F81` / `#38919B`, outline `#12303A`, text
  white / pale teal `#DDF3F2` / muted `#ABD0CE` / dim `#90B4B2`, titles white (were yellow `#FBDB3F` until the
  second pass). Before the skin: navy `#1A1629` / `#2B2242` / `#3E345C`,
  outline `#151428`, lavender `#DDD4F3` / `#A99BD0` / `#8C80B4`.
- **The Play page's top band** (`PlayPage/TopBand`) covers the chapter picture's baked wood strip with
  the HUD's navy top bar, so the menu and the fight share one top bar; on the menu it is taller and holds the
  mode row too.
- **No colour in runtime code.** Every colour a script switches between is a serialized field on the
  prefab: tab on/off/locked, tile frames by rarity / boss / unknown, button sprites by state.
- Text is ASCII; icons are Images (`StarRow` for stars, `IconCatalog` for every emoji the demo puts
  in text). A highlight inside a sentence is a style tag, e.g. `UiFormat.Hi("Level 3")`.
- **Little text, big text** (2026-10-30, the user's call: the menu read as too wordy and too small).
  One short line per idea, no hint lines that repeat what the art shows, details one tap away (a
  popup) or in the unlock news. Sizes on the 720 canvas: body and popup text 22-24, row titles 24,
  tab labels 30 (auto-sized down to fit, never under 22), the Items | Enemies switch 22,
  tags (NEW, BOSS, rarity) 16-18, auto-sized names never under 16 (both 20 since 2026-12-03, "Nothing under 20 px"
  below). Raised again on 2026-11-10 (the user: "many
  texts are a bit small"): every popup line (item star rows and foot, enemy traits and foot, level / news /
  confirm text) 24, stat labels under a number (enemy popup) 22, the game over's stat names 24, reward card descriptions 20-24 (24 fits
  every text), the bestiary names 18-24, the HUD boss bar 24; in the belly, the
  item info card's description 24 (22 at the least). An enemy card is portrait + name (+ BOSS, the red "!"; the kill count is on the big card's back); the big card shows its drops' pictures,
  the item popup its chapter.
- **Nothing under 20 px** (2026-12-03, the user's call: "many texts are too small, hard to read"; "the minimum must
  be 20"). On the 720 canvas a px is about 0.55 pt on a phone, so 16-18 was under the platforms' own floor (iOS
  11 pt, Android 12 sp = 20-21 px). The rule, measured as px on the 720 canvas after every parent scale (Settings
  x1.2; world text at 100 px a unit, TMP 3D font size 10 = one unit):
  - every text at least 20, and an auto-sized text's **min** at least 20 too;
  - tags and badges (NEW, BOSS, rarity, counts) 20; labels that were 20-23 (stat labels under a number,
    Lv, Wave n / OPEN in the chests, the CHAPTER kicker, card names, the HUD's evolve lines
    and wave counts, the belly's stat tip) 24;
  - floats over the field (`FieldLabels`) at least 27, since a far foe draws them at x0.75, and at least 20 in
    the mouth band and the belly (blocked 20).
  To make the longest real names fit at their min, the Encyclopedia item card's name is 188 wide (since 2026-12-16 on
  the card's banner, auto down to 20: "Chronomancer's Watch" needs 187). A new or changed text keeps to this; check its longest real
  string at its min size.

## Editing

The prefab is the source of truth: edit it in prefab mode, never as overrides on the scene instance (they
also break when objects move). A new list row is a change to its template child. **Tools ▸ Mimic ▸ Art
Tables ▸ Refresh UiArt** refills the sprite table after a re-bake adds chapters (items: Refresh Belly Art). The builder that
first scaffolded the prefab (and the stretched frame, the page fade) was retired on
2026-10-29; its code is in git before that date if a part ever has to be made again.

## Translation notes

The demo's Vietnamese UI text was translated here. Content strings (names, descriptions, blurbs,
wave names) come from the data assets (`tools/mimic/strings_en.json`). A few words were chosen on
purpose: "Nightmare" (Ac Mong), "Chapter Chests" (Ruong Chang), "Enemies" (So Quai; "Bestiary" until
2026-11-04), "Encyclopedia" (Tu Dien), "Items" (Bao Vat), "Quests" (Nhiem Vu), "Pick a reward!" (reward title; "Burp... so full!" until 2026-12-17),
"VICTORY" / "DEFEATED" (win / lose; "CHAPTER GOBBLED!" / "GUTTED..." until 2026-11-04).
