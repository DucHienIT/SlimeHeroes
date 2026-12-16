// A rune's words on screen: its tier ("Tier 3"), what it does at a tier ("+13% item damage", RuneDef.Effect), and the
// value alone for a slot ("+13%").
public static class RuneText
{
    public static string Tier(int tier) => "Tier " + (tier + 1);

    public static string Effect(RuneDef def, int tier) =>
        string.IsNullOrEmpty(def.Effect) ? Short(def, tier) : def.Effect.Replace("{v}", UiFormat.Pct(def.Value(tier)));

    public static string Short(RuneDef def, int tier) => "+" + UiFormat.Pct(def.Value(tier));
}
