using TMPro;
using UnityEngine;
using UnityEngine.UI;

// The big evolve / phoenix banner (demo: R.drawBanner): rays, the item, its stars, its new name and what it does now,
// with no card of its own (the user's call, 2026-11-12). A star-4 evolution's
// item is up here (ItemInstance.InBanner): when it leaves for its place (ItemFlight, from this picture's centre), the
// picture goes with it and the rest fades out. While it is up here a black backdrop dims the run and the HUD behind
// the banner (the user's call, 2026-11-12).
public class HudBanner : MonoBehaviour
{
    // The banner fades out over its last half second.
    private const float FadeOut = 0.5f;
    private const float PopFrom = 0.7f;
    private const float PopTime = 0.3f;
    // The backdrop comes in over DimIn and is gone over the last DimOut of the item's hold, before the item flies down:
    // it flies as a world sprite, under the HUD, and would fly under the black.
    private const float DimIn = 0.2f;
    private const float DimOut = 0.3f;

    [SerializeField] private RectTransform _root;
    [SerializeField] private CanvasGroup _group;
    // Banner/Dim: black over the whole canvas, under Content (its colour and opacity are on its Image). It takes no touch.
    [SerializeField] private CanvasGroup _dim;
    [SerializeField] private Image _glow;
    [SerializeField] private RectTransform _rays;
    [SerializeField] private Image _raysImage;
    [SerializeField] private Image _icon;
    // A star each, centred under the item: as many as an evolved item has (none below Star.EvolveAt).
    [SerializeField] private RectTransform[] _stars;
    [SerializeField] private float _starStep = 46f;
    [SerializeField] private TMP_Text _title;
    [SerializeField] private TMP_Text _sub;
    [SerializeField] private TMP_Text _desc;

    [Header("Look")]
    [SerializeField] private Sprite _raysGold;
    [SerializeField] private Sprite _raysPurple;
    [SerializeField] private Color _glowGold;
    [SerializeField] private Color _glowPurple;
    [SerializeField] private VertexGradient _titleGold;
    [SerializeField] private VertexGradient _titlePurple;
    [SerializeField] private float _life;
    [SerializeField] private float _phoenixLife;
    [SerializeField] private float _raysSpeed;

    private float _t;
    private float _max;
    // The item up in the banner until it leaves.
    private ItemInstance _leaving;

    public bool Active => _t < _max;

    private void Awake()
    {
        _root.gameObject.SetActive(false);
        _dim.gameObject.SetActive(false);
        _max = 0f;
    }

    public void Show(BannerKind kind, string title, ItemInstance it, Sprite icon, int evolveAt, int maxStar)
    {
        bool gold = it == null || it.Star >= maxStar;
        _root.gameObject.SetActive(true);
        _raysImage.sprite = gold ? _raysGold : _raysPurple;
        _glow.color = gold ? _glowGold : _glowPurple;
        _title.text = title;
        _title.enableVertexGradient = true;
        _title.colorGradient = gold ? _titleGold : _titlePurple;
        _sub.text = it != null ? it.Name : "";
        bool hasDesc = kind != BannerKind.Phoenix && it?.Evo != null;
        _desc.gameObject.SetActive(hasDesc);
        if (hasDesc) _desc.text = it.Evo.Desc;
        _icon.sprite = icon;
        _icon.enabled = true;
        int stars = it != null && it.Star >= evolveAt ? Mathf.Min(it.Star, _stars.Length) : 0;
        for (int i = 0; i < _stars.Length; i++)
        {
            _stars[i].gameObject.SetActive(i < stars);
            if (i < stars) _stars[i].anchoredPosition = new Vector2((i - (stars - 1) / 2f) * _starStep, 0f);
        }
        _leaving = it != null && it.InBanner ? it : null;
        _t = 0f;
        _max = kind == BannerKind.Phoenix ? _phoenixLife : _life;
    }

    // Pop in from PopFrom over PopTime with a little overshoot, fade in fast and out over the last half second.
    public void Tick(float dt)
    {
        if (!Active) return;
        _t += dt;
        if (_leaving != null && !_leaving.InBanner)
        {
            // Off to its place: the picture is the item flying now, and the banner goes.
            _leaving = null;
            _icon.enabled = false;
            _max = Mathf.Min(_max, _t + FadeOut);
        }
        if (_t >= _max)
        {
            _leaving = null;
            Dim(0f);
            _root.gameObject.SetActive(false);
            return;
        }
        Dim(_leaving != null ? Mathf.Min(1f, _t / DimIn, _leaving.BannerHold / DimOut) : 0f);
        float life = _max - _t;
        _group.alpha = Mathf.Min(1f, life / FadeOut, _t * 5f);
        float u = Mathf.Clamp01(_t / PopTime) - 1f;
        float sc = PopFrom + (1f - PopFrom) * (1f + 2.70158f * u * u * u + 1.70158f * u * u);
        _root.localScale = new Vector3(sc, sc, 1f);
        _rays.localRotation = Quaternion.Euler(0f, 0f, -_t * _raysSpeed);
    }

    private void Dim(float a)
    {
        bool on = a > 0f;
        if (_dim.gameObject.activeSelf != on) _dim.gameObject.SetActive(on);
        if (on) _dim.alpha = a;
    }
}
