// UI sounds, played as sfx_<name> through AudioManager (how loud: Data/SfxMix). The menu, the popups and the HUD's
// buttons speak with the slime set's UI clips (tools/mimic/audio, mg_ui); the belly and the fight with the sim's Sfx.
public static class UiSfx
{
    // Any button that does what it says: opens a popup, closes one, picks a card, flips a switch.
    public const string Tap = "ui_tap";
    // A tab or a sub-tab, a chapter slid in.
    public const string Tab = "ui_switch_tab";
    // A popup or an in-run overlay comes up (UiDialogs, UiOverlay), over the tap that opened it.
    public const string Popup = "ui_popup";
    // Locked, not enough coins: the toast says why.
    public const string Denied = "ui_cancel";
    // Coins paid out: a chapter chest, a collection star, the sold shelf landing.
    public const string Coins = "ui_collect_coin";
    // Something won: a run's reward card.
    public const string Upgrade = "ui_upgrade";
    // Cards dealt: the reward cards.
    public const string Deal = "card_shuffle";

    // the demo's
    public const string Place = "place";
    public const string Bad = "bad";
    public const string Merge = "merge";
    public const string Hex = "hex";
    public const string Evolve = "evolve";
    public const string Chomp = "chomp";

    public static void Play(string name)
    {
        if (string.IsNullOrEmpty(name)) return;
        var audio = AudioManager.Instance;
        if (audio != null) audio.Play("sfx_" + name);
    }
}
