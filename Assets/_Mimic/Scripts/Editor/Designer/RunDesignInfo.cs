using System;
using System.Collections.Generic;
using System.Globalization;

// What each mutation id does in code, in a designer's words, with the numbers it reads. A mutation is code: its id must
// be one the code knows (MutationId), and only its numbers and text
// are data. Checked against RunManager, ItemFiring, DamageSystem, HexManager, LootManager, ChapterManager.

// One number of Rules.MutVal a mutation reads.
public sealed class MutValue
{
    public readonly string Label;
    public readonly string Help;
    // Percent: stored as a share (0.5), shown as 50 %.
    public readonly bool Percent;
    public readonly bool Whole;
    public readonly string Unit;
    // The description should name it (Check warns when it does not).
    public readonly bool InDesc;
    private readonly Func<MutationValues, float> _get;
    private readonly Action<MutationValues, float> _set;

    public MutValue(string label, string help, Func<MutationValues, float> get, Action<MutationValues, float> set,
        bool percent = false, bool whole = false, string unit = "", bool inDesc = true)
    {
        Label = label; Help = help; _get = get; _set = set; Percent = percent; Whole = whole; Unit = unit; InDesc = inDesc;
    }

    public float Get(MutationValues v) => _get(v);
    public void Set(MutationValues v, float x) => _set(v, Whole ? (float)Math.Round(x) : x);
    public string Text(MutationValues v) => Fmt.Value(Get(v), Percent) + Unit;
}

public sealed class MutationInfo
{
    public MutationId Id;
    public string Does;
    // Extra offer rule beyond Max and NeedHurt ("" = none).
    public string Offer = "";
    public string Code;
    public MutValue[] Values = new MutValue[0];
    // The effect after `level` picks.
    public Func<Rules, int, string> AtLevel;
    // A description written from the numbers, in the table's style.
    public Func<DesignData, string> Suggest;

    public string Key => Id.ToString().ToLowerInvariant();
}

public static class MutationInfos
{
    public static readonly MutationInfo[] All =
    {
        new MutationInfo
        {
            Id = MutationId.Grow, Does = "Opens more belly cells, in Rules > Mimic > GrowOrder.", Offer = "Not offered once the belly is full.",
            Code = "RunManager.ApplyMutation, Bag.Grow",
            Values = new[] { new MutValue("Cells per pick", "Belly cells each pick opens.", v => v.GrowCells, (v, x) => v.GrowCells = (int)x, whole: true) },
            AtLevel = (r, l) => "+" + l * r.MutVal.GrowCells + " belly cells",
            Suggest = d => "Your belly grows " + d.Rules.MutVal.GrowCells + " more cells.",
        },
        new MutationInfo
        {
            Id = MutationId.Hide, Does = "Raises max HP and heals the same amount.", Code = "RunManager.ApplyMutation",
            Values = new[] { new MutValue("HP per pick", "Max HP added (and healed) each pick.", v => v.HideHp, (v, x) => v.HideHp = x) },
            AtLevel = (r, l) => "+" + Fmt.Value(l * r.MutVal.HideHp, false) + " max HP",
            Suggest = d => "+" + Fmt.Value(d.Rules.MutVal.HideHp, false) + " max HP, and heal " + Fmt.Value(d.Rules.MutVal.HideHp, false) + " HP.",
        },
        new MutationInfo
        {
            Id = MutationId.Nap, Does = "Heals the slime to full. Usually offered only when hurt (Offered at HP).", Code = "RunManager.ApplyMutation",
            AtLevel = (r, l) => "full heal",
            Suggest = d => "Restore all missing HP now.",
        },
        new MutationInfo
        {
            Id = MutationId.Gut, Does = "Every item charges faster.", Code = "ItemFiring.Tick",
            Values = new[] { new MutValue("Speed per pick", "Cooldowns are divided by 1 + this x level.", v => v.Gut, (v, x) => v.Gut = x, percent: true) },
            AtLevel = (r, l) => "items +" + Fmt.Value(l * r.MutVal.Gut, true) + " speed",
            Suggest = d => "All items charge " + Fmt.Value(d.Rules.MutVal.Gut, true) + " faster.",
        },
        new MutationInfo
        {
            Id = MutationId.Greed, Does = "Passives of Treasure items buff more.", Offer = "Requires a Treasure item with a positive buff.", Code = "Bag.BuffValue",
            Values = new[] { new MutValue("Treasure buff per pick", "Treasure passives x (1 + this x level).", v => v.Greed, (v, x) => v.Greed = x, percent: true) },
            AtLevel = (r, l) => "Treasure passives x" + Fmt.Value(1f + l * r.MutVal.Greed, false),
            Suggest = d =>
            {
                var gold = new List<string>();
                foreach (var it in d.Items) if (it.HasTag(ItemTags.Treasure) && it.Passive.IsPassive && it.Passive.Val > 0f) gold.Add(it.Name);
                string who = gold.Count == 0 ? "Treasure items" : string.Join(" and ", gold);
                return who + (gold.Count == 1 ? " boosts " : " boost ") + Fmt.Value(d.Rules.MutVal.Greed, true) + " more.";
            },
        },
        new MutationInfo
        {
            Id = MutationId.Shark, Does = "The War Hammer hits harder and reaches farther (Gel Hammer).", Code = "ItemFiring.ItemDamage / Bite",
            Values = new[]
            {
                new MutValue("Hammer damage per pick", "War Hammer damage x (1 + this x level).", v => v.SharkDmg, (v, x) => v.SharkDmg = x, percent: true),
                new MutValue("Bite reach per pick", "Added to every Bite's reach.", v => v.SharkRange, (v, x) => v.SharkRange = x),
            },
            AtLevel = (r, l) => "hammer x" + Fmt.Value(1f + l * r.MutVal.SharkDmg, false) + ", +" + Fmt.Value(l * r.MutVal.SharkRange, false) + " reach",
            Suggest = d => "War Hammer gets +" + Fmt.Value(d.Rules.MutVal.SharkDmg, true) + " damage and +" + Fmt.Value(d.Rules.MutVal.SharkRange, false) + " reach.",
        },
        new MutationInfo
        {
            Id = MutationId.Burp, Does = "Every few seconds, burns every foe near the mouth (ignores armor).", Code = "ItemFiring.TickBurp",
            Values = new[]
            {
                new MutValue("Every", "Seconds between burps.", v => v.BurpCd, (v, x) => v.BurpCd = x, unit: "s"),
                new MutValue("Damage per pick", "Burp damage = this x level.", v => v.BurpDmg, (v, x) => v.BurpDmg = x),
                new MutValue("Reach (px)", "How far up from the mouth it burns.", v => v.BurpReach, (v, x) => v.BurpReach = x, inDesc: false),
            },
            AtLevel = (r, l) => Fmt.Value(l * r.MutVal.BurpDmg, false) + " every " + Fmt.Value(r.MutVal.BurpCd, false) + "s",
            Suggest = d => "Every " + Fmt.Value(d.Rules.MutVal.BurpCd, false) + "s, blast nearby foes for " + Fmt.Value(d.Rules.MutVal.BurpDmg, false) + " damage.",
        },
        new MutationInfo
        {
            Id = MutationId.Owl, Does = "Shortens item stuns and sickness from hexes.", Code = "HexManager",
            Values = new[] { new MutValue("Duration reduction", "Seconds removed from item debuffs per pick.", v => v.Owl, (v, x) => v.Owl = x, unit: "s") },
            AtLevel = (r, l) => "Item hexes wear off " + Fmt.Value(l * r.MutVal.Owl, false) + "s faster",
            Suggest = d => "Item hexes wear off " + Fmt.Value(d.Rules.MutVal.Owl, false) + "s faster.",
        },
        new MutationInfo
        {
            Id = MutationId.Thorns, Does = "Melee foes that hit the slime take damage back (ignores armor).", Code = "DamageSystem.HurtMimic",
            Values = new[] { new MutValue("Damage per pick", "Per melee hit = this x level.", v => v.Thorns, (v, x) => v.Thorns = x) },
            AtLevel = (r, l) => Fmt.Value(l * r.MutVal.Thorns, false) + " per melee hit",
            Suggest = d => "Enemies that hit you up close take " + Fmt.Value(d.Rules.MutVal.Thorns, false) + " damage.",
        },
        new MutationInfo
        {
            Id = MutationId.Magnet, Does = "Foe drops come a star higher more often (never more drops).", Code = "LootManager.Roll",
            Values = new[] { new MutValue("Star-up chance per pick", "Each drop's chance of one star more, up to Rules > Loot > MagnetMaxStar.", v => v.Magnet, (v, x) => v.Magnet = x, percent: true) },
            AtLevel = (r, l) => "+" + Fmt.Value(l * r.MutVal.Magnet, true) + " star-up chance",
            Suggest = d => Fmt.Value(d.Rules.MutVal.Magnet, true) + " chance for +1 star loot.",
        },
        new MutationInfo
        {
            Id = MutationId.CritRate, Does = "Every item hit gets crit chance (weapons have none of their own).",
            Code = "RunManager.CritChance, DamageSystem.Hit",
            Values = new[] { new MutValue("Crit chance per pick", "Crit chance = this x level.", v => v.CritRate, (v, x) => v.CritRate = x, percent: true) },
            AtLevel = (r, l) => "+" + Fmt.Value(l * r.MutVal.CritRate, true) + " crit chance",
            Suggest = d => "Item hits gain +" + Fmt.Value(d.Rules.MutVal.CritRate, true) + " crit chance.",
        },
        new MutationInfo
        {
            Id = MutationId.CritDmg, Does = "Crits hit harder: added to Combat > CritBase (x2).",
            Offer = "Not offered while nothing can crit (no Bullseye yet).",
            Code = "RunManager.CritMul, DamageSystem.Hit",
            Values = new[] { new MutValue("Crit damage per pick", "A crit deals (CritBase + this x level) x the hit.", v => v.CritDmg, (v, x) => v.CritDmg = x, percent: true) },
            AtLevel = (r, l) => "crits x" + Fmt.Value(r.Combat.CritBase + l * r.MutVal.CritDmg, false),
            Suggest = d => "Item hits gain +" + Fmt.Value(d.Rules.MutVal.CritDmg, true) + " crit damage.",
        },
    };

    public static MutationInfo Of(string id)
    {
        foreach (var m in All) if (m.Key == id) return m;
        return null;
    }
}

public static class Fmt
{
    public static string Value(float v, bool percent) =>
        percent ? (v * 100f).ToString("0.#", CultureInfo.InvariantCulture) + "%" : v.ToString("0.##", CultureInfo.InvariantCulture);

}
