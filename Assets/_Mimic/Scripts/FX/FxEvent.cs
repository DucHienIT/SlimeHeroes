// One thing the view should show or play (demo: an entry of G.fx / G.texts / G.toasts, a G.say,
// G.banner or SFX.play). Which fields matter depends on Kind.
public struct FxEvent
{
    public FxKind Kind;
    // FloatKind / ToastKind / SpeechKind / BannerKind / Sfx, by Kind.
    public int Code;
    public float X;
    public float Y;
    public float X2;
    public float Y2;
    public float R;
    // Number shown, burst count, star, wave, level ... by Kind.
    public float Value;
    // Sound throttle gap in seconds.
    public float Gap;
    public Tint Tint;
    // Tele index for Tint.Tele.
    public int TintIndex;
    public bool Big;
    public bool Evo;
    // Float: X, Y are a screen point over the belly (Feedback.BellyFloat), not a point of the field.
    public bool OnBelly;
    public ItemInstance Item;
    public ItemDef ItemDef;
    public EnemyDef EnemyDef;
    public ChapterDef Chapter;
    // Authored text from the data (a skill message, a wave name).
    public string Text;
    // StoneBurst / HexBroken / Grow / TrayOpen: cells [CellStart, CellStart + CellCount) of Feedback.Cells.
    public int CellStart;
    public int CellCount;
}
