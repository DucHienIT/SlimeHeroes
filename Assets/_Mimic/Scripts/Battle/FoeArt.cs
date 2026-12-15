using System;
using UnityEngine;

// The baked sprites of one adventurer type (Art/Enemies, pivot at the feet) and where its head and top are,
// as shares of its draw radius r (demo: drawEnemy / Scenery.form / drawStatus anchors).
[Serializable]
public class FoeArt
{
    [Serializable]
    public struct Frames
    {
        public Sprite Idle;
        public Sprite StepA;
        public Sprite StepB;
        public Sprite Flash;
        // The walk in this look: how fast the legs step and how far the body dips on each step, as shares of
        // FoeView's _walkFreq / _walkBob (1 = the demo's, the same for every foe). A big slow foe takes fewer,
        // heavier steps (the golem's shell; its broken form, which charges, steps quicker).
        public float Cadence;
        public float Bob;

        public bool Has => Idle != null;
    }

    public string Id;
    public Frames Normal;
    // Enraged look (berserker / slayer red eyes, the golem's broken form); empty = same as Normal.
    public Frames Enraged;
    // Miner digging mound, the 4 frames of its wobble; empty for the others.
    public Sprite[] Burrow;
    // Bone pile waiting to stand up (skeleton, death knight).
    public Sprite Bones;
    // A flyer's right wing at rest (the Dragon Rider's, the Vampire Bat's), pivot at the root.
    public Sprite Wing;
    public Sprite WingFlash;
    // Its own wingbeat: radians a second and swing either side of the rest angle; 0 = FoeView's (the rider's slow
    // beat). The Vampire Bat flaps fast and wide (2026-12-10).
    public float WingFreq;
    public float WingFlap;
    // Boss glow colour (config aura.glow).
    public Color Glow;
    // Head centre above the body centre, and head radius (drawStatus hy / hr).
    public float HeadY;
    public float HeadR;
    // Top of the figure above the body centre (the carried item floats over it).
    public float Top;
    // The HP bar lifted this much higher than FoeView's _hpRise (0 for most). The croc has no hat and its eyes sit
    // at the top of its head, where the bar covered them (the user's call, 2026-12-14).
    public float HpLift;
    // Flyers: hover height baked into the body sprite and its wobble (air = Hover + sin(3t + id) * HoverWobble).
    public float Hover;
    public float HoverWobble;
    // The ghost's body bobs on its own (Scenery.form ghost fl); its status marks do not.
    public float BodyWobble;
}
