using TMPro;
using UnityEngine;
using UnityEngine.UI;

// One toast pill (demo: G.toasts drawn in R.drawTexts).
public class HudToast : MonoBehaviour
{
    [SerializeField] private RectTransform _rect;
    [SerializeField] private CanvasGroup _group;
    [SerializeField] private Image _frame;
    [SerializeField] private TMP_Text _text;
    [SerializeField] private float _padding;
    [SerializeField] private float _frameAlpha;

    public float Life { get; private set; }
    public float Max { get; private set; }
    public bool Alive => Life > 0f;

    public void Show(string text, Color color, float life)
    {
        gameObject.SetActive(true);
        _text.text = text;
        _text.color = color;
        var c = color;
        c.a = _frameAlpha;
        _frame.color = c;
        _rect.sizeDelta = new Vector2(_text.GetPreferredValues(text).x + _padding, _rect.sizeDelta.y);
        Life = Max = life;
    }

    // Fade in fast, fade out over the last half second, sit at row y.
    public void Tick(float dt, float y)
    {
        Life -= dt;
        if (Life <= 0f) { gameObject.SetActive(false); return; }
        _group.alpha = Mathf.Min(1f, Life * 2f, (Max - Life) * 6f);
        _rect.anchoredPosition = new Vector2(0f, -y);
    }
}
