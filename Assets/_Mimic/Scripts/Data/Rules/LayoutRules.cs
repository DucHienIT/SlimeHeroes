using System;

// The 720x1280 logical frame. Every world position in the sim is in these units.
[Serializable]
public class LayoutRules
{
    public float W;
    public float H;
    public float HudH;
    public float FieldTop;
    public float GateY;
    public float MouthY;
    public float LidTop;
    public float MouthGapY;
    public float BellyTop;
    public int Cols;
    public int Rows;
    // The logic's belly cell (the demo's): with Cols it sets the belly's edge, BellyX0, the foes' lanes.
    public float CellSize;
    // The belly as drawn fills the height under the field, its cells at most this (BellyFrame); the logic never sees it.
    public float CellMax;
    public float SpitLineY;
    public float DragLift;
    public float EnemyDraw;

    public float BellyX0 => (W - Cols * CellSize) / 2f;
}
