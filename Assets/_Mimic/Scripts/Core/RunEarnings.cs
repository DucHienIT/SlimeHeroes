using System;
using System.Collections.Generic;

// Paid out as the run goes (per wave, on a win), so quitting keeps it.
[Serializable]
public class RunEarnings
{
    public int Coins;
    public int Xp;
    public List<int> LevelUps = new List<int>();
    // Chapters this run opened (their ids), for the result panel's NEW chip.
    public List<string> Chapters = new List<string>();
}
