using TMPro;
using UnityEngine;

// One floating text (demo: an entry of G.texts drawn by R.drawTexts): weight-900 text with a dark outline, and
// the coin icon after it for coin rewards.
public class FloatText : MonoBehaviour
{
    // TMP world text: fontSize 10 is an em of 1 unit, so a demo font size in px is fontSize px * 0.1 (100 px a unit).
    private const float FontSizePerPx = 0.1f;

    [SerializeField] private TextMeshPro _text;
    [SerializeField] private MeshRenderer _textRenderer;
    [SerializeField] private SpriteRenderer _coin;
    [SerializeField] private Color _bakedTint;
    [SerializeField] private float _coinGap;

    private Color _color;

    public void Set(in FieldLabels.Label label, float value, bool big, Color c, Sprite coin)
    {
        float size = big ? label.BigSize : label.Size;
        _text.fontSize = size * FontSizePerPx;
        if (label.ShowsValue) _text.SetText(label.Text, value);
        else _text.SetText(label.Text);
        _color = c;
        bool withCoin = label.Coin && coin != null;
        FieldSpace.Show(_coin, withCoin);
        if (!withCoin)
        {
            _text.transform.localPosition = Vector3.zero;
            return;
        }
        _coin.sprite = coin;
        float iconW = size;
        float textW = _text.preferredWidth * LogicalFrame.PixelsPerUnit;
        float shift = (_coinGap + iconW) / 2f;
        _text.transform.localPosition = FieldSpace.Local(-shift, 0f);
        _coin.transform.localPosition = FieldSpace.Local(textW / 2f + _coinGap + iconW / 2f - shift, 0f);
        _coin.transform.localScale = FieldSpace.Scale(FieldIcons.Scale(size));
    }

    public void Place(float sx, float sy, float scale, float alpha, int order)
    {
        transform.localPosition = FieldSpace.Screen(sx, sy);
        transform.localScale = FieldSpace.Scale(scale);
        var c = _color;
        c.a *= alpha;
        _text.color = c;
        if (_coin.enabled) FieldSpace.Tint(_coin, _bakedTint, alpha);
        _textRenderer.sortingOrder = order;
        _coin.sortingOrder = order + 1;
    }
}
