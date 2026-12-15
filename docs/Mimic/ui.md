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
| Art | **Our "Slime jelly" skin** (`Art/Ui/Skin/`, 2026-12-15, see "Look"): every frame, button, tab, ribbon, bar, built on the **Layer Lab GUI Pro-FantasyHero** pieces (`Assets/Layer Lab/GUI Pro-FantasyHero/`, third-party, never edited), which still give the chests and most `ui_*` icons. Ours: `Art/Icons/` (content icons + the `ui_*` emoji the pack has no match for), `Art/Menu/` (chapter pictures, jaws), `Art/Intro/` (the intro comic, cut by `tools/mimic/intro/cut_intro.py`) |
| Tables | `Prefabs/UI/UiArt.asset` (chapter pictures; the item blocks and pictures through the belly's `BellyArt`), `Data/IconCatalog.asset` and `Data/MimicPalette.asset` (shared) |
| Text styles | `Prefabs/UI/MimicTextStyles.asset`: `<style=hi>` yellow `#FBDB3F`, `<style=good>` green, `<style=evo>` lilac |
| Fonts | The pack's TMP fonts (`ResourcesData/Fonts/`): Germania One `SDF_OutlineDark` (titles, headers, big numbers), Afacad Flux ExtraBold `SDF_OutlineDark` (light labels on dark), Afacad Flux ExtraBold `SDF` (body, dark labels on light buttons). Each outline is its own font asset, not a material preset. `TMP Settings` default = Afacad Flux |

## How it runs

`UIManager` (the old game's UIManager hub) sits on the prefab root together with the **meta managers**
(old UIRoot style, wired inside the prefab):

| Manager | Owns |
|---|---|
| `SaveManager` | the one `SaveFile` (JSON in PlayerPrefs via `SaveStore`), loaded on first use; `Write` |
| `WalletManager` | coins (named apart from the legacy `MyAssets` CoinsManager that AdsManager uses) |
| `AccountManager` | level, XP, the Enemies' unlock level (`EnemiesLevel` / `EnemiesOpen`), the unlock news queue |
| `TalentManager` | the talent draw path (`NextDraw`, `TryDraw`; X10: `NextDraws`, `TryDrawMany`), levels, the run's `TalentEffects` |
| `ChapterManager` | bests per chapter and mode, unlocks, chapters beaten (`Beaten`, `QuestsOpen`), Nightmare, wave / win rewards, the selected chapter, run count |
| `ChestManager` | chapter chests (`StateOf`, `TryOpen`) |
| `QuestManager` | lifetime counters (`Stat`, `Bump`) and the daily quests (`ClaimAll`, `OpenAllChests`; see "Daily quests") |
| `CollectionManager` | the Encyclopedia's records: foes met, items' best star, their rewards (items: `ItemStarsUnpaid`, `CollectItem`, `CollectAllItems`; foes: `FoeUnpaid`, `CollectFoe`, `CollectAllFoes`) |
| `EquipmentManager` | the bridge to the Imba Equipment module (see "Equipment") |
| `DailyLoginManager` | the Daily Login week (`IsOpen`, `CurrentDay`, `CanClaim`, `TryClaim`; see "Daily Login") and the app launch count (`MetaSave.Sessions`) |
| `AfkManager` | AFK rewards: the pile since the last claim (`Minutes`, `Coins`, `Xp`, `Items`, `Claim`; see "AFK rewards") |

The root also holds `TutorialManager`, the first-run guide, which draws on `UIRoot/Tutorial` (its own canvas, sorted
above the popups): see [tutorial.md](tutorial.md).

A player action on a manager saves at once and raises that manager's `Changed`; what a run pays in (coins,
XP, stats, bests) only changes the document, and the run saves itself through `MimicGameManager`. `UIManager`
listens to every manager's `Changed` and redraws the open menu.

`UIManager` has one scene reference, `_game` (MimicGameManager), and `MimicGameManager` has `_ui` back (both wired on
the scene instances). In `Start` (after `MimicGameManager.Awake` has built the run) it builds a
`UiContext` (game, managers, icons, art, palette, popups, toast), initialises every part, and follows the
game:

- `MimicGameManager.StateChanged` drives `Sync`: phase Menu opens the menu (not while a new player's intro
  plays), Reward shows the cards, Over shows the result panel. This is the demo's `UI.syncState`.
- `MimicGameManager.PauseChanged` shows or hides the pause panel.

Run actions are `MimicGameManager` calls (`StartRun`, `ContinueRun`, `PickReward`, `Reroll`, `QuitToMenu`,
`PlayAgain`, `Resume`); meta actions go straight to the manager, as the old menu called
`TalentManager.TryDraw` (`Ctx.Talents.TryDraw`, `Ctx.Chests.TryOpen`, `Ctx.Quests.ClaimAll`,
`Ctx.Chapters.Select`, `Ctx.Account.DropNews`).

### Menu

`MenuScreen` holds the top bar, the five tabs (Encyclopedia, Equipment, Play, Talents, Quests) and one
`MenuPage` per tab. It also holds the menu state the demo keeps in `Menu`: the chosen chapter, the wanted mode
(`Hard` is only true once Nightmare is open for that chapter), the tab, and the chapter filter of the Enemies page. A tab switch fades the new page in (0.18 s, `MenuPage.Show`) and slides it in
from the old tab's side; opening the menu shows the Play page at once (its pieces then come in: see
"Motion" below).

**Feature unlocks** (the designer's unlock table, 2026-12-04). "Beating chapter N" is its first Normal win
(`ChapterManager.Beaten`), not the next chapter opening (that is its wave 5).

| Feature | Opens | How it is told | Where |
|---|---|---|---|
| Equipment | after the first run (the guided run: won, lost or left) | "Equipment unlocked!" reveal, then its lesson | `TutorialRuntime.EquipmentShut` (tutorial.md) |
| Talents | after the second run | "Talents unlocked!" reveal, then its lesson | `TutorialRuntime.TalentsShut` |
| Encyclopedia | with the Talents | "Encyclopedia unlocked!" reveal, just before the Talents' | `TutorialRuntime.EncyclopediaShut` |
| Daily Login | the second play session on (a launch, or back after 30 min away) | its popup, by itself (once a UTC day) | `DailyLogin.asset ▸ _fromSession` 2, `MetaSave.Sessions` |
| Daily Quests | beating chapter 3 | "Quests unlocked!" reveal (queued by the win) | `Rules.Meta.QuestChapter` 3 |
| AFK rewards | beating chapter 3 (the pile starts then) | "AFK Rewards unlocked!" reveal onto the Play page's AFK button (queued by the win, after the Quests'); then its popup, by itself, 60 min later | `Rules.Afk.AfterChapter` 3 |
| Modes (the Tower) | beating chapter 4 | the Modes button is there locked ("Unlocks after beating Chapter 4"); "Modes unlocked!" reveal onto it (queued by the win) | `Rules.Tower.AfterChapter` 4, `TowerManager.ModesOpen`, `NewsItem.ModesId` |
| Nightmare | beating chapter 5 | the skull's reveal onto the Nightmare toggle | `Rules.Meta.HardChapter` 5 |

Equipment and Talents "or after beating chapter 1 / 2" in the table is the same moment: the guided run is chapter 1,
and the second run comes after it. A save past the first-run guide (or that skipped it) has the three tabs open. Before
the table: Quests at level 3, AFK with chapter 2 open, Nightmare after chapter 4, the Encyclopedia always open, the
Daily Login after the whole guide. The Enemies half of the Encyclopedia still opens at `UnlockFoeLevel` (2).

- **Quests = daily quests** (2026-12-01, the user's call: the tab left on the right holds them; they replaced the demo's
  lifetime quests, whose table and `MetaSave.Claimed` stay but nothing reads them). See "Daily quests" below.
  `QuestManager._shown` (on in UIRoot.prefab since then; it was off from 2026-11-10) still hides the whole feature:
  off, the tab stays locked at any level (a tap toasts "Quests coming soon", `MenuScreen.Hidden`), its unlock news
  is dropped unshown and its row leaves the Level popup.

- **Locks and red dots.** The Quests tab opens with chapter `MetaRules.QuestChapter` (3) beaten
  (`ChapterManager.QuestsOpen`; it opened at level 3 until 2026-12-04); the Equipment, Encyclopedia and Talents tabs
  are shut until the first-run guide reveals them (`TutorialRuntime.EquipmentShut / EncyclopediaShut / TalentsShut`,
  see tutorial.md; the Encyclopedia was always open until 2026-12-04), its Enemies half opening at `UnlockFoeLevel`
  with no reveal. A locked tab shows its lock alone (no "Lv N" since no tab opens with a level) and a tap toasts
  `MenuScreen.LockText`: "Equipment opens after your first run", "Encyclopedia opens after your second run", "Talents
  open after your second run", "Quests open after beating Chapter 3". The badges: a "!" on the Encyclopedia while
  `EncyclopediaPage.HasNews` (an item or a foe with coins waiting; `MenuTab._badgeMark` shows it instead of a
  count), 1 when the next talent draw is affordable, daily quests ready to claim plus the daily track's chests ready to
  open (Quests), chests ready (Play).
- **Labels on the selected tab only** (2026-11-10, the user's call). `MenuTab._labelOnlyOn` on the five bar tabs:
  the selected tab keeps its icon on top and pops its label in under it (`UiTween.Pop`, 2 × `_moveTime`); the
  others hide the label and drop the icon to the middle of the tab (`_iconOffY` −21), moving with the raise. A
  locked tab shows only its lock; a tap toasts how it opens. The Encyclopedia's Items | Enemies switch keeps
  its labels (`_labelOnlyOn` off). **Bigger icons and text** (2026-11-12, the user's call): the icons are 68 px
  (were 46); the selected one grows to `_iconOnScale` 1.45 and **sticks out over the tab's top edge** (its prefab
  place, top-pivoted at y +40, so ~56 px above the bar with the body's 16 px raise), both with OutBack over
  `_moveTime` 0.16 s. The tab bar draws after the menu's `Frame`, so the icon covers the page's bottom edge; the
  icons take no raycasts, so that part never steals a tap. The label: TMP 36 auto-sized 22-36 in a rect 12 px in
  from each side of the tab (122 wide), 48 tall at y 6 (under 48 the auto-size shrinks even "Play"). The selected
  frame's rim takes ~6 px a side, so a wider rect lets the text sit on the rim, which reads as overflowing (the
  user's report, same day). Play, Talents, Quests at 36, Equipment ~29, Encyclopedia ~23, the longest name.
- **No "NEW" marks** in the Encyclopedia any more: an item's or a foe's red "!" is its coins waiting ("Item rewards",
  "Foe rewards" below). Items lost their NEW mark on 2026-11-04, foes on 2026-12-10 (the user's call: the Enemies pay
  coins too); `MetaSave.Fresh`, which kept the marks, went with it.
- **Equipment** (2026-11-04, the user's call: the Items tab became it, the items went to the Encyclopedia) holds
  the Equipment module's screen (see "Equipment" below). The tab wears the `ItemIcon_Gear_Helmet`.
- **Unlock news.** 0.45 s after the menu opens, `MenuScreen.NextNews` plays the queued news
  (`AccountManager.NewsAt` / `DropNews`) one at a time, 0.25 s apart, oldest first among those it can show now. A new
  feature gets one (2026-11-09, the user's call): the Quests tab (queued by the win that beats chapter 3,
  `RunManager.GameOver`, since 2026-12-04; a level-3 one an older save still holds is dropped until then, `Kept`);
  the AFK rewards (queued by the same win, `AfkManager.NewsId` "afk"; 2026-12-14, the task "Patrol (AFK Reward)":
  an unlock like the Equipment's and the Talents'): the AFK button's own icon (`ItemIcon_Timer_Gold`) pops up with
  "AFK Rewards unlocked!" (the button's label, `PlayPage.AfkName`) and lands on the button's art, where the lock is,
  and the button hops (`MenuScreen.RevealAfk`). It plays on the Play tab only (it waits in the queue on another tab,
  as a Nightmare's does). Till it lands the button keeps its lock (`MenuScreen.AfkHeld`: the news queued or in
  flight; a tap does nothing, the icon is coming) and the menu does not offer the AFK popup by itself. A save that
  had beaten chapter 3 before has no news: the button is simply open;
  the Play tab's Modes button (2026-12-14, the user's call: the same effect; queued by the win that opens the Tower, chapter 4;
  `NewsItem.ModesId`, `MenuScreen.RevealModes`: the portal icon, "Modes unlocked!", lands on the button's art and the button hops as its
  lock lifts, as the Nightmare skull lands on its toggle's lock; it plays on the Play tab only, so it waits for it, and `ModesHeld` keeps
  the lock on until it has landed);
  and since 2026-11-14 (the user's call: nothing
  said Nightmare had opened) a chapter's Nightmare, below. (The Enemies page had one too, the
  `tab_foe` icon flying onto the Encyclopedia tab, until 2026-11-13: the user's call, the Enemies open at
  `UnlockFoeLevel` with no reveal, `AccountManager` queues no "foe" news and an older save's is dropped unshown; the
  menu shows the Equipment unlock there instead.) It plays `FeatureReveal` (UIRoot/FeatureReveal, 2026-11-10, the
  user's call: the old Route Raid unlock instead of the UNLOCKED popup with Later / Show me): the screen dims (0.8),
  the icon (`tab_quest`, 160 px) pops up in the middle with "Quests unlocked!" under it, holds 0.9 s, then flies an
  arc (147 px bulge) onto its tab's icon, shrinking to it; the tab hops (punch 0.25) and the dim goes. The tab stays
  locked until then (`MenuScreen._revealing`). It jumps nowhere. The first-run guide plays the same reveal, with the
  tab's own icon ("Equipment unlocked!", "Encyclopedia unlocked!", "Talents unlocked!"), onto the Equipment tab before
  its Equipment lesson and onto the Encyclopedia then the Talents tab before the Talents lesson (`MenuScreen.RevealTab`,
  see tutorial.md); each is shut until then.
  The tab is measured as the icon leaves the middle, since the tab bar may still be sliding in when it starts. The dim takes every tap from the first frame;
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
  the guided run's win opens chapter 1's Nightmare, and its reveal would land in the Equipment lesson and put the
  guide's second run in Nightmare. It waits in the queue instead (the guide's `MenuReady` asks
  `MenuScreen.NewsWaiting`, which leaves it out), and the menu opening after the second run plays it, on its chapter,
  before the guide's Talents reveal and lesson (2026-11-14, the user's call; it used to wait for the whole guide). A tap
  on the held toggle meanwhile toasts "Nightmare opens after your second run" (in the guide)
  or does nothing (the menu has just opened, the reveal is coming). A Nightmare news from a save older than
  2026-11-09 plays too: its Nightmare is open.
- **The Encyclopedia** (2026-11-04, the user's wireframe and calls: Items and Enemies together in one page, on the
  tab where the Bestiary was; the Items tab became Equipment). The tab: `ItemIcon_Book_2_Brown`, label Encyclopedia,
  a "!" badge; locked until the first-run guide's Talents lesson reveals it, just before the Talents (the unlock table,
  2026-12-04: "with the Talents"). `EncyclopediaPage` (a `MenuPage` holding two) has, in order: `ItemsPage` (`CollectionPage`),
  `EnemiesPage` (`BestiaryPage`: the demo's Bestiary, no tab of its own any more), `Switch`, `CoinBurst`. The two
  pages keep their own ground and list but no ribbon: `Switch` takes the ribbon's place (y −136, 480x64), the Play
  page's mode frame with two halves, each a `MenuTab` (`_raise` 0): the lit half a purple button plate with white
  text, the other a muted label; bag / skull icon, a red count (Items = items with coins waiting, Enemies = foes
  with coins waiting); Enemies shows `PictoIcon_Lock` and "Lv N" until `UnlockFoeLevel` (a tap toasts it). A switch slides the new
  page in from its side (48 px, 0.28 s, the menu's tab numbers) and cascades its cards. The tab opens on the half
  it was left on, or on Enemies when only Enemies has news. (Cuts the same day: a book on the Play page opening a full-screen overlay with its
  own Items | Enemies bar and BACK, then the book in the tab bar opening that overlay; the user wanted it a plain
  page.) The Enemies page's chapter filter chips (`ChipBar`) read "All", then the chapter's number alone, no icon (2026-12-14,
  the user's call: nine "Chapter N" chips ran off the row); the sections below keep "Chapter N".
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
  8 px out: the grid's gap is 10), and a tap collects it (the coin burst from the tile), else opens the foe popup;
  the page has its own **Collect All** (`EnemiesPage/CollectAll`, a copy of the Items page's; the list's bottom
  padding 130 as there). The tile's NEW tag went, and BOSS moved to its top-left corner to leave the "!" its place.
  The Enemies half still opens at `UnlockFoeLevel`: coins wait behind the lock, its count shows once open.
  `FoeCoins` is the port's own too (not in the demo, not in `export_config.js`).
- **Play tab.** The chapter picture is `menu_{chapter}` (the empty corridor: the demo's waiting horde
  was dropped on 2026-11-03, the user's call), with a dim layer when locked and `menu_jaws` on top. Swipe or the arrows change chapter, **between open chapters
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
  dialog is the confirm popup's copy: "Continue your run?", "Your last progress:" over the run in yellow
  ("Chapter 4 (Normal): Wave 2/10"), then **Abandon** (red, `Button_01_Mian_s_Bg_Red`, white outlined label)
  and **Continue** (green, `_Bg_Green`, the green buttons' `#257358` label). It is modal (`UiDialog.Modal`): no
  X, and a tap on the backdrop does nothing. Continue bites into the run through the same dive as PLAY
  (`MimicGameManager.ContinueRun`); Abandon drops the save (`MimicGameManager.AbandonSavedRun`; coins and XP were
  paid as they came), leaves the menu with PLAY, and lets the news play. The first-run guide waits while a run
  is saved on the open menu (`MenuScreen.ResumePending`).
- **PLAY: lunge and bite into the run** (2026-11-03, the user's call: an animation and effect on PLAY,
  then "stronger, clearer"). `PlayPage.Dive` hands the run start to `DiveCurtain` (UIRoot `Dive`, right over `Menu`,
  so it outlives the menu closing). Its `Frame` (a `FrameRect`, like `ToastFrame`) holds `Mouth` (pivot at the
  mouth's middle, y 436): a copy of the page's picture (`View`, a `RectMask2D` over y 76..776, the picture on its
  top) and of `menu_jaws` cut just under the upper teeth (y 286) into `Upper` (with `Lid`, black above the lid strip)
  and `Lower` (with `Floor`, black under the rim), each a `RectMask2D` that moves; all laid exactly over the page's
  own, so **moving the page's picture means moving `View`, `Upper` and `Lower` (and the pivot) the same**. `Black` is a full-screen
  black under it. In unscaled time:
  - the copy and the black come up (`_coverTime` 0.12 s, the black in twice that), so the page's titles, buttons, top
    bar and tab bar vanish under them;
  - **lunge** (`_lungeTime` 0.38 s): the picture zooms ×`_lungeZoom` 2.2 about `_lungeAt` (355, 215 in the picture, the archway),
    eased in, while the whole mouth leans in to `_lean` 1.05;
  - **bite** (`_biteTime` 0.09 s): each jaw slams `_bite` 205 px, so the black swallows the picture from above and
    below and only the interlocked teeth are left; the mouth leans back. On the hit: `sfx_chomp`, `Mouth` shakes
    (`_shakeTime` 0.35 s, `_shakeStrength` 22 px) and the picture behind the teeth goes dark over `_holdTime` 0.3 s.
    (The first cut, on 2026-11-03, had the jaws gape before the bite, wood behind them and a white flash on the hit:
    the user found it ugly. Gaping parts the two halves and shows the cut in the cheeks' shading, hence the lean;
    the cut sits under the upper teeth so the upper half carries no cheek shading down over the lower teeth);
  - the shut mouth fades to black (`_darkTime` 0.15 s), the run starts in the dark (`StartRun`, or `ContinueRun` from
    the resume popup; a failed resume shows its toast on the menu), then the black lifts over `_revealTime` 0.4 s on the field's arrival,
    whose jaws open from shut ([field-view.md](field-view.md)).
  The black takes the taps the whole time, and a second PLAY while it plays does nothing.
- **Play tab: the stage** (2026-12-15, the user's call with the move to a Slime hero, the approved concept "A,
  full-screen stage", `GPTImage/ui_concept/img_sl2_stage.png`). It overrides the older layout below where they differ:
  - **The picture fills the page**: `Scene` / `SceneOld` are top-centred 720x1080 with an `AspectRatioFitter`
    (EnvelopeParent, 1080/1620), so on any height the picture covers the page down to the tab bar, the sides cut on a
    tall screen. It draws `UiArt.Stage(chapter)`: `Art/Menu/stage_{chapter}.png` (1080x1620), the chapter picture
    with its baked wood strip cut off, outpainted by gpt-image above (ceiling) and below (the floor coming toward the
    viewer), the picture itself kept pixel for pixel through a mask. `ArtTables ▸ Refresh UiArt` lists them as
    `stage_{chapter}`; a chapter without one falls back to its `menu_` picture. `LockedDim` covers the whole page.
  - **Off:** `Jaws` (no mouth any more: the view is third person, behind the slime), `TopBand`, `Below` and `Lower`
    (its layout groups; its buttons moved out, see next).
  - **The slime** (`Slime`, `Art/Menu/hero_slime_back.png`, gpt-image, the hero seen from behind): 330x220,
    bottom-centred 168 over the page's foot, under `LockedDim`.
  - **PLAY** (`Start`) out of `Lower`: bottom-centred 26 over the page's foot (the page stops at the tab bar,
    `FrameRect._bottomGap`), 480x118, `pixelsPerUnitMultiplier` 0.8 so its corners round it into a pill; its label
    white in AfacadFlux `_OutlineDark` (`_startLabelNormal` white).
  - **Round side buttons**, anchored on the page's top corners, 118x118, centred 74 in: Chests on the right, 420 down
    (as the concept). Each `Bg` is the skin's circle (`skin_Button_Border_Circle_H67_White_Bg`, teal `#1F8284`) with a
    `Ring` child (the circle border, `#12303A`). Daily Login (left, 420), AFK Rewards / Patrol (left, 560) and Modes
    (right, 560) have their places but are off, see next.
  - **Daily Login, AFK Rewards (Patrol, Quick Patrol) and Modes (so the Tower) are switched off** (2026-12-15, the
    user's call: "bỏ 3 tính năng"). Each manager on UIRoot has `_enabled` off (`DailyLoginManager`, `AfkManager`,
    `TowerManager`): `IsOpen` stays false, so no button (`PlayPage.RefreshDaily` / `RefreshAfk` / `RefreshModes`),
    no popup on launch (`ShouldGreet`), no AFK pile, no unlock news (`MenuScreen` only plays an open feature's), no
    way into the Tower. The code, the popups and their docs below stay; tick `_enabled` to bring one back. The tests'
    rigs (`MetaRig`, `AddComponent`) keep them on, so their logic stays tested.
  - **Mode toggle and titles**: the lit Normal half is the mint plate (`skin_Button_01_Mian_s_Bg_Green`) with a white
    outlined label (`_modeOnLabel` white; the chests popup's toggle too); CHAPTER N and the name are AfacadFlux
    `_OutlineDark`, white.
  - **Not yet redone:** the PLAY dive (`DiveCurtain`, below) still bites with the old picture and `menu_jaws`; the
    Mimic's bite has no place with a slime, so the transition is part of the fight's third-person rework.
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
  - **Daily Login button** (2026-12-01, the user's calls, after reference screenshots of a "Daily Gifts" side button):
    `PlayPage/Daily`, on the picture's left edge under the Prev arrow (2026-12-07, the user's Figma; until then
    right of the chests, out of the Track's layout): anchored on the page's top-left, centred 62 in and 565 down, drawn
    over the jaws (after `Next` in the page), so it stays put on any screen height. It does not slide with the carousel.
    100x96: the reference's plate (`Bg`, the plain rounded `BaseFrame_Basic_Rectangle_H50`, black 45 %, no rim), the
    icon 96x88 filling it, 18 over its top, a 36x38 badge on the icon's top-right (8 in, so it stays on screen), then
    the label (AfacadFlux `_OutlineDark`, 20 auto-sized down to 14) over the icon's foot, 20 up, and its countdown (18,
    `#DDD4F3`) at the plate's foot. **The icon is ours** (`Art/Icons/ui_daily_login.png`, the user's call: one that
    says "daily, 7 days"): the pack's `ItemIcon_Calendar` with its grid cleared, a big red "7" outlined in the pack's
    outline colour, and the pack's `ItemIcon_Gift_Yellow` on its lower-right corner. `tools/mimic/make_daily_icon.py`
    draws it from the pack's 512 icons (run it again after changing them). It grows in with the page (`PlayPage._enter`, 0.22 s). On
    2026-12-01 it also sat on the picture's top-right corner for a while. The Figma's Quest button on the picture's
    right edge is not on the page (Quests stay a tab; the user said to leave it alone).
  - **Modes button** (2026-12-09, the user's reference: a "Modes" button beside PLAY): `Lower/Action/Modes`, a copy of the AFK plate
    (a portal icon, `Art/Ui/icon_modes.png`, drawn by ChatGPT in the pack's style on 2026-12-11 so it no longer repeats PLAY's crossed swords; "Modes", the red "!" while a mode can be played), 124x116, right of PLAY on its row and out of
    the layout (`ignoreLayout`, 290 right of the row's centre). **Always there, locked until the Modes open** (2026-12-14, as the AFK
    button below: its lock, the art tinted, the label muted, and a tap toasts "Unlocks after beating Chapter 4", `ModesDialog.ShutText`;
    `TowerManager.ModesOpen`, chapter 4 beaten, and its unlock reveal has landed on it, "Unlock news" above; `PlayPage._modesArt` is
    the picture that flies and the landing place, `_modesLock` the lock). It opens the Modes list (`ModesDialog`) and from its Tower card the
    Tower popup (`TowerDialog`; "Endless Dungeon" on screen, with a Reward section of framed coin and gear tiles): see [tower.md](tower.md) "The screens".
  - **Under the jaws** `Lower` stretches to the tab bar as a vertical layout: `SpaceTop`, `Track` (a horizontal
    layout, 20 apart, centred: the **AFK Rewards** button, then the **Chests** button; 2026-12-07, the user's Figma).
    Both are 154x116 plates like Daily Login's (`Bg`, `BaseFrame_Basic_Rectangle_H50`, black 45 %), the label at the
    foot (AfacadFlux `_OutlineDark` 20, 8 up), white, gold while there is something to take. **AFK Rewards**
    (`Track/Afk`, a copy of Daily Login's button): the pack's `ItemIcon_Timer_Gold` (90x90, 20 over the plate's top),
    the bob and the red "!" while the pile can be claimed (`AfkManager.Ready`, checked once a second by
    `PlayPage.Update`: the pile grows with the clock); a tap opens the AFK popup (`AfkDialog.Show(null)`). **Always
    there** (the user's second Figma, 2026-12-07): until the AFK rewards open (`AfkManager.IsOpen`, chapter 3 beaten)
    and their unlock reveal lands on it (`MenuScreen.AfkHeld`, see "Unlock news" above; 2026-12-14) it is locked: the art tinted `_lockedArt`, the Nightmare toggle's lock (`Lock`, `PictoIcon_Lock`, 52 tall) on it,
    the label `_lockedInfo` (the toggle's muted `#A99BD0`), and a tap plays Denied and toasts "Unlocks after beating
    Chapter 3" (`PlayPage.AfkShut`, from `AfkManager.Gate`; the Figma's "Unlocks at level xx" was a placeholder, the
    gate is a chapter). The Figma's Events / Modes button right of PLAY was not built while there was no feature for it (the user's call); the Tower is one, and the Modes button above (2026-12-09) is it. **Chests**:
    the chest (112x84, 14 over the plate's top) with "Chapter Chests" under it, gold while a chest is ready in any
    open chapter, either mode (since 2026-11-26, when the popup came to list every chapter; before, the shown
    chapter only), when the chest also bobs and the red badge on its corner counts them (`ChestManager.ReadyCount()`,
    the Play tab's number). The badge (`Art/Badge`, `Alert_Diamond_Single_Red`) is 44x46 (52x54 until the plates of
    2026-12-07), centred 2 / 10 in from the art's top-right corner so it sits on the lid; its `Count` is 24 auto-sized down to 12 in a 30x32 box in the
    diamond's middle, so three digits shrink (19) instead of spilling (2026-11-26, the user's call: at 30x32 with an
    18 count it was too small and "122" overflowed its red; the pack's bigger `Badge_Value_01_Red` star, tried the
    same day, was too big); the open-chest art once the shown chapter's own are all opened; no card frame and no
    "Chests 1/3" pill since the wireframe; the wave track and the counts are in the chest popup), `SpaceMid`, `Action` (PLAY
    alone), `SpaceBottom`. The three spacers share the free height, so a taller screen spreads the two groups
    instead of opening one gap.
- **Chapter chests popup** (`ChestDialog`; 2026-11-26, the user's call: redone after Route Raid's stage chest
  popup, `StageChestPopupUI` in git before `bd7f4d84`, so that it shows **every chapter's chests**, not the shown
  chapter's alone; Route Raid's layout and flow, the FantasyHero art kept). Top to bottom in the auto-sized
  `Panel`: "Chapter Chests", the **mode tabs** (`Mode/Toggle`, a copy of the Play page's toggle: lit half,
  skull or lock, the red "!" on the other mode's tab while it has a chest ready), and the **list** (`List`, a
  `ScrollRect` like the Quests page's: `Viewport` with a `RectMask2D`, `Content` a vertical layout, 12 apart, 6
  of padding for the glow). One row (`ChestRow`, copies of the authored `Row`, `UiRows`) per chapter that has
  one in that mode: Normal, every open chapter; Nightmare, every open chapter whose Nightmare is open and shown
  open (not while its reveal is still to land, `MenuScreen.HardHeld`). Locked chapters have no row. The list is
  as tall as its rows between `_minListHeight` (one row) and `_maxListHeight` (two and a half: the half row
  says it scrolls), `ChestDialog.FitList` setting the `List`'s `LayoutElement`.
  - **It opens** on the Play page's mode, or the other one when only that one has a chest ready, and scrolls
    (instantly, the row centred as near as the ends allow) to the Play page's chapter when it has a chest
    ready, else to the first chapter that has one, else to the Play page's chapter (the latest row when that
    one has none in the mode). A tab switches the list and scrolls the same way; a tap on a locked Nightmare
    tab toasts how to open it (`PlayPage.NightmareShut`, the toggle's words).
  - **A row** (284 tall): the quest card's frame (`Fill`, `SkinInner`, `Ring`, `ListFrame_01`), its gold `Glow`
    while a chest of the chapter is ready, "Chapter N - Name" (26, auto-sized down to 20; gold while one is
    ready), and the chests' `Track`.
  - **Any OPEN opens every ready chest of its chapter** (2026-11-26, the user's call, as Route Raid's
    `TryClaimAll`: three taps to clear one chapter were too many). `ChestManager.TryOpenAll` pays them together
    (one wallet add, one save); the opened chests pop in turn (`_openPop` 0.28 s, the Play page's `_popTime`,
    `_openStagger` 0.08 s apart, from 0.8), the row and the tabs' badges redraw, and the **rewards popup** shows all
    the coins over this one (see "Rewards popup" under AFK rewards; 2026-12-07, the user's call: the coins burst from
    the chest tapped before, `CoinBurst`, now gone with the nodes' `BurstAnchor`). Other chapters' chests stay as
    they are.
  - **A row's chests** (one `ChestNode` per chest, at `ChestManager.ChestWave`: the rules'
    3 / 6 / 10, or the same shares of a shorter chapter's waves, 1 / 3 / 5 on chapter 1's 5 waves). The chests
    stand in equal columns (`Track/Columns`, a horizontal layout): chest art, "Wave N", and the button.
    The button is the yellow OPEN (pulsing, notches on) only while the chest is ready; otherwise its art
    is hidden and the `Idle` pill shows (a navy `Button_Border_Rectangle_H35` fill and ring) with the coins or a green
    Claimed. Under the chests runs a tapered bar (the XP bar's look) with a diamond marker under each
    chest, gold once its wave is reached. The bar is drawn to the columns, not to wave scale
    (`ChestRow.TrackFill`): wave 0 at the left end, each chest's wave under that chest, the last
    wave at the right end, so the fill always meets the chest it has reached.
- **Daily Login** (`DailyLoginDialog`, `Dialogs/DailyLogin`; 2026-12-01, the user's calls: after the pack's
  `Daily_Bonus_7Day`, coins and Equipment, a missed day costs nothing, the popup opens by itself and from a button,
  no x2 ad).
  - **Data**: `Data/DailyLogin.asset` (`DailyLoginTable`, on `DailyLoginManager._table`): one `DailyLoginDay` per day
    of the week, day 1 first: `Coins`; `Gear` (a count) + `GearRarity`, that many Equipment items of that rarity, each
    rolled on its own (uniform among the config rows of the rarity, any slot: `EquipmentManager.RollItem` + `Give`);
    `Blueprints` (2026-12-04, the user's call: blueprints come from Daily Login too), that many of one slot type rolled
    at the claim (`EquipmentManager.RollBlueprintType`). A small card shows one reward, so only the last day (the wide
    card) mixes them. Shipped (the designer's sheet, 2026-12-14; "Random Material" there is the blueprints): 200 coins,
    a Rare, 10 blueprints, 500 coins, 2 Rares, 20 blueprints, an Epic + 800 coins + 30 blueprints. Before: 50, 10
    blueprints, a Common, 120, 20 blueprints, a Rare, an Epic + 300 (`Gear` was an on/off until then; a saved 1 still
    reads as one item). Tuned there, not in config.json.
  - **Days**: one claim a UTC day, the daily quests' day (`QuestManager.DayOf`, a new one at 0h UTC).
    `MetaSave.LoginClaims` counts every claim ever made, so the week's day is that count mod the week's length, and
    `LoginLast` is the UTC day of the latest one. **A missed day costs nothing**: the next claim is the next day of the
    week, however long the gap; after the last day the week starts over at day 1, all unclaimed. `TryClaim` pays
    (coins into the wallet, the item into the bag, new) and saves. `DailyLoginManager.Update` checks once a second and
    redraws the open menu when a day turns.
  - **Opening**: by itself once a UTC day as the menu opens (`ShouldGreet` / `MarkGreeted`, per launch), in
    `MenuScreen.GreetSteps` after the resume popup and before the AFK rewards, only while today's claim is open;
    closed unclaimed, it waits for the button rather than coming back on the next menu. And from the Play page's
    **Daily Login** button, on the picture's left edge (see "Daily Login button" above; the gold label, the bob and the red "!" while today's claim is open; once claimed, the time
    to the next day under the label, `Timer`, "11h 59m", ticked once a second by `PlayPage.TickDaily`). **Nothing on the first app launch** (the unlock table, 2026-12-04;
    until then nothing before the first-run guide was done): `DailyLoginManager.IsOpen` once `MetaSave.Sessions`
    reaches `DailyLogin.asset ▸ _fromSession` (2). Shut, no popup and **no button at all** (`PlayPage.RefreshDaily`
    switches `PlayPage/Daily` off; the user's call, 2026-12-04: not dimmed, as it was until then, with a CanvasGroup now
    gone). It lies out of any layout, so nothing moves. The week starts with the first claim, so nothing is
    lost meanwhile.
  - **Sessions** (the second play session, not the next day: the user's call, 2026-12-04): `MetaSave.Sessions` counts
    play sessions, one as `DailyLoginManager` wakes (an app launch: its `Awake`, play only) and one on a return from
    the background after `DailyLogin.asset ▸ _sessionGapMinutes` (30) away (`OnApplicationPause`), as analytics count
    a session: a phone keeps the app alive, so the next launch alone often comes the next day. A return mid-menu
    redraws it (the button shows); the popup itself comes the next time the menu opens. A save from before they were
    counted (0) that has played (a run, a lesson) counts as past its first. In the Editor the next Play is the next
    session.
    From the second launch the popup may come mid-guide (the player quit after the first run): the first-run guide
    waits for the menu's opening popups (`MenuScreen.Greeting`, in its `MenuReady`), so it never lands in a lesson.
  - **Popup** (the Settings popup's box, 600 wide, ribbon "Daily Login", the X): days 1-6 in a 3x2 grid (160x186
    cells), the last day as the wide card under it (520x206), then the footer. A card (`DailyLoginCard`) is "DAY N"
    over the pack's `RewardFrame_01` (`_Default_Border`; the wide card `_Advanced_Border` + `InnerBg` /
    `InnerBorder`). A small card shows one reward, its icon (`ItemIcon_Coin_Gold`, a gear day the random-equipment
    picture `equip_random`, a blueprint day the generic blueprint sheets, `EquipmentManager.GenericBlueprintIcon`) and
    its amount (coins, the gear's rarity, "Rare x2" for two items, or the blueprints' count). **The wide card**
    (`DailyLoginDialog.SetWide`; 2026-12-14, the user's call, after a reference shot of a day 7 with its rewards side
    by side: until then the lead reward's picture and name beside a chest, the rest in a row under the name) puts each
    reward on a tile of its own, centred on the inner frame (`Frame/Tiles`, a HorizontalLayoutGroup, 26 px apart):
    `Coins`, `Gear`, `Sheets`, `GainChip` copies of the daily chests' bubble tile at 116 px (`DailyLoginCard._coinsTile /
    _gearTile / _sheetsTile`), the amount on the tile's foot as the bubble writes it: the coin on the Coins tile
    ("x800"), the random-gear card of the rarity (`EquipmentManager.RandomGearCard`, "Epic", "Epic x2" for two items),
    the generic blueprint on the Equipment tile ("x30"). A reward the day does not give has no tile and the row closes
    up. The check sits in the card's middle. Today's reads TODAY in yellow and wears the pack's `RewardFrame_01_Focus_Border`;
    a claimed day is dimmed (`RewardFrame_01_Dim`) under `Icon_Check_01`. The footer is **CLAIM** (yellow
    `Button_01_Mian_l`, pulsing) while today's claim is open, else "Next reward: 5h 12m" (to 0h UTC; under an hour
    minutes and seconds), and at 0 the popup redraws with the next day ready. CLAIM or a tap on today's card claims:
    the check pops, a gear day's card shows the (first) item it gave (its module icon, punched), a blueprint day's the
    type it gave (`DailyLoginDialog.Reveal`; on the wide card, `RevealTiles`, the blueprints' tile shows the type and
    the gear tile keeps its rarity's card, both punched: the Equipment tile's red would read Immortal), and the
    **rewards popup** shows what came in (coins, each item with its rarity, the blueprints)
    over this one, which is back as it closes (2026-12-07, the user's call: the coins burst
    from the card before, `CoinBurst`, now gone).
  - **Testing**: Tools ▸ Mimic ▸ Cheats ▸ Daily Login: Next Day (the latest claim moves back a day) / Reset Week /
    Open Now (as on the second launch). `DailyLoginTests` covers the table, the second launch, one claim a day, a
    missed day, the week starting over, gear (a day of two items too), blueprints
    (`BlueprintDaysGiveBlueprintsOfOneType`), the last day paying all three (`TheLastDayPaysEverythingItShows`) and the
    save.
- **AFK rewards** (`AfkDialog`, `Dialogs/Afk`, `AfkManager` on the root; 2026-12-01, the user's calls: laid out after
  the pack's `PopupDimmed_Offline`, coins + XP + Equipment, the pay by the furthest chapter, a 12 h cap, a button on
  the Play page and the popup by itself after a long time away, x2 Claim with a rewarded ad).
  - **Data**: `Rules.Afk` (`AfkRules`, in `Rules.asset`):
    `AfterChapter` 3 (the feature opens once chapter 3 is won on Normal, `ChapterManager.Beaten`; the unlock table,
    2026-12-04; it was `FromChapter` 2, open with chapter 2), `CapMinutes` 720, `CoinsPerHour` 120 and `XpPerHour` 150 (x the
    furthest open chapter's reward multiplier, Normal: 1 on chapter 1, 3.2 on chapter 4, more on the loops), one
    Equipment item every `ItemMinutes` 240 (3 at the cap; rarity by `EquipmentRewards.WinRarityWeights`, 80 % Common /
    20 % Rare, uniform among the rows: `EquipmentManager.RollWinRarity` + `RollItem`), one blueprint every
    `BlueprintMinutes` 40 (18 at the cap, each of a slot type at random; 2026-12-04, temporary), `ReadyMinutes` 10
    (Claim takes from here), `GreetMinutes` 60.
  - **The pile**: `MetaSave.AfkSince` (UTC ticks) is its start. It is 0 until the feature is first asked about while
    open, which starts the clock (no pay for the time before chapter 3 is beaten). Minutes = now - start, capped. A device clock
    set back before the start restarts the pile there (nothing paid for it). The items are rolled from the start's
    ticks and their index, so the popup shows the same ones across relaunches until they are claimed, and a longer pile
    keeps the first ones; the blueprints too (`AfkManager.Blueprints`, one stack per slot type: blueprint k's type
    from the start and k). `Claim(mul)` pays coins and XP x `mul` (the level-ups pay their coins as usual), gives the
    items and blueprints once (new, into the bag / the Equipment's store), restarts the pile at now and saves. The x2
    doubles coins and XP, not the items or blueprints.
    Claiming early loses the part-grown item.
  - **Opening**: by itself, once an app launch (`ShouldGreet` / `MarkGreeted`): the last of
    `MenuScreen.GreetSteps` (resume, Daily Login, AFK, then the news), once the pile is `GreetMinutes` old, the
    first-run guide is done and the AFK rewards' unlock reveal has played (`AfkHeld`). And from the Play page's **AFK Rewards** button, left of the chests (2026-12-07, the
    user's Figma; see "Under the jaws" above; from 2026-12-01 there was no button, the popup alone).
  - **Popup** (the resume popup's box, 660 wide, auto-sized): the pack's `Image_Chest_01` stands on the box's top,
    behind the `Title_Flag_01_Purple` ribbon "AFK Rewards"; the Settings popup's corner X (a tap outside closes it too).
    Then "Collected for 3h 20m" ("Full!" in front at the cap), the coins and XP boxes (`BaseFrame_Basic_Rectangle_H50`,
    the ui coin and xp icons), the items (`Items`: the pack's `DecoLine` over a 4-column grid of the game over's
    `GainChip` tiles, red, the rarity under the icon, then one tile per blueprint stack, "+3" under its type's icon;
    hidden with neither), "Next item in 1h 10m" (hidden once the cap's
    items are in), and on the pack's `Popup_Box_Bg_Bottom` band **Claim** (yellow; grey `_Gray` before `ReadyMinutes`,
    a tap toasts "Come back in 6m") and **x2 Claim** (green, the `Pictoicon_Movie` clapper, shown only while Claim
    takes). The numbers follow the pile once a second while it is up; a new item pops in. Claim pays and hands over
    to the rewards popup. The x2 plays a rewarded ad (`AdsManager.ShowRewardedAd`, placement `RV_AfkDouble`) and pays
    x2 once it is earned; no ad or a skipped one leaves the popup with the "No video right now" toast.
  - **Rewards popup** (`RewardsDialog`, `Dialogs/Rewards`; 2026-12-02, the user's call: the claim closed at once and
    the player could not tell what came in; laid out after the pack's `PopupDimmed_RewardItems`): no box, over the
    dim plus its own `Dim` (alpha 0.7, no raycast; 2026-12-03, the user found the shared one too light with no box
    on it), the pack's `Title_Ribbon_02_Red` "Congratulations", its `Title_LineDivider_03` "Rewards" and a 4-column grid
    of `GainChip` tiles: coins, XP (an "x2" corner tag after the ad), each Equipment item with its rarity, each
    blueprint stack with its count. **Every claim outside a run shows it** (2026-12-07, the user's call, after a
    reference shot of a "Rewards" popup over the popup that paid): the AFK rewards, Daily Login, the chapter chests
    and the daily quests' chests (not a quest's CLAIM, whose points fill the track, nor the Encyclopedia's item
    rewards, which keep their coin burst). After AFK it takes the AFK popup's place (`Show`, with the greeting
    callback). After Daily Login and the chapter chests it opens **over** their popup (`ShowOver` →
    `UiDialogs.OpenOver`): the popup that paid stays where it is, the shared `Backdrop` moves up between the two (so
    it is dimmed like the menu and a tap on it goes to the rewards), and it is back, with its own callback, when the
    rewards close (the backdrop goes back to the first child). From the Quests page, with no popup up, it opens on
    its own. It plays `ui_collect_coin`, drops the ribbon in and pops the tiles
    one by one. Taps go nowhere until the last tile is in (`Modal`); then a tap anywhere closes it, and it closes
    itself after `_hold` (no TAP TO CONTINUE). Its CanvasGroup lets taps on the tiles through to the backdrop.
  - **Testing**: Tools ▸ Mimic ▸ Cheats ▸ AFK: +1 Hour / Fill To The Cap (the pile's start moves back) / Greet Again
    (the menu offers it again on its next opening) / Show Unlock Again (the reveal is queued again: the button locks,
    and it plays as the Play tab next comes up). `AfkTests` covers the gate, the cap, the items staying the same,
    the blueprints (`BlueprintsPileUpAndAreGivenOnce`), Claim and x2, Ready, and a clock set back;
    `MetaEconomyTests.BeatingChapter3OpensTheQuestsAndAfk` the reveal queued once, by chapter 3's first win.
- **Daily quests** (`QuestPage`, the Quests tab; 2026-12-01, the user's calls: daily instead of the lifetime quests,
  a point track with chests, a new day at 0h UTC). The tab opens once chapter `Rules.Meta.QuestChapter` (3) is
  beaten, with the "Quests unlocked!" reveal (the unlock table, 2026-12-04; it opened at level 3 before). The counters
  count from the start, the day's quests are drawn whenever first read. The Level popup's Quests row reads
  "Chapter 3: Quests" (`LevelDialog`).
  - **Data**: `Data/DailyQuests.asset` (`DailyQuestTable`, on `QuestManager._daily`): the day's `Slots` (a list of
    points, one entry per quest of a day; 7 quests since 2026-12-03, the user's call; 10 from 2026-12-02, 5 before),
    the pool (`DailyQuestDef`: Desc, a counter `Stat`, `Goal`, `Points`, `Coins`, `MinLevel`, `Icon`) and the track's
    chests (`DailyChestDef`: Points, then what it holds, all paid together: `Coins`, `Gear` + `GearRarity` for one
    Equipment item of that rarity, any slot, `Blueprints` rolled each of a slot type at random; see "Chest rewards"
    below), lowest first; the last chest's points are the track's end. Tuned in the Inspector, not in config.json.
    `QuestManager._equipment` (wired on UIRoot.prefab and in `MetaRig`) is what the chests pay gear and blueprints
    through.
  - **Tiers** (2026-12-07, the user's call: a harder quest gives more points and a day totals 105). Points are
    10 / 15 / 20 and the slots are 2 x 10 + 3 x 15 + 2 x 20 = 105, so **every day is worth 105 whatever the shuffle
    gives** (the track's 100 still needs all seven, as it did at 7 x 15). One quest per counter; the goals are
    the user's sheet of the same day (and the two Equipment quests, below). **13 quests since 2026-12-14** (15
    before): the user had two taken out of the pool, "Rotate items 10 times" (`turns`; Easy, goal 10, the `ui_rotate` icon) and "Pick 20
    reward cards" (`picks`; Easy, goal 20, `Card_2_Yellow`). Their counters still count (`RunManager.NoteTurn` /
    `PickReward`, and the tests) and a quest comes back by adding its entry again:

    | Tier | Points | Quests (goal) |
    |---|---|---|
    | Easy | 10 | 5 spits, 40 items put into the belly, 4 runs, 2 Equipment upgrades |
    | Medium | 15 | 300 enemies, 30 merges, 60 pick-ups, 200 coins earned in runs, 1 Equipment merge |
    | Hard | 20 | 30 waves, 4 bosses, 2 chapters won, an evolve to 4 stars (from level 4) |

    **Two Equipment quests** (2026-12-12, the user took the suggestions). `EquipmentManager.Upgraded` / `Merged`
    (raised from the module's `ItemUpgraded` / `ItemMerged` in `Init`) are what `QuestManager.OnEnable` listens to
    (`NoteUpgrade`, `NoteGearMerge` bump the counters); the edit-mode rig runs no `OnEnable`, so
    `DailyQuestTests.EquipmentUpgradesCount` / `EquipmentMergesCount` call it by reflection. Neither has a `MinLevel`:
    the Equipment tab opens after the first run and the Quests tab only with chapter 3 beaten.
    - **Upgrade equipment 2 times** (`upgrades`, 10 points, `ItemIcon_Gear_Hammer`): each level an item gains counts;
      the first levels cost 100-150 coins and 1 blueprint, so it is easy to do.
    - **Merge equipment 1 time** (`gearMerges`, 15 points, `ItemIcon_Gear_Armor`): each merge of three identical
      items into the next rarity counts. The counter is not `merges`, which is the run's item merges. It is a Medium
      quest because it needs three copies of one item, which the player may not have that day; with five Medium
      quests and three slots it shows up on about 6 days in 10.

    The pool grew from 13, so the day's shuffle (seeded by the day number) is another from here on; a day already
    drawn and saved keeps its quests.

    A quest pays **points only** (2026-12-10, the user's call; it paid 20 coins on its claim from 2026-12-04: `Coins`
    is 0 on all thirteen, and the field stays for a quest that should pay some again).
  - **Chest rewards** (2026-12-10, the user's call: they paid 30 / 60 / 90 / 150 coins until then; "material" is the
    Equipment's blueprints, the user's words):

    | Chest | Points | Pays |
    |---|---|---|
    | 1 | 20 | 300 coins |
    | 2 | 50 | 1 Rare Equipment item (any slot) |
    | 3 | 80 | 20 blueprints, each of a slot type at random (stacked by type, as a won run's) |
    | 4 | 100 | 1 Epic Equipment item (any slot) |

    So a full day pays 300 coins, 2 items and 20 blueprints. The item comes from
    `EquipmentManager.RollItem` + `Give` (uniform among the config rows of the rarity, into the bag as new, as Daily
    Login's gear days), the blueprints from `RollBlueprints` + `GiveBlueprints`; `QuestManager.Pay` does both, and
    `DailyChestPay` carries what came in for the popup.
  - **Pacing**: every counter fills at once while one plays, so a day's length is its slowest quest, not the sum. A
    day always holds two hard quests. The goals were first sized for a day of 40 minutes or more (90 waves, 20 bosses,
    15 wins); the user's sheet replaced them the same day with smaller ones, and **the day is shorter now** (30 waves
    is about 15 minutes on a rough pace of 30 s a wave at x2 plus 45 s of menu a run; not measured). Retune the goals
    in the asset against a measured run: the Auto Play log prints a run's minutes of game time.
  - **Icons** (the user's call, same day: the old quests' emoji read wrong, a skull for waves, a castle for a win):
    the pack's where it has one (`Skill_DamageEnemy` enemies, `Dungeon` waves, `Grade_Star` merges, `Meat` pick-ups as
    the HUD's `ui_eaten`, `Skull_Boss` bosses, `Trophy` a win, `Battle` runs, `Coin_Gold`, `Card_2_Yellow` cards,
    `Chest_Wood` the belly), else the game's own (`ui_spit`, `ui_rotate`, `quest_e3` for an evolve).
  - **The day**: `QuestManager.DayOf` = whole days of the UTC clock (`Clock`, tests set it). The first read or bump
    on a new day draws: the pool's quests the player's level allows, shuffled by a `System.Random` seeded with the
    day, then for each slot the first of them worth that many points whose counter the day has not got yet (a tier the
    level leaves short is filled from any other), kept in pool order (`MetaSave.Daily`). The draw notes the counters
    (`DailyBase`) and clears the claims and opened chests. A quest's progress = its counter now - that note, so the
    counters `RunManager` banks (`Bump`) are all it needs. Added for it: `wins`, `picks` (`PickReward`), `coins`
    (the rise of `Earned.Coins` at each `Bank`), `turns` and `stored` (`BellyGestures`: a turn that worked; an item
    dropped into the belly from the tray or the floor, not moved inside it). `eaten` ("Pick up dropped items") is
    `Stats.Eaten`: since 2026-12-12 a dropped item the finger takes off the shelf (`LootManager.Take`; loot waits
    for the wave's end and the tongue takes none, so the quest never moved before); like every run counter it reaches the quest at the next `Bank` (a wave's end, the run's end, Home). A draw only changes the
    document (the next write saves it; the same day draws the same quests again before that). A bump draws first,
    so a run crossing midnight counts what it banks after 0h for the new day. `QuestManager.Update` checks once a
    second and redraws the open menu when a day turns.
  - **Points and chests**: CLAIM on any ready quest claims **every** ready one (`ClaimAll(out coins)`, one save;
    2026-12-03, the user's call), adds their points (the claimed quests' sum, `Points`; one toast with the total,
    "+45 points") and pays their coins at once when a quest has any (none now; the coins would burst from the button
    tapped, `CoinBurst`, `ui_collect_coin`; with none the tap plays the upgrade sound instead).
    The card's button shows its rewards on one line: `ItemIcon_Coin_Gold` + coins when the quest pays any, then the
    track's medal (`ItemIcon_Medal_Gold_2`, 30 px so its laurel reads apart from the 24 px coin) + points; `Claim`
    is 160 wide for both (`QuestRow._claimRewards`, `_claimCoinGroup` hidden when a quest pays no coins, as now, so
    only the medal and the points show). `TryClaim` (one quest) is left for the tests. A chest is ready once the points reach it; a tap
    on one opens **every** ready chest (`OpenAllChests`, one save; 2026-12-03, the user's call, as the chapter chests'
    OPEN), and the **rewards popup** shows what they gave (2026-12-07, the user's call; the coins burst from the chest
    tapped before; since 2026-12-10 their items and blueprints too: `RewardsDialog.ShowOver(coins, gear, blueprints)`,
    one tile per item and per blueprint stack). The page's `CoinBurst` stays for CLAIM.
    `TryOpenChest` (one chest) is left for the tests. A tap on a locked chest shows what it holds in a **bubble**
    over it (2026-12-11, the user's call, after a reference game's milestone track: a toast line before): see
    `RewardBubble` below. Chests and points left at 0h UTC are lost.
  - **Filling up** (2026-12-11, the user's call: the bar popped to its value on a claim). The points the track
    shows (`_shown`, a DOTween float, unscaled time) grow from where they were to the new total, the medal's number
    counts with them, and a chest turns ready as the bar reaches it (`Draw` takes each chest's state from `_shown`,
    not from the save). Any other redraw (the page opening, a new day, the page's own refreshes) shows the points at
    once; `OnShown` calls `DailyTrack.Snap`. While it runs (`DailyTrack.Filling`: `_shown` under the total) a chest
    tap is ignored (the save already holds the points, so a chest still shown locked would otherwise open).
  - **Points pour into the medal** (2026-12-14, the user's call: "they pour from the claim button to the medal and
    the bar increases"; the same day, after a test: from **every** quest the claim pays, not only the one tapped).
    CLAIM reads every ready row's button before the claim (`QuestPage.ReadSources`: its `BurstAnchor`'s world position
    and the quest's points, as `PointSource`s), keeps them while `ClaimAll` runs, and the `Refresh` it brings calls
    `DailyTrack.Set(manager, onChest, sources)`; with sources and a total above `_shown` the track `Pour`s instead of
    snapping. A ready quest scrolled out of the viewport has no button to pour from, so its points come from the
    tapped one; so does whatever a cut-short earlier pour left owing. `PointFly` (last child of `QuestPage`, after
    `CoinBurst`; a stretched empty rect, so a drop is not clipped by the scroll view's `RectMask2D` and draws over
    the rows) splits each source's points over `ceil(points / _pointsPerDrop)` drops (the pool is `Drop` x24, 52 px
    medal pictures authored inactive: a day's seven quests pour 2-4 drops each, 21 at most; an exhausted pool delivers
    the share at once). Button i starts `_sourceGap` s after button i - 1 (`DailyTrack`, top to bottom). Each drop pops
    out on a golden-angle offset around its button (`_spread`, `_popTime`, `_stagger` apart), holds `_holdTime`, then
    flies a quadratic Bezier bowed `_bow` px to the medal's **live** position (`_flyTime`, shrinking to `_endScale`).
    On landing it punches the medal (`_punch`), plays `_landSfx` (`ui_collect_coin`, throttled `_landSfxGap`) and
    gives its share of the points to `DailyTrack.Receive`, which eases `_shown` up to what has landed in `_landTime`
    s: the bar and the number grow step by step as the drops arrive, and `Filling` stays true until the last one
    lands. Without `_fly` wired the old timed fill (`_fillTime`, never under `_fillMin`, `OutQuad`) runs instead.
    `Snap` (the page opening again) and any new redraw stop the drops. The claim also scrolls the page back to the
    top (`ScrollBackTime`) when the CLAIM tapped was further down, so the medal is in view for the pour; the toast
    with the total stays.
  - **Page** (top to bottom in `Scroll/Viewport/Content`): "New quests in 8h 13m" (`_timer`, the old summary line,
    minutes; under an hour just minutes), `Track` (`DailyTrack`, 144 tall, the quest card's frame: the day's points
    on `ItemIcon_Medal_Gold_2`, then `Lane` (150 in from the left, 52 from the right) with the quest bar's copy in
    `Slider_Border_Tapered_01_Fill_Yellow` and a `DailyChest` (template `Chest`) per chest: the chapter chests' art
    (`Chest_Wood`, `Chest_Gold_Effect` bobbing while ready, `Chest_Wood_Open` + a check once opened) 84x63 **standing
    on the bar, centred on it** (2026-12-11, the user's call, after a reference's milestone track: they were above
    it before), its points under it, yellow once reached). The medal, the bar and the chests share one centre line,
    y -64 from the track's top: the bar's and the medal's anchored y, the chest art's pivot (its top) at that plus
    half its height, the label 4 px under the art. Then the quests, ready first, claimed last. The CLAIM button
    shows the points with the same medal.
  - **Even chests** (2026-12-11, the user's call: at their share of the points the gaps were uneven, 86 / 86 / 57
    px). The chests stand in equal columns, chest i of n at (i+1)/n of the lane (`DailyChest.Set(..., at, ...)`,
    its anchors), the last at the bar's end. The bar is drawn to the chests, not to point scale (`DailyTrack.Fill`):
    0 points at the lane's left end, each chest's points at that chest, straight lines between (as
    `ChestRow.TrackFill`), so a chest looks reached exactly when the bar touches it.
  - **`RewardBubble`** (`Track/Holds`, last child of `Track`; `DailyTrack.ShowHolds(i, ctx)`): the HUD speech
    bubble's frame (`BubbleFrame_01_Bg`, `BgShadow`, `Tail`, `TailShadow`, copied) around one `GainChip` tile (a copy
    of the rewards popup's, 88 px, inactive template cloned by `UiRows`): the coin for coins ("x300"), the **random-gear
    card of the chest's rarity** for a gear chest, labelled with the rarity ("Rare"; 2026-12-14, the user's call: it
    wore the Equipment tile's red, which is Immortal's colour in the Equipment module's palette, whatever the rarity).
    The cards are the baked tiles `Art/Ui/RandomGear/equip_random_<rarity>` (blue Rare, purple Epic, ...), listed in
    `EquipmentManager._randomGearCards` (Common, Rare, Epic, Legendary, Immortal; `RandomGearCard(rarity)`: Epic1 /
    Epic2 wear Epic's, and so on; on `RewardBubble._gearCards` until Daily Login's wide card took them too). A card
    is a whole tile, so `GainChip.SetCard` hides the colour tile and `_border` and stretches the icon over the chip;
    the next `Set` puts both back (the rows are reused). A rarity with no card falls back to `_gearIcon` (the generic
    `equip_random`) on the Equipment tile. Blueprints show the generic blueprint picture with "x20" on the Equipment red,
    and the rewards popup, the AFK popup and the game-over panel still show every gear tile on it. The bubble stands on
    the chest art's top (`DailyChest.Top`), `_gap` above it, kept `_edge` inside the Track's sides with the arrow sliding to stay over the chest (`_tailEdge`); it pops from the arrow's
    tip (`_popTime`) and closes after `_hold` s, on a scroll of the page, on the points redrawing, and when the
    tab opens again. **`Bubble` carries its own `Canvas` (override sorting 101, above the menu's 100, under the
    tutorial's 150)**: the Track is the first thing in the scroll view, so a bubble above it would be clipped by
    the viewport's `RectMask2D` (an override canvas leaves the mask) and would sit under the rows below it. Its
    graphics take no raycasts, so a tap passes through to the chest.
  - **`TipBubble`** (2026-12-14, the user's call: a tap on a reward says what it is; the name only, for now): the same bubble look (frame, `Shade`, `Tail`,
    `TailShadow`, its own override `Canvas` at 101) around one line of text, `Show(text, target, bounds)`: it stands `_gap` over the target's top, kept `_edge` inside
    `bounds`' sides with the arrow sliding to stay over the target, pops from the arrow's tip, and closes after `_hold` s, on a second tap on the same target, and when
    its host goes inactive (a dialog closing). The Tower popup's reward tiles use it (`Panel/Tip`, out of the panel's layout: [tower.md](tower.md)), and so does the game-over
    panel's gear and blueprint tiles (`GameOver/Panel/Tip`, below). The Tower test
    `TheRewardTilesHaveATapAndABubbleThatStartsHidden` checks the wiring. It stands beside `RewardBubble` rather than under it: that one shows tiles, this one a line.
    `DailyQuestTests` covers the table, the draw, progress, claims (one and all), chests (one and all, and that they
    pay their coins, items and blueprints) and midnight.

- **Settings popup** (`SettingsDialog`): the Sound effects, Music and Vibration switches, nothing
  else (2026-10-30, the user's call). Dressed as the pause was then (2026-11-03): the box, the "Settings"
  ribbon (420 wide, as Daily Login's) and the corner X, then the pack's `Setting` rows with no frame (a lavender
  pictogram, the label, the switch on the right); the whole row is the button (a clear `Image` takes the taps).
  Sized up about 1.2x on 2026-12-03 (the user found it too small): a 620-wide box, 88-high rows, 46 px pictograms,
  32 px labels, the switch 155x70 (its `ON` / `OFF` faces at scale 1.2 so the knob x on `UiSwitch` stays valid,
  the `Bg` slice at ppu 1.39 to keep its border in step). There is no erase-data button (in the editor: Edit ▸
  Clear All PlayerPrefs).
- **Strings derived from data.** `MenuData` builds the per-chapter foe lists, the item order and the
  chapters a foe appears in. `FoeNotes` writes the Bestiary trait lines from `EnemyDef` (port of
  `traits()`). If a foe gains a new flag, add its line there. The burrow line names neither ground nor water (the
  miner digs, chapter 6's crocs swim; 2026-12-08): "Moves out of sight (cannot be hit) and surfaces halfway", or "close
  to your mouth" past half the way (`EnemyDef.Burrow` > 0.5). A foe that dodges (chapter 7's elves): "Dodges 15% of item
  hits (blasts always hit)". A foe that drinks blood (2026-12-10, chapter 9's vampires): "Drinks your blood: heals 50% of
  the damage it deals you". A foe that gets back up (2026-12-09, chapter 8's Holy rule): "Gets back up once with 40% HP,
  unless a Holy item finishes it". `UiFormat.Talent` writes a talent's line
  at a level ("{v}" = Per x level, with "%" for percent talents; "{s}" = "s" unless that value is 1, so "1 free item"
  and "2 free items").

### First-launch intro

A new player (never started a run: `SaveFile.Runs` 0, `IntroComic.ForNewPlayer`) gets a motion comic instead of
the menu (2026-11-04, the user's comic and call): the sleeping Mimic, adventurers at the door, it wakes ("!?"),
rages, the heroes ready up, it charges them ("!!!"). Then it bites straight into the first run (no How to play: the
popup was dropped the same day, the user's call): the Play page's bite (`DiveCurtain`, on chapter 1's picture),
chapter 1 Normal. Killing the app mid-intro shows it again next time (a run is only counted and saved as it starts).
`UIManager.Start` plays it; `Sync` opens no menu while it plays.

- **Where.** `UIRoot/Intro` (`IntroComic`), right above `Menu` and under `Dive` and `Dialogs`, so the bite plays
  over it. `Ground` (opaque, the tap target: a tap cuts the current hold short), `Stage` (fades in
  from the ground): `Backs` (two blurred copies of the current panel, envelope-fitted to the screen, cross-faded,
  alpha `_backAlpha`), `Frame` (a `FrameRect`, the 720x1280 view) > `Camera` (shakes) > `Content` (moved and scaled
  so a shot fits the view) > the three layouts and `Panels`; `Frame/Skip` (the pack's small grey button, top right:
  straight to the bite); `Flash`.
- **A beat per panel** (`IntroPanel`, in story order): the camera moves to the panel's shot (`_moveTime`), the panel
  comes in (`_inTime`: Fade, Slide from the right, Drop from above, Pop, Slam), and lands: its sound, a screen flash
  (its `_flash` colour; alpha 0 = none), a camera shake (`_shake` px), its blur behind; its **bits** (`IntroBit`:
  cut-outs of its own art laid over themselves, a hit that only grows, then maybe a breathe loop) and **lights**
  (`IntroLight`: the white `glow_torch` tinted in the prefab, pulsing, or flickering for flames) start on their own
  delays. Over its `_hold` the camera pans to the beat's Pan, or creeps in by `_drift`. After the last beat the
  camera goes to the layout's End (`_endTime`, `_endHold`). Panel 1 Fade, silent, zZ breathing + torch; 2 Slide,
  `wave`, alert strokes, eyes light up; 3 Pop, "!?" (`steal`); 4 Slam, `fire`, red flash, shake, anger mark throbs;
  5 Drop, `shield`, alert strokes, orb; 6 Slam, `boom`, white flash, big shake, "!!!" (`zap`), sweat, pan along the
  charge. 16-18 s untouched (fewer camera moves in One panel).
- **Three layouts** (`IntroLayout`, the user wanted all three to compare): each is a set of empty RectTransforms
  under `Content` (anchored top-left, so they are rects to drag in the Scene view): a slot per panel (the panel is
  scaled to its width), a shot per beat (fitted inside the view; the same object twice = the camera stays), a pan per
  beat (optional) and End. **Page**: the comic's own page, in its pixels; the camera flies from panel to panel
  (3 and 4 share a shot), closes on the Mimic for 6 and pans to the heroes, then pulls back to the whole page.
  **Webtoon**: the panels stacked in one 680-wide column, the camera scrolling down two at a time; panel 6 breaks
  out wider than the screen and the camera pans along it; End shows the whole strip. **One panel**: every panel
  alone in the middle, fitted to the width, the last one pushed off to the left; 6 is 600 tall and panned; End is
  6 whole.
  **The intro plays Page.** Webtoon and One Panel are hidden for now (2026-11-25, the user's call): their rects
  stay in the prefab, only their menu items are gone (behind the `MIMIC_INTRO_LAYOUTS` define).
- **Tools ▸ Mimic ▸ Intro**: *Layout: Page* writes `IntroComic._layout` into UIRoot.prefab (and into the running
  game; with `MIMIC_INTRO_LAYOUTS` defined, *Webtoon* and *One Panel* are back next to it); *Play Now* plays it from
  the menu in Play mode and fades back to the menu, no run.
  To see the real first launch: Edit ▸ Clear All PlayerPrefs, then Play.
- **Scaled time**, unlike the other overlays: it runs on the menu (never paused) and its first beat starts on the
  game's first frames, where an unscaled DOTween tick can be seconds long (the first-frame hitch).
- **Music** (2026-11-11, the user's call): `_music` (`bgm_intro`) plays from the first beat in place of the game's
  track, on the game's own music source (AudioManager's looping AudioSource, so the Music switch mutes it too); it
  fades out under the bite (`_musicOut`; Play Now: `_outTime`), and the game's track (`bgm_battle`) starts over as
  the run starts in the dark.
- **Art**: [art-and-audio.md](art-and-audio.md), "The intro comic". `IntroPrefabTests` checks the wiring.

### Equipment

The Imba Equipment module (`Assets/Modules/Equipment`, asmdefs `Imba.Equipment*`, imported from another
Imba game; never let it reference game code, and keep its C# as shipped but for `ApplyStats` (used by `CreateItem`,
`PreviewMerge`, `TryUpgrade`) and `EquipmentDatabase.damageSlots` (2026-12-04, see "Balance"),
`InfoItemEquipmentPopup.ShowStat` (2026-12-04, "One stat an item"), the blueprints (2026-12-04, "Blueprints" below:
`BlueprintInfoConfig`, `UpgradeCostData.Blueprint`, the service's store and `TryUpgrade`, the popup's cost row,
`EquipmentUIEvents.UpgradeFailed`),
`EquipmentUI.UpdateHeroDisplay` (total HP, the gear's Attack, below; 2026-12-07 `EquipmentUIEvents.HeroStatsChanged`,
"Power effect" below), `EquipmentUIEvents.ItemEquipped` (2026-12-07: `EquipmentUI.EquipItem`, `AutoEquip`;
"Equip effect" below) and the new marks and Auto Equip
(2026-11-12, "Dots and Auto Equip" below); re-do them after a re-import; its skill is `.claude/skills/equipment-integration`)
is a hero equipment screen: a bag, 6 slots, merge 3 same items into the next rarity, level up for coins and blueprints.
`EquipmentManager` (UI root, execution order -500) is its only bridge:

- **Hero**: the Mimic is the one hero (`"mimic"`). Base HP = `Rules.Mimic.Hp` + the hp talent, the gear's HP on top.
  The Mimic has no damage of its own, so its base damage is 0 and the screen's **Attack is the gear's alone: damage
  added to every hit of every item** (`TalentEffects.Atk`, 2026-11-06, the user's call: a flat "+3 Attack an item"
  instead of a % power index). Its icons are the stats bar's sword and heart (`ItemIcon_Gear_Sword`,
  `ItemIcon_Skill_Health`).
- **Into a run**: `RunManager.NewRun` takes `Equipment.Apply(Talents.Effects())`, and continuing a saved run
  takes it again (`RunManager.ResyncMeta`, 2026-11-05, the user's call: gear or talents changed in the menu must show
  in the run): the numbers only (HP, damage, speeds, crit, defense, dodge, lifesteal, loot, coins, range, shot speed);
  cells, tray, gift and rerolls stay as the run started. Max HP moves by the change and HP with it (never below 1).
  `EquipmentTests.ContinuedRunTakesTheGearWornNow`. Flat HP / damage and the Max HP % / Damage % bonuses come through
  the module's hero stats into `TalentEffects.Hp` / `Dmg`; every other bonus is its percent / 100 added to:

  | Module bonus | Run value | What it does |
  |---|---|---|
  | Attack Rate, Reduce Cooldown | `Spd` | items charge faster |
  | Attack Range | `Range` | item act ranges (bite reach, chain jumps, bell reach, how far shots aim) x (1 + Range) |
  | Crit Chance, Crit Damage | `CritRate`, `CritDmg` | as the talents |
  | Resource Generate | `Magnet` | chance a foe drop comes a star higher (never more drops) |
  | Bullet Speed | `ShotSpd` | item shot speeds (throw, arrow, pierce, fireball, bomb) x (1 + ShotSpd) |
  | Reduce Damage From Mob | `Defense` | share of foe hits taken off |
  | Gold From Battle | `Purse` | wave / win coins |

  `Range` and `ShotSpd` have no talent; only equipment fills them. `EquipmentTests.EachBonusReachesItsRunValue`
  checks the table.
- **Balance** (2026-11-05, retuned for the Mimic: the shipped config was another game's, a max set gave
  +460 HP / +326 % damage and level 2 cost 400 coins; 2026-12-04, the user's call: levels, prices and merge gains
  from ButtonClash's Winter Defense, see below). The assets in `Modules/Equipment/Configs` are the source of truth;
  the CSVs beside them are exported from them.
  - **Left slots (weapon, ring, necklace) give Attack only, right slots (hat, shirt, gloves) HP only**
    (2026-12-04, the user's call): in the rows, on level up and on merge. Which slots grow damage is
    `EquipmentDatabase.damageSlots` (SubWeapon, Ring, Necklace; the rest grow HP). `EquipmentTests.LeftSlotsGiveAttackRightSlotsHp`.
  - Rows (r = rarity 0..10, kept from 2026-11-06): Attack (flat damage a hit; item damage at star 1 is 7 dagger .. 32
    axe, ~14 typical, ~40-100 at star 3) weapon 1,1,1,2,2,3,3,3,4,4,5; ring / necklace 0,0,1,1,1,1,1,2,2,2,3; HP
    4 + 2r on the right slots; 0 HP on the left, 0 Attack on the right.
  - An item's stats are `EquipmentService.ApplyStats`: its rarity's row + the rank-up gain of every rarity up to
    its own + its level x its rarity's level gain (the Attack columns on the left, the HP ones on the right). A
    created (dropped), merged, levelled or loaded item all go through it, so a merged item equals a dropped one
    (`MergeEqualsADroppedItem`) and keeps its level (`MergeKeepsLevelGains`).
  - Merge gain (`DamageRankUp` / `HPRankUp`): Winter's halved, rounded down. Into Rare .. Immortal2: Attack
    +4, 6, 8, 10, 15, 17, 19, 21, 23, 25; HP +2, 3, 4, 5, 7, 8, 9, 10, 11, 12 (`MergeAddsTheRankUpGain`). A
    weapon's Attack by rarity at level 1: 1, 5, 11, 20, 30, 46, 63, 82, 104, 127, 153.
  - Levels: Winter's caps 30, 50, 70, 80, 90, 110, 130, 150, 170, 190, 210; a level gives +1 (+2 from
    Legendary1) Attack on the left, HP on the right (`DamageLevelUp` = `HPLevelUp`). The gain is the current
    rarity's for every level, so a merge into Legendary1 counts the kept levels at +2.
  - Price to reach level L (2026-12-04, the user's sheet `Equipment_UpgradeCost.xlsx`, replacing Winter's / 4 of the
    same morning): coins and blueprints of the item's slot (`UpgradeCostInfoConfig`, 210 rows `Level`, `Coin`,
    `Blueprint`; the sheet's formulas from L158 on taken as their values). L2 100 + 1, L10 500 + 6, L30 2,000 + 25,
    L50 6,900 + 60, L110 90,000 + 280, L210 9,500,000 + 1,600. To each rarity's cap from level 1 (the sheet's "Total
    Coin"): Common 25,950 coins + 302 blueprints, Rare 109,650 + 1,062, Epic 328,850 + 2,672, Legendary 2,055,350 +
    10,432, Immortal2 226,453,350 + 86,802. `EquipmentTests.UpgradePricesAreTheSheets`.
  - Bonus lines (kept from 2026-11-06), scaled to the talents' per-level steps: Damage 3 / 6 %, Attack Rate 2.5 /
    5 %, Crit Damage 10 / 20 %, Resource 3 %, Reduce Damage 5 %, Reduce Cooldown 3 %, Max HP 2 / 3 / 5 %; range,
    bullet speed, crit chance and gold kept. Damage % lines sit on the left slots only, Max HP % on the right.
    Damage % bonus lines multiply the items' damage like the dmg talent (`TalentEffects.Dmg`).
  - Saved items carry baked stats; `EquipmentManager.Resync` caps the level and recomputes them on load
    (`ApplyStats`), so a retune reaches old saves.
- **Blueprints** (2026-12-04, the user's call: "Blueprint (mảnh trang bị)" joins the level-up cost; six types for now,
  sources: wins, AFK, Daily Login). One type per slot (Weapon, Ring, Necklace, Hat, Shirt, Gloves Blueprint): a level
  up of an item costs its row's coins **and** its row's blueprints of the item's slot.
  - **Module**: `BlueprintInfoConfig` (`Configs/BlueprintInfoConfig.asset`, on `EquipmentDatabase.blueprints`): per
    `TypeEquipment` a `Name` and an `Icon`, plus `Generic` (a blueprint of a slot not rolled yet,
    `blueprint_generic.png`: two fanned sheets, sketch lines only). The icons are temporary,
    `Art/Blueprints/blueprint_<slot>.png`: a blue blueprint sheet (grid, folded corner, the pack's navy outline) with the
    slot's silhouette (the module's `Art/SlotIcons`, the empty slots' pictures) drawn on it in white, baked with PIL.
    Not a scroll: the first version (the pack's scroll + a slot badge) read as the Quests tab's icon (the user, same day).
  - **Store**: `EquipmentService.GetBlueprints(type)` / `AddBlueprints(type, n)` (or several at once, one save), never
    below 0, saved as JSON under `EquipmentDatabase.blueprintSaveKey` (`BlueprintEquipment`) beside the bag, so it lives
    in `MetaSave.Equipment` like the bag. `GetUpgradeBlueprints(item)` is the next level's count. `TryUpgrade` checks
    the blueprints, then spends the coins, then the blueprints: short of either it spends nothing
    (`UpgradeResult.NotEnoughBlueprints`, appended to the enum; `EquipmentTests.UpgradeSpendsCoinsAndBlueprints`).
  - **Item popup** (`EquipPopup.prefab`): the cost row over the buttons (`BotContainer/Coin`, now an HLG, 620 wide)
    holds two groups side by side, centred: `CoinGroup` (coin, coins owned, "/", price: the old row) and `Blueprint`
    (the slot's blueprint icon, owned, "/", needed; `InfoItemEquipmentPopup.blueprintIcon` / `blueprintText` /
    `blueprintPriceText`). The owned count turns red when short, as the coins do; the group hides at max level. A
    refused Level Up raises `EquipmentUIEvents.UpgradeFailed`: `EquipmentPage` toasts "Not enough blueprints" / "Not
    enough coins" (`ui_denied`).
  - **Sources** (temporary numbers, each blueprint of a slot type at random, `EquipmentManager.RollBlueprintType`;
    stacked one per type for the tiles, `BlueprintGain`):
    a won run, `EquipmentRewards.asset ▸ _winBlueprints` 3 x the chapter's reward multiplier (x2 on Nightmare),
    rounded (`GrantWinBlueprints`, onto `RunEarnings.Blueprints`; the result panel shows one red tile per stack, "+2"
    under its type's icon; `WinDropsBlueprints`); the AFK pile, one every `Rules.Afk.BlueprintMinutes` 40 ("AFK
    rewards"); Daily Login days 3, 6 and 7, 10, 20 and 30 of one type ("Daily Login").
  - **Testing**: Tools ▸ Mimic ▸ Cheats ▸ Equipment: +50 Blueprints Each (Play mode). `BlueprintsLiveInTheSave`.
- **Where items come from** (2026-11-05, the user's call: ButtonClash's sources, `docs/Mimic/REWARD_SOURCES.md`,
  on top of the rewards the game already had; a lost run still pays coins only). Rolled as the last wave's field
  empties and shown there (`EquipmentManager.RollWin`, from `RunManager.DropWinGear`; the field shows them for
  `Combat.WinClearDelay`, see [sim.md](sim.md) "The run's last wave drops no item"), given by `RunManager.GameOver(true)`
  (`GiveWin`; `GrantWin` is both, for tests), rates in `Data/EquipmentRewards.asset` (`EquipmentRewardsAsset`), on the
  run's `Rng`:
  - every win: 1 item (weight 75) or 2 (25), each Common (80) or Rare (20);
  - the first win of a chapter mode (`BestRecord.Wins` was 0): +1 Common, tag FIRST;
  - the first perfect win of a chapter mode: +1 Epic, tag PERFECT. Perfect = no HP lost on the last wave
    (`Stats.Taken` unchanged since that wave started; a dodge or a shield-absorbed hit costs nothing). Given once per
    mode (`MetaSave.EquipmentPerfect`, keyed by `ChapterManager.ModeKey`).
  - Each item is uniform among the config rows of its rarity, any slot, no pity (as ButtonClash).
  - The items go into the bag at once and onto `RunEarnings.Equipment`; the result panel shows one red `GainChip`
    (`Look.Equipment`) per item: its icon, its rarity, the FIRST / PERFECT tag; then one per blueprint stack
    ("Blueprints" above). `Gains` is a 5-column grid, so a big win (up to 9 tiles before the blueprints, 15 with six
    stacks on a late Nightmare) takes two or three rows; past two the tiles scroll (Game over, "Overlays and popups").
  - `EquipmentTests`: `WinDropFollowsTheRewardRates`, `FirstAndPerfectWinsAddTheirItems`.
- **Testing**: Tools ▸ Mimic ▸ Cheats ▸ Equipment (Play mode, writes the real save): one of each item, 3 copies
  (Merge lights up), Wear Max Rarity Set (every bonus line active), Clear Bag And Slots, Log Bonuses (what the next
  run gets, and what the current run has). Start a run after changing the set.
- **Coins**: upgrades spend from `WalletManager` (and the module's blueprints, above) and save at once.
- **Save**: the module's bag and slot JSON live in `MetaSave.Equipment` (its save keys -> JSON), so a
  reset save and the in-memory test saves cover it too. The module's own PlayerPrefs keys are unused, but
  for its "starter items given" flag, which it reads from PlayerPrefs directly: `EquipmentManager` sets it
  from the save (given = the bag is in the save) before the service starts, so each fresh save gets
  `starterItemIds`. `EquipmentTests` covers all of this.
- **Icons** (2026-12-04, redrawn twice that day, the user's calls): the 18 item icons
  (`Modules/Equipment/Art/Icons/01..18.png`, keyed by the id's last two digits) are new ChatGPT drawings, not the
  shipped shapes: a casual mobile-RPG look (two-tone cel shading, dark outline, chunky stubby shapes, weapons on
  the 45 degree diagonal, very few details), the commons in plain material colours (steel, wood, leather, cloth; no
  red on the weapons). The bow is a wooden bow crossed with an arrow, the sword short and broad. The names stay
  the CSV's (`EquipmentBaseConfig.csv` / `EquipmentInfoConfig`): an icon follows its item's name, a redraw never
  renames an item nor touches the CSV or a config (the user's rule, 2026-12-07). All 512 px with the picture's long side 450 px, so every card shows its icon
  the same size. The originals and `import_equip_art.py` (writes them over the module's PNGs, guids kept) live in
  `tools/mimic/equip_art/` on the art machine only, not in the repo (the user's rule: generator tools stay local). `10112.png`, `cup.png` and `SlotIcons/` are not item
  icons and were left as shipped.
- **Menu**: the Equipment tab (`MenuScreen.Tab.Equipment`, where the Items tab was). `EquipmentPage` holds
  `EquipmentScreen.prefab` (a nested prefab under `EquipmentPage/Screen`); the screen draws itself. The
  module is laid out for a 1080-wide canvas, ours is 720: `Screen` carries `UiScaleFit` (`_refWidth` 1080),
  which scales it by page width / 1080 and sizes it to cover the page. The bag's scroll (`Bottom` > `Scroll View`)
  hangs off the screen's root, not `Middle` (a fixed band under the top): its top 1114.9 under the screen's top,
  its bottom on the screen's bottom, so it ends on the tab bar and grows with the screen; its grid has 90 of bottom
  padding so the last row clears the Equipment tab's raised helmet (2026-12-14: inside `Middle` it ran ~210 px
  past the tab bar on 9:16 and the last row could not be scrolled into view). The tab's badge is
  `EquipmentManager.HasNews` (below). UI clicks play `UiSfx.Place` (`EquipmentUIEvents.ButtonClicked`).
  Coming in, it cascades like the other tabs (`MenuPage.Cascade`, 0.28 s a piece, 0.03 s apart, the first 30):
  `EquipmentPage._pieces` (shadow, Mimic, the slots row by row, stats, name, EQUIPMENT band, wired in UIRoot),
  then the bag's cards in list order. The screen rebuilds its bag on enable and destroys the old cards only at
  the end of the frame, so the page takes the last `Bag.Count` active children of `_bag`.
- **Dots and Auto Equip** (2026-11-12, the user's call). Red dots (`EquipmentNoticeDot`, the pack's
  `Alert_Diamond_Single_Red`):
  - **Tab**: a new item that came in since the screen was last opened, or three that can merge
    (`EquipmentManager.HasNews` = `EquipmentService.HasNew` || `CanMergeAny`).
  - **New item** (the user's call, 2026-12-03: a new card's dot goes when its info is opened or the screen is
    left; a dot kept until each card was tapped read as stuck): `EquipmentItemData.New` and `Noticed`, saved with
    the bag. `AddToBag` (drops, win rewards, starter items, cheats) sets `New`; a merge result, an item taken off
    and an equipped one are never new. Opening the screen (`EquipmentUI.OnEnable`, `EquipmentService.NoticeNew`)
    sets `Noticed`, so the tab's dot goes; tapping the card (`EquipmentUI.OnItemClicked`, `MarkSeen`) clears `New`
    on it and on every copy of it (same id) in the bag; leaving the screen (`EquipmentUI.OnDisable`,
    `MarkNoticedSeen`) clears `New` on every `Noticed` item, so the next visit shows no dot on them. An item that
    came in while the screen was open is not `Noticed` and keeps its dot.
  - **Card** (the user's call: merge dots only where merging happens): on the equipment screen, new only
    (`ItemEquipmentUI.SetItem` `isNew`); in the merge popup, three of it can merge (`showMergeNotice`).
  - **Merge popup** (`MergeUI.PopulateList`): every item that can still rank up, the ones with three copies
    first wearing the merge dot, the rest after in the bag's order (they stay in sight: what is short of three).
  - **Merge button**: some three items can merge (`EquipmentUI.mergeNotice`).
  - **Auto Equip** (`Equipment_Bar/Button_AutoEquip`, left of the band, mirroring Merge, on
    `Button_01_Mian_s_Bg_Green`, "Auto Equip" auto-sized 24-42; wired to `EquipmentUI.autoEquipButton` /
    `autoEquipNotice` in `EquipmentScreen.prefab`, its click added in code). `EquipmentService.AutoEquip` puts the
    bag's strongest item on every slot it beats (an empty slot takes the best there is) and sends what it
    replaced back to the bag. Stronger = `CompareStrength`: Damage (the Mimic's Attack), then HP, then rarity,
    then level; a tie keeps what is on. Its dot: `CanAutoEquip` (some slot has a stronger item in the bag).
  - `EquipmentTests`: `DropsAreNewUntilTheScreenTakesThem`, `AutoEquipWearsTheStrongest`.
- **Merge effect** (2026-11-12, the user's call, after the talent level-up merge in `TalentReveal`). The module
  has no tween library, so it asks the game: `IEquipmentMergeEffect` (module), set on
  `EquipmentUIEvents.MergeEffect` by `EquipmentMergeFx` (`EquipmentPage/MergeFx` in UIRoot) while the page is
  up. `MergeUI.OnMergeButtonClicked` hides the Merge button and calls `PlayGather`; the merge itself
  (`DoMerge`) runs when it calls back, then `PlayReveal` gets the merge-complete popup's card. Without an effect
  the merge happens on the tap, as shipped.
  - **Gather** (about 1 s): the three input cards swell (x1.12), fly one after another (0.07 s apart, 0.35 s,
    InBack) into the result slot shrinking to x0.55; on the last landing (`sfx_merge`) the page blinks white
    (`MergeFx/Blink`, 0.85) and the result card punches; 0.2 s later the merge happens and the cards are put
    back. `MergeFx/Blocker` takes every tap meanwhile.
  - **Reveal**: `sfx_evolve`, the popup's card pops from 0 (0.45 s OutBack, after 0.3 s, as the popup slides in).
  - No glow and no rays (the user's call, 2026-11-12: the gold glow and the turning rays looked off; they were
    taken out of the code and the prefabs).
  - Leaving the page mid-gather (`EquipmentMergeFx.OnDisable`) puts the cards back and never calls back:
    nothing is merged. Timings are on the component.
- **Power effect** (2026-12-07, the user's call: green arrows up when stronger gear goes on, the same going down).
  When the screen's Attack or HP moves while it is up, `EquipmentUI.UpdateHeroDisplay` raises
  `EquipmentUIEvents.HeroStatsChanged` (`HeroStatsChange`: the change of each, and their two value texts). It
  compares with what it drew last for the same hero, so equip, unequip, Auto Equip and levelling up a worn item
  (seen as the item popup closes, which redraws the screen) all play it; the screen's first draw on enable and a hero
  switch do not. `EquipmentPowerFx` (`EquipmentPage/PowerFx` in UIRoot, between `Screen` and `EquipFx`) plays it,
  1.3 s, on unscaled time, sized by the Mimic's box (`_hero` = the screen's `Character`). The first take (ten
  outlined stat arrows washing over the Mimic) was turned down the same day: too many arrows, too much ink; the
  second's column of light and glow behind the Mimic went too ("bỏ glow đi": arrows, sparks and numbers only). Now:
  - **Arrows, over the Mimic**: 4 pooled `Arrow0..3`, 48 x 72, x1-1.3, colour baked (`Fx/power_up` / `Fx/power_down`:
    light head, body, tail fading out, halo, no ink), in even lanes over 75 % of the box's width, 0.1 s apart in a
    shuffled lane order, 0.75 s each. Up: from 0.1-0.35 of the box up, rise 0.8 of its height (+-15 %). Down: from
    -0.05-0.2 above its top, sink 0.6, so they stay off the stats row. Both ways when the stats moved both ways (lanes
    take turns).
  - **Sparks**: 8 `Spark0..7` (`Fx/twinkle`, tinted `_riseSpark` / `_fallSpark`), drifting the arrows' way 60-130
    over 0.5-0.8 s, starting within 0.45 s, growing in and shrinking out. None when one stat rose and the other fell.
  - **Numbers**: a stat that moved turns `_rise` / `_fall` (the stats bar's colours, `MimicStatsView`) with one pop
    (x1.3), holds 0.9 s, fades back in 0.4 s; its change (`AttackFloat` / `HpFloat`, AfacadFlux `_OutlineDark` 32,
    "+12" / "-120") pops in over its row, centred on the number, and rises 30 as it fades (1.2 s).
  - A rise plays `ui_upgrade` (`UiSfx.Upgrade`); a fall plays nothing (the tap already clicked).
  - A new change cuts the last one short; leaving the page (`OnDisable`) stops it and puts the numbers' colour and
    scale back. Timings are on the component. The two arrows are baked by `jobs_fx.js` ("power arrow"); the PNGs in
    the repo were drawn to the same recipe offline, as the bake needs the deleted demo.
  - **After an equip it waits for the landing** (2026-12-07): while an icon of the equip effect is still flying
    (`_equip.LandsIn` > 0, `_equip` = `EquipFx`), the whole effect starts that much later (a `DOVirtual.DelayedCall`,
    killed by `Stop`, so a newer change or leaving the page drops it), the Mimic's box taken when it starts. Level-up,
    unequip and redraws play at once. The stat's number already reads the new value during the flight
    (`UpdateUI` writes it at once); only its pop and float wait.
- **Equip effect** (2026-12-07, the user's call: "a little animation of the item going into its slot"; slowed down
  the same day, "too fast", and the swap redone: the old item used to vanish as the new one took off; then started on
  the bag card: from the popup's own card, the popup gone, it seemed to come from nowhere). The module raises
  `EquipmentUIEvents.ItemEquipped` (`ItemEquip`: the item, `Previous` = the one it replaced, `From` = its bag card,
  `Slot` = its slot's card) right after equipping and before the redraw, so the bag card is still in place: the info
  popup's Equip (`EquipmentUI.EquipItem`, the card tapped to open the popup) and Auto Equip (once per slot it filled). `EquipmentEquipFx` (`EquipmentPage/EquipFx` in UIRoot,
  between `PowerFx` and `MergeFx`; 6 pooled `Old0..5`, `Ring0..5`, `Icon0..5`) plays it on unscaled time, about 0.8 s
  to the landing:
  - The slot's card is hidden (scale 0). The item's icon (`EquipmentService.LoadIcon`) sits on its bag card (gone
    from the bag the same frame) at 80 % of the card, lifts x1.25 (0.25 s, OutBack), then flies on a low arc (90 up at the middle, CatmullRom) into the slot in
    0.55 s, speeding up (InQuad) and shrinking to 80 % of the slot. No card to start from: it drops in from 140 above.
  - **A swap**: the replaced item stays in the slot until the new one hits it, drawn by a stand-in (`Old0..5`:
    instances of the module's `ItemEquipment.prefab`, `SetItem(previous)`, a CanvasGroup that takes no taps, placed
    and scaled over the slot); at the hit it is knocked out: hops 30, drops 160 below the slot (towards the bag),
    shrinks to x0.6 and fades (0.45 s).
  - Landing: the slot's card comes back at x1.25 and settles (0.4 s, OutBack); a ring (`Fx/ring_glow`, `_ringTint`
    gold) spreads from the slot x0.6 to x1.8 as it fades (0.55 s); sfx `place` (`UiSfx.Place`, the belly's drop).
  - **The bag closes up behind it** (2026-12-10, the user's call: the bag re-sorting at once, under the flight, looked
    clumsy). The module rebuilds the bag's cards, sorted, in the frame of the equip; `EquipFx` takes the cards' places
    at the first `ItemEquipped` of that frame (the bag is `From`'s parent, no wiring), and in its `LateUpdate` each new
    card that moved starts from its old place and slides to its new one (0.35 s, InOutCubic) once the last icon has
    lifted off; the card of the replaced item pops into the bag (x0 to x1, 0.3 s, OutBack) halfway through its
    stand-in's fall. Only the cards' children move: the bag's `GridLayoutGroup` places the cards themselves. A new
    card's place is the old card's of the same rank (an equip never makes the bag longer). Unequip still redraws the
    bag at once (no event before its redraw).
  - Auto Equip's icons all show on their cards at once and leave 0.12 s apart. A new equip into a slot still in flight puts that slot back at once; leaving
    the page (`OnDisable`) does it for all and hides the rig. `LandsIn` (seconds to the last landing) is what the power
    effect waits for. Timings are on the component.
- **A tap outside closes the item info popup** (2026-11-12, the user's call, like the game's other popups):
  `EquipPopup/Close Button Panel` (its dim) carries a Button (no transition) calling
  `InfoItemEquipmentPopup.Close`, as the X does; the box (`Noti Popup (1)`) takes taps inside. The
  merge-complete popup's dim already closed it.
- **Leaving the tab closes the popups** (2026-11-12, the user's call): `EquipmentUI.OnDisable` shuts the item
  info popup and the merge panel, `MergeUI.OnDisable` the merge-complete popup, so the tab always comes back on
  the equipment panel alone.
- **Item info popup text** (2026-11-12, the user's call: too small once the 1080 layout is scaled to 720). In
  `EquipPopup/Noti Popup (1)`, all auto-sized (min 21.5 since 2026-12-03, 20 px at the popup's scale; see "Nothing
  under 20 px"; the module's other texts min 30) up to: name 50 (box 60 high), rarity 34 (box 46), Level and
  its value 42 (box 58), Attack / HP labels 30, their values 50, Equip / Level Up 42; the bonus lines (the
  `BonusItem` template of both bonus lists, the merge-complete popup's too) 40, rows 58 high. The merge-complete
  popup's text matches since 2026-11-16 (set on `MergeCompletePopup.prefab` itself): name 50, rarity 34, Attack / HP
  labels 30, their values 50.
- **One stat an item** (2026-12-04, the user's call, with the left / right split of "Balance"): the item info
  popup, the merge panel's preview and the merge-complete popup show Attack alone for a weapon, ring or necklace
  and HP alone for a hat, shirt or gloves (`InfoItemEquipmentPopup.ShowStat`, by `EquipmentService.GrowsDamage`;
  no item in the merge preview: neither). The two stat rows (`Stat_Attack`, `Stat_Hp`, each the parent of its
  value text) sit in the same place, the middle of where the pair stood: x -16.3 in `EquipPopup`, 25.8 in `Merge`,
  -18.2 in `MergeCompletePopup`.
- **The info popup's card frame is mirrored** (2026-12-04, the user's call: this popup only; the slots, bag and
  merge cards keep the pack's way): its cut corners sit top-left and bottom-right (`ItemFrame_Square_02` has them
  top-right and bottom-left). `EquipPopup` overrides its card's `Bg (1)` to scale x -1, which mirrors the frame
  layers under it and not the icon, level or stars.
- **The info popup's bonus list fits its three lines** (2026-12-04, the user's call: too much room under them;
  every item has exactly three bonus lines). The list is 200 high (was 308): `EquipPopup` overrides `UIBonusList`
  to 200, its `Scroll View` to 184.2 and `Content` to 184 (10 top padding + 3 rows of 58), so the merge-complete
  popup's list, the same prefab, is unchanged. The box is 108 shorter (`Noti Popup (1)` 650x592) and what sits
  below the list or is not anchored to the top moved by it: `Info (1)` y 345, `BotContainer` y -604, the level
  row's `Grey Bar` y 160.9 (centre-anchored). The box keeps y 101.9, so the frame stays centred.
- **Item info popup size** (2026-12-03, the user's call: too small). `EquipPopup/Noti Popup (1)` is scaled 1.4 as
  one piece (frame, text, buttons together; its rect stays 650x700): 910 of the module's 1080 wide, about 600 px on
  our 720. `EquipmentPopOut` (slide-in, `inplace` off) moves the box only, so the scale holds while it plays.
- **Slices** (2026-11-16, the user's call: the buttons looked squashed). The module is laid out at 1080, so a
  sliced image's pixels-per-unit is set for 1080, not for our 720:
  - `Button_01_Mian_s_*` (104 px high, borders 35 bottom + 26 top): pixels-per-unit = 104 / the button's height, so
    the sprite keeps its own height ratio and the 3D lip its thickness (the menu's buttons do the same at 720). At
    the module's old 0.667 the borders came to 91 px, more than a 90-high button: the lip took half of it. Now: the
    band's Auto Equip and Merge 220x90 (1.156, were 200 wide), the info popup's Equip / Level Up 230x110 (0.945), the
    merge panel's Merge 350x119 (0.871) and back 180x140 (0.743, 40 in from the left edge, was 10). A label sits
    on the face, above the lip (bottom inset 12-14).
  - `StageFrame_02_Bg` (the bars behind Level, Attack and HP in both popups, 50 high, borders 25): 1, so its
    pointed ends are not squashed.
  - Both popups: the item card is 25 in from the frame's top as from its left (`ItemEquipment` y -110) and the
    Attack / HP row 14 lower (`Info (1)` y 453; 345 in the info popup since its box shrank, see above) to clear it. The info popup's frame reaches 30 further below the
    buttons (`Skin` 146 below the box), `BotContainer` 7 lower, and `Skin/Fill` takes taps so a tap on the frame
    does not close it.
- **Look** (2026-11-05, the user's call: the tab looks like the other tabs). The module's chrome came from Layer
  Lab GUI Pro-SuperCasual, which this project does not have, so its prefabs were restyled in place with the
  menu's own kit (see "Look"): ground `#2A2342`, hero area `#2F2750`, the EQUIPMENT band `#151428`; slots and item
  cards `ItemFrame_Square_02_White_*` (the card's Bg is tinted by rarity at run time; since 2026-12-04 the card is a
  180 x 180 square (icon 144), the bag and Merge grids' cells 180 x 180 with 25 spacing (5 columns fill the
  1000 px content), the worn slots' and Merge slots' cards 180 too (the item info and merge-complete popups keep
  theirs at 150), its CornerDeco deleted, and its Bg
  `Ui/equip_card.png`: a grey rounded tile with a dark outline, a raised rim with a thicker bottom lip and a sunken face,
  drawn by a local tool (`equip_art/make_card_frame.py`, not in the repo) in grey so the rarity tint colours it; the user's calls and
  reference, Simple, not 9-sliced, as the card is always square);
  Merge / Equip on
  `Button_01_Mian_s_Bg_Yellow`, Level Up / back on `_Green`; popups (item info, merge complete) wear the dialogs'
  frame on the dialogs' `#120D22C8` dim: a `Skin` first child of `Noti Popup (1)` with the Talent popup's layers
  (`Popup_Box_Bg` `#2B2242`, `_Deco1`, `_InnerBorder1`, `_Border`, the `SkinTop` knob), offsets x 1.5 and
  pixels-per-unit 1 (the dialogs' 1.5 at 720 = 1 at the module's 1080); on the info popup it reaches down over
  `BotContainer` (the price and buttons), and the bonus list and `BotContainer` sit 30 in from the sides, close `Button_Convex_Circle_02_Red`, bonus list `ListFrame_01_Bg`; stars `Grade_Star`. Stat
  icons are the stats bar's `ItemIcon_Gear_Sword` and `ItemIcon_Skill_Health` (the talents' tooth and wood until
  2026-11-06), each with the bar's green `Icon_Add_02` plus at its lower right (a `Plus` child, 40 % of the icon): they
  are bonuses, as on the bar. The screen's Attack is the gear's share (`EquipmentUI.UpdateHeroDisplay`); its HP is
  the total max HP (`GetHeroHP`), and its heart has no `Plus`. In a run the
  stats bar's total ATK counts the +Attack in once per firing item (`BellyDamage`), the +ATK cell shows the share per
  item, and an item's info card shows the item's own damage (`ItemFiring.OwnDamage`) then the +Attack in its gain
  colour, "15 +3" (2026-11-06, the user's call; the chip values have rich text on; the total goes up 18 when it lands); a heal / shield / coin item gets none. A hit's
  damage number in the field is the real one (with the +Attack). Text: titles GermaniaOne `_OutlineDark`
  `#FBF4BD`, labels AfacadFlux `_OutlineDark` `#A99BD0`, button labels AfacadFlux on yellow `#8E464C` / on green
  `#257358`. The slot-type filter bar under the band and the background pattern are off; the CornerDeco
  `UI_addtive` material is cleared. Every text is AfacadFlux / GermaniaOne and the merge dot is the tabs'
  `Alert_Diamond_Single_Red`: nothing in the module uses the package's `_Template` (Helvetica, `CoinText`, its
  sprites; the nested `CoinText` was unpacked) or `_Gameplay` folders any more (2026-11-05). **Re-importing the Equipment package overwrites all of this** (the module's
  prefabs are edited by hand from here on, like ours).
- **The Mimic in the middle** (2026-11-06, the user's own picture: lid tilted open, tongue out). It idles on a
  `Rig` under the module's `Character` (whose own image is off; the page's pop-in scales `Character`, the idle
  scales `Rig`), over the game's `chest_shadow`, between the two slot columns. Three layers in
  `Art/Equipment/`, cut from the picture at 655x620 (`Rig` 435x412): `mimic_portrait.png` the body WITHOUT the
  tongue (the teeth, lock and rim behind it painted in by ChatGPT, then laid back over the original so only the
  tongue's place changed), `mimic_tongue.png` (outline redrawn) and `mimic_eyes_shut.png` (lids + a lash line,
  inactive). `MimicIdle` on `Rig` (DOTween, unscaled time): breathing (squash on the feet), a blink every
  2.2-4.5 s (one in four double), the tongue wagging +-4 degrees about its root and every 2.5-5 s pulled in to
  0.85 x 0.3 and sprung out. `tools/mimic/mimic_portrait.py` drew the old portrait: do not run it, it would
  overwrite the body. The module's `RawImage` (a 3D hero preview) stays hidden: there is no `IEquipmentHeroPreview`.
- **Fonts on the screen instance**: the UIRoot instance of `EquipmentScreen` must not override fonts (an
  AfacadFlux pass over UIRoot had left 26 such overrides; they were reverted). Change text on the module's prefabs.

### The old menu's UX (Talents, Items, page frame)

Taken from the deleted ColorTD menu (`git show 18efe2ed:Assets/_TDColor/...`: `TalentsPageUI`,
`TalentDrawRevealUI`, `UnitsPageUI`, `PageHeader`), drawn with the FantasyHero pack (see "Look").

- **Page frame.** Every list tab is a flat navy ground (no icon pattern), its title on a
  `Title_Ribbon_02_Purple` banner (the old `PageHeader`), then the page body down to the tab bar.
- **The Talents grid scrolls** like the other tabs: `Cards` (ScrollRect) > `Viewport` (RectMask2D) > `Grid`
  (3-column GridLayoutGroup + ContentSizeFitter, pinned to the top), between the header and DRAW.
- **Talents = a fixed draw path.** The page shows one `TalentCard` per talent, in the order the draw
  path first reaches it, so the grid reads as the unlock path. A talent not drawn yet lies face down
  (a dim "?") and takes no taps; a drawn one wears its grade colour on the frame (`MimicPalette.Grade`),
  a level badge (green MAX at the top), icon and name, and opens `TalentDialog` (grade name and frame
  colour, level, now / next line; no stars since 2026-11-10, the user's call: stars read as an item's merge
  level). **DRAW** buys the next step of `GameData.TalentPath` (see [sim.md](sim.md)):
  cost pill red when short, red "!" when affordable, grey ALL DRAWN at the end.
- **DRAW X10** (2026-11-20, the user's call): an orange button (`DrawTen`, no badge) that buys the next ten
  steps of the path at once for the sum of their prices (`TalentManager.NextDraws` / `TryDrawMany`: one spend,
  one save, one `Changed`). It shows only while ten steps are left **and** the wallet covers all ten; otherwise
  it is hidden (never grey) and DRAW stands alone in the middle. While it shows, DRAW moves to the mirror of
  its x and takes its width (290), so the prefab authors only X10's place. The button row sits at y 126
  (bottom edge 64 over the tab bar, top 188 under the grid's 200): X10 stands right over the Talents tab, whose
  selected icon sticks out 56 px over the bar and covered the buttons at the old y 86.
- **The reveal** (`Popup/TalentReveal`, port of `TalentDrawRevealUI`): four card backs fan in, gather,
  get dealt and spin down, then the drawn card flips up. A level up splits into OLD and NEW cards
  that merge inside a white flash with a ray burst (`banner_rays_gold`), a glow and a screen blink;
  the level ticks up in the light. Then the effect line and TAP TO CONTINUE. The draw is paid and
  saved before it starts. A tap mid-way skips to the end (silently), the next tap closes it. While it
  plays the Talents page keeps its old state (`_holding`), then scrolls the drawn card into view
  (`_scrollToTime`) and punches it. **X10** (`PlayMany`) runs the same backs, then deals ten face-down
  cards from the pile into `Stage/Many` (ten slots authored in rows 3-4-3 at scale 0.8) and turns them over
  one by one (a squash on x, the face swapped in at its thinnest), each at the level its step gives; no
  effect line. Closing punches every drawn talent on the page and scrolls to the deepest one.
- **Items = the old Units page, view only** (the Encyclopedia's Items page since 2026-11-04). UNLOCKED (gobbled at least once) over TO BE UNLOCKED,
  each a ribbon over a 3-column grid of `ItemCard`s: name pill over the top edge, the item block with its
  picture over it (`ItemArt`: two preserve-aspect Images, centred over one rect; each sprite is baked
  once, so each Image is turned on its own, its sides swapped on a quarter turn),
  best stars, a tag (rarity, or EVOLVED with the evolution's name as the card name). **Rarity is hidden since
  2026-11-09** (the user's call: items are not told apart by rarity for now): `CollectionPage._showRarity` is off,
  so a card has no rarity tag (only EVOLVED shows) and no rare / epic frame, and `ItemDialog` drops its rarity
  text from its `SubRow`. Tick it to bring it all back; the page's order and the
  drop weights still go by rarity. A locked card
  shows the shadow under a lock and its chapter. The shadow of anything not met yet (`ItemArt`,
  `BookTile`, `FoeDialog`) is the sprite tinted pure black (2026-11-04): an Image tint multiplies, so any
  other colour lets the sprite's detail through. A card opens `ItemDialog` (or first collects its coins:
  "Item rewards" above). Items have no level to buy: the old page's UPGRADE was left out on purpose (it would
  change the demo's balance).
- **The item popup** (`Dialogs/Item`, `ItemDialog`; 2026-12-03, the user's call from another game's item card, laid
  out as the pack's chest info popup): the item (`Art/Item`, 300 x 170) hangs over the panel's top edge on a soft gold
  glow (`Art/Glow`, `Image_Glow_Circle_03`, owned items only), so the panel's top ornament (`SkinTop`) is off. Under
  it the name (54), the `SubRow` (the tags as pills in their colours, as on the info card, then the best stars on a
  dark pill), what it does (26), then its key numbers as up to three `ItemStatBox`es (icon + number over a label,
  188 x 108): Damage or Heal / Shield, then Cooldown, then Armor, Coins per wave, or a booster's Damage / Speed boost;
  the Bomb, with none of these, shows its Blast damage (the spit). The numbers are the item's own at one star
  (`ItemDef.At(..., 1)`), before talents, mutations and its neighbours' buffs. No "damage x1.85" a star any more
  (the user's call): only the two evolutions keep a row (`Evos/Evo0`, `Evo1`, `TierRow`: stars, "Evolves: name", its
  line), then where it drops. A row reached (the item's best star is at least its star) and one not reached look
  apart at a glance (the user's call, 2026-12-03: a row only dimmed read the same): reached, a lit purple fill in a
  3-px gold ring (`Border`, the fill's sprite 3 px bigger behind it), gold stars, the name in the evo style and a green
  check (`Mark/Check`); not reached, a dark fill, grey stars (`ItemIcon_Star_Disable`), grey name and line and a lock
  (`Mark/Lock`). Not owned yet: the shadow, "???", "Gobble it once to see more." and where it drops; no tags, numbers
  or evolutions. The popup has its own `Dim` (first child, `#0B0613` at 0.92, no raycast: a tap still reaches the
  backdrop) over the dialogs' shared backdrop (0.78), which let the menu show through (the user's call, 2026-12-03);
  together about 16 % of the menu's brightness is left (blending is linear; 0.97, about 10 %, was too dark).

### Overlays and popups

- `UiOverlay` is the shared base: a dim layer, a centred 660-wide panel that sizes to its content,
  and a fade/pop on show.
- **Game over** (`GameOverOverlay`, 2026-10-30, the user's call: the boxed popup did not read as a
  result screen) is laid out as the pack's `Play_Result_Victory` / `_Defeat`, with no popup box: the
  `Panel` is a bare 720-wide vertical layout on an opaque dark dim (2026-11-04, the user's call: at 96 %
  the fight still showed through; see "Look" on dims in linear space). `Emblem` holds `Win` (`Title_Result_Victory`
  on a gold `Image_Glow_Circle_03` and the `Effect_Lihgt_02` rays) and `Lose` (`Title_Result_Defeat` on
  a grey glow); the script shows one, and the ribbon text ("VICTORY" / "DEFEATED", 2026-11-04) lives in
  the prefab. Then one line of where (a loss adds "Fell on wave N / 10" above it), a REWARDS head
  (`Title_LineDivider_03`), the reward tiles, a STATS head, the eight run numbers in `StatsBox` (the
  menu rows' `ListFrame_01` frame: frameless numbers over the fight did not read) and the `Buttons` column.
  Every text that sits straight on the dim uses an `_OutlineDark` font.
  **Buttons** (2026-11-05, the user's call; MENU / PLAY AGAIN are gone): `Double` (x2 COINS, green, the
  `Pictoicon_Movie` clapper from GUI Pro-CasualGame, 320x76, text 30) over `Home` (orange, 440x100, text 42),
  both cloned from the pause popup's buttons. HOME is the main button, bigger and easier to hit than the x2
  (the user's call, 2026-12-03; it was x2 440 over HOME 300, both 84 tall). The x2 and HOME are both there from the start (the user's call, 2026-12-03: HOME no
  longer waits 2 s). The x2 shows only from chapter `Rules.Meta.DoubleFromChapter` (2) on, and only with coins to
  double (`RunManager.DoubleOffered`); chapter 1 never offers it. Each button sits in its own slot (a `CanvasGroup`),
  so nothing in the column moves. The x2 pays every coin of the run once more (`RunManager.DoubleCoins`, once
  per game over, the save written at once); the coins tile shows the doubled amount and punches
  (`_coinPunch`), the x2 fades out (`_buttonFade` 0.25 s). It is paid only once its rewarded ad (`RV_DoubleCoins`)
  was watched to its reward. A reward tile (`GainChip`) is the pack's
  `ItemFrame_Square_02` at 120 px: colour by kind (coins yellow, XP blue, level up green, unlocks
  purple, Equipment items red), the amount or name over the icon's foot, and a
  `Label_Grade_TaperedRight_01` corner tag on a level up ("UP!"), the Nightmare unlock ("NEW"; a new chapter
  gets no tile) or a first / perfect win's
  item ("FIRST" / "PERFECT"). `Gains/Viewport/Content` is a 5-column grid: five tiles fill the 640 content width
  exactly, more wrap to a second row (Equipment, "Where items come from"). `Gains` is a `ScrollRect` at most two
  rows tall (2026-12-10, the user's call: a big win pushed HOME below the screen): `FitGains` sets its
  `LayoutElement` to the grid's height, up to `_maxGainsHeight` (258 = two rows), as `ChestDialog.FitList`
  does; a third row scrolls, and the list starts on its first row at each show. **A tap on a tile names it**
  (2026-12-14, the user's call): the gear's own name ("Iron Sword"; the tile shows only its rarity), the blueprint's
  ("Weapon Blueprint", `EquipmentManager.BlueprintName`), or "Coins", "XP", "Level Up", "Nightmare", in the `TipBubble` over the tile (`GameOver/Panel/Tip`, bounds the panel;
  a second tap on the tile, 2 s or the overlay closing closes it). The tile's pictures are not raycast targets, so the chip root carries a
  see-through `Image` and a `Button` (`GainChip._tap`, no transition); `GainChip.Named(name, onTap)` is set by `GameOverOverlay.Refresh` on every
  tile it fills (`Tile`; a pooled tile keeps the last name it had, so it is set each time). The other `GainChip`s (rewards
  popup, chests, AFK) have no button. The Tower test `AResultTileNamesItselfWhenTappedAndOnlyThen` covers it, and
  `TheTowerScreensAreOnThePrefabAndWired` the wiring. The `Viewport`'s `RectMask2D`
  is padded 8 px out left, right and top, so the corner tags and the tiles' pop are not cut. On show the emblem
  lands from 0.6, the rays turn (24 s a turn, win only) and the tiles pop one by one; it plays once
  per show, not on every `Refresh`.
- **Reward** (`RewardOverlay`, 2026-11-02, the user's call: three cards side by side, after the pack)
  is laid out as the pack's `Play_Choice_Skill`, its pieces cloned and scaled from the pack's 1080
  canvas to ours (rects, sliced ppu x1.5, text x2/3), no popup box: a `Title_Ribbon_01_Purple`
  ("Burp... so full!"), one line (wave cleared, belly cells, HP), three `FlagFrame_01` cards, then
  the eye and REROLL (green, the dice and "Reroll (n)" while free rerolls last). **Buttons** (2026-12-07, the GD's
  sheet, row 88): the eye centred under the cards and REROLL centred under the eye, placed by hand (`Buttons` is
  top-anchored at -697, `Peek` at its top, `Reroll` 96 lower; the row's HorizontalLayoutGroup, which put them side by
  side, is gone, and with it the scene's stale overrides of REROLL's rect). REROLL hiding leaves the eye where it is. **REROLL for a video** (2026-12-03, the user's
  call): once the free rerolls are spent (or with none, the usual case since Extra Reroll left the talents), REROLL
  shows `Buttons/Reroll/Group/Ad` (`Pictoicon_Movie` in the label's dark green, as the game-over x2) in place of the
  dice (`Icon`) and reads "Reroll"; a tap shows a rewarded ad (`RV_Reroll`) and, watched to its reward, deals a new
  set (`RunManager.AdReroll`). `Rules.Reward.AdRerolls` (1) a draft, offered again by the next draft; then REROLL
  hides. An ad that did not show or was skipped leaves it, with the "No video" toast. Never in the first-run guide's
  run (`TutorialRuntime.LocksRunButtons`). **GET ALL for a video** (2026-12-11, the user's call: on every draft; the rules in
  [sim.md](sim.md) "GET ALL for an ad"): `Buttons/GetAll`, REROLL cloned on `Button_01_Mian_s_Bg_Yellow` (its deco white
  50 %, the clapper and "Get All" in the yellow buttons' maroon ink), shows while `RunManager.TakeAllOffered`; with
  REROLL up too they stand side by side under the eye, REROLL at -`_pairX` (112) and GET ALL at +112, one alone in the
  middle (`SetX`, in `Refresh`). A tap shows a rewarded ad (`RV_GetAll`); neither button takes a tap meanwhile (`Ask`).
  Watched to its reward, `MimicGameManager.AdTakeAll` takes every card, each item card's item flying in from its own
  card's picture (as a tapped card's), and the overlay goes. An ad that did not show or was skipped leaves it, with the
  "No video" toast. Never in the first-run guide's run. Each set is dealt once (`RunManager.DealCount`). **The eye** (`Buttons/Peek`, above REROLL, 2026-11-12, the user's call:
  Route Raid's "eye", to look the board over before picking): a 104-wide `Button_01_Mian_s_Bg_Blue` plate with the
  white `Pictoicon_View` (GUI Pro-CasualGame). It is a `PeekButton`, not a Button: **held**, the overlay's group (dim,
  title, cards, REROLL) fades to nothing over `_peekFade` 0.18 s and stops taking taps (`interactable` off; the dim
  still swallows them), so the belly, the field and the HUD show; let go (or the finger slides off and lifts, or the
  overlay goes) and it fades back. The eye keeps showing: its own `CanvasGroup` ignores the overlay's. It sinks to
  0.88 while held. **A tap on a card takes it** (the pack's SELECT button
  and its select-then-confirm were tried and dropped, the user's call); the card shrinks while pressed
  (`UiPress`). An item card's item then **flies out of the card's picture** into the tray (or the belly) as the
  overlay goes (2026-12-09, the user's call; `_frame` is `UIRoot/ToastFrame`, read to turn the picture's place into
  logical px; see [belly-and-input.md](belly-and-input.md) "A reward card's item flies in"). Cards sit at a fixed step (`_cardStep` 220, the flags overlap at their clear edges),
  centred when fewer than three. A card (`RewardCardView`): a tag (`Label_Grade_Tapered_01`: ITEM /
  MUTATION / MERGE), the name, the icon, the description (auto 16-22, down to just above the bottom
  row), then an item's stars or a mutation's level gems (`Grade_Gem`, a slot per level up to `Max`,
  filled up to the level it would reach; "Lv N" past four). No item shape cells: they read as stray
  squares (the user's call). `Rules > Reward.ItemCards` is 1 (one item card, two mutation cards; see
  [designer.md](designer.md)). **Coloured by kind** (`RewardCardView._item / _mutation / _owned`, the
  user's call, 2026-11-11): ITEM green (`FlagFrame_01_Bg_Green`), MUTATION blue (`_Blue`), and an item card
  with a twin in the belly or the tray (`RewardCard.Owned`: an owned copy, or a new item that happens to match one)
  is a MERGE card in orange (`_Yellow`); taken, it merges at once. No twin, it says ITEM (bug 54, 2026-11-12). The star row and the level gems
  carry the grade. (On 2026-11-09 cards were coloured by star / level on one scale, green to red, and the
  MERGE look was dropped; before that items were blue, owned copies orange, mutations purple.)
- **Pause** (`PauseOverlay`, 2026-11-05, laid out after the user's reference screenshot; until then a
  480-wide `Popup_Rate` box with a ribbon, a corner X and three stacked labelled buttons): no popup box, the
  `Panel` a bare 720x1280 frame on the game over's opaque dark dim, every piece at a fixed place (anchored
  top) so nothing moves with the number of mutations. Every text on the dim uses an `_OutlineDark` font.
  Top to bottom:
  - `Title` "Paused" (Germania One, 64, y −230).
  - `Head` "Mutations" between two `Title_LineDivider_02` lines that run out to the screen sides (y −345).
  - `Mutations` (y −385, 572 wide, a vertical layout): `Grid` (5 columns, 104x128 cells, left-aligned as in
    the reference), `Empty` ("None yet", when the run has none) and `Detail` (the name in yellow, the
    description). One `MutationTile` per mutation with a level above 0, in the data's order (`Grid/Tile` is
    the template): the `mut_*` icon on a purple `ItemFrame_Square_02`, its level as the reward card's gems
    under it (a slot per level up to `Max`, "Lv N" when `Max` is over four: Nap). Nothing is picked on open; a
    tap rings a tile (yellow, `Selected`) and shows its name and line in `Detail`, a second tap hides them. A
    run takes at most 9 rewards (one per wave but the last), so the grid never passes two rows.
  - `Toggles` (y −886): three square `Button_01_Mian_l` plates, icon only, 196x112: Sound
    (`PictoIcon_Sound` / `_Sound_Mute`, all sound: `SfxOn` and `MusicOn` go off and on together and the music
    mutes at once, 2026-11-20 feedback; it reads on while either is on, Settings still keeps them apart), Vibration (`PictoIcon_Vibration`,
    `GameSettings.HapticOn`) and Home (back to the menu; the run is dropped, nothing is left to continue:
    the user's call, 2026-11-05. `RunManager.Quit` clears `File.Run`; coins and XP were paid wave by wave). **Home
    asks first** (2026-11-12, feedback): the `ConfirmDialog` ("Are you sure you want to quit?" / "Your current
    progress will be lost.", a red Quit and a green Cancel, as the resume popup's Abandon / Continue) opens over the pause (`Dialogs` sits after `Pause` in UIRoot);
    Cancel or a tap outside closes it and the game stays paused, Esc resumes and drops it (`UIManager.OnPause`). An off switch
    turns its plate grey (`_plateOff`, `Button_01_Mian_l_Bg_Gary`) and its icon dim (`_iconOff`).
  - `Resume` (y −1060, 276x140, `PictoIcon_Arrow_Next`).
  All four plates are orange as in the reference, the notches (`SkinDeco`) white 50 % so the grey swap keeps
  them right, the icons in the pack's orange label colour.
- `UiDialogs` is the popup layer: one dialog at a time, tap outside to close (not a modal one: the resume
  popup), and an optional callback when it closes. Leaving the menu closes any popup without
  running its callback.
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
    header ribbon (and Talents' DRAW at 0.2 s).
  - The Encyclopedia: its switch grows in as the page shows (as the list pages' ribbons), then the shown half's
    cards cascade (`MenuPage.OnEnter`). Collect All pops as it comes on (`CollectionPage._popTime` 0.28 s).
- **Cards one by one** (`MenuPage.Cascade`, each list page lists its shown cards: tiles, item cards, talent cards,
  quest rows): each grows from nothing (`UiTween.Pop`, OutBack) over `_cascadeTime` 0.28 s, `_cascadeStep` 0.03 s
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
- **Coins** (`MenuTopBar`): a total that changes while the menu is up (a chest, a quest, a draw) counts to the new
  one over `_countTime` 0.6 s while the coin punches (`_coinPunch` 0.35); the menu opening shows it as it is.
- **Pops as things come on** (`UiTween.Pop`): a tab badge (`MenuTab._badgeTime` 0.3 s), the selected tab's label
  (0.24 s), the Play page's chest badge
  and the lit mode plate (from 0.8) on a switch (`PlayPage._popTime` 0.28 s).
- **Reward deal** (`RewardOverlay`): a new set (the overlay showing, a reroll) pops in card by card: each card's
  `Body` (the root keeps its slot and its tap) from nothing, `_dealDelay` 0.1 s, `_dealStep` 0.09 s apart, over
  `_dealTime` 0.34 s. A picked item card's item flies from the card into its place (0.6 s, a bow, a pop as it lands;
  [belly-and-input.md](belly-and-input.md)).
- Already there before: the popups' fade and pop (`UiDialogs`, `UiOverlay`), the tab's raise, `UiPress`, the
  chest bob and CLAIM pulse (`UiLoop`), the coin burst, the talent reveal, the game-over emblem and tiles, the PLAY
  dive, the menu toast.

## Layout

The menu pages and the toast sit in a 720-wide frame placed by `FrameRect` (Core / FX / Utils), the same
frame as the battle view, so the demo's CSS pixel values work as they are. **The menu's frame is
stretched** (`FrameRect._stretched`): its top is the battle frame's, its bottom is the top of the tab
bar (`_bottomGap` 110, the `TabBar` height), so on screens taller than 9:16 the pages grow instead of leaving a band. Lay
page content out from the top; anything bottom-anchored (the DRAW button, the list scroll views)
sits on the tab bar, and Play's lower area fills the height down to it (see "Play tab layout"). **The tab bar is not in that frame:** it hangs off the `Menu`
root, on the screen bottom. The toast's frame (`ToastFrame`) is stretched too, with `_bottomGap` 0 (down to the
screen bottom), and the toast is anchored on its centre, so it shows in the middle of the screen (the user's call,
2026-11-06; it was under the top bar). Its text is 34 (2026-11-10, the user's call: bigger, clearer motion): it
comes up `_slide` 36 from below while growing from `_popFrom` 0.5 (`_popTime` 0.35 s, OutBack) and fading in
(`_fadeTime` 0.18 s); a bad toast (red edge) then shakes sideways (`_shake` 16 px, `_shakeTime` 0.4 s); it holds
`_hold` 2.2 s and leaves upward, fading. Overlays, popups and the talent reveal are centred on the whole screen.

Lists are built from one inactive template child per list (`UiRows<T>`). Rows are cloned when first
needed and only hidden after that. This covers tiles, talent and quest cards, chest rows, chips, pips, reward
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
- **Button colours** keep their pack names: `_Yellow` is the lime main button, `_Green` a mint green
  (`#35C98F`), `_Mint` aqua, `_Gary` / `_Gray` grey (disabled only), the rest as named. The dark text on a
  main button is dark green `#2D5711` (was `#8E464C` on yellow).
- **Kept from the pack:** the white lines and glows that take any tint (`Title_LineTopBottom_03_Line`,
  `ToastMessage_01_Line`, `ItemFrame_Square_02_White_Glow` / `_Gradient`, `BaseFrame_Border_Rectangle_H60_InnerGlow`,
  the `Demo_Image` rays and glows) and the white pictograms (see "Icons" below). The Equipment module
  (`Assets/Modules/Equipment`, a teammate's) still uses the pack's chrome and icons.

The pack is laid out for a 1080-wide canvas; ours is 720, so its 9-slices run at `pixelsPerUnitMultiplier` 1.5
(corners at 2/3) and its prefab sizes scale by 2/3. A thinner piece raises the multiplier to keep its border
inside. The table below names the pack sprite each piece was built on; the skin's twin is `skin_<that name>`.

| Piece | Pack art (`ResourcesData/Sptites/`), drawn by its `skin_` twin |
|---|---|
| Game over | `Title_Result_Victory` / `_Defeat`, `Image_Glow_Circle_03`, `Effect_Lihgt_02`, `Title_LineDivider_03_*`; tiles `ItemFrame_Square_02_White_*` + `Label_Grade_TaperedRight_01_*` (no panel box; see "Overlays and popups") |
| Wave preview (HUD, prep) | `Title_LineTopBottom_03_Bg` / `_Line` / `_CenterBg_Navy` + `_CenterIcon_1` (boss: `_CenterBg_Red` + `_CenterIcon_2`), the pack's `Play_UI_Action` wave title, no box ([hud-and-scene.md](hud-and-scene.md)) |
| Panels (overlays, dialogs) | `Popup_Box_Bg` `#2B2242` + `SkinDeco` (`Popup_Box_Deco1`), `SkinInner`, `SkinBorder`, `SkinTop` (the diamond) as ignore-layout children |
| Close | `Button_Convex_Circle_02_Red` + `Icon_Close_02` |
| Buttons | `Button_01_Mian_s_Bg_*` under 80 px, `_l_Bg_*` above; `SkinDeco` child = the side notches, white 50 % so a script's sprite swap keeps it right. **Grey means disabled** (2026-11-12, the user's call): a grey plate only for a button that is off, locked or has nothing to do (ALL DRAWN, a locked chapter, a quest still running, a switched-off toggle), never for a live one such as Cancel (green) |
| Secondary rows (Show other cards, the chest popup's `Idle` pill) | `Button_Border_Rectangle_H35_White_Bg` + `_Border` |
| Settings title | `Title_Ribbon_01_Purple` from the pack's `Popup_Rate` (no `SkinTop` diamond, the ribbon covers it), the X on the box's corner at the pack's size |
| Pause | no box: `Title_LineDivider_02` head lines, `Button_01_Mian_l_Bg_Orange` / `_Gary` square plates (see "Overlays and popups") |
| List rows, blurb, chest popup rows | `ListFrame_01_Bg` / `_Border` (+ `SkinInner` white 12 %) on the old `Fill` / `Ring` |
| Reward cards | `FlagFrame_01_Bg_Green` / `_Blue` / `_Purple` / `_Yellow` / `_Red` + `FlagFrame_01_InnerDeco` (tinted), `Label_Grade_Tapered_01_*` tag, `Grade_Star` / `Grade_Gem_Bg` + `Grade_Gem_Purple`; reroll `Button_01_Mian_s_Bg_Green` |
| Bestiary tiles, item cards, talent art box | `ItemFrame_Square_02_White_Bg` / `_Border` |
| Talent cards and reveal backs | `CardFrame_Rectangle_02_Bg` / `_Border` (+ `SkinInner`) |
| Filter chips | `Tab_Middle_02_Bg` / `_Border` |
| Tags (NEW, rarity, BOSS, NIGHTMARE), name pills | `Label_Grade_Rectangle_01`, `Label_Grade_Tapered_01` / `_02` |
| Tab bar | each tab `Tab_BottomFlush_01_Single_Nomal`; the raised selected frame `_Single_Select`. Flush as the pack's `TabMenu_BottomFlush_01`: tabs edge to edge on the screen bottom (no padding, spacing -3 so the borders overlap), the bar `Bg` exactly as tall as the tabs, in the tab border colour, so only the notches between the bevelled tops show it; no band above the tabs. The selected `OnFrame` reaches `_raise` below its body, down to the screen bottom |
| Top bar | level / coins on `ResourceBar_01_White_Bg` in `#2B2242`, so the pills show on the navy band; settings `Button_Convex_Rectangle_01_Gray` |
| Page titles, section ribbons | `Title_Ribbon_02_Purple` |
| Bars | thin: `Slider_Wave_01_bg` / `_border`; thick: `Slider_Border_Tapered_01_Bg` / `_Fill_*` / `_Border` (`SkinBorder` over the fill). The fill sits in a `Clip` child (the track sprite with a `Mask`, graphic hidden), as the pack's `Bg_Mask`: the fill's square left end must be cut to the tapered cap or it pokes out of it. The clip is inset 3 / 2 px (sides / top-bottom) inside the border ring: the stencil counts the track's soft outer edge as inside, so a full-size clip still bleeds fill past the outline. Border, text and ticks stay outside the clip |
| Chest-bar markers (chest popup) | `Slider_Wave_01_Point1_Bg` / `_Border` |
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
  parts of the fight visible, so the game-over screen (no panel box) is fully opaque; a dim under an
  opaque popup can stay lighter. A preview over a flat
  colour hides this: check a dim over a busy picture.
- **Colours** (2026-12-15, the slime skin; `recolor.py` moved every navy / lavender tint of the pack to teal,
  saturated purples kept): grounds and panels teal `#184449` / `#216971` / `#38919B`, outline `#144248`
  (the skin's own `#12303A`), text white / pale teal `#DDF3F2` / muted `#ABD0CE` / dim `#90B4B2`, titles
  yellow `#FBDB3F`, dark text on a main (lime) button `#2D5711`. Talent grades (`MimicPalette`, not
  recoloured): `#8F86B3`, `#3E8BFF`, `#B65CFF`. Before the skin: navy `#1A1629` / `#2B2242` / `#3E345C`,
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
  tab labels 30 (auto-sized down to fit, never under 22: Encyclopedia ~25), the Items | Enemies switch 22,
  tags (NEW, BOSS, rarity) 16-18, auto-sized names never under 16 (both 20 since 2026-12-03, "Nothing under 20 px"
  below). Raised again on 2026-11-10 (the user: "many
  texts are a bit small"): every popup line (item star rows and foot, enemy traits and foot, level / talent / news /
  confirm text) 24, stat labels under a number (enemy popup, game over) 22, reward card descriptions 20-24 (24 fits
  every text), the quest bar 22 and CLAIM 20, the bestiary names 18-24, the HUD boss bar 24; in the belly, the
  item info card's description 24 (22 at the least). The quest row is
  icon / goal / bar / points (CLAIM only over a ready one; the claim toast says the points);
  a Bestiary tile is portrait + name (+ BOSS, the red "!"; the kill count is in the foe popup); the foe popup lists drops,
  the item popup its chapter.
- **Nothing under 20 px** (2026-12-03, the user's call: "many texts are too small, hard to read"; "the minimum must
  be 20"). On the 720 canvas a px is about 0.55 pt on a phone, so 16-18 was under the platforms' own floor (iOS
  11 pt, Android 12 sp = 20-21 px). The rule, measured as px on the 720 canvas after every parent scale (the
  Equipment module x2/3, its item popup x2/3 x 1.4, the TalentReveal "Many" cards x0.8, Settings x1.2; world text at
  100 px a unit, TMP 3D font size 10 = one unit):
  - every text at least 20, and an auto-sized text's **min** at least 20 too (in the module that is min 30, in
    the item popup 21.5, on the Many cards 25);
  - tags and badges (NEW, BOSS, rarity, counts, RAPID FIRE) 20; labels that were 20-23 (stat labels under a number,
    Lv, CLAIM, the quest bar, Wave n / OPEN in the chests, the CHAPTER kicker, card names, the HUD's evolve lines
    and wave counts, the belly's stat tip) 24;
  - floats over the field (`FieldLabels`) at least 27, since a far foe draws them at x0.75, and at least 20 in
    the mouth band and the belly (blocked 20).
  To make the longest real names fit at their min, the Encyclopedia item card's name pill is 196 wide (text 188:
  "Chronomancer's Watch" needs 187), the Many cards' name pill 182 (text 168: "Critical Damage" 163), and Daily
  Login's label has character spacing 4 (was 6). A new or changed text keeps to this; check its longest real
  string at its min size.

## Editing

The prefab is the source of truth: edit it in prefab mode, never as overrides on the scene instance (they
also break when objects move). A new list row is a change to its template child. **Tools ▸ Mimic ▸ Art
Tables ▸ Refresh UiArt** refills the sprite table after a re-bake adds chapters (items: Refresh Belly Art). The builder that
first scaffolded the prefab (and the stretched frame, the page fade, the talent reveal rig) was retired on
2026-10-29; its code is in git before that date if a part ever has to be made again.

## Translation notes

The demo's Vietnamese UI text was translated here. Content strings (names, descriptions, blurbs,
wave names) come from the data assets (`tools/mimic/strings_en.json`). A few words were chosen on
purpose: "Nightmare" (Ac Mong), "Chapter Chests" (Ruong Chang), "Enemies" (So Quai; "Bestiary" until
2026-11-04), "Encyclopedia" (Tu Dien), "Items" (Bao Vat), "Equipment" (Trang Bi), "Talents" (Thien Phu), "Quests" (Nhiem Vu), "Burp... so full!" (reward title),
"VICTORY" / "DEFEATED" (win / lose; "CHAPTER GOBBLED!" / "GUTTED..." until 2026-11-04).
