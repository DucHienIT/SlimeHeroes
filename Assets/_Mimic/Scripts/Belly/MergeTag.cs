using TMPro;
using UnityEngine;

// The "MERGE 3" / "EVOLVE 4" tag over the item a drop would merge into (demo: R.mergeTag), and "SWAP 3" over the
// copy a drop would trade places with (not in the demo). Text stays ASCII: the demo's star and DNA glyphs
// are sprites here.
public class MergeTag : MonoBehaviour
{
    private const string MergeText = "MERGE";
    private const string EvolveText = "EVOLVE";
    private const string SwapText = "SWAP";
    private static readonly string[] Digits = { "0", "1", "2", "3", "4", "5", "6", "7", "8", "9" };

    [SerializeField] private SpriteRenderer _back;
    [SerializeField] private SpriteRenderer _evolveIcon;
    [SerializeField] private TMP_Text _label;
    [SerializeField] private SpriteRenderer _star;
    [SerializeField] private TMP_Text _number;
    // Logical px: tag padding round the content (demo: text + 24), gap between parts, icon and star sizes.
    [SerializeField] private float _padding;
    [SerializeField] private float _gap;
    [SerializeField] private float _iconSize;
    [SerializeField] private float _starSize;
    [SerializeField] private float _height;

    private int _shownStar = -1;
    private bool _shownEvolve;
    private bool _shownSwap;
    private float _iconW, _labelW, _numberW;

    public void Hide()
    {
        if (gameObject.activeSelf) gameObject.SetActive(false);
    }

    // Centred on (x, y), logical px. `star`: what the target becomes (a swap: the held item's star, with no evolve icon).
    public void Show(float x, float y, int star, bool evolve, bool swap)
    {
        if (!gameObject.activeSelf) gameObject.SetActive(true);
        evolve &= !swap;
        if (star != _shownStar || evolve != _shownEvolve || swap != _shownSwap) Layout(star, evolve, swap);
        float total = _iconW + _labelW + _gap + _starSize + _numberW;
        SpriteFit.ContentRect(_back, x - (total + _padding) / 2f, y - _height / 2f, total + _padding, _height);
        float left = x - total / 2f;
        if (evolve) _evolveIcon.transform.localPosition = LogicalFrame.ToWorld(left + _iconSize / 2f, y);
        left += _iconW;
        _label.transform.localPosition = LogicalFrame.ToWorld(left, y);
        left += _labelW + _gap;
        _star.transform.localPosition = LogicalFrame.ToWorld(left + _starSize / 2f, y);
        left += _starSize;
        _number.transform.localPosition = LogicalFrame.ToWorld(left, y);
    }

    private void Layout(int star, bool evolve, bool swap)
    {
        _shownStar = star;
        _shownEvolve = evolve;
        _shownSwap = swap;
        _evolveIcon.enabled = evolve;
        _label.text = swap ? SwapText : evolve ? EvolveText : MergeText;
        _number.text = Digits[Mathf.Clamp(star, 0, 9)];
        _iconW = evolve ? _iconSize + _gap : 0f;
        _labelW = _label.GetPreferredValues(_label.text).x * LogicalFrame.PixelsPerUnit;
        _numberW = _number.GetPreferredValues(_number.text).x * LogicalFrame.PixelsPerUnit;
    }
}
