using System;

// The Rapid Fire booster (the user's call, 2026-11-26; RunManager.StartHaste): a rewarded ad, once a run, in a run of
// chapter FromChapter or later, makes every belly item charge in CdMul of its time for Time seconds of fighting.
// Not the demo's.
[Serializable]
public class HasteRules
{
    // 1-based: 2 = chapter 2 and every chapter after it, Normal or Nightmare.
    public int FromChapter;
    // An item's cooldown x this while it lasts (0.5: it charges twice as fast).
    public float CdMul;
    // Seconds of fighting it lasts: its clock runs only while the items do, at the fight's speed.
    public float Time;
}
