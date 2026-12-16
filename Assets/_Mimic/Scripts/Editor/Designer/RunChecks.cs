using System;
using System.Collections.Generic;
using UnityEngine;

// The Check tab's rules for the roguelike layer (mutations, reward and loot rules, the starting kit).
// Errors break the game (an id the code does not know throws or does nothing, a starter item on a closed cell);
// warnings are design smells.
public static class RunChecks
{
    private const int MaxDescLength = 80;

    public static void Run(DesignData data, List<CheckIssue> list, Action<UnityEngine.Object, string, Action> edit)
    {
        Mutations(data, list, edit);
        Rewards(data, list);
        StartKit(data, list);
    }

    private static void Mutations(DesignData data, List<CheckIssue> list, Action<UnityEngine.Object, string, Action> edit)
    {
        var rows = data.Mutations;
        var r = data.Rules;
        var seen = new HashSet<string>();
        for (int i = 0; i < rows.Count; i++)
        {
            var m = rows[i];
            int index = i;
            string who = string.IsNullOrEmpty(m.Id) ? "mutation #" + (i + 1) : m.Id;
            var info = MutationInfos.Of(m.Id);
            if (info == null) Add(list, CheckArea.Mutations, CheckLevel.Error, i, who + ": no code knows this id (MutationId): picking the card throws.");
            if (!string.IsNullOrEmpty(m.Id) && !seen.Add(m.Id)) Add(list, CheckArea.Mutations, CheckLevel.Error, i, who + ": listed twice.");
            Text(list, CheckArea.Mutations, i, who, m.Name, m.Desc);
            if (m.Max < 1) Add(list, CheckArea.Mutations, CheckLevel.Error, i, who + ": Max levels " + m.Max + ": never offered.");
            if (m.NeedHurt < 0f || m.NeedHurt > 1f) Add(list, CheckArea.Mutations, CheckLevel.Error, i, who + ": Offered at HP must be 0 to 100%.");
            if (m.Chapter < 0 || m.Chapter >= data.Chapters.Count)
                Add(list, CheckArea.Mutations, CheckLevel.Error, i, who + ": first chapter " + (m.Chapter + 1) + " does not exist: never offered.");
            if (data.IconOf("mut", m.Id) == null) Add(list, CheckArea.Mutations, CheckLevel.Warning, i, who + ": no icon mut_" + m.Id + " (reward card and HUD chip show none).");
            if (info == null) continue;
            if (!string.IsNullOrEmpty(m.Desc))
                foreach (var v in info.Values)
                    if (v.InDesc && !m.Desc.Contains(v.Text(r.MutVal)))
                    {
                        string suggest = info.Suggest(data);
                        Add(list, CheckArea.Mutations, CheckLevel.Warning, i, who + ": the description does not say " + v.Text(r.MutVal) + " (" + v.Label + ").",
                            "Use suggested", () => edit(data.MutationTable, "Mutation description", () => data.Mutations[index].Desc = suggest));
                        break;
                    }
            if (info.Id == MutationId.Grow && r.MutVal.GrowCells > 0 && m.Max * r.MutVal.GrowCells > r.Mimic.GrowOrder.Count)
                Add(list, CheckArea.Mutations, CheckLevel.Warning, i, who + ": " + m.Max + " picks x " + r.MutVal.GrowCells + " cells is more than the " + r.Mimic.GrowOrder.Count
                    + " closed cells (fewer with growth per wave): the last levels are never offered.");
        }
        foreach (var info in MutationInfos.All)
            if (!seen.Contains(info.Key))
                Add(list, CheckArea.Mutations, CheckLevel.Warning, -1, "Mutation '" + info.Key + "' has code but no row: it is never offered.");
    }

    private static void Rewards(DesignData data, List<CheckIssue> list)
    {
        var r = data.Rules;
        var rw = r.Reward;
        var loot = r.Loot;
        if (rw.Cards < 1) Add(list, CheckArea.Rewards, CheckLevel.Error, -1, "Reward cards " + rw.Cards + ": the reward screen is empty.");
        if (rw.ItemCards < 0 || rw.ItemCards > rw.Cards) Add(list, CheckArea.Rewards, CheckLevel.Error, -1, "Item cards must be 0 to " + rw.Cards + ".");
        // Chapter 1 offers the fewest mutations (each later chapter adds its own).
        int first = 0;
        foreach (var m in data.Mutations) if (m.Max >= 1 && m.Chapter <= 0) first++;
        if (rw.Cards - rw.ItemCards > first)
            Add(list, CheckArea.Rewards, CheckLevel.Warning, -1, (rw.Cards - rw.ItemCards) + " mutation cards but chapter 1 offers only " + first + " mutations.");
        if (loot.OwnedChance < 0f || loot.OwnedChance > 1f) Add(list, CheckArea.Rewards, CheckLevel.Error, -1, "Owned copy chance must be 0 to 100%.");
        for (int i = 1; i < loot.OwnedStarCapAt.Count; i++)
            if (loot.OwnedStarCapAt[i] < loot.OwnedStarCapAt[i - 1]) Add(list, CheckArea.Rewards, CheckLevel.Warning, -1, "Owned copy star cap waves are not in order.");
        int max = r.Star.Max;
        if (loot.BossStar < 1 || loot.BossStar > max || loot.BossStarLate < 1 || loot.BossStarLate > max)
            Add(list, CheckArea.Rewards, CheckLevel.Error, -1, "Boss drop stars must be 1 to " + max + ".");
        if (loot.DropOwnedMaxStar > max) Add(list, CheckArea.Rewards, CheckLevel.Warning, -1, "Owned drop max star is above the max star.");
        if (loot.MagnetMaxStar < 2 || loot.MagnetMaxStar > max)
            Add(list, CheckArea.Rewards, CheckLevel.Warning, -1, "Magnet max star " + loot.MagnetMaxStar + ": Magnet only does something from 2 to " + max + ".");
        var bands = loot.WaveDrops;
        if (bands.Count == 0) Add(list, CheckArea.Rewards, CheckLevel.Warning, -1, "No drops per wave: only bosses drop items.");
        else if (bands[0].From > 1) Add(list, CheckArea.Rewards, CheckLevel.Warning, -1, "Drops per wave start at wave " + bands[0].From + ": the waves before drop nothing.");
        for (int i = 0; i < bands.Count; i++)
        {
            if (bands[i].Min > bands[i].Max)
                Add(list, CheckArea.Rewards, CheckLevel.Error, -1, "Drops from wave " + bands[i].From + ": min " + bands[i].Min + " is above max " + bands[i].Max + ".");
            if (i > 0 && bands[i].From <= bands[i - 1].From)
                Add(list, CheckArea.Rewards, CheckLevel.Error, -1, "Drops per wave are not in wave order (wave " + bands[i].From + " after " + bands[i - 1].From + ").");
        }
        if (loot.RarityCommon <= 0f) Add(list, CheckArea.Rewards, CheckLevel.Warning, -1, "Common weight is 0: common items never show up.");
        if (r.Combat.WaveHealFrac < 0f || r.Combat.WaveHealFrac > 1f) Add(list, CheckArea.Rewards, CheckLevel.Error, -1, "Heal between waves must be 0 to 100%.");
    }

    private static void StartKit(DesignData data, List<CheckIssue> list)
    {
        var r = data.Rules;
        var m = r.Mimic;
        int cols = r.Layout.Cols, rows = r.Layout.Rows;
        if (m.Hp <= 0f) Add(list, CheckArea.StartKit, CheckLevel.Error, -1, "The Mimic starts with " + m.Hp + " HP.");
        if (m.StartCells.Count == 0) Add(list, CheckArea.StartKit, CheckLevel.Error, -1, "No belly cell is open at the start.");
        var seen = new HashSet<int>();
        foreach (var c in m.StartCells) CellCheck(list, c, cols, rows, seen, "open at the start");
        foreach (var c in m.GrowOrder) CellCheck(list, c, cols, rows, seen, "in the growth order");
        int unused = cols * rows - seen.Count;
        if (unused > 0) Add(list, CheckArea.StartKit, CheckLevel.Warning, -1, unused + " belly cell(s) are neither open nor in the growth order: they never open.");

        Kit(data, list, "", m.Starter, m.StarterTray);
        for (int i = 0; i < data.Chapters.Count; i++)
        {
            var ch = data.Chapters[i];
            if (ch.OwnKit) Kit(data, list, data.ChapterLabel(i) + "'s own kit: ", ch.Starter, ch.StarterTray);
        }

        // Chapter gifts (ChapterDef.Gifts): known items; chapter 1's own round never gives one (the tutorial).
        for (int i = 0; i < data.Chapters.Count; i++)
        {
            var gifts = data.Chapters[i].Gifts;
            for (int g = 0; gifts != null && g < gifts.Count; g++)
            {
                if (string.IsNullOrEmpty(gifts[g])) continue;
                string where = data.ChapterLabel(i) + " " + MimicDatabase.Roman(g + 1) + "'s gift";
                if (data.IndexOf(gifts[g]) < 0) Add(list, CheckArea.StartKit, CheckLevel.Error, -1, where + " is unknown item '" + gifts[g] + "'.");
                else if (i == 0 && g == 0) Add(list, CheckArea.StartKit, CheckLevel.Warning, -1, where + " is never given: chapter 1's first round is the tutorial's.");
            }
        }
    }

    // A start kit (the rules', or a chapter's own, ChapterDef.OwnKit; `where` says which): its items are known, lie on
    // cells open at the start without overlapping, and the loose ones (on the shelf at the start) are known.
    private static void Kit(DesignData data, List<CheckIssue> list, string where, List<StarterItem> belly, List<string> tray)
    {
        var r = data.Rules;
        var m = r.Mimic;
        int cols = r.Layout.Cols;
        var taken = new HashSet<int>();
        var open = new HashSet<int>();
        foreach (var c in m.StartCells) open.Add(c.Y * cols + c.X);
        for (int i = 0; i < belly.Count; i++)
        {
            var s = belly[i];
            int k = data.IndexOf(s.Id);
            if (k < 0) { Add(list, CheckArea.StartKit, CheckLevel.Error, -1, where + "The starting belly holds unknown item '" + s.Id + "'."); continue; }
            foreach (var c in data.Items[k].Shape)
            {
                int x = s.X + c.X, y = s.Y + c.Y, key = y * cols + x;
                if (!open.Contains(key)) Add(list, CheckArea.StartKit, CheckLevel.Error, -1, where + s.Id + " at " + s.X + "," + s.Y + " covers cell " + x + "," + y + ", which is not open at the start.");
                else if (!taken.Add(key)) Add(list, CheckArea.StartKit, CheckLevel.Error, -1, where + s.Id + " at " + s.X + "," + s.Y + " overlaps another starting item at " + x + "," + y + ".");
            }
        }
        foreach (var id in tray)
            if (data.IndexOf(id) < 0) Add(list, CheckArea.StartKit, CheckLevel.Error, -1, where + "The starting shelf holds unknown item '" + id + "'.");
    }

    private static void CellCheck(List<CheckIssue> list, Cell c, int cols, int rows, HashSet<int> seen, string where)
    {
        if (c.X < 0 || c.Y < 0 || c.X >= cols || c.Y >= rows)
        {
            Add(list, CheckArea.StartKit, CheckLevel.Error, -1, "Belly cell " + c.X + "," + c.Y + " " + where + " is outside the " + cols + "x" + rows + " belly.");
            return;
        }
        if (!seen.Add(c.Y * cols + c.X)) Add(list, CheckArea.StartKit, CheckLevel.Error, -1, "Belly cell " + c.X + "," + c.Y + " is listed twice (" + where + ").");
    }

    private static void Text(List<CheckIssue> list, CheckArea area, int i, string who, string name, string desc)
    {
        if (string.IsNullOrEmpty(name)) Add(list, area, CheckLevel.Error, i, who + ": no name.");
        if (string.IsNullOrEmpty(desc)) Add(list, area, CheckLevel.Warning, i, who + ": no description.");
        else if (desc.Length > MaxDescLength) Add(list, area, CheckLevel.Warning, i, who + ": description longer than " + MaxDescLength + " letters.");
        if (!ItemChecks.Ascii(name) || !ItemChecks.Ascii(desc)) Add(list, area, CheckLevel.Error, i, who + ": name or description has a non-ASCII letter.");
    }

    private static void Add(List<CheckIssue> list, CheckArea area, CheckLevel level, int item, string text, string fixLabel = null, Action fix = null) =>
        list.Add(new CheckIssue { Area = area, Level = level, Item = item, Text = text, FixLabel = fixLabel, Fix = fix });
}
