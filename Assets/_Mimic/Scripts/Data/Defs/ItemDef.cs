using System;
using System.Collections.Generic;

[Serializable]
public class ItemDef
{
    public string Id;
    public string Name;
    public string Desc;
    public ItemTags Tags;
    // 0 = never dropped, 1 common, 2 rare, 3 epic.
    public int Rarity;
    // Index of the first chapter it can appear in.
    public int Chapter;
    public List<Cell> Shape = new List<Cell>();
    public ActDef Act = new ActDef();
    public PassiveDef Passive = new PassiveDef();
    public float Armor;
    public bool Bait;
    public bool Booby;
    public bool Reveal;
    // Coins it makes after each wave cleared while it lies in the belly (a Resource item), at star 1; each star doubles
    // them (the GD's sheet, 2026-11-19: the Coin Pouch makes 1 / 2 / 4 / 8). 0 = none.
    public float Coins;
    public float Spit;
    public float SpitR;
    // Burn per second a melee attacker takes when it hits you while this lies in the belly (the Lava Shell), at
    // star 1; x star power. 0 = none.
    public float Scorch;
    public List<EvoDef> Evos = new List<EvoDef>();
    // Numbers typed per star, one row a stat (the Designer's Per star section). A stat with no row follows Formula.
    public List<StarValuesDef> PerStar = new List<StarValuesDef>();

    public bool HasTag(ItemTags t) => (Tags & t) != 0;

    // Its type (ItemTags): the colour it is drawn in (MimicPalette.ItemType). Every item has one; with more than one tag
    // the lowest bit counts.
    public ItemTags Type => (ItemTags)((int)Tags & -(int)Tags);

    // A shape that is the same after a quarter turn (1x1, 2x2) never turns: it always lies at rotation 0, and a tap on
    // it does nothing (the user's call, 2026-11-05).
    public bool Turns => ShapeMath.Turns(Shape);

    public EvoDef EvoAt(int star)
    {
        EvoDef evo = null;
        for (int i = 0; i < Evos.Count; i++) if (Evos[i].Star == star) evo = Evos[i];
        return evo;
    }

    // The act fired at a star: the evolution's when it replaces the act (as ItemInstance.Act).
    public ActDef ActAt(int star)
    {
        var e = EvoAt(star);
        return e != null && e.Act.IsActive ? e.Act : Act;
    }

    public StarValuesDef PerStarRow(ItemStat stat)
    {
        for (int i = 0; i < PerStar.Count; i++) if (PerStar[i].Stat == stat) return PerStar[i];
        return null;
    }

    public bool ByHand(ItemStat stat, int star, out float v)
    {
        var row = PerStarRow(stat);
        if (row != null && star >= 1 && star <= row.Values.Count)
        {
            v = row.Values[star - 1];
            return true;
        }
        v = 0f;
        return false;
    }

    // A number at a star, before mutations and the buffs of touching items: the one typed for that star, else
    // the formula. Readers ask only for what that star's act reads (no Dmg of a heal, no Amount of a throw).
    public float At(ItemStat stat, int star, Rules r) => ByHand(stat, star, out float v) ? v : Formula(stat, star, r);

    // The number from the item's fields and the star rules (the demo's own scaling).
    public float Formula(ItemStat stat, int star, Rules r)
    {
        var a = ActAt(star);
        switch (stat)
        {
            case ItemStat.Cd: return a.Cd;
            case ItemStat.Dmg: return a.Dmg * Table(r.Star.Power, star);
            case ItemStat.Range: return a.Range;
            case ItemStat.Radius: return a.Type == ActType.Fireball ? a.R * (1f + r.Combat.FireballStarGrow * (star - 1)) : a.R;
            case ItemStat.Splash: return a.Splash;
            case ItemStat.Width: return a.Width;
            case ItemStat.Jumps:
            {
                var e = EvoAt(star);
                return e != null && e.Fx.Jumps > 0 ? e.Fx.Jumps : a.Jumps + (star - 1);
            }
            case ItemStat.Amount: return a.Amount * Table(r.Star.Power, star);
            case ItemStat.SlowPct: return a.OnHit.SlowPct;
            case ItemStat.SlowDur: return a.OnHit.SlowDur;
            case ItemStat.Stun: return a.OnHit.Stun;
            case ItemStat.BurnDps: return a.OnHit.BurnDps;
            case ItemStat.BurnDur: return a.OnHit.BurnDur;
            case ItemStat.PoisonDps: return a.OnHit.PoisonDps;
            case ItemStat.PoisonDur: return a.OnHit.PoisonDur;
            case ItemStat.Shock: return a.OnHit.Shock;
            case ItemStat.Scorch: return Scorch * Table(r.Star.Power, star);
            case ItemStat.Shred: return a.OnHit.Shred;
            case ItemStat.Buff: return Passive.Val * Table(r.Star.Buff, star);
            case ItemStat.Armor: return Armor * star;
            case ItemStat.Spit: return Spit * Table(r.Spit.StarMul, star);
            case ItemStat.SpitR: return SpitR;
            case ItemStat.Booby: return Spit * Table(r.Star.Power, star);
            case ItemStat.Coins: return Coins * (1 << Math.Max(0, star - 1));
        }
        return 0f;
    }

    // The act's own on-hit at a star with the numbers typed per star in place. Touching items and the evolution's
    // effects still overlay it afterwards (ItemFiring.HitOptsOf).
    public void PerStarOnHit(int star, OnHitDef o)
    {
        if (PerStar.Count == 0) return;
        if (ByHand(ItemStat.SlowPct, star, out float v)) o.SlowPct = v;
        if (ByHand(ItemStat.SlowDur, star, out v)) o.SlowDur = v;
        if (ByHand(ItemStat.Stun, star, out v)) o.Stun = v;
        if (ByHand(ItemStat.BurnDps, star, out v)) o.BurnDps = v;
        if (ByHand(ItemStat.BurnDur, star, out v)) o.BurnDur = v;
        if (ByHand(ItemStat.PoisonDps, star, out v)) o.PoisonDps = v;
        if (ByHand(ItemStat.PoisonDur, star, out v)) o.PoisonDur = v;
        if (ByHand(ItemStat.Shock, star, out v)) o.Shock = v;
        if (ByHand(ItemStat.Shred, star, out v)) o.Shred = v;
    }

    private static float Table(List<float> t, int i) => i >= 0 && i < t.Count ? t[i] : 1f;
}
