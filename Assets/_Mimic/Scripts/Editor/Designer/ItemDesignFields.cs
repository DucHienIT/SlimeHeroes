using System;
using System.Collections.Generic;
using System.Globalization;

// What each field of an item means to the sim, in a designer's words, and which act type reads which field.
// Checked against ItemFiring, ProjectileManager, DamageSystem, Bag and EnemyManager; keep it in step with them.
public static class ActInfo
{
    public static string Describe(ActType t)
    {
        switch (t)
        {
            case ActType.None: return "Passive: never charges. It works through Passive, Armor, Coins, Bait, Booby or Reveal.";
            case ActType.Bite: return "Bites the ground foe nearest its column within Range of the mouth. Fliers are out of reach.";
            case ActType.Throw: return "Throws at the foe nearest the mouth, once one is within Range (a foe carrying stolen loot first).";
            case ActType.Cleave: return "Same rule as Throw: hits the front foe; Splash hurts the foes around it.";
            case ActType.Snipe: return "Arrow at the FARTHEST foe within Range (a foe carrying stolen loot first).";
            case ActType.Pierce: return "Spear toward the front foe within Range that goes through every foe in its line.";
            case ActType.Fireball: return "Lobbed at the thickest crowd within Range; burns every foe in R, ignores armor. R grows with stars.";
            case ActType.Chain: return "Bolt at the front foe, then jumps up to Range px to the next foe. Ignores armor.";
            case ActType.Heal: return "Heals the Mimic by Amount x star power. Skips while the Mimic is at full HP.";
            case ActType.Shield: return "Adds Amount x star power of shield, up to 50% of max HP, while foes are on the field.";
            case ActType.Bomb: return "Lobbed at the thickest crowd within Range; explodes in R, ignores armor.";
            case ActType.Ring: return "Tolls round the mouth: hits every foe within Range of it, fliers too. Cleanse cures the items next to it.";
        }
        return "";
    }

    public static bool HitsFoes(ActType t) => t != ActType.None && t != ActType.Heal && t != ActType.Shield;

    // Status effects and ArmorBreak ride on a single hit: area blasts (fireball, bomb) do not carry them.
    public static bool CarriesOnHit(ActType t) =>
        t == ActType.Bite || t == ActType.Throw || t == ActType.Cleave || t == ActType.Snipe || t == ActType.Pierce || t == ActType.Chain || t == ActType.Ring;

    // Fires a shot at a foe it picks within Range of the mouth (ItemFiring.ShotMinY); Range 0 = the whole corridor.
    public static bool Shoots(ActType t) =>
        t == ActType.Throw || t == ActType.Cleave || t == ActType.Snipe || t == ActType.Pierce || t == ActType.Fireball || t == ActType.Bomb;

    public static bool UsesRange(ActType t) => t == ActType.Bite || t == ActType.Chain || t == ActType.Ring || Shoots(t);
    public static bool UsesSplash(ActType t) => t == ActType.Throw || t == ActType.Cleave;
    public static bool UsesRadius(ActType t) => UsesSplash(t) || t == ActType.Fireball || t == ActType.Bomb;
    public static bool UsesWidth(ActType t) => t == ActType.Pierce;
    public static bool UsesJumps(ActType t) => t == ActType.Chain;
    public static bool UsesAmount(ActType t) => t == ActType.Heal || t == ActType.Shield;
    public static bool UsesCleanse(ActType t) => t == ActType.Heal || t == ActType.Ring;

    public static string RangeLabel(ActType t) => t == ActType.Chain ? "Jump distance (px)" : "Reach from mouth (px)";

    public static string RadiusLabel(ActType t) => UsesSplash(t) ? "Splash radius (px)" : "Blast radius (px)";
}

// The numbers an item can type per star (ItemDef.PerStar): how the Designer shows each and which star reads it.
public sealed class StatInfo
{
    public readonly ItemStat Stat;
    public readonly string Label;
    public readonly string Help;
    public readonly bool Percent;
    public readonly bool Whole;
    // Listed whenever the item reads it; the others only once they are not 0 (or are typed per star).
    public readonly bool Core;
    private readonly Func<ItemDef, ActDef, bool> _reads;

    private StatInfo(ItemStat stat, string label, string help, Func<ItemDef, ActDef, bool> reads, bool core = true, bool percent = false, bool whole = false)
    {
        Stat = stat;
        Label = label;
        Help = help;
        _reads = reads;
        Core = core;
        Percent = percent;
        Whole = whole;
    }

    public static readonly StatInfo[] All =
    {
        new StatInfo(ItemStat.Cd, "Cooldown (s)", "Seconds to charge. Speed buffs, the Gut mutation and talents shorten it.", (d, a) => a.IsActive),
        new StatInfo(ItemStat.Dmg, "Damage", "Per hit. Formula: Damage x star power.", (d, a) => a.HitsFoes),
        new StatInfo(ItemStat.Range, "Range (px)", "Bite: reach from the mouth (the Shark mutation adds to it). Chain: how far a bolt jumps. "
            + "Throw, Cleave, Snipe, Pierce, Fireball, Bomb: how far up from the mouth it aims; 0 = the whole corridor.",
            (d, a) => ActInfo.UsesRange(a.Type)),
        new StatInfo(ItemStat.Radius, "Radius (px)", "Throw / Cleave: splash radius. Fireball / Bomb: blast radius; a fireball's grows with "
            + "Combat.FireballStarGrow per star above 1.", (d, a) => ActInfo.UsesRadius(a.Type)),
        new StatInfo(ItemStat.Splash, "Splash", "Share of the damage the other foes in the splash radius take.", (d, a) => ActInfo.UsesSplash(a.Type),
            core: false, percent: true),
        new StatInfo(ItemStat.Width, "Spear width (px)", "A foe is hit when the spear passes within its radius + half this.", (d, a) => ActInfo.UsesWidth(a.Type)),
        new StatInfo(ItemStat.Jumps, "Jumps", "Foes hit per charge; 99 = every foe. Formula: the act's Jumps + 1 per star above 1, or an evolution's Jumps.",
            (d, a) => ActInfo.UsesJumps(a.Type), whole: true),
        new StatInfo(ItemStat.Amount, "Heal / shield", "Per charge. Formula: Amount x star power.", (d, a) => ActInfo.UsesAmount(a.Type)),
        new StatInfo(ItemStat.SlowPct, "Slow", "Speed taken off the foe (needs Slow for).", (d, a) => ActInfo.CarriesOnHit(a.Type), core: false, percent: true),
        new StatInfo(ItemStat.SlowDur, "Slow for (s)", "0 = no slow.", (d, a) => ActInfo.CarriesOnHit(a.Type), core: false),
        new StatInfo(ItemStat.Stun, "Stun (s)", "The foe stops for this long. 0 = none.", (d, a) => ActInfo.CarriesOnHit(a.Type), core: false),
        new StatInfo(ItemStat.BleedDps, "Bleed per s", "Damage per second while it bleeds (needs Bleed for).", (d, a) => ActInfo.CarriesOnHit(a.Type), core: false),
        new StatInfo(ItemStat.BleedDur, "Bleed for (s)", "0 = no bleed.", (d, a) => ActInfo.CarriesOnHit(a.Type), core: false),
        new StatInfo(ItemStat.Shred, "Shred armor", "Armor taken off the foe for good on every hit.", (d, a) => ActInfo.CarriesOnHit(a.Type), core: false),
        new StatInfo(ItemStat.Buff, "Passive buff", "What it adds to each touching active item. Formula: Buff at star 1 x star buff.", (d, a) => d.Passive.IsPassive,
            percent: true),
        new StatInfo(ItemStat.Armor, "Armor", "Taken off every hit on the Mimic (stoned items give none). Formula: Armor per star x star.", (d, a) => true, core: false),
        new StatInfo(ItemStat.Spit, "Spit damage", "Blast when spat; ignores armor, the Acid mutation adds to it. Formula: Spit damage x spit multiplier.",
            (d, a) => true),
        new StatInfo(ItemStat.SpitR, "Spit radius (px)", "Blast radius when spat or stolen as a booby trap.", (d, a) => true),
        new StatInfo(ItemStat.Booby, "Booby blast", "Damage when a thief steals it. Formula: Spit damage x star power.", (d, a) => d.Booby),
        new StatInfo(ItemStat.Coins, "Coins a wave", "Paid after each wave cleared while it lies in the belly (the tray's make none). "
            + "Formula: Coins at star 1, doubled each star.", (d, a) => true, core: false, whole: true),
    };

    public static StatInfo Of(ItemStat stat)
    {
        foreach (var s in All) if (s.Stat == stat) return s;
        return null;
    }

    // That star's act (or the item, for passive, armor and spit numbers) reads it.
    public bool Reads(ItemDef d, int star) => _reads(d, d.ActAt(star));

    public bool ReadsAny(ItemDef d, int max)
    {
        for (int s = 1; s <= max; s++) if (Reads(d, s)) return true;
        return false;
    }

    public string Format(float v)
    {
        if (Percent) return (v * 100f).ToString("0.#", CultureInfo.InvariantCulture) + "%";
        return v.ToString(Whole ? "0" : "0.##", CultureInfo.InvariantCulture);
    }
}

public enum FxFieldKind { Float, Percent, Int, Bool, OnHit, Extra }

// One effect an evolution can add (EvoFxDef). The Design tab lists the set ones and offers the rest in a menu.
public sealed class FxField
{
    public readonly string Label;
    public readonly string Help;
    public readonly FxFieldKind Kind;
    // The act types or roles it matters for, shown next to it in the menu ("" = any).
    public readonly string For;
    private readonly Func<EvoFxDef, float> _get;
    private readonly Action<EvoFxDef, float> _set;
    private readonly Func<EvoFxDef, OnHitDef> _onHit;

    private FxField(string label, FxFieldKind kind, string forWhat, string help,
        Func<EvoFxDef, float> get, Action<EvoFxDef, float> set, Func<EvoFxDef, OnHitDef> onHit = null)
    {
        Label = label; Kind = kind; For = forWhat; Help = help; _get = get; _set = set; _onHit = onHit;
    }

    public static FxField Num(string label, FxFieldKind kind, string forWhat, string help, Func<EvoFxDef, float> get, Action<EvoFxDef, float> set) =>
        new FxField(label, kind, forWhat, help, get, set);

    public static FxField Hit(string label, string forWhat, string help, Func<EvoFxDef, OnHitDef> onHit) =>
        new FxField(label, FxFieldKind.OnHit, forWhat, help, null, null, onHit);

    public float Get(EvoFxDef fx) => _get != null ? _get(fx) : 0f;
    public void Set(EvoFxDef fx, float v) => _set?.Invoke(fx, v);
    public OnHitDef OnHit(EvoFxDef fx) => _onHit?.Invoke(fx);

    public bool IsSet(EvoFxDef fx)
    {
        if (Kind == FxFieldKind.OnHit) return OnHit(fx).Any;
        return Get(fx) != 0f;
    }

    // The first value a designer gets when adding it from the menu.
    public void Add(EvoFxDef fx)
    {
        switch (Kind)
        {
            case FxFieldKind.Bool: Set(fx, 1f); break;
            case FxFieldKind.Percent: Set(fx, 0.25f); break;
            case FxFieldKind.Int: Set(fx, 2f); break;
            case FxFieldKind.OnHit: OnHit(fx).SlowPct = 0.3f; OnHit(fx).SlowDur = 1f; break;
            case FxFieldKind.Extra: Set(fx, 0.2f); break;
            default: Set(fx, 10f); break;
        }
    }

    public void Clear(EvoFxDef fx)
    {
        if (Kind == FxFieldKind.OnHit) { OnHit(fx).Clear(); return; }
        Set(fx, 0f);
        if (Kind == FxFieldKind.Extra) fx.ExtraStat = StatKind.Dmg;
    }

    public string Describe(EvoFxDef fx)
    {
        float v = Get(fx);
        switch (Kind)
        {
            case FxFieldKind.Bool: return Label.ToLowerInvariant();
            case FxFieldKind.Percent: return Label.ToLowerInvariant() + " " + (v * 100f).ToString("0", CultureInfo.InvariantCulture) + "%";
            case FxFieldKind.OnHit: return Label.ToLowerInvariant() + " (" + OnHitText(OnHit(fx)) + ")";
            case FxFieldKind.Extra: return "+" + (v * 100f).ToString("0", CultureInfo.InvariantCulture) + "% " + fx.ExtraStat + " to touching items";
            default: return Label.ToLowerInvariant() + " " + v.ToString("0.##", CultureInfo.InvariantCulture);
        }
    }

    public static string OnHitText(OnHitDef o)
    {
        var parts = new List<string>();
        if (o.SlowDur > 0) parts.Add("slow " + (o.SlowPct * 100f).ToString("0", CultureInfo.InvariantCulture) + "% " + o.SlowDur.ToString("0.##", CultureInfo.InvariantCulture) + "s");
        if (o.Stun > 0) parts.Add("stun " + o.Stun.ToString("0.##", CultureInfo.InvariantCulture) + "s");
        if (o.BleedDur > 0) parts.Add("bleed " + o.BleedDps.ToString("0.##", CultureInfo.InvariantCulture) + "/s " + o.BleedDur.ToString("0.##", CultureInfo.InvariantCulture) + "s");
        if (o.Shred > 0) parts.Add("shred " + o.Shred.ToString("0.##", CultureInfo.InvariantCulture) + " armor");
        return parts.Count == 0 ? "none" : string.Join(", ", parts);
    }
}

public static class EvoFxFields
{
    public static readonly FxField[] All =
    {
        FxField.Num("Lifesteal", FxFieldKind.Percent, "Bite", "Heals the Mimic by this share of the bite damage dealt.", f => f.Lifesteal, (f, v) => f.Lifesteal = v),
        FxField.Num("Bite all", FxFieldKind.Bool, "Bite", "Bites every ground foe within reach at once.", f => f.BiteAll ? 1 : 0, (f, v) => f.BiteAll = v != 0),
        FxField.Num("Shots", FxFieldKind.Int, "Throw, Cleave, Snipe, Fireball, Bomb", "Distinct targets per charge.", f => f.Shots, (f, v) => f.Shots = (int)v),
        FxField.Num("Fan", FxFieldKind.Int, "Pierce", "Spears per charge, fanned out.", f => f.Fan, (f, v) => f.Fan = (int)v),
        FxField.Num("Knockback", FxFieldKind.Float, "Pierce", "Pushes every foe the spear hits this many px back.", f => f.Knock, (f, v) => f.Knock = v),
        FxField.Hit("On hit", "single hits", "Status each hit leaves (replaces the act's own, field by field).", f => f.OnHit),
        FxField.Num("Execute", FxFieldKind.Percent, "single hits", "Kills a non-boss foe left under this share of its HP.", f => f.Execute, (f, v) => f.Execute = v),
        FxField.Num("Pierce armor", FxFieldKind.Bool, "single hits", "Hits ignore armor.", f => f.PierceArmor ? 1 : 0, (f, v) => f.PierceArmor = v != 0),
        FxField.Num("Burn pool dps", FxFieldKind.Float, "Fireball, Bomb", "Damage per second of the pool left where it lands (needs a duration).", f => f.ZoneDps, (f, v) => f.ZoneDps = v),
        FxField.Num("Burn pool time", FxFieldKind.Float, "Fireball, Bomb", "Seconds the pool lasts; 0 = no pool.", f => f.ZoneDur, (f, v) => f.ZoneDur = v),
        FxField.Num("Jumps", FxFieldKind.Int, "Chain", "Jumps per charge (replaces base + 1 per star); 99 = every foe on the field.", f => f.Jumps, (f, v) => f.Jumps = (int)v),
        FxField.Num("Cleanse all", FxFieldKind.Bool, "Heal", "Cleanses stone and plague from every item, not only the touching ones.", f => f.CleanseAll ? 1 : 0, (f, v) => f.CleanseAll = v != 0),
        FxField.Num("Phoenix", FxFieldKind.Percent, "any", "Once per wave, the Mimic rises at this share of max HP instead of dying.", f => f.Phoenix, (f, v) => f.Phoenix = v),
        FxField.Num("Ward", FxFieldKind.Bool, "any", "This item and the items touching it are immune to hexes.", f => f.Ward ? 1 : 0, (f, v) => f.Ward = v != 0),
        FxField.Num("Reflect", FxFieldKind.Percent, "any", "Sends this share of every melee hit on the Mimic back at the attacker.", f => f.Reflect, (f, v) => f.Reflect = v),
        FxField.Num("Shield cap", FxFieldKind.Percent, "Shield", "Shield cap as a share of max HP (default 50%).", f => f.ShieldCap, (f, v) => f.ShieldCap = v),
        FxField.Num("Diagonal reach", FxFieldKind.Bool, "Passive", "The passive also buffs the diagonal neighbours.", f => f.Diag ? 1 : 0, (f, v) => f.Diag = v != 0),
        FxField.Num("Extra buff", FxFieldKind.Extra, "Passive", "A second flat buff to each item it buffs (not scaled by star).", f => f.ExtraVal, (f, v) => f.ExtraVal = v),
        FxField.Num("Magnet", FxFieldKind.Percent, "any", "Each foe drop's chance of one star more (up to Rules > Loot > MagnetMaxStar); never more drops.", f => f.Magnet, (f, v) => f.Magnet = v),
        FxField.Hit("Grant on hit", "Passive", "Gives this status to the items it buffs.", f => f.GrantOnHit),
        FxField.Num("Grant pierce", FxFieldKind.Bool, "Passive", "The items it buffs ignore armor.", f => f.GrantPierce ? 1 : 0, (f, v) => f.GrantPierce = v != 0),
    };
}
