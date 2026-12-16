using UnityEngine;

// Where the view behind the slime is this frame: the sideways pan (camX; always 0 since 2026-12-16, the camera no longer
// follows the foes as the Mimic's eyes did), the head bob, and how far the slime has come down the screen for the
// fight (the floor's drop, FpvProjection.Project).
// The field view writes it; anything else that projects into the corridor (a dash, a hex line, a floor pick) reads it.
public class FpvEye : MonoBehaviour
{
    public float CamX { get; private set; }
    public float Bob { get; private set; }
    public float Drop { get; private set; }

    public void Set(float camX, float bob, float drop)
    {
        CamX = camX;
        Bob = bob;
        Drop = drop;
    }
}
