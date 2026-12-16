using System;

// A point of the top-down world seen from behind the slime (demo: R.proj / R.textPos).
// Screen values are in the 720x1280 logical frame, y down. camX = the eyes' sideways glance, bob = head bob.
// drop = how far the slime has come down the screen for the fight (BellyFrame.HeroDrop, 2026-12-16, the user's call):
// the floor is drawn that much longer, from the gate (where it stays) to the mouth line (which comes down by all of it).
// View only: the sim's floor, its distances and its speeds are the same.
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

    public static Point Project(Rules r, float x, float y, float camX, float bob, float drop = 0f)
    {
        var p = r.Fpv;
        var l = r.Layout;
        float d = Math.Max(p.DMin, l.MouthY + p.Near - y);
        float s = p.F / (d + p.D0);
        return new Point
        {
            X = l.W / 2f + (x - l.W / 2f - camX) * s * p.Kx,
            Y = p.H0 + bob + p.Hgt * s + Drop(r, s, drop),
            S = s,
            K = p.K0 + (float)Math.Pow(s, p.KExp) * p.K1,
        };
    }

    // The fight's drop at perspective factor s: none at the gate, all of it at the mouth line and past it (the shots'
    // start under the slime), eased in between (FpvRules.DropCurve).
    private static float Drop(Rules r, float s, float drop)
    {
        if (drop == 0f) return 0f;
        var p = r.Fpv;
        var l = r.Layout;
        float gate = p.F / (l.MouthY + p.Near - l.GateY + p.D0);
        float mouth = p.F / (p.Near + p.D0);
        float u = Math.Min(1f, Math.Max(0f, (s - gate) / (mouth - gate)));
        return drop * (float)Math.Pow(u, p.DropCurve);
    }

    // Where a floating text over world point (x, y) sits on screen, and its scale.
    // Texts below the mouth line (Mimic HP, shield) are placed in the mouth band instead. The demo also read a point
    // past its view bottom as a belly point; here belly floats are flagged (FxEvent.OnBelly) and placed without this.
    public static void TextPos(Rules r, float x, float y, float camX, float bob, float drop, out float sx, out float sy, out float k)
    {
        var l = r.Layout;
        if (y <= l.MouthY)
        {
            var pt = Project(r, x, y, camX, bob, drop);
            sx = pt.X;
            sy = pt.Y - 30f * pt.K;
            k = Math.Min(Math.Max(0.6f + pt.S * 0.25f, 0.75f), 1.25f);
            return;
        }
        sx = x;
        k = 1f;
        sy = r.Fpv.ViewBot + drop - MouthBandRise + (y - l.MouthY) * 0.8f;
    }
}
