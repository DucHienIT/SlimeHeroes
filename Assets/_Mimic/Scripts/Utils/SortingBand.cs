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
    // The slime hero at the corridor's near end (the Mimic's jaws until 2026-12-15).
    public const int Hero = 1000;
    // What leaves an item floating over the slime in a fight (the user's call, 2026-12-16: "items always over the slime"):
    // its shot or its own thrown picture (Projectile.From) and a chain's first bolt; over the slime, under the items.
    public const int ItemShots = 1050;
    public const int Chest = 1100;
    public const int Belly = 1200;
    public const int Items = 1300;
    public const int BellyFx = 1500;
    public const int Shelf = 1700;
    public const int Drag = 1800;
    public const int FloatingText = 2000;
}
