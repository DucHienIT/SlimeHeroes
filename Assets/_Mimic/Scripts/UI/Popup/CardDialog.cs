using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

// An Encyclopedia entry as a collectible card (2026-12-16, the user's call: "make it nothing like the old Mimic"; the
// flip card was their pick). The card the player tapped in the grid flies to the middle of the screen and grows into
// the big card (Panel): its front shows the picture, a tap on it flips it over (the card squeezes to its edge and opens
// on the other face) to its back, the numbers. A swipe across it, or the round arrows on the screen's sides, deals the
// next / previous card of the page's own order (wrapping round): the card slides out tilted and the new one slides in
// from the other side, on the same face. A card not found / met yet shows its face-down side and does not flip.
public abstract class CardDialog : UiDialog
{
    [Header("Card")]
    [SerializeField] private GameObject _front;
    [SerializeField] private GameObject _back;
    // The flip mark in the card's corner: hidden on a card that cannot flip.
    [SerializeField] private GameObject _flipMark;
    // On the card: a swipe deals the next card, a tap flips it.
    [SerializeField] private SwipeArea _swipe;
    [SerializeField] private Button _prev;
    [SerializeField] private Button _next;
    // On the card: it fades as it is dealt.
    [SerializeField] private CanvasGroup _fade;
    [Header("Motion")]
    // From the grid's card to the middle.
    [SerializeField] private float _flyTime;
    // Each half of the flip (to the edge, then open).
    [SerializeField] private float _flipHalf;
    // The flip lifts the card a little.
    [SerializeField] private float _flipLift;
    // A deal: out, then in; how far it slides and how much it tilts.
    [SerializeField] private float _dealOut;
    [SerializeField] private float _dealIn;
    [SerializeField] private float _dealSlide;
    [SerializeField] private float _dealTilt;

    private readonly List<string> _ids = new List<string>(80);
    private int _index;
    private bool _showBack;
    private bool _canFlip;
    private bool _busy;
    private Vector2 _rest;
    private Sequence _motion;

    protected override void OnInit()
    {
        _rest = Panel.anchoredPosition;
        _prev.onClick.AddListener(() => Step(-1));
        _next.onClick.AddListener(() => Step(1));
        _swipe.Swiped += Step;
        _swipe.Clicked += Flip;
    }

    // ids: the entries in the page's order; index: the one tapped; from: its card in the grid (the big card flies out
    // of it), or null.
    protected void Browse(IReadOnlyList<string> ids, int index, RectTransform from)
    {
        _ids.Clear();
        for (int i = 0; i < ids.Count; i++) _ids.Add(ids[i]);
        _index = Mathf.Clamp(index, 0, _ids.Count - 1);
        bool many = _ids.Count > 1;
        _prev.gameObject.SetActive(many);
        _next.gameObject.SetActive(many);
        _showBack = false;
        Show(_ids[_index]);
        Ctx.Dialogs.Open(this);
        FlyIn(from);
    }

    private void Show(string id)
    {
        _canFlip = Fill(id);
        if (!_canFlip) _showBack = false;
        _front.SetActive(!_showBack);
        _back.SetActive(_showBack);
        _flipMark.SetActive(_canFlip);
    }

    private void Rest()
    {
        _motion?.Kill();
        Panel.DOKill();
        _busy = false;
        Panel.anchoredPosition = _rest;
        Panel.localScale = Vector3.one;
        Panel.localRotation = Quaternion.identity;
        _fade.alpha = 1f;
    }

    // The grid's card grows into the big one, from its place.
    private void FlyIn(RectTransform from)
    {
        Rest();
        if (from == null || Panel.rect.width <= 0f) return;
        var parent = (RectTransform)Panel.parent;
        Vector3 world = from.TransformPoint(from.rect.center);
        Vector2 start = (Vector2)parent.InverseTransformPoint(world) - (Vector2)Panel.localPosition + _rest;
        float scale = from.rect.width * from.lossyScale.x / (Panel.rect.width * Panel.lossyScale.x);
        Panel.anchoredPosition = start;
        Panel.localScale = Vector3.one * scale;
        _motion = DOTween.Sequence()
            .Join(Panel.DOAnchorPos(_rest, _flyTime).SetEase(Ease.OutCubic))
            .Join(Panel.DOScale(1f, _flyTime).SetEase(Ease.OutBack))
            .SetUpdate(true).SetLink(gameObject);
    }

    // The card squeezes to its edge, turns to its other face and opens again, lifted a little on the way.
    private void Flip()
    {
        if (!_canFlip || _busy) return;
        Rest();
        _busy = true;
        UiSfx.Play(UiSfx.Tab);
        _motion = DOTween.Sequence()
            .Append(Panel.DOScale(new Vector3(0f, 1f + _flipLift, 1f), _flipHalf).SetEase(Ease.InQuad))
            .AppendCallback(() =>
            {
                _showBack = !_showBack;
                _front.SetActive(!_showBack);
                _back.SetActive(_showBack);
            })
            .Append(Panel.DOScale(Vector3.one, _flipHalf).SetEase(Ease.OutQuad))
            .OnComplete(() => _busy = false)
            .SetUpdate(true).SetLink(gameObject);
    }

    // Deals the next (dir 1) or previous (-1) card: this one slides out the other way, tilted, the new one comes in.
    private void Step(int dir)
    {
        if (_ids.Count < 2 || _busy) return;
        Rest();
        _busy = true;
        _index = (_index + dir + _ids.Count) % _ids.Count;
        UiSfx.Play(UiSfx.Tab);
        var outPos = _rest + new Vector2(-dir * _dealSlide, 0f);
        var inPos = _rest + new Vector2(dir * _dealSlide, 0f);
        _motion = DOTween.Sequence()
            .Append(Panel.DOAnchorPos(outPos, _dealOut).SetEase(Ease.InQuad))
            .Join(Panel.DOLocalRotate(new Vector3(0f, 0f, dir * _dealTilt), _dealOut))
            .Join(_fade.DOFade(0f, _dealOut))
            .AppendCallback(() =>
            {
                Show(_ids[_index]);
                Panel.anchoredPosition = inPos;
                Panel.localRotation = Quaternion.Euler(0f, 0f, -dir * _dealTilt);
            })
            .Append(Panel.DOAnchorPos(_rest, _dealIn).SetEase(Ease.OutCubic))
            .Join(Panel.DOLocalRotate(Vector3.zero, _dealIn).SetEase(Ease.OutCubic))
            .Join(_fade.DOFade(1f, _dealIn))
            .OnComplete(() => _busy = false)
            .SetUpdate(true).SetLink(gameObject);
    }

    // Fills both faces for one entry; false when it is not found / met yet (the face-down card, no flip).
    protected abstract bool Fill(string id);
}
