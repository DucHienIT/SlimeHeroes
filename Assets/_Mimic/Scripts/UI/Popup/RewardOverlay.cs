using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// After a wave (demo #reward), laid out as the pack's Play_Choice_Skill: the cards side by side, a tap on
// one takes it (no select-then-confirm: the user's call); REROLL shows another set while rerolls last.
// Once the free ones (the Extra Reroll talent) are spent, REROLL wears the video badge instead of the dice and a tap
// shows a rewarded ad (AdsManager, placement RV_Reroll; the user's call, 2026-12-03): watched to its reward, a new set
// (RunManager.AdReroll; Rules.Reward.AdRerolls a run, the GD's sheet, 2026-12-14, its label counting those left); an ad
// that did not show or was skipped leaves it, with the toast. Never in the first-run guide's run.
// GET ALL beside REROLL (the user's call, 2026-12-11; RunManager.TakeAllOffered, Rules.Reward.AdTakeAlls a run): a rewarded
// ad (placement RV_GetAll), watched to its reward, takes every card of the set (RunManager.AdTakeAll), each item flying in
// from its own card; an ad that did not show or was skipped leaves it, with the toast. With both up they stand side by side
// under the eye (_pairX); one alone stands in the middle. Never in the first-run guide's run.
// A new set (the overlay showing, a reroll) is dealt: the cards pop in one after another. A picked item card's item
// flies into the tray (or the belly) out of the card's picture as the overlay goes (ItemInstance.StartFromCard).
// The eye beside REROLL (Route Raid's peek, the user's call, 2026-11-12): while it is held the dim and the cards fade
// away, so the belly and the field can be looked over before picking; the eye itself stays (its own CanvasGroup
// ignores the overlay's). Nothing can be tapped meanwhile: the dim still takes the taps, the cards are off.
public class RewardOverlay : UiOverlay
{
    private const string Placement = "RV_Reroll";
    private const string TakeAllPlacement = "RV_GetAll";

    [SerializeField] private TMP_Text _sub;
    [SerializeField] private RewardCardView[] _cards;
    [SerializeField] private Button _reroll;
    [SerializeField] private TMP_Text _rerollLabel;
    // REROLL's icon: the dice for a free reroll, the video badge for one paid with a rewarded ad.
    [SerializeField] private GameObject _rerollDice;
    [SerializeField] private GameObject _rerollAd;
    // GET ALL: always for an ad (its video badge is on the prefab).
    [SerializeField] private Button _takeAll;
    // REROLL and GET ALL side by side: each this far off the middle.
    [SerializeField] private float _pairX;
    // centre-to-centre distance of the cards (they overlap a little, as the pack's flags do)
    [SerializeField] private float _cardStep;
    [SerializeField] private PeekButton _peek;
    // A Tower climb's picks as numbered circles (PickDots); off the Tower the row is hidden. Optional: with none on the prefab
    // the line under the title says "Pick 2 of 3".
    [SerializeField] private PickDots _dots;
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
    // Unscaled time before which a card takes no tap (a Tower draft's next set was just dealt).
    private float _tapFrom;
    // An ad (REROLL's, GET ALL's) is on screen: neither takes a tap.
    private bool _asking;
    // GET ALL: where each card's picture is (logical px) and its longer side, for its item's flight (AdTakeAll).
    private float[] _fromX, _fromY, _fromBox;

    // For the first-run guide: the card views (those dealt are active), and whether the dealing is over.
    public int CardSlots => _cards.Length;
    public RectTransform Card(int i) => (RectTransform)_cards[i].transform;
    public float DealTime => _dealDelay + _dealStep * Mathf.Max(0, _cards.Length - 1) + _dealTime;

    private void OnDisable()
    {
        _dealt = -1;
        _asking = false;
        _reroll.interactable = true;
        _takeAll.interactable = true;
        DOTween.Kill(Group);
        Group.interactable = true;
    }

    // the cards are dealt with their own sound (Refresh)
    protected override string OpenSfx => null;

    protected override void OnInit()
    {
        _peek.Held += Peek;
        _reroll.onClick.AddListener(OnReroll);
        _takeAll.onClick.AddListener(OnTakeAll);
        _fromX = new float[_cards.Length];
        _fromY = new float[_cards.Length];
        _fromBox = new float[_cards.Length];
    }

    // A free reroll at once (the new cards are dealt with their own sound, Refresh); else the ad first.
    private void OnReroll()
    {
        if (_asking) return;
        var run = Ctx.Run;
        if (run.Rerolls > 0)
        {
            Ctx.Game.Reroll();
            return;
        }
        if (!run.AdRerollOffered) return;
        UiSfx.Play(UiSfx.Tap);
        var ads = AdsManager.Instance;
        if (ads == null)
        {
            NoAd();
            return;
        }
        Ask(true);
        ads.ShowRewardedAd(OnAdEarned, OnAdRefused, Placement);
    }

    // Exactly one of the two comes back, maybe inside the call (AdsManager).
    private void OnAdEarned()
    {
        Ask(false);
        Ctx.Game.AdReroll();
    }

    private void OnAdRefused()
    {
        Ask(false);
        if (Visible) NoAd();
    }

    private void OnTakeAll()
    {
        if (_asking || !Ctx.Run.TakeAllOffered) return;
        UiSfx.Play(UiSfx.Tap);
        var ads = AdsManager.Instance;
        if (ads == null)
        {
            NoAd();
            return;
        }
        Ask(true);
        ads.ShowRewardedAd(OnTakeAllEarned, OnTakeAllRefused, TakeAllPlacement);
    }

    // Every item card's item flies in from its own card's picture, as a tapped card's does.
    private void OnTakeAllEarned()
    {
        Ask(false);
        int n = Mathf.Min(Ctx.Run.Rewards.Count, _cards.Length);
        for (int i = 0; i < n; i++)
        {
            _fromBox[i] = Picture(_cards[i], out Vector2 from);
            _fromX[i] = from.x;
            _fromY[i] = from.y;
        }
        if (Ctx.Game.AdTakeAll(_fromX, _fromY, _fromBox)) UiSfx.Play(UiSfx.Upgrade);
    }

    private void OnTakeAllRefused()
    {
        Ask(false);
        if (Visible) NoAd();
    }

    // While an ad is on screen neither button takes a tap.
    private void Ask(bool on)
    {
        _asking = on;
        _reroll.interactable = !on;
        _takeAll.interactable = !on;
    }

    private void NoAd() => Ctx.Toast.Show("No video right now, try again", true);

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
        // On a Tower draft the circles say which pick this is and how many there are, in the line's place; without them the line does.
        _sub.text = run.IsTower
            ? _dots != null ? "" : "Pick " + (run.Picks - run.PicksLeft + 1) + " of " + run.Picks + " for floor " + run.Floor
            : "Wave " + run.Wave + " cleared! +" + grow + (grow == 1 ? " belly cell, +" : " belly cells, +")
                + UiFormat.Pct(rules.Combat.WaveHealFrac) + " HP";
        if (_dots != null)
        {
            _dots.gameObject.SetActive(run.IsTower);
            if (run.IsTower) _dots.Set(run.Picks, run.Picks - run.PicksLeft + 1);
        }
        bool free = run.Rerolls > 0;
        bool ad = !free && run.AdRerollOffered && !TutorialRuntime.LocksRunButtons;
        _reroll.gameObject.SetActive(free || ad);
        _rerollDice.SetActive(!ad);
        _rerollAd.SetActive(ad);
        // the rerolls left: the free ones while they last, then those of the run's ads
        _rerollLabel.text = "Reroll (" + (free ? run.Rerolls : run.AdRerolls) + ")";
        bool all = run.TakeAllOffered && !TutorialRuntime.LocksRunButtons;
        _takeAll.gameObject.SetActive(all);
        bool pair = all && (free || ad);
        SetX(_reroll, pair ? -_pairX : 0f);
        SetX(_takeAll, pair ? _pairX : 0f);
        var cards = run.Rewards;
        int n = Mathf.Min(cards.Count, _cards.Length);
        int set = run.DealCount;
        bool deal = set != _dealt;
        _dealt = set;
        if (deal) UiSfx.Play(UiSfx.Deal);
        // A Tower pick deals the next set at once (a chapter run's leaves the overlay): a quick second tap on the same spot would take a
        // card of the new set unseen. Taps wait until the first card has landed.
        if (deal && run.IsTower) _tapFrom = Time.unscaledTime + _dealDelay + _dealTime;
        for (int i = 0; i < _cards.Length; i++)
        {
            var view = _cards[i];
            view.gameObject.SetActive(i < n);
            if (i >= n) continue;
            int index = i;
            var rt = (RectTransform)view.transform;
            rt.anchoredPosition = new Vector2((i - (n - 1) / 2f) * _cardStep, rt.anchoredPosition.y);
            view.Set(Ctx, cards[i], () =>
            {
                if (Time.unscaledTime < _tapFrom) return;
                UiSfx.Play(UiSfx.Upgrade);
                float box = Picture(view, out Vector2 from);
                Ctx.Game.PickReward(index, from, box);
            });
            if (deal) UiTween.Pop(view.Body, _dealTime, _dealDelay + i * _dealStep);
        }
    }

    private static void SetX(Component c, float x)
    {
        var rt = (RectTransform)c.transform;
        rt.anchoredPosition = new Vector2(x, rt.anchoredPosition.y);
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
