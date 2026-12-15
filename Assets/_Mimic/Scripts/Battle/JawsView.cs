using UnityEngine;

// The Mimic's own mouth framing the view (demo: render.js drawJaws): mouth vignette and cheeks, the blood streaks
// of a hit, the fire belch, the big tongue, the lower jaw, the lid's wood edge and upper jaw (the wood rim under the
// lower jaw is the chest's, ChestView). The jaws snap shut on every bite and open a little when something is
// swallowed. The vignette never moves, so it is a plain child of the prefab.
public class JawsView : MonoBehaviour
{
    private const float DotSpriteR = 16f;
    // jaw_upper_wood is baked 32 px tall and stretched from hudH down to the upper jaw.
    private const float LidWoodSpriteH = 32f;

    [SerializeField] private SpriteRenderer[] _streaks;
    [SerializeField] private SpriteRenderer _burp;
    [SerializeField] private SpriteRenderer _tongue;
    [SerializeField] private SpriteRenderer _lower;
    [SerializeField] private SpriteRenderer _lidWood;
    [SerializeField] private SpriteRenderer _upper;
    [SerializeField] private Color _bakedTint;
    [SerializeField] private Color _streakColor;

    [Header("Bite and swallow")]
    // Jaw opening per unit of run.MouthOpen.
    [SerializeField] private float _swallowOpen;
    // The lid wood runs this far under the upper jaw's gold band.
    [SerializeField] private float _lidOverlap;

    [Header("Tongue sway")]
    [SerializeField] private float _tongueSway;
    [SerializeField] private float _tongueFreq;

    [Header("Fire belch")]
    [SerializeField] private float _burpLife;

    [Header("Blood streaks when hit")]
    [SerializeField] private float _streakAlpha;
    [SerializeField] private Vector2 _streakCentre;
    [SerializeField] private Vector2 _streakOrbit;
    [SerializeField] private Vector2 _streakRadii;
    [SerializeField] private float _streakStep;

    private float _burpLeft;
    private float _tongueT;

    public void Burp() => _burpLeft = _burpLife;

    public void Tick(in FieldFrame f, float jawClose, float mouthOpen, float hurtFlash)
    {
        var L = f.R.Layout;
        float cx = L.W / 2f;
        float close = jawClose * f.R.Fpv.JawSnap, open = mouthOpen * _swallowOpen;
        float top = L.HudH + close - open, bot = f.R.Fpv.ViewBot - close + open;
        _tongueT += f.Dt;
        _burpLeft = Mathf.Max(0f, _burpLeft - f.SimDt);

        bool hurt = hurtFlash > 0f;
        for (int i = 0; i < _streaks.Length; i++)
        {
            var s = _streaks[i];
            FieldSpace.Show(s, hurt);
            if (!hurt) continue;
            float a = i * _streakStep + f.T;
            s.transform.localPosition = FieldSpace.Screen(_streakCentre.x + Mathf.Cos(a) * _streakOrbit.x, _streakCentre.y + Mathf.Sin(a) * _streakOrbit.y);
            s.transform.localRotation = FieldSpace.Turn(a);
            s.transform.localScale = new Vector3(_streakRadii.x / DotSpriteR, _streakRadii.y / DotSpriteR, 1f);
            FieldSpace.Tint(s, _streakColor, hurtFlash * _streakAlpha);
        }

        bool burp = _burpLeft > 0f;
        FieldSpace.Show(_burp, burp);
        if (burp)
        {
            _burp.transform.localPosition = FieldSpace.Screen(cx, bot);
            FieldSpace.Tint(_burp, _bakedTint, _burpLeft / _burpLife);
        }

        _tongue.transform.localPosition = FieldSpace.Screen(cx + Mathf.Sin(_tongueT * _tongueFreq) * _tongueSway, bot);
        _lower.transform.localPosition = FieldSpace.Screen(cx, bot);
        _lidWood.transform.localPosition = FieldSpace.Screen(cx, L.HudH);
        _lidWood.transform.localScale = new Vector3(1f, Mathf.Max(0f, top + _lidOverlap - L.HudH) / LidWoodSpriteH, 1f);
        _upper.transform.localPosition = FieldSpace.Screen(cx, top);
    }
}
