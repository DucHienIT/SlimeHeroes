using System;

[Serializable]
public class ThiefRules
{
    public float FleeSpd;
    public float ExitY;
    // Items of this many cells or fewer are what a thief grabs when there is no bait.
    public int SmallCells;
}
