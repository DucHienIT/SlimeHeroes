using System;

// The chapters after the last authored one (not in the demo; the user's call, 2026-11-12): the authored chapters
// come round again, loop after loop, each loop harder and better paid. MimicDatabase builds them after the
// authored ones, so the menu, the saves and a run take them as plain chapters ("crypt_2": loop 1 of the crypt).
[Serializable]
public class LoopRules
{
    // Loops built after the last authored chapter, each one every authored chapter again, in order.
    public int Count;
    // A loop chapter's foe HP, foe damage and pay over the replayed chapter's own, compounding: loop k is x Hp^k.
    // 1.1 each (the user's call, 2026-11-16): every loop is the round before it +10%.
    public float Hp;
    public float Dmg;
    public float Reward;
    // Waves to clear on the chapter before a loop chapter to open it.
    public int UnlockWave;
}
