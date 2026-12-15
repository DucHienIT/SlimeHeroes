using System;

// Per-wave growth of normal foes (bosses do not scale).
[Serializable]
public class ScaleRules
{
    public float HpPerWave;
    public float DmgPerWave;
    // On top, from the wave after LateFrom (0-based): (wave - LateFrom) x these more. Not in the demo: the later waves
    // drop more loot, so their foes grow faster (the user's call, 2026-11-06).
    public int LateFrom;
    public float HpLatePerWave;
    public float DmgLatePerWave;

    // Multipliers of a foe's HP / damage at a wave (0-based, as RunManager.Wave), before the chapter and Nightmare.
    public float Hp(int wave) => 1f + HpPerWave * wave + HpLatePerWave * Math.Max(0, wave - LateFrom);
    public float Dmg(int wave) => 1f + DmgPerWave * wave + DmgLatePerWave * Math.Max(0, wave - LateFrom);
}
