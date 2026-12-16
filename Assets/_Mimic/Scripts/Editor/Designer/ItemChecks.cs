using System;
using System.Collections.Generic;

public enum CheckLevel { Error, Warning }

// Which part of the designer an issue belongs to (the Open button goes there).
public enum CheckArea { Items, Mutations, Rewards, StartKit }

public sealed class CheckIssue
{
    public CheckLevel Level;
    public CheckArea Area;
    // Row in the area's table; -1 = not about one row.
    public int Item;
    public string Text;
    public string FixLabel;
    public Action Fix;
}

// Everything that would break the game or confuse a player, per item. Errors stop the game from reading the item
// (missing art crashes the belly, a dangling id throws on a drop); warnings are design smells.
public static class ItemChecks
{
    private const int MaxNameLength = 22;
    private const int MaxDescLength = 80;

    public static List<CheckIssue> Run(DesignData data, Action<string, Action> edit)
    {
        var list = new List<CheckIssue>();
        var items = data.Items;
        var r = data.Rules;
        var seen = new Dictionary<string, int>();
        for (int i = 0; i < items.Count; i++)
        {
            var d = items[i];
            int index = i;
            string who = string.IsNullOrEmpty(d.Id) ? "item #" + (i + 1) : d.Id;
            if (string.IsNullOrEmpty(d.Id)) Add(list, CheckLevel.Error, i, who + ": no id.");
            else if (seen.ContainsKey(d.Id)) Add(list, CheckLevel.Error, i, who + ": the same id as item #" + (seen[d.Id] + 1) + ".");
            else seen[d.Id] = i;
            if (!string.IsNullOrEmpty(d.Id) && d.Id != d.Id.ToLowerInvariant().Trim())
                Add(list, CheckLevel.Warning, i, who + ": ids are lower case (art files are named item_{id}).");

            if (string.IsNullOrEmpty(d.Name)) Add(list, CheckLevel.Error, i, who + ": no name.");
            else if (d.Name.Length > MaxNameLength) Add(list, CheckLevel.Warning, i, who + ": name longer than " + MaxNameLength + " letters may not fit the cards.");
            if (string.IsNullOrEmpty(d.Desc)) Add(list, CheckLevel.Warning, i, who + ": no description.");
            else if (d.Desc.Length > MaxDescLength) Add(list, CheckLevel.Warning, i, who + ": description longer than " + MaxDescLength + " letters (keep it one short line).");
            if (!Ascii(d.Name) || !Ascii(d.Desc)) Add(list, CheckLevel.Error, i, who + ": name or description has a non-ASCII letter (the game fonts are ASCII).");

            if (d.Shape.Count == 0) Add(list, CheckLevel.Error, i, who + ": no cells in its shape.");
            else
            {
                if (!ItemStats.Connected(d.Shape)) Add(list, CheckLevel.Error, i, who + ": its cells do not touch each other.");
                if (HasDuplicateCells(d.Shape)) Add(list, CheckLevel.Error, i, who + ": a cell is listed twice.", "Clean shape", () => edit("Clean shape", () => Normalize(items[index])));
                else if (!Normalized(d.Shape)) Add(list, CheckLevel.Warning, i, who + ": shape does not start at the top-left cell.", "Normalize", () => edit("Normalize shape", () => Normalize(items[index])));
                ShapeMath.Bounds(d.Shape, out int w, out int h);
                int cols = r.Layout.Cols, rows = r.Layout.Rows;
                if (Math.Min(w, h) > Math.Min(cols, rows) || Math.Max(w, h) > Math.Max(cols, rows))
                    Add(list, CheckLevel.Error, i, who + ": " + w + "x" + h + " does not fit the " + cols + "x" + rows + " belly.");
            }

            if (d.Rarity < 0 || d.Rarity > 3) Add(list, CheckLevel.Error, i, who + ": rarity " + d.Rarity + " (0 starter, 1 common, 2 rare, 3 epic).");
            if (d.Chapter < 0 || d.Chapter >= data.Chapters.Count) Add(list, CheckLevel.Error, i, who + ": chapter " + (d.Chapter + 1) + " does not exist.");
            if (d.Rarity == 0 && data.StarterCount(d.Id) == 0 && data.DroppedBy(d.Id).Count == 0)
                Add(list, CheckLevel.Warning, i, who + ": rarity Starter but nobody starts with it or drops it: players never get it.");
            if (d.Rarity > 0 && data.DroppedBy(d.Id).Count == 0)
                Add(list, CheckLevel.Warning, i, who + ": no foe drops it (it still comes from reward cards).");

            // A field typed per star is not read: CheckPerStar looks at the typed numbers instead.
            var a = d.Act;
            bool typedCd = d.PerStarRow(ItemStat.Cd) != null, typedRange = d.PerStarRow(ItemStat.Range) != null, typedR = d.PerStarRow(ItemStat.Radius) != null;
            if (a.IsActive && a.Cd <= 0f && !typedCd) Add(list, CheckLevel.Error, i, who + ": an active item needs a cooldown above 0.");
            if (!a.IsActive && a.Cd != 0f) Add(list, CheckLevel.Error, i, who + ": no act but a cooldown of " + a.Cd + ".", "Zero it", () => edit("Zero cooldown", () => items[index].Act.Cd = 0f));
            if (ActInfo.HitsFoes(a.Type) && a.Dmg <= 0f && d.PerStarRow(ItemStat.Dmg) == null) Add(list, CheckLevel.Warning, i, who + ": " + a.Type + " with 0 damage.");
            if (ActInfo.UsesAmount(a.Type) && a.Amount <= 0f && d.PerStarRow(ItemStat.Amount) == null) Add(list, CheckLevel.Warning, i, who + ": " + a.Type + " with an amount of 0.");
            if (a.Type == ActType.Bite && a.Range <= 0f && !typedRange) Add(list, CheckLevel.Warning, i, who + ": Bite with no reach never finds a foe.");
            if (a.Type == ActType.Chain && a.Range <= 0f && !typedRange) Add(list, CheckLevel.Warning, i, who + ": Chain with no jump distance only hits one foe.");
            if (ActInfo.UsesRadius(a.Type) && a.Type != ActType.Throw && a.Type != ActType.Cleave && a.R <= 0f && !typedR) Add(list, CheckLevel.Warning, i, who + ": " + a.Type + " with no blast radius.");
            if (ActInfo.UsesSplash(a.Type) && a.Splash > 0f && a.R <= 0f && !typedR) Add(list, CheckLevel.Warning, i, who + ": splash with no splash radius hits nobody.");
            CheckPerStar(list, d, i, who, r, edit, items);
            if (a.IsActive && d.Passive.IsPassive) Add(list, CheckLevel.Warning, i, who + ": both an act and a passive; no other item does both, check its card still reads clearly.");
            if (!a.IsActive && !d.Passive.IsPassive && d.Armor <= 0f && d.Coins <= 0f && d.PerStarRow(ItemStat.Coins) == null && !d.Bait && !d.Booby && !d.Reveal
                && d.Scorch <= 0f)
                Add(list, CheckLevel.Warning, i, who + ": does nothing in the belly (no act, passive, armor, coins, bait, booby, reveal or scorch).");
            if ((d.Coins > 0f || d.PerStarRow(ItemStat.Coins) != null) && !d.HasTag(ItemTags.Treasure))
                Add(list, CheckLevel.Warning, i, who + ": makes coins but is not a Treasure item.");
            if (d.Tags == ItemTags.None) Add(list, CheckLevel.Warning, i, who + ": no role (drawn tan, no resonance).");
            else if (((int)d.Tags & ((int)d.Tags - 1)) != 0) Add(list, CheckLevel.Warning, i, who + ": more than one role; only the first counts.");
            if (d.Passive.IsPassive && !d.Passive.ToAll && d.Passive.ToTag == ItemTags.None)
                Add(list, CheckLevel.Warning, i, who + ": passive with no target tag and not To All buffs nobody.");
            if (d.Booby && d.Spit <= 0f && d.PerStarRow(ItemStat.Booby) == null) Add(list, CheckLevel.Warning, i, who + ": booby trap with 0 spit damage does not hurt the thief.");
            if (d.Spit > 0f && d.SpitR <= 0f && d.PerStarRow(ItemStat.SpitR) == null) Add(list, CheckLevel.Warning, i, who + ": spit damage but no blast radius.");

            var stars = new HashSet<int>();
            foreach (var e in d.Evos)
            {
                if (e.Star < r.Star.EvolveAt || e.Star > r.Star.Max) Add(list, CheckLevel.Error, i, who + ": evolution at star " + e.Star + " (stars " + r.Star.EvolveAt + "-" + r.Star.Max + " only).");
                if (!stars.Add(e.Star)) Add(list, CheckLevel.Error, i, who + ": two evolutions at star " + e.Star + ".");
                if (string.IsNullOrEmpty(e.Name)) Add(list, CheckLevel.Warning, i, who + ": the star " + e.Star + " evolution has no name.");
                if (string.IsNullOrEmpty(e.Desc)) Add(list, CheckLevel.Warning, i, who + ": the star " + e.Star + " evolution has no description.");
                else if (e.Desc.Length > MaxDescLength) Add(list, CheckLevel.Warning, i, who + ": the star " + e.Star + " description is longer than " + MaxDescLength + " letters.");
                if (!Ascii(e.Name) || !Ascii(e.Desc)) Add(list, CheckLevel.Error, i, who + ": the star " + e.Star + " evolution text has a non-ASCII letter.");
                if (e.Act.IsActive && e.Act.Cd <= 0f && !typedCd) Add(list, CheckLevel.Error, i, who + ": the star " + e.Star + " act needs a cooldown above 0.");
                // A coin maker's evolution is its doubled coins (the Coin Pouch's names only).
                bool coins = d.Coins > 0f || d.PerStarRow(ItemStat.Coins) != null;
                if (!e.Act.IsActive && ItemStats.Effects(e.Fx).Length == 0 && !coins)
                    Add(list, CheckLevel.Warning, i, who + ": the star " + e.Star + " evolution adds no effect and keeps the act.");
            }
            for (int s = r.Star.EvolveAt; s <= r.Star.Max; s++)
                if (!stars.Contains(s)) Add(list, CheckLevel.Warning, i, who + ": no evolution at star " + s + ".");

            if (string.IsNullOrEmpty(d.Id)) continue;
            if (data.Icon(d.Id) == null) Add(list, CheckLevel.Error, i, who + ": no icon item_" + d.Id + " in IconCatalog (menu, cards and floor loot draw it).");
            if (!data.HasBellyArt(d.Id)) Add(list, CheckLevel.Error, i, who + ": no belly art in BellyArt: the belly and the Items page throw on it. "
                + "Draw it (docs/Mimic/designer.md, \"A new item's art\"), then Build Catalogs and Refresh Belly Art.");
            else
            {
                string art = data.ArtShape(d.Id), want = "shape_" + ItemStats.CanonicalKey(d.Shape);
                if (art != null && art != want) Add(list, CheckLevel.Error, i, who + ": belly art is drawn for " + art + " but the shape is now " + want + ": redraw the item.");
            }
            if (data.BakedType(d.Id, out var baked) && baked != d.Type)
                Add(list, CheckLevel.Warning, i, who + ": the belly block is " + (baked == ItemTags.None ? "tan" : baked.ToString())
                    + " but the role is now " + (d.Type == ItemTags.None ? "none" : d.Type.ToString()) + ": give it the block of its role in "
                    + "Art/item_sprites.json (tools/mimic/items_art/blocks.py), then Refresh Belly Art.");
        }

        var ids = new HashSet<string>(seen.Keys);
        foreach (var e in data.Enemies.Enemies)
            foreach (var id in e.Loot)
                if (!ids.Contains(id)) Add(list, CheckLevel.Error, -1, e.Id + " drops unknown item '" + id + "'.");
        foreach (var kv in DesignData.CodeIds)
            if (!ids.Contains(kv.Key)) Add(list, CheckLevel.Error, -1, "'" + kv.Key + "' is gone but the code needs it: " + kv.Value + ".");
        for (int c = 0; c < data.Chapters.Count; c++)
        {
            bool any = false;
            foreach (var d in items) if (d.Rarity > 0 && d.Chapter <= c) any = true;
            if (!any) Add(list, CheckLevel.Error, -1, "Chapter " + (c + 1) + " has no item to put on a reward card.");
        }
        return list;
    }

    public static bool Ascii(string s)
    {
        if (string.IsNullOrEmpty(s)) return true;
        foreach (char ch in s) if (ch > 126 || (ch < 32 && ch != '\n')) return false;
        return true;
    }

    public static bool Normalized(List<Cell> shape)
    {
        int minX = int.MaxValue, minY = int.MaxValue;
        foreach (var c in shape) { minX = Math.Min(minX, c.X); minY = Math.Min(minY, c.Y); }
        return minX == 0 && minY == 0;
    }

    private static bool HasDuplicateCells(List<Cell> shape)
    {
        var set = new HashSet<long>();
        foreach (var c in shape) if (!set.Add(((long)c.X << 32) | (uint)c.Y)) return true;
        return false;
    }

    // Shifts the shape to the top-left cell and drops repeated cells, keeping the order the cells were listed in.
    // Numbers that should not fall as a merge raises the star.
    private static readonly ItemStat[] Growing = { ItemStat.Dmg, ItemStat.Amount, ItemStat.Buff, ItemStat.Spit, ItemStat.Booby, ItemStat.Coins };

    // Numbers typed per star (ItemDef.PerStar): one row a number, one value a star, read by some star; no cooldown of
    // 0 where the act charges; no damage, heal, buff or spit at 0 or below the star before.
    private static void CheckPerStar(List<CheckIssue> list, ItemDef d, int i, string who, Rules r, Action<string, Action> edit, List<ItemDef> items)
    {
        int index = i, max = r.Star.Max;
        var seen = new HashSet<ItemStat>();
        foreach (var row in d.PerStar)
        {
            var stat = row.Stat;
            var info = StatInfo.Of(stat);
            if (info == null)
            {
                Add(list, CheckLevel.Error, i, who + ": a per-star row for an unknown number (" + (int)stat + ").", "Remove",
                    () => edit("Remove unknown row", () => items[index].PerStar.RemoveAll(x => x.Stat == stat)));
                continue;
            }
            if (!seen.Add(stat))
            {
                Add(list, CheckLevel.Warning, i, who + ": " + info.Label + " is typed per star twice; the first row counts.", "Drop it",
                    () => edit("Drop duplicate row", () => DropDuplicateRows(items[index])));
                continue;
            }
            if (!info.ReadsAny(d, max))
            {
                Add(list, CheckLevel.Warning, i, who + ": " + info.Label + " is typed per star but no star reads it.", "Remove",
                    () => edit("Remove per-star row", () => items[index].PerStar.RemoveAll(x => x.Stat == stat)));
                continue;
            }
            if (row.Values.Count != max)
                Add(list, CheckLevel.Warning, i, who + ": " + info.Label + " per star has " + row.Values.Count + " numbers for " + max + " stars "
                    + "(a star without one uses its formula).", "Fit", () => edit("Fit per-star row", () => FitPerStar(items[index], stat, r)));
            bool grows = Array.IndexOf(Growing, stat) >= 0;
            float last = 0f;
            int lastStar = 0;
            for (int s = 1; s <= Math.Min(row.Values.Count, max); s++)
            {
                if (!info.Reads(d, s)) continue;
                float v = row.Values[s - 1];
                if (stat == ItemStat.Cd && v <= 0f) Add(list, CheckLevel.Error, i, who + ": cooldown 0 at star " + s + " (it needs one above 0).");
                if (!grows) continue;
                if (v <= 0f) Add(list, CheckLevel.Warning, i, who + ": " + info.Label + " is 0 at star " + s + ".");
                else if (v < last) Add(list, CheckLevel.Warning, i, who + ": " + info.Label + " at star " + s + " (" + info.Format(v) + ") is below star "
                    + lastStar + " (" + info.Format(last) + "): merging makes it weaker.");
                if (v > 0f) { last = v; lastStar = s; }
            }
        }
    }

    // One value a star: extra ones go, a missing star gets its formula's number.
    public static void FitPerStar(ItemDef d, ItemStat stat, Rules r)
    {
        var row = d.PerStarRow(stat);
        if (row == null) return;
        int max = r.Star.Max;
        while (row.Values.Count > max) row.Values.RemoveAt(row.Values.Count - 1);
        while (row.Values.Count < max) row.Values.Add(d.Formula(stat, row.Values.Count + 1, r));
    }

    private static void DropDuplicateRows(ItemDef d)
    {
        var seen = new HashSet<ItemStat>();
        d.PerStar.RemoveAll(x => !seen.Add(x.Stat));
    }

    public static void Normalize(ItemDef d)
    {
        var set = new HashSet<long>();
        var kept = new List<Cell>();
        foreach (var c in d.Shape) if (set.Add(((long)c.X << 32) | (uint)c.Y)) kept.Add(c);
        var into = new List<Cell>(kept.Count);
        ShapeMath.Rotate(kept, 0, into);
        d.Shape.Clear();
        d.Shape.AddRange(into);
    }

    private static void Add(List<CheckIssue> list, CheckLevel level, int item, string text, string fixLabel = null, Action fix = null) =>
        list.Add(new CheckIssue { Level = level, Item = item, Text = text, FixLabel = fixLabel, Fix = fix });
}
