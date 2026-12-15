using System;

[Serializable]
public class QuestDef
{
    public string Id;
    public string Name;
    public string Desc;
    // Lifetime stat key read from the meta save ("kills", "win:crypt", "items", "lv" ...).
    public string Stat;
    public int Goal;
    public int Coins;
}
