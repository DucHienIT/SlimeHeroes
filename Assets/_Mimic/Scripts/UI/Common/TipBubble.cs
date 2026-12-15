using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// A small bubble with one line of text and an arrow to what was tapped (2026-12-14, the user's call: a tap on a reward tile of the
// Endless Dungeon names it; the name is enough for now, not the icon, title and description of a reference game's tooltip).
// It stands on the target's top, kept inside `bounds`' sides with its arrow still on the target, and closes by itself after
// _hold, on a second tap on the same target, or when the host goes inactive (the dialog closing). The Bubble is a Canvas that
// overrides sorting, as RewardBubble's: it rises above the section it stands in and over the rows around it.
public class TipBubble : MonoBehaviour
{
    [SerializeField] private RectTransform _bubble;
    // The arrow and its shadow, anchored at the bubble's foot.
    [SerializeField] private RectTransform[] _tails;
    [SerializeField] private TMP_Text _text;
    [Header("Motion")]
    [SerializeField] private float _popTime;
    [SerializeField] private float _hold;
    [Header("Place")]
    // From the target's top to the bubble's foot (the arrow's length), the least gap to the bounds' sides, and the least
    // from the arrow to the bubble's corners.
    [SerializeField] private float _gap;
    [SerializeField] private float _edge;
    [SerializeField] private float _tailEdge;

    private float[] _tailX;
    private Tween _life;
    private RectTransform _target;
    private readonly Vector3[] _corners = new Vector3[4];

    // Shows `text` over `target`; a second call for the target already named closes the bubble.
    public void Show(string text, RectTransform target, RectTransform bounds)
    {
        if (_bubble.gameObject.activeSelf && _target == target)
        {
            Hide();
            return;
        }
        if (_tailX == null)
        {
            _tailX = new float[_tails.Length];
            for (int i = 0; i < _tails.Length; i++) _tailX[i] = _tails[i].anchoredPosition.x;
        }
        _target = target;
        _text.text = text;
        _life?.Kill();
        _bubble.gameObject.SetActive(true);
        LayoutRebuilder.ForceRebuildLayoutImmediate(_bubble);
        Place(target, bounds);
        UiTween.Pop(_bubble, _popTime);
        _life = DOVirtual.DelayedCall(_hold, Hide).SetUpdate(true).SetLink(gameObject);
    }

    public void Hide()
    {
        _life?.Kill();
        DOTween.Kill(_bubble);
        _target = null;
        _bubble.gameObject.SetActive(false);
    }

    // The dialog that holds it closing leaves no bubble up for the next time it opens.
    private void OnDisable()
    {
        if (_bubble != null) Hide();
    }

    // On the target's top, clamped inside `bounds`' sides; the arrow slides to stay over the target.
    private void Place(RectTransform target, RectTransform bounds)
    {
        float scale = transform.lossyScale.x;
        float half = _bubble.rect.width * 0.5f;
        target.GetWorldCorners(_corners);
        float at = (_corners[0].x + _corners[2].x) * 0.5f;
        float top = _corners[1].y;
        float z = target.position.z;
        bounds.GetWorldCorners(_corners);
        float min = _corners[0].x + (_edge + half) * scale, max = _corners[2].x - (_edge + half) * scale;
        float x = min < max ? Mathf.Clamp(at, min, max) : (_corners[0].x + _corners[2].x) * 0.5f;
        _bubble.position = new Vector3(x, top + _gap * scale, z);
        float tail = Mathf.Clamp((at - x) / scale, -half + _tailEdge, half - _tailEdge);
        for (int i = 0; i < _tails.Length; i++)
            _tails[i].anchoredPosition = new Vector2(_tailX[i] + tail, _tails[i].anchoredPosition.y);
    }
}
