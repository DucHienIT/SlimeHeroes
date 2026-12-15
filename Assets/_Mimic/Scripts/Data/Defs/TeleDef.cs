using System;

// A kind of hex cast on the belly.
[Serializable]
public class TeleDef
{
    public string Id;
    public string Name;
    public TeleEffect Eff;
    // The coat a stunned item wears (ItemInstance.StunLook, ItemView): Stone unless the chapter gives its hexes another.
    public HexLook Look;
}
