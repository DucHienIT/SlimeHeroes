using System;
using System.Collections.Generic;

[Serializable]
public class MimicRules
{
    public float Hp;
    public List<Cell> StartCells = new List<Cell>();
    public List<Cell> GrowOrder = new List<Cell>();
    public int GrowPerWave;
    // The loot tray (TrayGrid): TrayRows x TrayMax cells, the first TrayCap columns open when a run starts (the tray
    // talent and Forked Tongue open one more each). Not the demo's slot counts any more.
    public int TrayCap;
    public int TrayMax;
    public int TrayRows;
    public List<string> StarterTray = new List<string>();
    public List<StarterItem> Starter = new List<StarterItem>();
}
