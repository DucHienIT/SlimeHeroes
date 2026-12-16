using System.Collections.Generic;
using System.Globalization;
using System.Text;

// What an item does at each star, as the sim computes it (ItemFiring, Bag.Recompute / Armor, ProjectileManager.Spit,
// EnemyManager booby trap), before mutations and adjacency buffs. One place, so the Design and Balance tabs
// can not disagree.
public struct StarStats
{
    public int Star;
    public string Name;
    public bool Evolved;
    public ActType Type;
    // Per shot, after the star's power.
    public float Dmg;
    public float Cd;
    // Distinct foes one charge can hit at most (Shots / Fan / Jumps); 0 = every foe in reach.
    public int Hits;
    public float Dps;
    // Heal or shield per charge.
    public float Amount;
    // The passive's buff to each touching item, 0.45 = +45 %.
    public float Buff;
    public float Armor;
    // Coins after each wave cleared (RunManager.PayResources).
    public float Coins;
    public float Spit;
    public float Radius;
    public string Notes;

    public float BestDps(int crowd) => Dps * (Hits <= 0 ? crowd : Hits);
}

public static class ItemStats
{
    public static StarStats At(ItemDef d, int star, Rules r)
    {
        var evo = d.EvoAt(star);
        var act = d.ActAt(star);
        var fx = evo != null ? evo.Fx : null;
        var s = new StarStats
        {
            Star = star,
            Name = evo != null && !string.IsNullOrEmpty(evo.Name) ? evo.Name : d.Name,
            Evolved = evo != null,
            Type = act.Type,
            Cd = act.IsActive ? d.At(ItemStat.Cd, star, r) : 0f,
            Hits = 1,
            Armor = d.At(ItemStat.Armor, star, r),
            Coins = d.At(ItemStat.Coins, star, r),
            Spit = d.At(ItemStat.Spit, star, r),
            Radius = ActInfo.UsesRadius(act.Type) ? d.At(ItemStat.Radius, star, r) : act.R,
        };
        if (d.Passive.IsPassive) s.Buff = d.At(ItemStat.Buff, star, r);
        if (!act.IsActive) { s.Notes = Effects(fx); return s; }

        s.Dmg = act.HitsFoes ? d.At(ItemStat.Dmg, star, r) : 0f;
        int shots = System.Math.Max(1, System.Math.Max(act.Shots, fx != null ? fx.Shots : 0));
        switch (act.Type)
        {
            case ActType.Bite:
                s.Hits = fx != null && fx.BiteAll ? 0 : 1;
                break;
            case ActType.Throw:
            case ActType.Cleave:
            case ActType.Snipe:
            case ActType.Fireball:
            case ActType.Bomb:
                s.Hits = shots;
                break;
            case ActType.Pierce:
                s.Hits = fx != null ? System.Math.Max(1, fx.Fan) : 1;
                break;
            case ActType.Chain:
                int jumps = (int)System.Math.Round(d.At(ItemStat.Jumps, star, r));
                s.Hits = jumps >= 99 ? 0 : jumps;
                break;
            case ActType.Ring:
                s.Hits = 0;
                break;
            case ActType.Heal:
            case ActType.Shield:
                s.Amount = d.At(ItemStat.Amount, star, r);
                break;
        }
        if (s.Dmg > 0f && s.Cd > 0f) s.Dps = s.Dmg / s.Cd;
        s.Notes = Effects(fx);
        return s;
    }

    // The evolution's effects in a few words ("lifesteal 35%, hits every foe at the mouth").
    public static string Effects(EvoFxDef fx)
    {
        if (fx == null) return "";
        var b = new StringBuilder();
        foreach (var f in EvoFxFields.All)
            if (f.IsSet(fx)) { if (b.Length > 0) b.Append(", "); b.Append(f.Describe(fx)); }
        return b.ToString();
    }

    public static int Cells(ItemDef d) => d.Shape.Count;

    // ---- shape footprint (the bake's shapeKey / canonOf in tools/mimic/bake/jobs_items.js) ----------------------

    // "2x2_0111": bounding box, then each cell row by row.
    public static string ShapeKey(List<Cell> cells)
    {
        ShapeMath.Bounds(cells, out int w, out int h);
        var b = new StringBuilder();
        b.Append(w).Append('x').Append(h).Append('_');
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++) b.Append(Has(cells, x, y) ? '1' : '0');
        return b.ToString();
    }

    // Of the shape's four turns, the smallest key: the footprint its block and shape sprites are baked under.
    public static string CanonicalKey(List<Cell> shape)
    {
        string best = null;
        var turned = new List<Cell>(shape.Count);
        for (int k = 0; k < 4; k++)
        {
            ShapeMath.Rotate(shape, k, turned);
            string key = ShapeKey(turned);
            if (best == null || string.CompareOrdinal(key, best) < 0) best = key;
        }
        return best;
    }

    public static bool Has(List<Cell> cells, int x, int y)
    {
        foreach (var c in cells) if (c.X == x && c.Y == y) return true;
        return false;
    }

    // Every cell reaches every other through edges.
    public static bool Connected(List<Cell> cells)
    {
        if (cells.Count <= 1) return true;
        var seen = new HashSet<int> { 0 };
        var stack = new Stack<int>();
        stack.Push(0);
        while (stack.Count > 0)
        {
            var c = cells[stack.Pop()];
            for (int i = 0; i < cells.Count; i++)
            {
                if (seen.Contains(i)) continue;
                var o = cells[i];
                if (System.Math.Abs(o.X - c.X) + System.Math.Abs(o.Y - c.Y) != 1) continue;
                seen.Add(i);
                stack.Push(i);
            }
        }
        return seen.Count == cells.Count;
    }

    public static string Num(float v)
    {
        if (v == 0f) return "-";
        return v >= 100f ? v.ToString("0", CultureInfo.InvariantCulture) : v.ToString("0.##", CultureInfo.InvariantCulture);
    }

    public static string Pct(float v) => v == 0f ? "-" : "+" + (v * 100f).ToString("0", CultureInfo.InvariantCulture) + "%";
}
