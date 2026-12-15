using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Talents tab, the old menu's draw page: one card per talent in the order the draw path first reaches
// it (so the grid reads as the unlock path), and the DRAW button that buys the next card of the path.
// DRAW X10 buys the next ten at once; it shows only while the wallet covers all ten (and ten are left),
// and DRAW then moves aside to sit beside it, at its width.
// The page keeps showing the state from before a draw until the reveal closes, so the grid never
// tells the result before the reveal does.
public class TalentPage : MenuPage
{
    private const int TenDraws = 10;

    [SerializeField] private TalentCard _cardTemplate;
    // The card grid scrolls once the talents outgrow the space between the header and DRAW.
    [SerializeField] private ScrollRect _scroll;
    [SerializeField] private Button _draw;
    [SerializeField] private Image _drawBg;
    [SerializeField] private TMP_Text _drawLabel;
    [SerializeField] private GameObject _cost;
    [SerializeField] private TMP_Text _costText;
    [SerializeField] private GameObject _badge;
    // Authored where it sits beside DRAW; DRAW takes the mirror place and the same width while it shows.
    [SerializeField] private Button _drawTen;
    [SerializeField] private TMP_Text _drawTenCost;
    [SerializeField] private TalentReveal _reveal;
    [Header("Look")]
    [SerializeField] private Sprite _drawSprite;
    [SerializeField] private Sprite _maxedSprite;
    [SerializeField] private Color _drawLabelColor;
    [SerializeField] private Color _maxedLabelColor;
    [SerializeField] private Color _costAffordable;
    [SerializeField] private Color _costShort;
    [SerializeField] private float _shakeAngle;
    [SerializeField] private float _shakeTime;
    [SerializeField] private float _scrollToTime;

    private UiRows<TalentCard> _cards;
    // The talents in card order: the order the draw path first reaches them.
    private readonly List<TalentDef> _order = new List<TalentDef>();
    private bool _holding;
    // The talents the last draw gave, punched once its reveal closes.
    private readonly List<string> _drawnIds = new List<string>(TenDraws);
    private readonly List<TalentDraw> _ten = new List<TalentDraw>(TenDraws);
    private readonly List<TalentReveal.Card> _tenCards = new List<TalentReveal.Card>(TenDraws);
    // DRAW's own place and width, for when X10 is hidden.
    private Vector2 _drawSoloPos;
    private float _drawSoloWidth;

    // DRAW, for the first-run guide's hand.
    public RectTransform DrawButton => (RectTransform)_draw.transform;

    protected override void OnInit()
    {
        _cards = new UiRows<TalentCard>(_cardTemplate);
        _draw.onClick.AddListener(OnDraw);
        _drawTen.onClick.AddListener(OnDrawTen);
        _drawSoloPos = DrawButton.anchoredPosition;
        _drawSoloWidth = DrawButton.sizeDelta.x;
        var data = Ctx.Data;
        foreach (var id in data.TalentPath)
        {
            int t = data.TalentIndex(id);
            if (t >= 0 && !_order.Contains(data.Talents[t])) _order.Add(data.Talents[t]);
        }
    }

    protected override void OnShown()
    {
        // whatever a reveal left behind, coming back shows the truth
        _holding = false;
    }

    private void OnDisable() => _holding = false;

    public override void Refresh()
    {
        if (_holding) return;
        var talents = Ctx.Talents;
        for (int i = 0; i < _order.Count; i++)
        {
            var d = _order[i];
            _cards.Get(i).Set(Ctx.Icons.Get("talent", d.Id), d.Name, Ctx.Palette.Grade(d.Grade), talents.LevelOf(d.Id), d.Max,
                () => { UiSfx.Play(UiSfx.Tap); Ctx.Dialogs.Talent.Show(d); });
        }
        _cards.Trim(_order.Count);

        var next = talents.NextDraw();
        bool affordable = next.IsValid && Ctx.Coins.Coins >= next.Cost;
        _badge.SetActive(affordable);
        _draw.interactable = next.IsValid;
        _drawBg.sprite = next.IsValid ? _drawSprite : _maxedSprite;
        _drawLabel.color = next.IsValid ? _drawLabelColor : _maxedLabelColor;
        _drawLabel.text = next.IsValid ? "DRAW" : "ALL DRAWN";
        _cost.SetActive(next.IsValid);
        if (next.IsValid)
        {
            _costText.text = UiFormat.N(next.Cost);
            _costText.color = affordable ? _costAffordable : _costShort;
        }
        RefreshTen();
    }

    private void RefreshTen()
    {
        Ctx.Talents.NextDraws(TenDraws, _ten);
        int cost = TalentManager.TotalCost(_ten);
        bool shown = _ten.Count == TenDraws && Ctx.Coins.Coins >= cost;
        _drawTen.gameObject.SetActive(shown);
        if (shown) _drawTenCost.text = UiFormat.N(cost);

        var draw = DrawButton;
        var ten = (RectTransform)_drawTen.transform;
        draw.anchoredPosition = shown ? new Vector2(-ten.anchoredPosition.x, _drawSoloPos.y) : _drawSoloPos;
        draw.sizeDelta = new Vector2(shown ? ten.sizeDelta.x : _drawSoloWidth, draw.sizeDelta.y);
    }

    protected override void Cascade(List<Transform> into) => _cards.AddShown(into);

    private void OnDraw()
    {
        var next = Ctx.Talents.NextDraw();
        if (!next.IsValid) return;
        if (Ctx.Coins.Coins < next.Cost)
        {
            UiSfx.Play(UiSfx.Denied);
            Shake();
            Ctx.Toast.Show("Not enough coins - you need " + UiFormat.Hi(UiFormat.N(next.Cost)), true);
            return;
        }
        // held before the draw: committing it raises TalentManager.Changed straight into Refresh
        _holding = true;
        if (!Ctx.Talents.TryDraw(out var drawn))
        {
            _holding = false;
            Refresh();
            return;
        }
        _drawnIds.Clear();
        _drawnIds.Add(drawn.Id);
        _reveal.Play(RevealCard(drawn), OnRevealClosed);
    }

    // Shown only while affordable, so a tap that fails is a wallet that changed under it: the page just catches up.
    private void OnDrawTen()
    {
        _holding = true;
        if (!Ctx.Talents.TryDrawMany(TenDraws, _ten))
        {
            _holding = false;
            UiSfx.Play(UiSfx.Denied);
            Refresh();
            return;
        }
        _drawnIds.Clear();
        _tenCards.Clear();
        for (int i = 0; i < _ten.Count; i++)
        {
            if (!_drawnIds.Contains(_ten[i].Id)) _drawnIds.Add(_ten[i].Id);
            _tenCards.Add(RevealCard(_ten[i]));
        }
        _reveal.PlayMany(_tenCards, OnRevealClosed);
    }

    private TalentReveal.Card RevealCard(TalentDraw drawn)
    {
        var d = Ctx.Data.Talents[Ctx.Data.TalentIndex(drawn.Id)];
        return new TalentReveal.Card
        {
            Icon = Ctx.Icons.Get("talent", d.Id),
            Name = d.Name,
            Grade = Ctx.Palette.Grade(d.Grade),
            From = drawn.Level - 1,
            To = drawn.Level,
            Max = d.Max,
            Effect = d.Name + ": " + UiFormat.Talent(d, drawn.Level),
        };
    }

    // Every drawn card punches; the grid scrolls to the deepest one, where a newly found talent turns up.
    private void OnRevealClosed()
    {
        _holding = false;
        Refresh();
        TalentCard deepest = null;
        for (int slot = 0; slot < _order.Count; slot++)
        {
            if (!_drawnIds.Contains(_order[slot].Id)) continue;
            deepest = _cards.Get(slot);
            deepest.Punch();
        }
        if (deepest != null) ScrollTo((RectTransform)deepest.transform);
    }

    // Brings a card to the middle of the grid's view (as far as the grid goes), so the punch is seen.
    private void ScrollTo(RectTransform card)
    {
        Canvas.ForceUpdateCanvases();
        var content = _scroll.content;
        var view = _scroll.viewport.rect;
        float overflow = content.rect.height - view.height;
        if (overflow <= 0f) return;
        // the content's pivot is its top edge: a card's local y is minus its depth into the grid
        float depth = -content.InverseTransformPoint(card.TransformPoint(card.rect.center)).y;
        float top = Mathf.Clamp(depth - view.height * 0.5f, 0f, overflow);
        _scroll.StopMovement();
        DOTween.Kill(_scroll);
        _scroll.DOVerticalNormalizedPos(1f - top / overflow, _scrollToTime).SetEase(Ease.OutCubic).SetUpdate(true)
            .SetLink(_scroll.gameObject);
    }

    private void Shake()
    {
        var t = _draw.transform;
        DOTween.Kill(t);
        t.localRotation = Quaternion.identity;
        t.DOShakeRotation(_shakeTime, new Vector3(0f, 0f, _shakeAngle), 12, 90f).SetUpdate(true).SetLink(_draw.gameObject);
    }
}
