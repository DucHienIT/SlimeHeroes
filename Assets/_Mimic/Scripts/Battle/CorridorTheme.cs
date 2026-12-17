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

    // A roadside prop of a road map (2026-12-16): CorridorView stands copies of it along both sides of the road, in
    // perspective, and the walk between waves moves them past while the road and the landmark stay put.
    [Serializable]
    public struct Prop
    {
        // Pivoted on the middle of its base (Art/Corridor/Props/{theme}/).
        public Sprite Sprite;
        // Its height on screen where the perspective factor is 1 (logical px); it scales with the depth.
        public float Height;
        // How far outside the road's edge its base stands (sim units), picked between x and y.
        public Vector2 Out;
        // 0: the things right by the road (bushes, rocks); 1: the tall ones further out (the tree line).
        public int Lane;
    }

    [SerializeField] private string _id;
    [SerializeField] private Texture2D _corridor;
    // Lair only: the lava cracks at full glow; null elsewhere.
    [SerializeField] private Texture2D _lava;
    // The middle of the dark archway at the far end (logical px at camX = 0): the walk to the next tunnel goes through it.
    [SerializeField] private Vector2 _gate;

    [Header("Colours")]
    [SerializeField] private Color _ember;
    [SerializeField] private Color _mote;

    [Header("Spots")]
    [SerializeField] private Twinkle[] _twinkles;
    [SerializeField] private Ember[] _embers;

    [Header("Road map")]
    // Empty: the walk between waves zooms into the gate and cross-fades to the next tunnel. Some: the picture is a road
    // with nothing by its sides, and the walk moves these past instead (CorridorView).
    [SerializeField] private Prop[] _props;
    // Half the road's width (sim units, about the floor's middle x 360): a path narrower than the floor, the ground by
    // it on both sides.
    [SerializeField] private float _roadHalf;
    // The floor from the road's far end down (RoadGround shader): seamless top-down tiles of the road and of the ground
    // by its sides (Art/Corridor/Ground/), and how many sim units one tile covers.
    [SerializeField] private Texture2D _groundRoad;
    [SerializeField] private Texture2D _groundSide;
    [SerializeField] private float _roadTile;
    [SerializeField] private float _sideTile;
    // Multiplies the tiles (to sit with the painted picture), and the haze they fade into toward the far end (alpha:
    // how much at the crest).
    [SerializeField] private Color _groundTint;
    [SerializeField] private Color _groundHaze;

    [Header("Road map: the fence along both sides of the road")]
    // A post (Art/Corridor/Props/{theme}/, pivoted on the middle of its base) stood every _fenceGap along the road,
    // _fenceOut outside its edge, _fencePostHeight tall where the sim's s is 1 (as a prop's Height); null: no fence.
    [SerializeField] private Sprite _fencePost;
    [SerializeField] private float _fencePostHeight;
    // What runs between two posts, drawn by RoadGround on the fence's upright plane (Art/Corridor/Ground/{theme}_fence):
    // one gap across, the ground (bottom) up to _fenceHeight (top), transparent where there is nothing; null: posts only.
    [SerializeField] private Texture2D _fenceRails;
    [SerializeField] private float _fenceHeight;
    [SerializeField] private float _fenceOut;
    [SerializeField] private float _fenceGap;

    public string Id => _id;
    public Sprite FencePost => _fencePost;
    public float FencePostHeight => _fencePostHeight;
    public Texture2D FenceRails => _fenceRails;
    public float FenceHeight => _fenceHeight;
    public float FenceOut => _fenceOut;
    public float FenceGap => _fenceGap;
    public Prop[] Props => _props ?? Array.Empty<Prop>();
    public float RoadHalf => _roadHalf;
    public Texture2D GroundRoad => _groundRoad;
    public Texture2D GroundSide => _groundSide;
    public float RoadTile => _roadTile;
    public float SideTile => _sideTile;
    public Color GroundTint => _groundTint;
    public Color GroundHaze => _groundHaze;
    public Texture2D Corridor => _corridor;
    public Texture2D Lava => _lava;
    public Vector2 Gate => _gate;
    public Color EmberColor => _ember;
    public Color MoteColor => _mote;
    public Twinkle[] Twinkles => _twinkles;
    public Ember[] Embers => _embers;
}
