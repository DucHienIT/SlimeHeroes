using System;
using System.Collections.Generic;

[Serializable]
public class MimicRules
{
    public float Hp;
    public List<Cell> StartCells = new List<Cell>();
    public List<Cell> GrowOrder = new List<Cell>();
    public int GrowPerWave;
    // The kit's loose items: they wait on the shelf at the start, for the finger (the loot tray's, until it went on
    // 2026-12-15; the field keeps its name so the data keeps it).
    public List<string> StarterTray = new List<string>();
    public List<StarterItem> Starter = new List<StarterItem>();
}
