using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEditor;
using UnityEngine;

// The Items mode's Balance and Drops tabs: every item at once. A click on an item row opens it in the Design tab.
public partial class MimicDesignerWindow
{
    private const float TableRow = 22f;

    private sealed class BalanceRow
    {
        public int Index;
        public ItemDef Def;
        // Indexed by star (0 unused).
        public StarStats[] Stars;
    }

    private sealed class BalanceCol
    {
        public string Title;
        public string Help;
        public float Width;
        // Null = a text column, sorted by Text.
        public Func<BalanceRow, float> Value;
        // A count or an index, not an amount: no bar behind it.
        public bool NoBar;
        public Func<BalanceRow, string> Text;
    }

    // ---- Balance ----------------------------------------------------------------------------------------------

    private List<BalanceCol> BalanceColumns()
    {
        int max = _data.Rules.Star.Max;
        int mid = Mathf.Clamp((max + 1) / 2, 1, max);
        return new List<BalanceCol>
        {
            new BalanceCol { Title = "Item", Width = 150f, Text = r => r.Def.Name },
            new BalanceCol { Title = "Rarity", Width = 62f, Value = r => r.Def.Rarity, Text = r => RarityName(r.Def.Rarity) },
            new BalanceCol { Title = "Ch", Help = "First chapter", Width = 32f, Value = r => r.Def.Chapter + 1, NoBar = true },
            new BalanceCol { Title = "Cells", Width = 40f, Value = r => r.Def.Shape.Count, NoBar = true },
            new BalanceCol { Title = "Act", Width = 66f, Text = r => r.Def.Act.IsActive ? r.Def.Act.Type.ToString() : "-" },
            new BalanceCol { Title = "Cd", Help = "Cooldown in seconds at star 1", Width = 40f, Value = r => r.Stars[1].Cd },
            new BalanceCol { Title = "Dmg *1", Help = "Damage per hit at star 1", Width = 52f, Value = r => r.Stars[1].Dmg },
            new BalanceCol { Title = "DPS *1", Help = "Damage per second on one foe at star 1", Width = 52f, Value = r => r.Stars[1].Dps },
            new BalanceCol { Title = "DPS *" + mid, Width = 52f, Value = r => r.Stars[mid].Dps },
            new BalanceCol { Title = "DPS *" + max, Width = 52f, Value = r => r.Stars[max].Dps },
            new BalanceCol { Title = "Best *" + max, Help = "DPS x distinct foes one charge hits at star " + max + " (\"every foe\" counts as the crowd size). "
                + "Area blasts and splash count one foe.", Width = 58f, Value = r => r.Stars[max].BestDps(_crowd) },
            new BalanceCol { Title = "DPS/cell", Help = "DPS at star 1 per belly cell it takes", Width = 66f,
                Value = r => r.Def.Shape.Count > 0 ? r.Stars[1].Dps / r.Def.Shape.Count : 0f },
            new BalanceCol { Title = "Sup/s *1", Help = "Heal or shield per second at star 1", Width = 64f,
                Value = r => r.Stars[1].Cd > 0f ? r.Stars[1].Amount / r.Stars[1].Cd : 0f },
            new BalanceCol { Title = "Buff *1", Help = "Passive buff to each touching item at star 1", Width = 52f, Value = r => r.Stars[1].Buff,
                Text = r => ItemStats.Pct(r.Stars[1].Buff) },
            new BalanceCol { Title = "Armor *1", Width = 66f, Value = r => r.Stars[1].Armor },
            new BalanceCol { Title = "Coins *1", Help = "Coins after each wave cleared at star 1 (doubled each star)", Width = 58f, Value = r => r.Stars[1].Coins },
            new BalanceCol { Title = "Spit *1", Help = "Spit blast damage at star 1", Width = 50f, Value = r => r.Stars[1].Spit },
            new BalanceCol { Title = "Evolves into", Width = 260f, Text = Evolutions },
        };
    }

    private string Evolutions(BalanceRow r)
    {
        var names = new List<string>();
        for (int s = _data.Rules.Star.EvolveAt; s <= _data.Rules.Star.Max; s++)
            if (r.Stars[s].Evolved) names.Add("*" + s + " " + r.Stars[s].Name);
        return string.Join(", ", names);
    }

    private List<BalanceRow> BalanceRows()
    {
        var rows = new List<BalanceRow>();
        var items = _data.Items;
        int max = _data.Rules.Star.Max;
        for (int i = 0; i < items.Count; i++)
        {
            var d = items[i];
            if (_hidePassives && !d.Act.IsActive) continue;
            if (!string.IsNullOrEmpty(_search) && !PassesFilter(d)) continue;
            var row = new BalanceRow { Index = i, Def = d, Stars = new StarStats[max + 1] };
            for (int s = 1; s <= max; s++) row.Stars[s] = ItemStats.At(d, s, _data.Rules);
            rows.Add(row);
        }
        return rows;
    }

    private void DrawBalanceTab()
    {
        using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
        {
            _search = EditorGUILayout.TextField(_search, EditorStyles.toolbarSearchField, GUILayout.Width(200f));
            _hidePassives = GUILayout.Toggle(_hidePassives, "Only items with an act", EditorStyles.toolbarButton);
            GUILayout.Space(10f);
            GUILayout.Label(new GUIContent("Crowd", "How many foes \"every foe\" counts for in Best DPS."), EditorStyles.miniLabel);
            _crowd = EditorGUILayout.IntSlider(_crowd, 1, 12, GUILayout.Width(160f));
            GUILayout.FlexibleSpace();
            GUILayout.Label("Base numbers: no talents, mutations or buffs from touching items. Click a header to sort, a row to edit.", EditorStyles.miniLabel);
        }

        var cols = BalanceColumns();
        var rows = BalanceRows();
        _sortColumn = Mathf.Clamp(_sortColumn, 0, cols.Count - 1);
        var sortBy = cols[_sortColumn];
        rows.Sort((a, b) =>
        {
            int c = sortBy.Value != null ? sortBy.Value(a).CompareTo(sortBy.Value(b)) : string.CompareOrdinal(sortBy.Text(a), sortBy.Text(b));
            if (c == 0) c = a.Index.CompareTo(b.Index);
            return _sortDescending ? -c : c;
        });
        var top = new float[cols.Count];
        for (int c = 0; c < cols.Count; c++)
            if (cols[c].Value != null) foreach (var r in rows) top[c] = Mathf.Max(top[c], cols[c].Value(r));

        float width = 26f;
        foreach (var c in cols) width += c.Width;
        _tableScroll = EditorGUILayout.BeginScrollView(_tableScroll, true, true);
        var head = GUILayoutUtility.GetRect(width, TableRow, GUILayout.ExpandWidth(false));
        float x = head.x + 26f;
        for (int c = 0; c < cols.Count; c++)
        {
            var col = cols[c];
            string arrow = c == _sortColumn ? (_sortDescending ? " ▼" : " ▲") : "";
            if (GUI.Button(new Rect(x, head.y, col.Width, head.height), new GUIContent(col.Title + arrow, col.Help), DesignerStyle.Header))
            {
                if (_sortColumn == c) _sortDescending = !_sortDescending;
                else { _sortColumn = c; _sortDescending = col.Value != null; }
            }
            x += col.Width;
        }
        for (int i = 0; i < rows.Count; i++)
        {
            var row = rows[i];
            var rect = GUILayoutUtility.GetRect(width, TableRow, GUILayout.ExpandWidth(false));
            if (Event.current.type == EventType.Repaint)
            {
                if (row.Def.Id == _selectedId) EditorGUI.DrawRect(rect, DesignerStyle.Selection);
                else if (i % 2 == 1) EditorGUI.DrawRect(rect, DesignerStyle.RowAlt);
                EditorGUI.DrawRect(new Rect(rect.x, rect.y + 2f, 3f, rect.height - 4f), DesignerStyle.Rarity(row.Def.Rarity));
            }
            DesignerStyle.DrawSprite(new Rect(rect.x + 5f, rect.y + 1f, 20f, 20f), _data.Icon(row.Def.Id));
            x = rect.x + 26f;
            for (int c = 0; c < cols.Count; c++)
            {
                var col = cols[c];
                var cell = new Rect(x, rect.y, col.Width, rect.height);
                if (col.Value != null)
                {
                    float v = col.Value(row);
                    if (col.Text == null && !col.NoBar && top[c] > 0f && v > 0f && Event.current.type == EventType.Repaint)
                        EditorGUI.DrawRect(new Rect(cell.x + 1f, cell.y + 3f, (cell.width - 2f) * v / top[c], cell.height - 6f), DesignerStyle.Bar);
                    GUI.Label(cell, col.Text != null ? col.Text(row) : ItemStats.Num(v), DesignerStyle.Cell);
                }
                else GUI.Label(cell, col.Text(row), DesignerStyle.CellLeft);
                x += col.Width;
            }
            if (Event.current.type == EventType.MouseDown && rect.Contains(Event.current.mousePosition))
            {
                int index = row.Index;
                if (Event.current.clickCount >= 2) _after.Add(() => Select(index));
                else _selectedId = row.Def.Id;
                Event.current.Use();
                Repaint();
            }
        }
        EditorGUILayout.EndScrollView();
        GUILayout.Label(rows.Count + " items. Double-click a row to open it in the Design tab.", EditorStyles.centeredGreyMiniLabel);
    }

    // ---- Drops ------------------------------------------------------------------------------------------------

    private void DrawDropsTab()
    {
        int waves = 10;
        if (_dropChapter >= 0 && _dropChapter < _data.Chapters.Count) waves = Mathf.Max(1, _data.Chapters[_dropChapter].Waves.Count);
        using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
        {
            var labels = new string[Mathf.Max(1, _data.Chapters.Count)];
            for (int i = 0; i < labels.Length; i++) labels[i] = _data.ChapterLabel(i);
            GUILayout.Label("Chapter", EditorStyles.miniLabel);
            _dropChapter = EditorGUILayout.Popup(Mathf.Clamp(_dropChapter, 0, labels.Length - 1), labels, EditorStyles.toolbarPopup, GUILayout.Width(180f));
            GUILayout.Space(10f);
            GUILayout.Label("Foe wave", EditorStyles.miniLabel);
            _dropWave = EditorGUILayout.IntSlider(Mathf.Clamp(_dropWave, 1, waves), 1, waves, GUILayout.Width(180f));
            GUILayout.FlexibleSpace();
        }

        _tableScroll = EditorGUILayout.BeginScrollView(_tableScroll);
        DrawRewardOdds(RewardWaves(_dropChapter));
        EditorGUILayout.Space(10f);
        DrawFoeDrops();
        EditorGUILayout.EndScrollView();
    }

    private void DrawRewardOdds(int waves)
    {
        var loot = _data.Rules.Loot;
        GUILayout.Label("Reward cards after each wave of " + _data.ChapterLabel(_dropChapter), EditorStyles.boldLabel);
        GUILayout.Label("A card first has a " + Pct(loot.OwnedChance) + " chance to be a copy of an item you own (when you own one). Otherwise it is a new "
            + "item drawn with these odds: every Common / Rare / Epic item unlocked by this chapter, weighted by rarity (Rules > Loot).", DesignerStyle.MiniWrap);

        var pool = new List<int>();
        for (int i = 0; i < _data.Items.Count; i++)
        {
            var d = _data.Items[i];
            if (d.Rarity > 0 && d.Chapter <= _dropChapter) pool.Add(i);
        }
        pool.Sort((a, b) =>
        {
            int c = _data.Items[b].Rarity.CompareTo(_data.Items[a].Rarity);
            return c != 0 ? c : a.CompareTo(b);
        });

        const float name = 170f, cell = 50f;
        var head = GUILayoutUtility.GetRect(name + 26f + waves * cell, TableRow, GUILayout.ExpandWidth(false));
        GUI.Label(new Rect(head.x + 26f, head.y, name, head.height), "Item", EditorStyles.miniBoldLabel);
        for (int w = 1; w <= waves; w++)
            GUI.Label(new Rect(head.x + 26f + name + (w - 1) * cell, head.y, cell, head.height), "after " + w, DesignerStyle.Cell);

        float top = 0f;
        foreach (int i in pool)
            for (int w = 1; w <= waves; w++) top = Mathf.Max(top, RewardOdds(_data.Items[i], _dropChapter, w));
        int line = 0;
        foreach (int i in pool)
        {
            var d = _data.Items[i];
            var rect = GUILayoutUtility.GetRect(name + 26f + waves * cell, TableRow, GUILayout.ExpandWidth(false));
            ItemRowHead(rect, d, i, line++, name);
            for (int w = 1; w <= waves; w++)
            {
                float p = RewardOdds(d, _dropChapter, w);
                HeatCell(new Rect(rect.x + 26f + name + (w - 1) * cell, rect.y, cell, rect.height), p, top);
            }
        }
        var star = GUILayoutUtility.GetRect(name + 26f + waves * cell, TableRow, GUILayout.ExpandWidth(false));
        GUI.Label(new Rect(star.x + 26f, star.y, name, star.height), new GUIContent("Star 2 chance", "A new item card is star 2 with this chance."), EditorStyles.miniLabel);
        for (int w = 1; w <= waves; w++)
            GUI.Label(new Rect(star.x + 26f + name + (w - 1) * cell, star.y, cell, star.height), Pct0(Mathf.Clamp01(loot.Star2Chance(w + 2))), DesignerStyle.Cell);
        if (pool.Count == 0) EditorGUILayout.HelpBox("No item can be on a reward card in this chapter.", MessageType.Error);
    }

    private void DrawFoeDrops()
    {
        var loot = _data.Rules.Loot;
        loot.WaveDropRange(_dropWave - 1, out int dropMin, out int dropMax);
        GUILayout.Label("What the foes of wave " + _dropWave + " drop", EditorStyles.boldLabel);
        GUILayout.Label("They drop " + (dropMin == dropMax ? dropMin.ToString() : dropMin + " to " + dropMax) + " items between them, a boss's own "
            + "included (Rewards & loot > Drops per wave); Magnet never adds any. "
            + "Each foe rolls one item from its own loot list per drop, weighted by rarity at this wave (a boss counts rare and epic x3). "
            + "Drop star: " + Pct(Mathf.Clamp01(loot.Star3Chance(_dropWave - 1))) + " star 3, " + Pct(Mathf.Clamp01(loot.Star2Chance(_dropWave - 1)))
            + " star 2 (a boss drops star " + loot.BossDropStar(_dropWave - 1) + "), then Magnet's chance of one star more, up to star "
            + loot.MagnetMaxStar + ". Edit loot lists on Enemies.asset.", DesignerStyle.MiniWrap);

        if (_dropChapter < 0 || _dropChapter >= _data.Chapters.Count) return;
        var chapter = _data.Chapters[_dropChapter];
        if (_dropWave - 1 >= chapter.Waves.Count) return;
        var wave = chapter.Waves[_dropWave - 1];
        var foes = new List<EnemyDef>();
        foreach (var s in wave.Spawns) AddFoe(foes, s.Type);
        if (wave.IsBoss) AddFoe(foes, wave.Boss);
        if (foes.Count == 0) { GUILayout.Label("Nobody spawns in this wave.", EditorStyles.miniLabel); return; }

        var shown = new List<int>();
        foreach (var f in foes)
            foreach (var id in f.Loot)
            {
                int i = _data.IndexOf(id);
                if (i >= 0 && !shown.Contains(i)) shown.Add(i);
            }
        shown.Sort();

        const float name = 170f, cell = 96f;
        float width = name + 26f + foes.Count * cell;
        var head = GUILayoutUtility.GetRect(width, TableRow * 2f, GUILayout.ExpandWidth(false));
        GUI.Label(new Rect(head.x + 26f, head.y, name, head.height), "Item", EditorStyles.miniBoldLabel);
        for (int f = 0; f < foes.Count; f++)
        {
            var e = foes[f];
            string chance = e.Boss ? loot.BossDrops + " (boss)" : "weight " + N(e.Drop);
            GUI.Label(new Rect(head.x + 26f + name + f * cell, head.y, cell, head.height),
                new GUIContent(e.Name + "\n" + chance, e.Id + ": a boss drops this many; a normal foe takes a share of the wave's drops by this weight "
                    + "(Enemies.asset Drop)"), DesignerStyle.ColumnHead);
        }
        int line = 0;
        foreach (int i in shown)
        {
            var d = _data.Items[i];
            var rect = GUILayoutUtility.GetRect(width, TableRow, GUILayout.ExpandWidth(false));
            ItemRowHead(rect, d, i, line++, name);
            for (int f = 0; f < foes.Count; f++)
                HeatCell(new Rect(rect.x + 26f + name + f * cell, rect.y, cell, rect.height), FoeOdds(foes[f], d.Id, _dropWave - 1), 1f);
        }
    }

    private void AddFoe(List<EnemyDef> foes, string id)
    {
        foreach (var f in foes) if (f.Id == id) return;
        foreach (var e in _data.Enemies.Enemies) if (e.Id == id) { foes.Add(e); return; }
    }

    // LootManager.Roll: the share of one foe's drops that are this item, at a 0-based wave.
    private float FoeOdds(EnemyDef e, string id, int wave)
    {
        var loot = _data.Rules.Loot;
        float sum = 0f, mine = 0f;
        foreach (var x in e.Loot)
        {
            int i = _data.IndexOf(x);
            if (i < 0) continue;
            int r = _data.Items[i].Rarity;
            float w = loot.RarityWeight(r, wave) * (e.Boss && r >= 2 ? 3f : 1f);
            sum += w;
            if (x == id) mine += w;
        }
        return sum > 0f ? mine / sum : 0f;
    }

    private void ItemRowHead(Rect rect, ItemDef d, int index, int line, float nameWidth)
    {
        if (Event.current.type == EventType.Repaint)
        {
            if (d.Id == _selectedId) EditorGUI.DrawRect(rect, DesignerStyle.Selection);
            else if (line % 2 == 1) EditorGUI.DrawRect(rect, DesignerStyle.RowAlt);
            EditorGUI.DrawRect(new Rect(rect.x, rect.y + 2f, 3f, rect.height - 4f), DesignerStyle.Rarity(d.Rarity));
        }
        DesignerStyle.DrawSprite(new Rect(rect.x + 5f, rect.y + 1f, 20f, 20f), _data.Icon(d.Id));
        GUI.Label(new Rect(rect.x + 26f, rect.y, nameWidth, rect.height), d.Name + "  (" + RarityName(d.Rarity) + ")", DesignerStyle.CellLeft);
        if (Event.current.type == EventType.MouseDown && rect.Contains(Event.current.mousePosition))
        {
            if (Event.current.clickCount >= 2) _after.Add(() => Select(index));
            else _selectedId = d.Id;
            Event.current.Use();
            Repaint();
        }
    }

    private static void HeatCell(Rect r, float p, float top)
    {
        if (p > 0f && top > 0f && Event.current.type == EventType.Repaint)
        {
            var c = DesignerStyle.Heat;
            c.a = 0.15f + 0.6f * Mathf.Clamp01(p / top);
            EditorGUI.DrawRect(new Rect(r.x + 1f, r.y + 1f, r.width - 2f, r.height - 2f), c);
        }
        GUI.Label(r, Pct0(p), DesignerStyle.Cell);
    }
}
