using System.Collections.Generic;
using System.Text;

// The Bestiary's trait lines, derived from the foe's data (demo menu.js traits()), in English.
public static class FoeNotes
{
    public static void Traits(GameData data, EnemyDef e, List<string> into)
    {
        into.Clear();
        var rules = data.Rules;
        string fang = ItemName(data, ItemFiring.FistId);
        if (e.Boss) into.Add("BOSS: fixed HP, not scaled by wave or chapter");
        if (!e.StopAtMouth) into.Add("Stays back in the rear ranks - " + fang + " cannot reach it, bring ranged items");
        if (e.Armor > 0) into.Add("Armor " + UiFormat.Num(e.Armor) + ": taken off every hit (some items and lightning ignore armor)");
        if (e.Thief) into.Add("Steals an item from your belly and runs for the gate - kill it to get the item back");
        // under the ground (the miner) or the water (chapter 6's crocs): the same rule, so the line names neither
        if (e.Burrow > 0) into.Add("Moves out of sight (cannot be hit) and surfaces " + (e.Burrow > 0.5f ? "right next to you" : "halfway"));
        if (e.Dodge > 0) into.Add("Dodges " + UiFormat.Pct(e.Dodge) + " of item hits (blasts always hit)");
        if (e.Lifesteal > 0) into.Add("Drinks your blood: heals " + UiFormat.Pct(e.Lifesteal) + " of the damage it deals you");
        if (e.Sapper) into.Add("BLOWS UP when it reaches you (" + UiFormat.Num(e.Atk.Dmg) + " damage). Killed on the way, its bomb hits its own side");
        if (e.Revive > 0) into.Add("Gets back up once with " + UiFormat.Pct(e.Revive) + " HP, unless a Healer item finishes it");
        if (e.SplitN > 0 && !string.IsNullOrEmpty(e.SplitType))
        {
            string young = data.Enemy(e.SplitType).Name;
            into.Add("When killed it splits into " + e.SplitN + " " + (e.SplitN > 1 && !young.EndsWith("s") ? young + "s" : young));
        }
        if (e.PhaseShow > 0) into.Add("Visible " + UiFormat.Num(e.PhaseShow) + "s, then invisible " + UiFormat.Num(e.PhaseHide)
            + "s (cannot be hit, does not attack) - a " + RevealItemName(data) + " in the belly reveals it");
        if (e.Fly) into.Add("Flies - " + fang + " cannot reach it and fire pools do not burn it");
        if (e.AuraArmor > 0) into.Add("Allies around it (" + UiFormat.Num(e.AuraR) + " px) get +" + UiFormat.Num(e.AuraArmor) + " armor");
        if (e.AuraHaste > 0) into.Add("Allies around it move and attack " + UiFormat.Pct(e.AuraHaste) + " faster");
        if (e.EnrageAt > 0)
        {
            var sb = new StringBuilder("Below " + UiFormat.Pct(e.EnrageAt) + " HP it goes BERSERK: speed x" + UiFormat.Num(e.EnrageSpd > 0 ? e.EnrageSpd : 1f));
            if (e.EnrageAtk > 0) sb.Append(", attacks x").Append(UiFormat.Num(e.EnrageAtk));
            if (e.EnrageArmor >= 0) sb.Append(", armor drops to ").Append(UiFormat.Num(e.EnrageArmor));
            into.Add(sb.ToString());
        }
        if (e.Atk.Kind == AttackKind.Heal) into.Add("Heals the weakest ally nearby");

        foreach (var s in e.Skills)
        {
            string cd = s.CdMax > s.CdMin ? UiFormat.Num(s.CdMin) + "-" + UiFormat.Num(s.CdMax) : UiFormat.Num(s.CdMin);
            switch (s.Kind)
            {
                case SkillKind.Cast:
                {
                    var t = data.TeleOf(s.Tele);
                    float stun = s.Stun > 0 ? s.Stun : rules.Hex.Stun;
                    string eff = t.Eff == TeleEffect.Sick ? Sickens(t.Look) + " (charge " + UiFormat.Pct(1f - rules.Hex.SickSlow) + " slower) for " + UiFormat.Num(s.Stun) + "s"
                        : t.Eff == TeleEffect.Burn ? Coats(t.Look) + " for " + UiFormat.Num(stun) + "s and burns you for each item hit"
                        : Coats(t.Look) + " for " + UiFormat.Num(stun) + "s";
                    into.Add(t.Name + " on " + ShapeText(s) + " of the belly every ~" + cd + "s: " + eff + (e.Boss ? "" : " - kill the caster to break it"));
                    break;
                }
                case SkillKind.Summon:
                    into.Add("Every " + cd + "s calls " + s.N + " " + data.Enemy(s.SummonType).Name);
                    break;
                case SkillKind.Rob:
                    into.Add("When it reaches you, it ROBS your highest-star item");
                    break;
                case SkillKind.Party:
                {
                    var at = new StringBuilder();
                    foreach (float a in s.At) { if (at.Length > 0) at.Append(" / "); at.Append(UiFormat.Pct(a)); }
                    var names = new List<string>();
                    foreach (var x in s.Types) { string n = data.Enemy(x).Name; if (!names.Contains(n)) names.Add(n); }
                    into.Add("At " + at + " HP it calls " + string.Join(", ", names));
                    break;
                }
                case SkillKind.Volley:
                    into.Add("Every " + cd + "s fires a volley of " + s.N + " arrows");
                    break;
            }
        }
    }

    public static string AttackKindName(AttackKind k) =>
        k == AttackKind.Melee ? "melee" : k == AttackKind.Arrow ? "arrows" : k == AttackKind.Bolt ? "magic" : "healing";

    // What a Sick hex does to the items it hits, by its look (TeleDef.Look).
    private static string Sickens(HexLook look) =>
        look == HexLook.Ice ? "items hit get FROSTBITE" : look == HexLook.Mud ? "items hit are BOGGED DOWN"
        : look == HexLook.Vine ? "items hit are covered in SPORES" : look == HexLook.Blood ? "items hit are DRAINED"
        : "items hit are PLAGUED";

    // What a stun does to the items it hits, by the hex's coat (TeleDef.Look).
    private static string Coats(HexLook look) =>
        look == HexLook.Ice ? "freezes items" : look == HexLook.Mud ? "buries items in mud"
        : look == HexLook.Vine ? "wraps items in roots" : look == HexLook.Blood ? "seals items in blood" : "turns items to stone";

    private static string ShapeText(SkillDef s) =>
        s.Shape == CastShape.Row ? "a whole ROW" : s.Shape == CastShape.Col ? "a whole COLUMN"
        : s.Shape == CastShape.Cross ? "a cross" : s.Shape == CastShape.Scatter ? s.N + " scattered cells" : "a " + s.W + "x" + s.H + " area";

    private static string ItemName(GameData data, string id)
    {
        foreach (var it in data.Items) if (it.Id == id) return it.Name;
        return id;
    }

    private static string RevealItemName(GameData data)
    {
        foreach (var it in data.Items) if (it.Reveal) return it.Name;
        return "revealing item";
    }
}
