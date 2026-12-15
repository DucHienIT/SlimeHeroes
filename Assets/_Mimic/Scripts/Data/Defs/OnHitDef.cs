using System;

// Status a hit leaves on a foe. Zero = not applied.
[Serializable]
public class OnHitDef
{
    public float SlowPct;
    public float SlowDur;
    public float Stun;
    public float BleedDps;
    public float BleedDur;
    public float Shred;

    public bool Any => SlowDur > 0 || Stun > 0 || BleedDur > 0 || Shred > 0;

    // Later sources override earlier ones field by field, like Object.assign in the demo.
    public void OverlayWith(OnHitDef o)
    {
        if (o == null) return;
        if (o.SlowDur > 0) { SlowPct = o.SlowPct; SlowDur = o.SlowDur; }
        if (o.Stun > 0) Stun = o.Stun;
        if (o.BleedDur > 0) { BleedDps = o.BleedDps; BleedDur = o.BleedDur; }
        if (o.Shred > 0) Shred = o.Shred;
    }

    public void Clear() { SlowPct = SlowDur = Stun = BleedDps = BleedDur = Shred = 0; }
}
