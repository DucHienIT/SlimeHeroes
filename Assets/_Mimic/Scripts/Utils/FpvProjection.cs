using System;

// A point of the top-down world seen through the Mimic's teeth (demo: R.proj / R.unproj / R.textPos).
// Screen values are in the 720x1280 logical frame, y down. camX = the eyes' sideways glance, bob = head bob.
public static class FpvProjection
{
    // The mouth band's top: this far above the view's bottom (demo: 470, over its 616).
    private const float MouthBandRise = 146f;

    public struct Point
    {
        public float X;
        public float Y;
        // Perspective factor: about 0.57 at the gate, 2.0 at the mouth.
        public float S;
        // Sprite scale: deliberately not physical, so far foes stay readable.
        public float K;
    }

    public static Point Project(Rules r, float x, float y, float camX, float bob)
    {
        var p = r.Fpv;
        var l = r.Layout;
        float d = Math.Max(p.DMin, l.MouthY + p.Near - y);
        float s = p.F / (d + p.D0);
        return new Point
        {
            X = l.W / 2f + (x - l.W / 2f - camX) * s * p.Kx,
            Y = p.H0 + bob + p.Hgt * s,
            S = s,
            K = p.K0 + (float)Math.Pow(s, p.KExp) * p.K1,
        };
    }

    // Screen point -> floor point (aiming a spit), clamped to the walkable field.
    public static void Unproject(Rules r, float sx, float sy, float camX, float bob, out float x, out float y)
    {
        var p = r.Fpv;
        var l = r.Layout;
        float sFar = p.F / (l.MouthY + p.Near - l.GateY + p.D0);
        float s = Math.Max(sFar, (sy - p.H0 - bob) / p.Hgt);
        float d = p.F / s - p.D0;
        float cx = l.W / 2f + camX + (sx - l.W / 2f) / (s * p.Kx);
        x = Math.Min(Math.Max(cx, 60f), l.W - 60f);
        y = Math.Min(Math.Max(l.MouthY + p.Near - d, l.GateY), l.MouthY);
    }

    // Where a floating text over world point (x, y) sits on screen, and its scale.
    // Texts below the mouth line (Mimic HP, shield) are placed in the mouth band instead. The demo also read a point
    // past its view bottom as a belly point; here belly floats are flagged (FxEvent.OnBelly) and placed without this.
    public static void TextPos(Rules r, float x, float y, float camX, float bob, out float sx, out float sy, out float k)
    {
        var l = r.Layout;
        if (y <= l.MouthY)
        {
            var pt = Project(r, x, y, camX, bob);
            sx = pt.X;
            sy = pt.Y - 30f * pt.K;
            k = Math.Min(Math.Max(0.6f + pt.S * 0.25f, 0.75f), 1.25f);
            return;
        }
        sx = x;
        k = 1f;
        sy = r.Fpv.ViewBot - MouthBandRise + (y - l.MouthY) * 0.8f;
    }
}
