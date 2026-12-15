using System;

[Serializable]
public class EvoDef
{
    public int Star;
    public string Name;
    public string Desc;
    public EvoFxDef Fx = new EvoFxDef();
    // The item's act with the evolution's overrides already merged in; Type None = unchanged.
    public ActDef Act = new ActDef();
}
