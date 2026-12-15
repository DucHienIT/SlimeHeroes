using UnityEngine;

// The demo's 720x1280 logical frame (y down) mapped onto the world: 1 logical px = 0.01 unit, the
// frame centred on the origin, y up. Every view places things through here, so the sim's numbers
// (and the demo's layout) are used as they are.
public static class LogicalFrame
{
    public const float Width = 720f;
    public const float Height = 1280f;
    public const float PixelsPerUnit = 100f;

    public static Vector3 ToWorld(float x, float y, float z = 0f) =>
        new Vector3((x - Width / 2f) / PixelsPerUnit, (Height / 2f - y) / PixelsPerUnit, z);

    public static Vector2 ToLogical(Vector3 world) =>
        new Vector2(world.x * PixelsPerUnit + Width / 2f, Height / 2f - world.y * PixelsPerUnit);

    // A logical length (radius, offset) in world units.
    public static float Units(float logical) => logical / PixelsPerUnit;
}
