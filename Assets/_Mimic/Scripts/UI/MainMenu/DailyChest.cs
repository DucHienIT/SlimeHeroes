using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// One chest on the daily point track (DailyTrack): its art by state (bobbing while it can open, a check once opened)
// standing on the bar, centred on it (2026-12-11, the user's call, after a reference's milestone track), and the points
// it opens at under it. The art is the button: a ready chest opens, a locked one shows what it holds.
public class DailyChest : MonoBehaviour
{
    [SerializeField] private Image _art;
    [SerializeField] private UiLoop _bob;
    [SerializeField] private Button _button;
    [SerializeField] private GameObject _check;
    [SerializeField] private TMP_Text _points;
    [Header("Look")]
    [SerializeField] private Sprite _lockArt;
    [SerializeField] private Sprite _readyArt;
    [SerializeField] private Sprite _openArt;
    [SerializeField] private Color _reachedLabel;
    [SerializeField] private Color _otherLabel;

    private Action _onTap;

    // The art's top edge, where its pivot is: what a bubble stands on.
    public RectTransform Top => (RectTransform)_art.transform;

    private void Awake() => _button.onClick.AddListener(() => _onTap?.Invoke());

    // at: the chest's place along the track, 0..1.
    public void Set(ChestState state, int points, float at, Action onTap)
    {
        var rt = (RectTransform)transform;
        rt.anchorMin = new Vector2(at, rt.anchorMin.y);
        rt.anchorMax = new Vector2(at, rt.anchorMax.y);
        bool ready = state == ChestState.Ready;
        _art.sprite = ready ? _readyArt : state == ChestState.Opened ? _openArt : _lockArt;
        _check.SetActive(state == ChestState.Opened);
        _points.text = UiFormat.N(points);
        _points.color = state == ChestState.Locked ? _otherLabel : _reachedLabel;
        _bob.Play(ready);
        _onTap = onTap;
    }
}
