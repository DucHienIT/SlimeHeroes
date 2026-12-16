using System;

[Serializable]
public class ItemSave
{
    public string Id;
    public int Star;
    public int Rot;
    public int Gx;
    public int Gy;
    // A shelf item that is the player's already (FloorLoot.Own: a reward's, the kit's, one put down from the belly).
    public bool Own;
}
