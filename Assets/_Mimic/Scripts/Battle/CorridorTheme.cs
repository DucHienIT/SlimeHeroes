using System;
using UnityEngine;

// One chapter's corridor: the baked static picture (+ the lair's pulsing lava) and every animated bit drawn over
// it, at the logical screen spot it has at camX = 0, bob = 0 (tools/mimic/bake/out/tables/corridor_{theme}.json).
// S is the spot's perspective factor: the eye pan moves it by -camX * kx * S.
// Fog is how much of it the demo's depth fog hides (the fog is in the static picture, the demo draws these under it).
[CreateAssetMenu(menuName = "Mimic/Field/Corridor Theme", fileName = "CorridorTheme")]
public class CorridorTheme : ScriptableObject
{
    [Serializable]
    public struct Torch
    {
        public Vector2 At;
        public float S;
        public float Scale;
        public float FlameY;
        public float FlamePhaseX;
        public float FlamePhaseY;
    }

    [Serializable]
    public struct Twinkle
    {
        public Vector2 At;
        public float S;
        public float Freq;
        public float Phase;
        public float Threshold;
        public float Fog;
    }

    [Serializable]
    public struct Ember
    {
        public Vector2 At;
        public float R;
        public float AlphaBase;
        public float AlphaAmp;
        public float Freq;
        public float Phase;
        public float S;
        public float Fog;
    }

    [SerializeField] private string _id;
    [SerializeField] private Texture2D _corridor;
    // Lair only: the lava cracks at full glow; null elsewhere.
    [SerializeField] private Texture2D _lava;
    // The floor nearer the camera, under the picture down to the screen's bottom (2026-12-15: the fight is third person
    // and the items float there behind the slime): Art/Corridor/Near/near_{theme}.png, painted on from the picture
    // (gpt-image), its top on CorridorView's NearTop, feathered over the picture's bottom.
    [SerializeField] private Sprite _near;
    // Flame flicker frames, f = -0.28 .. 0.28.
    [SerializeField] private Sprite[] _flames;
    // The middle of the dark archway at the far end (logical px at camX = 0): the walk to the next tunnel goes through it.
    [SerializeField] private Vector2 _gate;

    [Header("Colours")]
    [SerializeField] private Color _ember;
    [SerializeField] private Color _mote;

    [Header("Spots")]
    [SerializeField] private Torch[] _torches;
    [SerializeField] private Twinkle[] _twinkles;
    [SerializeField] private Ember[] _embers;

    public string Id => _id;
    public Texture2D Corridor => _corridor;
    public Texture2D Lava => _lava;
    public Sprite Near => _near;
    public Sprite[] Flames => _flames;
    public Vector2 Gate => _gate;
    public Color EmberColor => _ember;
    public Color MoteColor => _mote;
    public Torch[] Torches => _torches;
    public Twinkle[] Twinkles => _twinkles;
    public Ember[] Embers => _embers;

#if UNITY_EDITOR
    public void Fill(string id, Texture2D corridor, Texture2D lava, Sprite[] flames, Color ember, Color mote,
        Torch[] torches, Twinkle[] twinkles, Ember[] embers)
    {
        _id = id; _corridor = corridor; _lava = lava; _flames = flames;
        _ember = ember; _mote = mote;
        _torches = torches; _twinkles = twinkles; _embers = embers;
    }
#endif
}
