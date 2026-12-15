using System;
using System.Globalization;

// Number and highlight formatting for UI text (demo: menu.js fmtN / pct / num). Highlights are TMP
// style tags; the colours live in the style sheet asset (Prefabs/UI/MimicTextStyles), not here.
public static class UiFormat
{
    // Math.round, as the demo rounds (Math.Round is banker's rounding).
    public static int Round(float v) => (int)Math.Floor(v + 0.5f);

    public static string N(float v) => Round(v).ToString("#,0", CultureInfo.InvariantCulture);

    public static string Pct(float v) => Round(v * 100f) + "%";

    // Up to two decimals, no trailing zeros: 1.5, 2, 0.35.
    public static string Num(float v) => (Math.Round(v * 100f) / 100.0).ToString("0.##", CultureInfo.InvariantCulture);

    public static string Hi(string s) => "<style=hi>" + s + "</style>";

    public static string Good(string s) => "<style=good>" + s + "</style>";

    public static string Evo(string s) => "<style=evo>" + s + "</style>";

    public static string ChapterLabel(int index) => "Chapter " + (index + 1);

    // A talent's description at a level: "{v}" = Per x level, with "%" for Pct talents (demo Meta.talentVal);
    // "{s}" = "s" unless the value is 1 ("1 free item", "2 free items").
    public static string Talent(TalentDef d, int level)
    {
        string v = Num(TalentManager.ValueAt(d, level));
        return d.Desc.Replace("{v}", v + (d.Pct ? "%" : "")).Replace("{s}", v == "1" ? "" : "s");
    }
}
