using TMPro;
using UnityEngine;

// What the slime says, in a bubble over its top (demo: G.say + R.bubble). Hidden under a banner. It goes down with the
// slime's top for the fight (BellyFrame.HeroTopDrop: logical px, the HUD canvas's units).
public class HudSpeech : MonoBehaviour
{
    [SerializeField] private RectTransform _bubble;
    [SerializeField] private CanvasGroup _group;
    [SerializeField] private TMP_Text _text;
    [SerializeField] private float _padding;
    [SerializeField] private float _life;

    private float _left;
    private Vector2 _at;

    private void Awake()
    {
        _at = _bubble.anchoredPosition;
        _bubble.gameObject.SetActive(false);
    }

    public void Say(string line)
    {
        _text.text = line;
        _bubble.sizeDelta = new Vector2(_text.GetPreferredValues(line).x + _padding, _bubble.sizeDelta.y);
        _left = _life;
    }

    public void Tick(float dt, bool hidden, float drop)
    {
        _left -= dt;
        bool show = _left > 0f && !hidden;
        if (_bubble.gameObject.activeSelf != show) _bubble.gameObject.SetActive(show);
        if (!show) return;
        _group.alpha = Mathf.Min(1f, _left * 4f);
        _bubble.anchoredPosition = new Vector2(_at.x, _at.y - drop);
    }
}
