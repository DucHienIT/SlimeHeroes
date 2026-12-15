using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// The revive offer (RunManager.ReviveOpen: the Mimic fell for the first time this run), after the user's reference
// (2026-11-10): the pack's popup box, "Revive", a countdown, the question and one button in the middle that shows a
// rewarded ad (AdsManager, placement RV_Revive; no gem button, the game has no gems). The ad watched to its reward
// revives the Mimic; the X or the countdown running out gives up, and the run ends on the game-over panel. An ad
// that did not show or was skipped leaves the offer up and the countdown running. The run stands still meanwhile
// (MimicGameManager.Frozen, Time.timeScale 0), so everything here runs on unscaled time.
public class ReviveOverlay : UiOverlay
{
    private const string Placement = "RV_Revive";

    [SerializeField] private TMP_Text _count;
    [SerializeField] private Button _watch;
    [SerializeField] private CanvasGroup _watchGroup;
    [SerializeField] private Button _close;
    // Whole seconds the offer waits before it gives up.
    [SerializeField] private int _seconds;
    // The number punches by this much, over this long, each time it ticks down.
    [SerializeField] private float _tickPunch;
    [SerializeField] private float _tickTime;

    private float _left;
    private int _shown;
    // The ad is on screen: the countdown waits for it.
    private bool _asking;

    protected override void OnInit()
    {
        _watch.onClick.AddListener(OnWatch);
        _close.onClick.AddListener(() =>
        {
            UiSfx.Play(UiSfx.Tap);
            GiveUp();
        });
    }

    // Shown as the offer opens: the countdown starts over.
    public void Open()
    {
        _left = _seconds;
        _shown = -1;
        _asking = false;
        Taps(true);
        SetVisible(true);
        ShowCount();
    }

    private void Update()
    {
        if (_asking) return;
        _left -= Time.unscaledDeltaTime;
        if (_left <= 0f)
        {
            GiveUp();
            return;
        }
        ShowCount();
    }

    private void ShowCount()
    {
        int n = Mathf.Max(0, Mathf.CeilToInt(_left));
        if (n == _shown) return;
        bool tick = _shown >= 0;
        _shown = n;
        _count.text = n.ToString();
        if (!tick) return;
        var t = _count.transform;
        t.DOKill();
        t.localScale = Vector3.one;
        t.DOPunchScale(Vector3.one * _tickPunch, _tickTime, 4, 0.5f).SetUpdate(true).SetLink(gameObject);
    }

    private void OnWatch()
    {
        if (_asking) return;
        UiSfx.Play(UiSfx.Tap);
        var ads = AdsManager.Instance;
        if (ads == null)
        {
            NoAd();
            return;
        }
        _asking = true;
        Taps(false);
        ads.ShowRewardedAd(OnEarned, OnRefused, Placement);
    }

    private void OnEarned()
    {
        _asking = false;
        if (!Ctx.Run.ReviveOpen) return;
        UiSfx.Play(UiSfx.Upgrade);
        Ctx.Game.Revive();
    }

    private void OnRefused()
    {
        _asking = false;
        if (!Ctx.Run.ReviveOpen) return;
        Taps(true);
        NoAd();
    }

    private void NoAd() => Ctx.Toast.Show("No video right now, try again", true);

    private void GiveUp()
    {
        if (_asking || !Ctx.Run.ReviveOpen) return;
        Ctx.Game.DeclineRevive();
    }

    private void Taps(bool on)
    {
        _watchGroup.interactable = on;
        _watchGroup.blocksRaycasts = on;
        _close.interactable = on;
    }
}
