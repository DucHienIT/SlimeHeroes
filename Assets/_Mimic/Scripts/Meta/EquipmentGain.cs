using System;

// One Equipment item a won run gave (RunEarnings.Equipment), for the result panel.
[Serializable]
public class EquipmentGain
{
    public string Id;
    public EquipmentGainKind Kind;
}

public enum EquipmentGainKind { Win, FirstWin, PerfectWin, Tower }
