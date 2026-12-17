using DG.Tweening;
using TMPro;
using UnityEngine;

// After a wave (demo #reward), a basic popup since 2026-12-16 (the user's call: new UI, new UX; it was the pack's
// Play_Choice_Skill, three flags side by side), with no box since 2026-12-17 (the user's call): the title, what the
// wave gave on a dark pill, then the cards as wide rows one under the other (a vertical layout: the rows dealt show)
// on the dim, a tap on one takes it (no select-then-confirm: the user's call).
// A new set (the overlay showing) is dealt: the cards pop in one after another. A picked item card's item
// flies onto the shelf under the belly out of the card's picture as the overlay goes (ItemInstance.StartFromCard).
// The eye (Route Raid's peek, the user's call, 2026-11-12): while it is held the dim and the cards fade
// away, so the belly and the field can be looked over before picking; the eye itself stays (its own CanvasGroup
// ignores the overlay's). Nothing can be tapped meanwhile: the dim still takes the taps, the cards are off.
public class RewardOverlay : UiOverlay
{
    [SerializeField] private TMP_Text _sub;
    [SerializeField] private RewardCardView[] _cards;
    [SerializeField] private PeekButton _peek;
    // The fade out and back while the eye is held.
    [SerializeField] private float _peekFade;
    // A FrameRect's frame (UIRoot/ToastFrame): its top centre is the logical frame's, so a point (x, y) in it is the
    // logical point (360 + x, -y). A picked item card's item flies into its place from where the card's picture is.
    [SerializeField] private RectTransform _frame;
    [Header("Motion")]
    [SerializeField] private float _dealDelay;
    [SerializeField] private float _dealStep;
    [SerializeField] private float _dealTime;

    private readonly Vector3[] _corners = new Vector3[4];

    // The set last dealt (RunManager.DealCount); -1 after the overlay hides.
    private int _dealt = -1;

    // For the first-run guide: the card views (those dealt are active), and whether the dealing is over.
    public int CardSlots => _cards.Length;
    public RectTransform Card(int i) => (RectTransform)_cards[i].transform;
    public float DealTime => _dealDelay + _dealStep * Mathf.Max(0, _cards.Length - 1) + _dealTime;

    private void OnDisable()
    {
        _dealt = -1;
        DOTween.Kill(Group);
        Group.interactable = true;
    }

    // the cards are dealt with their own sound (Refresh)
    protected override string OpenSfx => null;

    protected override void OnInit()
    {
        _peek.Held += Peek;
    }

    private void Peek(bool held)
    {
        if (!Visible) return;
        DOTween.Kill(Group);
        Group.interactable = !held;
        Group.DOFade(held ? 0f : 1f, _peekFade).SetUpdate(true).SetLink(gameObject);
    }

    public void Refresh()
    {
        var run = Ctx.Run;
        var rules = Ctx.Data.Rules;
        int grow = rules.Mimic.GrowPerWave;
        _sub.text = "Wave " + run.Wave + " cleared! +" + grow + (grow == 1 ? " belly cell, +" : " belly cells, +")
            + UiFormat.Pct(rules.Combat.WaveHealFrac) + " HP";
        var cards = run.Rewards;
        int n = Mathf.Min(cards.Count, _cards.Length);
        int set = run.DealCount;
        bool deal = set != _dealt;
        _dealt = set;
        if (deal) UiSfx.Play(UiSfx.Deal);
        for (int i = 0; i < _cards.Length; i++)
        {
            var view = _cards[i];
            view.gameObject.SetActive(i < n);
            if (i >= n) continue;
            int index = i;
            view.Set(Ctx, cards[i], () =>
            {
                UiSfx.Play(UiSfx.Upgrade);
                float box = Picture(view, out Vector2 from);
                Ctx.Game.PickReward(index, from, box);
            });
            if (deal) UiTween.Pop(view.Body, _dealTime, _dealDelay + i * _dealStep);
        }
    }

    // The card's picture as it shows now (the press shrinks the card): its centre, logical px, and its longer side.
    private float Picture(RewardCardView view, out Vector2 centre)
    {
        view.Icon.GetWorldCorners(_corners);
        Vector2 a = _frame.InverseTransformPoint(_corners[0]), b = _frame.InverseTransformPoint(_corners[2]);
        centre = new Vector2(LogicalFrame.Width / 2f + (a.x + b.x) / 2f, -(a.y + b.y) / 2f);
        return Mathf.Max(Mathf.Abs(b.x - a.x), Mathf.Abs(b.y - a.y));
    }
}
