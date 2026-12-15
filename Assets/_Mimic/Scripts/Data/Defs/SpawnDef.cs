using System;

// N foes of Type, the first at T seconds into the wave, then every Gap seconds.
[Serializable]
public class SpawnDef
{
    public float T;
    public string Type;
    public int N;
    public float Gap;
    // Their HP x this, on top of the wave, chapter and Nightmare (not in the demo: chapter 1's warriors, 2026-11-09).
    public float HpMul = 1f;
}
