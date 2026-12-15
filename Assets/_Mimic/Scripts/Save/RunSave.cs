using System;
using System.Collections.Generic;

// A run frozen at the start of a prep phase. Leaving mid-fight replays that wave from its start.
[Serializable]
public class RunSave
{
    public string Chapter;
    public bool Hard;
    public TalentEffects Talents = new TalentEffects();
    public int Wave;
    public float Hp;
    public float MaxHp;
    public Dictionary<string, int> Mutations = new Dictionary<string, int>();
    // Open tray columns (TrayGrid; a save from before the grid counted slots, one per column now).
    public int TrayCap;
    // The tray's items, each with its tray cell in Gx, Gy (-1 in a save from before the grid).
    public List<ItemSave> Tray = new List<ItemSave>();
    public List<ItemSave> Items = new List<ItemSave>();
    // Loot left on the floor when the wave ended: it waits there through the prep phase.
    public List<ItemSave> Floor = new List<ItemSave>();
    // Open belly cells, row-major (Rows x Cols).
    public List<bool> Open = new List<bool>();
    public int GrowIdx;
    public RunStats Stats = new RunStats();
    public RunEarnings Earned = new RunEarnings();
    public int Rerolls;
    // Rerolls and GET ALLs the run has paid with a rewarded ad (RunManager.AdRerollsUsed, TakeAllsUsed): a run continued
    // gets none back. 0 in a save from before they were counted a run.
    public int AdRerollsUsed;
    public int TakeAllsUsed;
    // The run's one revive offer was already made (RunManager.ReviveUsed).
    public bool ReviveUsed;
    // The run's Rapid Fire booster was taken, and the seconds of it left (RunManager.HasteUsed, HasteLeft).
    public bool HasteUsed;
    public float HasteLeft;
    // This prep offers the free belly slots for an ad (RunManager.SlotAdOffered).
    public bool SlotAd;
    // A Tower climb (RunManager.IsTower): the floor it stands on, Chapter and Wave being that floor's. Picks are done by
    // the time a prep is saved.
    public bool Tower;
    public int TowerFloor;
    // A climb saved at a floor's RESULT (RunManager.SaveClimb): its next floor is still to be paid for and started, which Next
    // Dungeon does. Off in a climb saved in a prep (after the picks, or a floor going on with FightAtOnce off): that floor is already
    // paid and its prep is still to be played, so Next Dungeon puts the prep back and nothing more.
    public bool TowerResult;
}
