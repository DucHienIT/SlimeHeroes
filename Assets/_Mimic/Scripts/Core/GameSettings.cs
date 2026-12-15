using UnityEngine;

// AudioManager gates SFX and music on these, and gameplay vibrates through Vibrate, so the haptic switch is a single check instead of one at every call site.
public static class GameSettings
{
    private const string SfxKey = "OptSfx";
    private const string MusicKey = "OptMusic";
    private const string HapticKey = "OptHaptic";

    public static bool SfxOn
    {
        get => PlayerPrefs.GetInt(SfxKey, 1) == 1;
        set => PlayerPrefs.SetInt(SfxKey, value ? 1 : 0);
    }

    public static bool MusicOn
    {
        get => PlayerPrefs.GetInt(MusicKey, 1) == 1;
        set => PlayerPrefs.SetInt(MusicKey, value ? 1 : 0);
    }

    public static bool HapticOn
    {
        get => PlayerPrefs.GetInt(HapticKey, 1) == 1;
        set => PlayerPrefs.SetInt(HapticKey, value ? 1 : 0);
    }

    // Every gameplay vibration goes through here - never call RDG.Vibration directly. strength 1-255 (-1: full);
    // Android only, nothing elsewhere.
    public static void Vibrate(long milliseconds, int strength = -1)
    {
        if (HapticOn) RDG.Vibration.Vibrate(milliseconds, strength);
    }
}
