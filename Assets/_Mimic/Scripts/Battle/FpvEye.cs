using UnityEngine;

// Where the Mimic is looking this frame: the sideways glance (camX, demo FPV.camFollow) and the head bob.
// The field view writes it; anything that projects or unprojects the corridor (spit aim, hex lines) reads it.
public class FpvEye : MonoBehaviour
{
    public float CamX { get; private set; }
    public float Bob { get; private set; }

    public void Set(float camX, float bob)
    {
        CamX = camX;
        Bob = bob;
    }
}
