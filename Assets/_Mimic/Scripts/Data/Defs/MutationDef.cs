using System;

[Serializable]
public class MutationDef
{
    public string Id;
    public string Name;
    public string Desc;
    public int Max;
    // Offered only while HP / maxHp is at or below this (0 = always).
    public float NeedHurt;
    // Index of the first chapter whose reward cards offer it (and every later one). Chapter 1 keeps to the plain ones,
    // the rest wait for chapter 2 (the user's call, 2026-11-12).
    public int Chapter;
}
