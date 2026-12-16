using System;
using System.Collections.Generic;

// A run frozen at the start of a prep phase. Leaving mid-fight replays that wave from its start.
[Serializable]
public class RunSave
{
    public string Chapter;
    public bool Hard;
    public int Wave;
    public float Hp;
    public float MaxHp;
    public Dictionary<string, int> Mutations = new Dictionary<string, int>();
    // The loot tray's items, in a save from before it went (2026-12-15): RunManager.LoadRun puts them on the shelf.
    // Nothing writes it any more.
    public List<ItemSave> Tray = new List<ItemSave>();
    public List<ItemSave> Items = new List<ItemSave>();
    // Loot left on the floor when the wave ended: it waits there through the prep phase.
    public List<ItemSave> Floor = new List<ItemSave>();
    // Open belly cells, row-major (Rows x Cols).
    public List<bool> Open = new List<bool>();
    public int GrowIdx;
    public RunStats Stats = new RunStats();
    public RunEarnings Earned = new RunEarnings();
    // What the slotted runes gave the run as it began (RunManager.Runes). Null in a save from before the runes: none.
    public RuneBonus Runes;
    // What the skill tree gave the run as it began (RunManager.Skills). Null in a save from before the tree: none.
    public SkillBonus Skills;
}
