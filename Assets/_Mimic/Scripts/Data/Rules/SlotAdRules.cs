using System;
using System.Collections.Generic;

// The free belly slots for a rewarded ad (the GD's sheet, 2026-12-08; RunManager.SlotAdOffered / TakeSlotAd): in the prep
// of one of Waves, in a run of chapter FromChapter or later, a button beside FIGHT may offer Cells closed belly cells for
// an ad, at Chance; the first time a run of chapter SureChapter reaches wave SureWave it is always offered. Waves 3 and 7
// so the belly still has closed cells to give (it grows one a wave).
// Not the demo's.
[Serializable]
public class SlotAdRules
{
    // 1-based: 2 = chapter 2 and every chapter after it, Normal or Nightmare.
    public int FromChapter;
    // 1-based waves (as the top bar counts them) whose prep may offer it.
    public List<int> Waves = new List<int>();
    // The chance each of those preps offers it.
    public float Chance;
    // Belly cells the ad opens, at random among the closed ones next to the open belly.
    public int Cells;
    // 1-based: the chapter and wave whose prep always offers it the first time a run gets there (no run of the chapter
    // on Normal has cleared SureWave - 1 waves before).
    public int SureChapter;
    public int SureWave;
}
