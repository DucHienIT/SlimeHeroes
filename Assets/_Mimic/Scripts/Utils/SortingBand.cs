// Sorting orders of every world sprite, one band per layer of the demo's draw order (render.js draw()).
// Inside a band, order by depth or by spawn; never cross into the next band.
public static class SortingBand
{
    public const int StageBackground = 0;
    public const int Corridor = 100;
    public const int CorridorAnimated = 150;
    public const int FloorFx = 200;
    public const int Field = 300;
    public const int Shots = 700;
    public const int FieldFx = 800;
    public const int Jaws = 1000;
    public const int Chest = 1100;
    public const int Belly = 1200;
    public const int Items = 1300;
    public const int BellyFx = 1500;
    public const int Tray = 1600;
    public const int Shelf = 1700;
    public const int Drag = 1800;
    public const int FloatingText = 2000;
}
