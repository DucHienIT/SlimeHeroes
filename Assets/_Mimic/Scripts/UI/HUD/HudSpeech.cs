using TMPro;
using UnityEngine;

// What the Mimic says, in a bubble over its mouth (demo: G.say + R.bubble). Hidden under a banner.
public class HudSpeech : MonoBehaviour
{
    [SerializeField] private RectTransform _bubble;
    [SerializeField] private CanvasGroup _group;
    [SerializeField] private TMP_Text _text;
    [SerializeField] private float _padding;
    [SerializeField] private float _life;

    private float _left;

    private void Awake() => _bubble.gameObject.SetActive(false);

    public void Say(string line)
    {
        _text.text = line;
        _bubble.sizeDelta = new Vector2(_text.GetPreferredValues(line).x + _padding, _bubble.sizeDelta.y);
        _left = _life;
    }

    public void Tick(float dt, bool hidden)
    {
        _left -= dt;
        bool show = _left > 0f && !hidden;
        if (_bubble.gameObject.activeSelf != show) _bubble.gameObject.SetActive(show);
        if (show) _group.alpha = Mathf.Min(1f, _left * 4f);
    }
}
