using UnityEngine;

// The demo's withProj in Unity terms. A view root stands on the projected point of a world spot, scaled by the
// sprite factor k; its parts are then placed in that spot's own world px (y up), exactly as the demo draws
// inside withProj. Every position here is local to the FieldView root.
public static class FieldSpace
{
    // withProj(flat = true): things lying on the floor are squashed to this share of their height.
    public const float FlatSquash = 0.45f;

    private const float Rad2Deg = 180f / Mathf.PI;

    public static Vector3 Screen(float sx, float sy) => LogicalFrame.ToWorld(sx, sy);

    // Root on proj(x, y). Parts drawn at world (x + dx, y + dy) sit at Local(dx, dy - yOff) under it.
    // size draws the whole thing bigger about that point (a view's own scale over the demo's).
    public static FpvProjection.Point Stand(Transform root, in FieldFrame f, float x, float y, bool flat = false, float size = 1f)
    {
        var p = f.Project(x, y);
        float k = p.K * size;
        root.localPosition = LogicalFrame.ToWorld(p.X, p.Y);
        root.localScale = new Vector3(k, flat ? k * FlatSquash : k, 1f);
        return p;
    }

    // A part at demo offset (dx, dy) from the root's feet point, demo y pointing down.
    public static Vector3 Local(float dx, float dy) => new Vector3(dx / LogicalFrame.PixelsPerUnit, -dy / LogicalFrame.PixelsPerUnit, 0f);

    // A canvas angle (radians, y down, clockwise) as a Unity z rotation.
    public static Quaternion Turn(float canvasAngle) => Quaternion.Euler(0f, 0f, -canvasAngle * Rad2Deg);

    public static Vector3 Scale(float s) => new Vector3(s, s, 1f);

    // Sorting inside a band: rank 0 first, clamped so nothing ever leaves the band.
    public static int Order(int band, int rank, int bandSize) => band + Mathf.Clamp(rank, 0, bandSize - 1);

    public static void Tint(SpriteRenderer r, Color c, float alpha)
    {
        c.a *= alpha;
        r.color = c;
    }

    public static void Show(SpriteRenderer r, bool on)
    {
        if (r.enabled != on) r.enabled = on;
    }

    public static void Use(SpriteRenderer r, Sprite s)
    {
        if (r.sprite != s) r.sprite = s;
    }
}
