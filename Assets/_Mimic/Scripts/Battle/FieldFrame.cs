// What every field layer needs to draw one frame (demo: R.draw's dt, G.time, R.camX, R.bob).
public readonly struct FieldFrame
{
    public readonly Rules R;
    // Sim clock (demo G.time): stops on pause, runs x2 in a fast fight.
    public readonly float T;
    // Sim step since the last frame: fx and floating texts age on it, like the demo's G.fx / G.texts.
    public readonly float SimDt;
    // Real frame time (demo R.draw dt, 0 while paused): eye glance, dust motes.
    public readonly float Dt;
    public readonly float CamX;
    public readonly float Bob;
    // How far the slime has come down the screen for the fight, and the floor with it (FpvProjection.Project).
    public readonly float Drop;

    public FieldFrame(Rules r, float t, float simDt, float dt, float camX, float bob, float drop)
    {
        R = r;
        T = t;
        SimDt = simDt;
        Dt = dt;
        CamX = camX;
        Bob = bob;
        Drop = drop;
    }

    public FpvProjection.Point Project(float x, float y) => FpvProjection.Project(R, x, y, CamX, Bob, Drop);
}
