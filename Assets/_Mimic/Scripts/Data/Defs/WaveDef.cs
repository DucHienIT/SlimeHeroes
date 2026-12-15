using System;
using System.Collections.Generic;

[Serializable]
public class WaveDef
{
    public string Name;
    // Empty = not a boss wave.
    public string Boss;
    public List<SpawnDef> Spawns = new List<SpawnDef>();

    public bool IsBoss => !string.IsNullOrEmpty(Boss);
}
