using System;
using System.Collections.Generic;

// The one save document (demo: localStorage 'mimicGobbleFpv.v2').
[Serializable]
public class SaveFile
{
    public int Runs;
    // Key: chapter id, or chapter id + "_hard".
    public Dictionary<string, BestRecord> Bests = new Dictionary<string, BestRecord>();
    // The run in progress, written at the start of every prep phase. Null = none.
    public RunSave Run;
    // A living Tower climb (the user's call, 2026-12-09: its build stays until death): the next floor's prep, saved when a floor is
    // won (and when the picks are done), kept through Home, dropped when a fight starts or the climb dies. Its own slot, so
    // neither it nor a chapter run overwrites the other. Null = none.
    public RunSave Tower;
    public MetaSave Meta = new MetaSave();
}
