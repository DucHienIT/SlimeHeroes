using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// One daily quest card (demo .qcard): icon, goal, progress bar, and the claim button (the quest's coins and points;
// CLAIM over them when ready, a check once claimed). A ready card glows gold, a claimed one is faded.
public class QuestRow : MonoBehaviour
{
    [SerializeField] private CanvasGroup _group;
    [SerializeField] private Image _frame;
    [SerializeField] private GameObject _glow;
    [SerializeField] private Image _icon;
    [SerializeField] private TMP_Text _desc;
    [SerializeField] private UiBar _bar;
    [SerializeField] private TMP_Text _barText;
    [SerializeField] private Button _claim;
    [SerializeField] private Image _claimBg;
    [SerializeField] private TMP_Text _claimKicker;
    // The rewards line: coin + coins, medal + points.
    [SerializeField] private GameObject _claimRewards;
    [SerializeField] private GameObject _claimCoinGroup;
    [SerializeField] private TMP_Text _claimCoins;
    [SerializeField] private TMP_Text _claimPoints;
    [SerializeField] private GameObject _claimCheck;
    [SerializeField] private UiLoop _claimPulse;
    [Header("Look")]
    [SerializeField] private Sprite _readySprite;
    [SerializeField] private Sprite _runningSprite;
    [SerializeField] private Sprite _doneSprite;
    [SerializeField] private Color _readyLabel;
    [SerializeField] private Color _otherLabel;
    [SerializeField] private Color _frameReady;
    [SerializeField] private Color _frameOther;
    [SerializeField] private float _doneAlpha;

    private Action<QuestRow> _onClaim;

    // Where the claimed coins burst from.
    public RectTransform BurstAnchor => (RectTransform)_claim.transform;

    private void Awake() => _claim.onClick.AddListener(() => _onClaim?.Invoke(this));

    public void Set(DailyQuestDef q, int progress, QuestState state, Action<QuestRow> onClaim)
    {
        bool ready = state == QuestState.Ready, done = state == QuestState.Done;
        _icon.sprite = q.Icon;
        _desc.text = q.Desc;
        _bar.Set(q.Goal > 0 ? (float)progress / q.Goal : 0f);
        _barText.text = UiFormat.N(progress) + "/" + UiFormat.N(q.Goal);
        _group.alpha = done ? _doneAlpha : 1f;
        _frame.color = ready ? _frameReady : _frameOther;
        _glow.SetActive(ready);

        _claim.interactable = ready;
        _claimBg.sprite = ready ? _readySprite : done ? _doneSprite : _runningSprite;
        _claimKicker.gameObject.SetActive(ready);
        _claimRewards.SetActive(!done);
        _claimCheck.SetActive(done);
        var label = ready ? _readyLabel : _otherLabel;
        _claimCoinGroup.SetActive(q.Coins > 0);
        _claimCoins.color = label;
        _claimCoins.text = UiFormat.N(q.Coins);
        _claimPoints.color = label;
        _claimPoints.text = UiFormat.N(q.Points);
        _claimPulse.Play(ready);
        _onClaim = onClaim;
    }
}
