using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEngine;

// The Roguelike mode: what changes a run from wave to wave. Mutations (the draft cards and the Rules > MutVal numbers
// behind them), the reward and loot rules (Rules > Reward / Loot, the between-wave growth and heal) and the starting
// kit (Rules > Mimic: open belly cells, growth order, starting items, tray).
public partial class MimicDesignerWindow
{
    private const float BellyCell = 50f;
    private static readonly string[] KitModes = { "Open cells", "Growth order", "Move items" };

    [SerializeField] private int _kitMode;
    // A starting item row waiting for its new cell (Move items), -1 = none.
    [SerializeField] private int _placing = -1;
    // Non-null while the growth order is being recorded, cell by cell.
    private List<Cell> _recording;

    // ---- Mutations --------------------------------------------------------------------------------------------

    private void DrawMutationsTab()
    {
        var rows = _data.Mutations;
        int index = _data.MutationIndex(_selectedMutation);
        using (new EditorGUILayout.HorizontalScope())
        {
            using (new EditorGUILayout.VerticalScope(GUILayout.Width(ListWidth)))
            {
                _selectedMutation = DrawRows(rows.Count, i => rows[i].Id, i => _data.IconOf("mut", rows[i].Id), i => rows[i].Name,
                    i => rows[i].Id + "  max " + rows[i].Max + (rows[i].Chapter > 0 ? "  from ch" + (rows[i].Chapter + 1) : "")
                        + (rows[i].NeedHurt > 0f ? "  at HP <= " + Pct(rows[i].NeedHurt) : ""),
                    i => rows[i].NeedHurt > 0f ? DesignerStyle.Heat : DesignerStyle.Neutral, CheckArea.Mutations, _selectedMutation);
                using (new EditorGUILayout.HorizontalScope())
                {
                    var free = new List<MutationInfo>();
                    foreach (var m in MutationInfos.All) if (_data.MutationIndex(m.Key) < 0) free.Add(m);
                    using (new EditorGUI.DisabledScope(free.Count == 0))
                        if (GUILayout.Button(new GUIContent("New", free.Count == 0
                                ? "Every mutation the code has is in the table. A new effect needs code first (MutationId + where it acts)."
                                : "Add a mutation the code has but the table does not offer.")))
                        {
                            var menu = new GenericMenu();
                            foreach (var m in free)
                            {
                                var info = m;
                                menu.AddItem(new GUIContent(info.Key), false, () => _after.Add(() => AddMutation(info)));
                            }
                            menu.ShowAsContext();
                        }
                    using (new EditorGUI.DisabledScope(index < 0))
                    {
                        if (GUILayout.Button("Delete")) _after.Add(DeleteMutation);
                        if (GUILayout.Button("▲", GUILayout.Width(24f))) _after.Add(() => MoveRow(_data.MutationTable, rows, _data.MutationIndex(_selectedMutation), -1));
                        if (GUILayout.Button("▼", GUILayout.Width(24f))) _after.Add(() => MoveRow(_data.MutationTable, rows, _data.MutationIndex(_selectedMutation), 1));
                    }
                }
                GUILayout.Label(rows.Count + " mutations", EditorStyles.centeredGreyMiniLabel);
            }
            if (index < 0)
            {
                GUILayout.Label("Select a mutation on the left.", EditorStyles.centeredGreyMiniLabel);
                return;
            }
            var d = rows[index];
            bool wide = position.width >= WideLayout;
            _editScroll = EditorGUILayout.BeginScrollView(_editScroll);
            if (!wide) DrawMutationPreview(d, index);
            DrawMutationEditor(d);
            EditorGUILayout.EndScrollView();
            if (wide)
                using (new EditorGUILayout.VerticalScope(GUILayout.Width(PreviewWidth)))
                {
                    _previewScroll = EditorGUILayout.BeginScrollView(_previewScroll);
                    DrawMutationPreview(d, index);
                    EditorGUILayout.EndScrollView();
                }
        }
    }

    private void DrawMutationEditor(MutationDef d)
    {
        EditorGUIUtility.labelWidth = 170f;
        var info = MutationInfos.Of(d.Id);
        if (Section("mut.card", "Card"))
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                _target = _data.MutationTable;
                EditorGUILayout.LabelField(new GUIContent("Id", "The code's MutationId, lower case. It can not be renamed: the code switches on it."),
                    new GUIContent(d.Id + (info != null ? "   (code: " + info.Code + ")" : "   (no code knows it)")));
                if (info != null) EditorGUILayout.LabelField(" ", info.Does, DesignerStyle.MiniWrap);
                d.Name = Text("Name", d.Name, "Shown on the reward card and the HUD chip.");
                d.Desc = TextArea("Description", d.Desc, "One short line, English and ASCII. Name the numbers below in it.");
                if (info != null)
                {
                    string suggest = info.Suggest(_data);
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        EditorGUILayout.LabelField(new GUIContent("From the numbers", "A description written from the effect numbers below."),
                            new GUIContent(suggest), DesignerStyle.MiniWrap);
                        using (new EditorGUI.DisabledScope(suggest == d.Desc))
                            if (GUILayout.Button("Use", EditorStyles.miniButton, GUILayout.Width(40f))) d.Desc = UseText("Use suggested description", suggest);
                    }
                }
                d.Max = IntIn("Max levels", d.Max, 1, 999, "How many times a run can pick it. 99 = no limit.");
                var chapters = new string[Mathf.Max(1, _data.Chapters.Count)];
                for (int i = 0; i < chapters.Length; i++) chapters[i] = _data.ChapterLabel(i);
                // An out-of-range chapter is shown clamped and flagged by Check, never rewritten until the designer picks one.
                int shown = Mathf.Clamp(d.Chapter, 0, chapters.Length - 1);
                int ch = EditorGUILayout.Popup(new GUIContent("First chapter", "The first chapter whose reward cards can offer it (and every later "
                    + "one). Chapter 1 keeps to the plain mutations, to teach them."), shown, chapters);
                if (ch != shown) { Record("First chapter"); d.Chapter = ch; }
                d.NeedHurt = PercentUpTo1("Offered at HP at most", d.NeedHurt,
                    "Offered only while HP / max HP is at or below this. 0 = always offered.");
                if (d.NeedHurt <= 0f) EditorGUILayout.LabelField(" ", "0 = offered at any HP", EditorStyles.miniLabel);
                if (info != null && info.Offer.Length > 0) EditorGUILayout.LabelField(" ", info.Offer, EditorStyles.miniLabel);
            }
        if (info == null) { EditorGUIUtility.labelWidth = 0f; return; }
        if (Section("mut.values", "Effect numbers (Rules > MutVal)"))
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                _target = _data.RulesAsset;
                if (info.Values.Length == 0) GUILayout.Label("No number: the effect is fixed in code.", EditorStyles.miniLabel);
                foreach (var v in info.Values)
                {
                    var mv = _data.Rules.MutVal;
                    float now = v.Get(mv);
                    float n = v.Percent ? Percent(v.Label, now, v.Help) : v.Whole ? Int(v.Label, (int)now, v.Help) : Float(v.Label, now, v.Help);
                    if (n != now) v.Set(mv, n);
                }
            }
        if (Section("mut.levels", "Per level"))
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                int top = Mathf.Min(d.Max, 10);
                for (int l = 1; l <= top; l++) EditorGUILayout.LabelField("Level " + l, info.AtLevel(_data.Rules, l));
                if (d.Max > top) EditorGUILayout.LabelField("...", "up to level " + d.Max, EditorStyles.miniLabel);
            }
        _target = _data.Table;
        EditorGUIUtility.labelWidth = 0f;
    }

    private string UseText(string what, string text)
    {
        Record(what);
        return text;
    }

    private void DrawMutationPreview(MutationDef d, int index)
    {
        using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                DesignerStyle.DrawSprite(GUILayoutUtility.GetRect(72f, 72f, GUILayout.ExpandWidth(false)), _data.IconOf("mut", d.Id));
                using (new EditorGUILayout.VerticalScope())
                {
                    GUILayout.Label(d.Name, DesignerStyle.Title);
                    GUILayout.Label(d.Desc, DesignerStyle.MiniWrap);
                    GUILayout.Label("MUTATION, max " + d.Max, EditorStyles.miniLabel);
                }
            }
        }
        var rw = _data.Rules.Reward;
        int mutCards = Mathf.Max(0, rw.Cards - rw.ItemCards);
        // Per chapter from its first one: the pool grows as later chapters add their mutations.
        var healthyOdds = new List<string>();
        var hurtOdds = new List<string>();
        for (int c = Mathf.Max(0, d.Chapter); c < _data.Chapters.Count; c++)
        {
            int healthy = 0, all = 0;
            foreach (var m in _data.Mutations)
            {
                if (m.Max < 1 || m.Chapter > c) continue;
                all++;
                if (m.NeedHurt <= 0f) healthy++;
            }
            healthyOdds.Add("ch" + (c + 1) + " " + Pct0(Odds(mutCards, healthy)));
            hurtOdds.Add("ch" + (c + 1) + " " + Pct0(Odds(mutCards, all)));
        }
        EditorGUILayout.Space(4f);
        GUILayout.Label("How often it shows up", EditorStyles.boldLabel);
        using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
        {
            GUILayout.Label("Each reward shows " + rw.Cards + " cards: " + rw.ItemCards + " item card(s) and " + mutCards + " mutation card(s), drawn "
                + "evenly from the mutations still on offer (its chapter reached, below Max, HP rule met, belly / tray not full).", DesignerStyle.MiniWrap);
            if (hurtOdds.Count == 0)
                GUILayout.Label("Its first chapter does not exist: never offered.", DesignerStyle.MiniWrap);
            else if (d.NeedHurt > 0f)
                GUILayout.Label("Only when HP <= " + Pct(d.NeedHurt) + ": then about " + string.Join(", ", hurtOdds) + " of rewards show it.", DesignerStyle.MiniWrap);
            else
                GUILayout.Label("At full health about " + string.Join(", ", healthyOdds) + " of rewards show it (" + string.Join(", ", hurtOdds)
                    + " when hurt and every hurt-only card joins in).", DesignerStyle.MiniWrap);
            if (d.Chapter > 0 && hurtOdds.Count > 0)
                GUILayout.Label("Never in a run before " + _data.ChapterLabel(d.Chapter) + ".", DesignerStyle.MiniWrap);
        }
        DrawIssues(CheckArea.Mutations, index);

        EditorGUILayout.Space(6f);
        GUILayout.Label("Try it", EditorStyles.boldLabel);
        var game = RunningGame();
        var apply = typeof(RunManager).GetMethod("ApplyMutation", BindingFlags.NonPublic | BindingFlags.Instance);
        bool known = MutationInfos.Of(d.Id) != null;
        using (new EditorGUI.DisabledScope(game == null || apply == null || !known))
            if (GUILayout.Button("Apply one level to the running game"))
            {
                var g = game;
                string id = d.Id;
                _after.Add(() => apply.Invoke(g.Run, new object[] { id }));
            }
        GUILayout.Label(game == null ? "Enter Play mode and start a run." : "Level now: " + game.Run.MutationLevel(d.Id), DesignerStyle.MiniWrap);
    }

    private static float Odds(int cards, int pool) => pool <= 0 ? 0f : Mathf.Min(1f, (float)cards / pool);

    private void AddMutation(MutationInfo info)
    {
        var m = new MutationDef { Id = info.Key, Name = info.Id.ToString(), Desc = info.Suggest(_data), Max = 1 };
        Edit(_data.MutationTable, "New mutation", () => _data.Mutations.Add(m));
        _selectedMutation = m.Id;
    }

    private void DeleteMutation()
    {
        int i = _data.MutationIndex(_selectedMutation);
        if (i < 0) return;
        var m = _data.Mutations[i];
        if (!EditorUtility.DisplayDialog("Delete mutation", "Delete '" + m.Name + "' (" + m.Id + ")? It is no longer offered; its code stays. "
                + "Ctrl+Z puts it back.", "Delete", "Cancel")) return;
        Edit(_data.MutationTable, "Delete mutation", () => _data.Mutations.RemoveAt(i));
        _selectedMutation = _data.Mutations.Count > 0 ? _data.Mutations[Mathf.Clamp(i, 0, _data.Mutations.Count - 1)].Id : null;
    }

    // ---- Rewards & loot ---------------------------------------------------------------------------------------

    private void DrawRewardsTab()
    {
        var r = _data.Rules;
        var loot = r.Loot;
        int waves = Waves(_dropChapter);
        _editScroll = EditorGUILayout.BeginScrollView(_editScroll);
        EditorGUIUtility.labelWidth = 200f;
        _target = _data.RulesAsset;
        bool wide = position.width >= WideLayout;

        if (Section("rw.draft", "Reward draft (after every wave but the last)"))
            Columns(wide, () =>
            {
                r.Reward.Cards = IntIn("Cards", r.Reward.Cards, 1, 6, "Cards on the reward screen.");
                r.Reward.ItemCards = IntIn("Item cards", r.Reward.ItemCards, 0, r.Reward.Cards, "How many of them are items; the rest are mutations.");
                EditorGUILayout.LabelField("Mutation cards", (r.Reward.Cards - r.Reward.ItemCards).ToString());
                loot.OwnedChance = PercentUpTo1("Owned copy chance", loot.OwnedChance,
                    "An item card is first a copy of an item you own (to merge) with this chance; the copy is your best star at or under the cap below, so it always merges. With nothing owned under the cap, it is a new item.");
                loot.OwnedStarCapAt = IntList("Copy star cap +1 after waves", loot.OwnedStarCapAt,
                    "Copy star cap = 1 + how many of these wave counts are cleared. \"2, 4, 9\": star 2 after wave 2, star 3 after 4, star 4 after 9.");
                loot.Star2From = Float("Star 2 from wave", loot.Star2From, "Shared with floor drops. Chance = (wave - this) x per wave.");
                loot.Star2Per = Percent("Star 2 per wave", loot.Star2Per, "Shared with floor drops.");
                r.Reward.AdRerolls = IntIn("Rerolls for a video a run", r.Reward.AdRerolls, 0, 20,
                    "Once the free rerolls are spent, REROLL can be paid with a rewarded video this many times a run (a chapter run or a Tower climb), in any of its drafts. 0: never.");
                GUILayout.Label("Free rerolls per run come from the Extra Reroll talent.", EditorStyles.miniLabel);
                r.Reward.AdTakeAllFrom = IntIn("Get All from chapter", r.Reward.AdTakeAllFrom, 0, 99,
                    "Drafts of a run of this chapter or later show GET ALL: a rewarded video takes every card of the set. 1: every chapter. 0: never.");
                r.Reward.AdTakeAlls = IntIn("Get All a run", r.Reward.AdTakeAlls, 0, 20,
                    "How many times a run (a chapter run or a Tower climb) GET ALL can be taken, in any of its drafts. 0: never.");
            }, () =>
            {
                Grid(new[] { "After wave", "Star 2 card", "Copy cap" }, RewardWaves(_dropChapter), (w, c) =>
                    c == 0 ? w.ToString() : c == 1 ? Pct0(Mathf.Clamp01(loot.Star2Chance(w + 2))) : "*" + loot.OwnedStarCap(w));
            });

        if (Section("rw.rarity", "Rarity weights (new-item cards and foe loot)"))
            Columns(wide, () =>
            {
                loot.RarityCommon = Float("Common", loot.RarityCommon, "Weight of each Common item, every wave.");
                loot.RarityRareBase = Float("Rare at wave 0", loot.RarityRareBase, "Weight of each Rare item = this + wave x per wave.");
                loot.RarityRarePerWave = Float("Rare per wave", loot.RarityRarePerWave);
                loot.RarityEpicPerWave = Float("Epic per wave", loot.RarityEpicPerWave, "Weight of each Epic item = wave x this.");
                _dropChapter = EditorGUILayout.Popup("Pool of chapter", Mathf.Clamp(_dropChapter, 0, _data.Chapters.Count - 1), _data.ChapterLabels());
                GUILayout.Label("A new-item card draws from every Common / Rare / Epic item unlocked by the chapter. The table shows the share of "
                    + "each rarity, with the item count in brackets.", DesignerStyle.MiniWrap);
            }, () =>
            {
                var count = new int[4];
                foreach (var it in _data.Items) if (it.Rarity > 0 && it.Rarity < 4 && it.Chapter <= _dropChapter) count[it.Rarity]++;
                Grid(new[] { "After wave", "Common (" + count[1] + ")", "Rare (" + count[2] + ")", "Epic (" + count[3] + ")" }, RewardWaves(_dropChapter), (w, c) =>
                {
                    if (c == 0) return w.ToString();
                    float sum = 0f;
                    for (int k = 1; k < 4; k++) sum += count[k] * loot.RarityWeight(k, w + 1);
                    return sum > 0f ? Pct0(count[c] * loot.RarityWeight(c, w + 1) / sum) : "-";
                });
            });

        if (Section("rw.drops", "Floor drops (foes)"))
            Columns(wide, () =>
            {
                DrawWaveDrops(loot);
                loot.BossDrops = Int("Boss drops", loot.BossDrops, "Items a boss always drops, out of its wave's drops.");
                loot.Star3From = Float("Star 3 from wave", loot.Star3From, "Chance = (wave - this) x per wave.");
                loot.Star3Per = Percent("Star 3 per wave", loot.Star3Per);
                loot.MagnetMaxStar = IntIn("Magnet max star", loot.MagnetMaxStar, 1, r.Star.Max,
                    "Magnet (mutation, talent, gear, items) raises a drop one star with its chance, up to this star. It never adds drops.");
                loot.BossStar = IntIn("Boss drop star", loot.BossStar, 1, r.Star.Max);
                loot.BossStarLate = IntIn("Late boss drop star", loot.BossStarLate, 1, r.Star.Max);
                loot.BossStarLateFrom = Int("Late from wave", loot.BossStarLateFrom, "0-based wave index from which a boss drops the late star.");
                loot.DropOwned = PercentUpTo1("Owned copy chance", loot.DropOwned, "A foe drop is a copy of an owned item of the same star with this chance.");
                loot.DropOwnedMaxStar = Int("Owned copy max star", loot.DropOwnedMaxStar);
                loot.ShelfCoins = IntList("Unpicked loot sells for", loot.ShelfCoins, "Coins for a floor item left at FIGHT, by its star (index = star).");
            }, () =>
            {
                Grid(new[] { "Wave", "Drops", "Star 2", "Star 3", "Boss star" }, waves, (w, c) =>
                {
                    if (c == 0) return w.ToString();
                    if (c == 1)
                    {
                        loot.WaveDropRange(w - 1, out int min, out int max);
                        return min == max ? min.ToString() : min + " - " + max;
                    }
                    return c == 2 ? Pct0(Mathf.Clamp01(loot.Star2Chance(w - 1))) : c == 3 ? Pct0(Mathf.Clamp01(loot.Star3Chance(w - 1)))
                        : "*" + loot.BossDropStar(w - 1);
                });
            });

        if (Section("rw.between", "Between waves"))
            Columns(wide, () =>
            {
                r.Mimic.GrowPerWave = Int("Belly cells per wave", r.Mimic.GrowPerWave, "Cells opened (along the growth order) after every wave.");
                r.Combat.WaveHealFrac = PercentUpTo1("Heal per wave", r.Combat.WaveHealFrac, "Share of max HP healed after every wave.");
            }, () =>
            {
                int closed = r.Mimic.GrowOrder.Count;
                int full = r.Mimic.GrowPerWave > 0 ? Mathf.CeilToInt((float)closed / r.Mimic.GrowPerWave) : 0;
                GUILayout.Label(r.Mimic.GrowPerWave > 0
                    ? "The " + closed + " closed belly cells are all open after wave " + full + " (sooner with Big Belly and Belly Slot)."
                    : "The belly never grows by itself.", DesignerStyle.MiniWrap);
            });

        EditorGUIUtility.labelWidth = 0f;
        _target = _data.Table;
        EditorGUILayout.EndScrollView();
        DrawIssues(CheckArea.Rewards, -1);
    }

    private int Waves(int chapter) => chapter >= 0 && chapter < _data.Chapters.Count ? Mathf.Max(1, _data.Chapters[chapter].Waves.Count) : 10;

    // Rules > Loot > WaveDrops: one row per band (from wave, min, max).
    private void DrawWaveDrops(LootRules loot)
    {
        GUILayout.Label(new GUIContent("Drops per wave", "Items the foes of a wave drop between them, bosses included, rolled min to max at the "
            + "wave's start. A band lasts until the next one's first wave. Magnet never adds drops; it raises their star."), EditorStyles.boldLabel);
        var bands = loot.WaveDrops;
        for (int i = 0; i < bands.Count; i++)
        {
            var b = bands[i];
            int row = i;
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Label("From wave", GUILayout.Width(66f));
                int from = EditorGUILayout.IntField(b.From, GUILayout.Width(36f));
                GUILayout.Label("drops", GUILayout.Width(38f));
                int min = EditorGUILayout.IntField(b.Min, GUILayout.Width(36f));
                GUILayout.Label("to", GUILayout.Width(16f));
                int max = EditorGUILayout.IntField(b.Max, GUILayout.Width(36f));
                if (from != b.From || min != b.Min || max != b.Max)
                {
                    Record("Drops per wave");
                    b.From = Mathf.Max(1, from);
                    b.Min = Mathf.Max(0, min);
                    b.Max = Mathf.Max(0, max);
                }
                if (GUILayout.Button("x", EditorStyles.miniButton, GUILayout.Width(20f)))
                    _after.Add(() => Edit(_data.RulesAsset, "Remove drop band", () => bands.RemoveAt(row)));
            }
        }
        if (GUILayout.Button("Add band", EditorStyles.miniButton, GUILayout.Width(90f)))
            _after.Add(() => Edit(_data.RulesAsset, "Add drop band", () =>
            {
                var last = bands.Count > 0 ? bands[bands.Count - 1] : null;
                bands.Add(last == null ? new WaveDropBand { From = 1, Min = 3, Max = 4 }
                    : new WaveDropBand { From = last.From + 3, Min = last.Max, Max = last.Max + 1 });
            }));
    }

    // Fields on the left, their preview on the right (stacked when the window is narrow).
    private static void Columns(bool wide, Action fields, Action preview)
    {
        if (!wide)
        {
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox)) { fields(); preview(); }
            return;
        }
        using (new EditorGUILayout.HorizontalScope(EditorStyles.helpBox))
        {
            using (new EditorGUILayout.VerticalScope(GUILayout.Width(460f))) fields();
            GUILayout.Space(16f);
            using (new EditorGUILayout.VerticalScope()) preview();
        }
    }

    // A small read-only table: one row per wave (1-based), columns from cell(wave, column).
    private static void Grid(string[] heads, int rows, Func<int, int, string> cell)
    {
        const float w = 86f;
        using (new EditorGUILayout.HorizontalScope())
            foreach (var h in heads) GUILayout.Label(h, DesignerStyle.Centre, GUILayout.Width(w));
        for (int r = 1; r <= rows; r++)
        {
            var rect = EditorGUILayout.BeginHorizontal();
            if (r % 2 == 0 && Event.current.type == EventType.Repaint) EditorGUI.DrawRect(rect, DesignerStyle.RowAlt);
            for (int c = 0; c < heads.Length; c++) GUILayout.Label(cell(r, c), DesignerStyle.Centre, GUILayout.Width(w));
            EditorGUILayout.EndHorizontal();
        }
    }

    // ---- Start kit --------------------------------------------------------------------------------------------

    private void DrawStartKitTab()
    {
        var r = _data.Rules;
        var m = r.Mimic;
        _target = _data.RulesAsset;
        _editScroll = EditorGUILayout.BeginScrollView(_editScroll);
        using (new EditorGUILayout.HorizontalScope())
        {
            using (new EditorGUILayout.VerticalScope(GUILayout.Width(r.Layout.Cols * BellyCell + 24f)))
            {
                GUILayout.Label("Belly at the start", EditorStyles.boldLabel);
                int mode = GUILayout.Toolbar(_kitMode, KitModes);
                if (mode != _kitMode) { _kitMode = mode; _recording = null; _placing = -1; }
                DrawBellyGrid(r);
                GUILayout.Label(KitHint(r), DesignerStyle.MiniWrap);
                if (_kitMode == 1)
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        if (_recording == null && GUILayout.Button("Record growth order")) _recording = new List<Cell>();
                        if (_recording != null && GUILayout.Button("Cancel")) _recording = null;
                    }
            }
            GUILayout.Space(16f);
            using (new EditorGUILayout.VerticalScope())
            {
                EditorGUIUtility.labelWidth = 170f;
                if (Section("kit.mimic", "The Mimic"))
                    using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
                    {
                        m.Hp = Float("Max HP", m.Hp, "HP at the start of a run (the Max Health talent adds to it).");
                        m.TrayCap = IntIn("Tray columns open", m.TrayCap, 0, m.TrayMax, "Columns open at the start (talent and Second Stomach open more).");
                        m.TrayMax = IntIn("Tray columns", m.TrayMax, 1, 12);
                        m.TrayRows = IntIn("Tray rows", m.TrayRows, 1, 4);
                        DrawTrayPreview(m);
                    }
                if (Section("kit.items", "Starting belly items (star 1)"))
                    using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
                    {
                        for (int i = 0; i < m.Starter.Count; i++)
                        {
                            var s = m.Starter[i];
                            int row = i;
                            using (new EditorGUILayout.HorizontalScope())
                            {
                                DesignerStyle.DrawSprite(GUILayoutUtility.GetRect(22f, 22f, GUILayout.ExpandWidth(false)), _data.Icon(s.Id));
                                string id = ItemPopup(s.Id, GUILayout.Width(170f));
                                if (id != s.Id) { Record("Starting item"); s.Id = id; }
                                GUILayout.Label("x", GUILayout.Width(10f));
                                int x = EditorGUILayout.IntField(s.X, GUILayout.Width(32f));
                                GUILayout.Label("y", GUILayout.Width(10f));
                                int y = EditorGUILayout.IntField(s.Y, GUILayout.Width(32f));
                                if (x != s.X || y != s.Y) { Record("Starting item cell"); s.X = Mathf.Max(0, x); s.Y = Mathf.Max(0, y); }
                                if (GUILayout.Toggle(_placing == row && _kitMode == 2, "Move", EditorStyles.miniButton, GUILayout.Width(44f)) != (_placing == row && _kitMode == 2))
                                {
                                    _kitMode = 2;
                                    _placing = _placing == row ? -1 : row;
                                }
                                if (GUILayout.Button("x", EditorStyles.miniButton, GUILayout.Width(20f)))
                                    _after.Add(() => Edit(_data.RulesAsset, "Remove starting item", () => m.Starter.RemoveAt(row)));
                            }
                        }
                        if (GUILayout.Button("Add item", EditorStyles.miniButton, GUILayout.Width(90f)))
                            _after.Add(() =>
                            {
                                Edit(_data.RulesAsset, "Add starting item", () => m.Starter.Add(new StarterItem { Id = _data.Items.Count > 0 ? _data.Items[0].Id : "" }));
                                _kitMode = 2;
                                _placing = m.Starter.Count - 1;
                            });
                    }
                if (Section("kit.tray", "Starting tray items (star 1)"))
                    using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
                    {
                        var tray = m.StarterTray;
                        for (int i = 0; i < tray.Count; i++)
                        {
                            int row = i;
                            using (new EditorGUILayout.HorizontalScope())
                            {
                                DesignerStyle.DrawSprite(GUILayoutUtility.GetRect(22f, 22f, GUILayout.ExpandWidth(false)), _data.Icon(tray[i]));
                                string id = ItemPopup(tray[i], GUILayout.Width(170f));
                                if (id != tray[i]) { Record("Starting tray item"); tray[i] = id; }
                                if (GUILayout.Button("x", EditorStyles.miniButton, GUILayout.Width(20f)))
                                    _after.Add(() => Edit(_data.RulesAsset, "Remove tray item", () => tray.RemoveAt(row)));
                            }
                        }
                        if (GUILayout.Button("Add item", EditorStyles.miniButton, GUILayout.Width(90f)))
                            _after.Add(() => Edit(_data.RulesAsset, "Add tray item", () => tray.Add(_data.Items.Count > 0 ? _data.Items[0].Id : "")));
                        GUILayout.Label("The Gift talent adds random Common items here too.", EditorStyles.miniLabel);
                    }
                if (Section("kit.gifts", "Chapter gifts (star 1, every run)"))
                    using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
                    {
                        GUILayout.Label("Every run of a chapter is given its round's item: I is the chapter, II its first loop, and so on; "
                            + "past the end the list starts over. The first time an item is given it is introduced (NEW ITEM!), "
                            + "after that it comes in silently. Chapter 1's round I gives nothing (the tutorial).", DesignerStyle.MiniWrap);
                        for (int c = 0; c < _data.ChapterAssets.Count; c++) DrawChapterGifts(c);
                    }
                EditorGUIUtility.labelWidth = 0f;
                DrawIssues(CheckArea.StartKit, -1);
            }
        }
        EditorGUILayout.EndScrollView();
        _target = _data.Table;
    }

    private string KitHint(Rules r)
    {
        switch (_kitMode)
        {
            case 0: return "Click a cell to open or close it at the start. A closed cell goes to the end of the growth order.";
            case 1:
                if (_recording == null) return "Numbers: the order closed cells open in; w = after which wave (" + r.Mimic.GrowPerWave
                    + " a wave, before Big Belly and Belly Slot). Press Record, then click every closed cell in order.";
                return "Recording: click the closed cells in the order they should open (" + _recording.Count + " / " + CountClosed(r) + ").";
            default:
                var starters = r.Mimic.Starter;
                return _placing >= 0 && _placing < starters.Count
                    ? "Click the cell for the top-left of " + starters[_placing].Id + " (its shape at rotation 0)."
                    : "Click a starting item, then the cell it should move to.";
        }
    }

    private void DrawBellyGrid(Rules r)
    {
        var m = r.Mimic;
        int cols = r.Layout.Cols, rows = r.Layout.Rows;
        var area = GUILayoutUtility.GetRect(cols * BellyCell + 4f, rows * BellyCell + 4f, GUILayout.ExpandWidth(false));
        var e = Event.current;
        var owner = new int[cols * rows];
        // The one cell of each starting item that carries its icon (its shape's first cell).
        var iconAt = new bool[cols * rows];
        for (int i = 0; i < owner.Length; i++) owner[i] = -1;
        for (int s = 0; s < m.Starter.Count; s++)
        {
            int k = _data.IndexOf(m.Starter[s].Id);
            if (k < 0) continue;
            bool first = true;
            foreach (var c in _data.Items[k].Shape)
            {
                int x = m.Starter[s].X + c.X, y = m.Starter[s].Y + c.Y;
                if (x < 0 || y < 0 || x >= cols || y >= rows) continue;
                owner[y * cols + x] = s;
                if (first) iconAt[y * cols + x] = true;
                first = false;
            }
        }
        for (int y = 0; y < rows; y++)
            for (int x = 0; x < cols; x++)
            {
                var cell = new Rect(area.x + 2f + x * BellyCell, area.y + 2f + y * BellyCell, BellyCell - 2f, BellyCell - 2f);
                bool open = Contains(m.StartCells, x, y);
                int grow = IndexOf(m.GrowOrder, x, y);
                int who = owner[y * cols + x];
                if (e.type == EventType.Repaint)
                {
                    EditorGUI.DrawRect(new Rect(cell.x - 1f, cell.y - 1f, cell.width + 2f, cell.height + 2f), DesignerStyle.CellEdge);
                    EditorGUI.DrawRect(cell, open ? DesignerStyle.OpenCell : DesignerStyle.EmptyCell);
                    if (who >= 0)
                    {
                        var c = _data.ItemColor(m.Starter[who].Id);
                        c.a = who == _placing ? 1f : 0.75f;
                        EditorGUI.DrawRect(new Rect(cell.x + 3f, cell.y + 3f, cell.width - 6f, cell.height - 6f), c);
                    }
                }
                if (who >= 0)
                {
                    if (iconAt[y * cols + x]) DesignerStyle.DrawSprite(new Rect(cell.x + 8f, cell.y + 8f, cell.width - 16f, cell.height - 16f), _data.Icon(m.Starter[who].Id));
                }
                else if (!open)
                {
                    string label = "";
                    if (_recording != null) { int k = IndexOf(_recording, x, y); label = k >= 0 ? (k + 1).ToString() : ""; }
                    else if (grow >= 0) label = (grow + 1) + "\nw" + (m.GrowPerWave > 0 ? (grow / m.GrowPerWave + 1).ToString() : "-");
                    GUI.Label(cell, label, DesignerStyle.Centre);
                }
                if (e.type != EventType.MouseDown || e.button != 0 || !cell.Contains(e.mousePosition)) continue;
                int cx = x, cy = y;
                if (_kitMode == 0) _after.Add(() => ToggleStartCell(cx, cy));
                else if (_kitMode == 1 && _recording != null && !open && IndexOf(_recording, x, y) < 0)
                {
                    _recording.Add(new Cell(x, y));
                    if (_recording.Count >= CountClosed(r)) { var order = _recording; _recording = null; _after.Add(() => Edit(_data.RulesAsset, "Growth order", () => { m.GrowOrder.Clear(); m.GrowOrder.AddRange(order); })); }
                }
                else if (_kitMode == 2)
                {
                    if (_placing >= 0 && _placing < m.Starter.Count)
                    {
                        int row = _placing;
                        _placing = -1;
                        _after.Add(() => Edit(_data.RulesAsset, "Move starting item", () => { m.Starter[row].X = cx; m.Starter[row].Y = cy; }));
                    }
                    else if (who >= 0) _placing = who;
                }
                e.Use();
                Repaint();
            }
    }

    private static int CountClosed(Rules r)
    {
        int n = 0;
        for (int y = 0; y < r.Layout.Rows; y++)
            for (int x = 0; x < r.Layout.Cols; x++) if (!Contains(r.Mimic.StartCells, x, y)) n++;
        return n;
    }

    // Opening a cell takes it out of the growth order; closing one puts it at the end.
    private void ToggleStartCell(int x, int y)
    {
        var m = _data.Rules.Mimic;
        Edit(_data.RulesAsset, "Start cells", () =>
        {
            int i = IndexOf(m.StartCells, x, y);
            if (i >= 0)
            {
                m.StartCells.RemoveAt(i);
                if (IndexOf(m.GrowOrder, x, y) < 0) m.GrowOrder.Add(new Cell(x, y));
            }
            else
            {
                m.StartCells.Add(new Cell(x, y));
                int g = IndexOf(m.GrowOrder, x, y);
                if (g >= 0) m.GrowOrder.RemoveAt(g);
            }
        });
    }

    private void DrawTrayPreview(MimicRules m)
    {
        const float c = 18f;
        var area = GUILayoutUtility.GetRect(m.TrayMax * c + 4f, m.TrayRows * c + 4f, GUILayout.ExpandWidth(false));
        if (Event.current.type != EventType.Repaint) return;
        for (int y = 0; y < m.TrayRows; y++)
            for (int x = 0; x < m.TrayMax; x++)
                EditorGUI.DrawRect(new Rect(area.x + 2f + x * c, area.y + 2f + y * c, c - 2f, c - 2f), x < m.TrayCap ? DesignerStyle.OpenCell : DesignerStyle.EmptyCell);
    }

    // One authored chapter's gifts, a row per round (ChapterDef.Gifts).
    private void DrawChapterGifts(int index)
    {
        var asset = _data.ChapterAssets[index];
        var ch = asset.Chapter;
        if (ch.Gifts == null) ch.Gifts = new List<string>();
        var gifts = ch.Gifts;
        GUILayout.Label(_data.ChapterLabel(index), EditorStyles.boldLabel);
        for (int i = 0; i < gifts.Count; i++)
        {
            int row = i;
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Label(MimicDatabase.Roman(i + 1), GUILayout.Width(36f));
                DesignerStyle.DrawSprite(GUILayoutUtility.GetRect(22f, 22f, GUILayout.ExpandWidth(false)), _data.Icon(gifts[i]));
                using (new EditorGUI.DisabledScope(index == 0 && i == 0))
                {
                    string id = GiftPopup(gifts[i], GUILayout.Width(170f));
                    if (id != gifts[i]) Edit(asset, "Chapter gift", () => gifts[row] = id);
                }
                if (GUILayout.Button("x", EditorStyles.miniButton, GUILayout.Width(20f)))
                    _after.Add(() => Edit(asset, "Remove chapter gift", () => gifts.RemoveAt(row)));
            }
        }
        if (GUILayout.Button("Add round", EditorStyles.miniButton, GUILayout.Width(90f)))
            _after.Add(() => Edit(asset, "Add chapter gift", () => gifts.Add(index == 0 && gifts.Count == 0 ? "" : _data.Items.Count > 0 ? _data.Items[0].Id : "")));
    }

    // An item, or nothing ("").
    private string GiftPopup(string id, params GUILayoutOption[] options)
    {
        var items = _data.Items;
        var names = new string[items.Count + 1];
        names[0] = "Nothing";
        int at = string.IsNullOrEmpty(id) ? 0 : -1;
        for (int i = 0; i < items.Count; i++)
        {
            names[i + 1] = items[i].Name + " (" + items[i].Id + ")";
            if (items[i].Id == id) at = i + 1;
        }
        if (at < 0) return EditorGUILayout.TextField(id, options);
        int n = EditorGUILayout.Popup(at, names, options);
        return n == 0 ? "" : items[n - 1].Id;
    }

    private string ItemPopup(string id, params GUILayoutOption[] options)
    {
        var items = _data.Items;
        var names = new string[items.Count];
        int at = -1;
        for (int i = 0; i < items.Count; i++)
        {
            names[i] = items[i].Name + " (" + items[i].Id + ")";
            if (items[i].Id == id) at = i;
        }
        if (at < 0) return EditorGUILayout.TextField(id, options);
        int n = EditorGUILayout.Popup(at, names, options);
        return items[n].Id;
    }

    private static bool Contains(List<Cell> cells, int x, int y) => IndexOf(cells, x, y) >= 0;

    private static int IndexOf(List<Cell> cells, int x, int y)
    {
        for (int i = 0; i < cells.Count; i++) if (cells[i].X == x && cells[i].Y == y) return i;
        return -1;
    }
}
