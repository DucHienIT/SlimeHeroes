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
    public MetaSave Meta = new MetaSave();
}
