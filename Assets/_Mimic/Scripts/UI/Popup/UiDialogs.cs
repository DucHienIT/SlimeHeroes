using System;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

// The popup layer (demo #overlay): a dim backdrop and one dialog at a time. Opening a dialog while
// another is up replaces it, as the demo's modal() does. Tapping the backdrop closes it, unless it is modal.
// OpenOver is the one exception: a popup over the one that opened it (the rewards over the popup that paid them, the
// Endless Dungeon over the Modes list, Quick Patrol over Auto-Patrol), which stays in sight behind the backdrop and is
// back when the top one closes. They stack (Auto-Patrol, Quick Patrol, its rewards: 2026-12-14, the user's Figma).
public class UiDialogs : MonoBehaviour
{
    [SerializeField] private CanvasGroup _group;
    [SerializeField] private Button _backdrop;
    [Header("Dialogs")]
    [SerializeField] private ConfirmDialog _confirm;
    [SerializeField] private SettingsDialog _settings;
    [SerializeField] private LevelDialog _level;
    [SerializeField] private ChestDialog _chests;
    [SerializeField] private FoeDialog _foe;
    [SerializeField] private ItemDialog _item;
    [SerializeField] private TalentDialog _talent;
    [SerializeField] private ResumeDialog _resume;
    [SerializeField] private AfkDialog _afk;
    [SerializeField] private QuickPatrolDialog _quickPatrol;
    [SerializeField] private DailyLoginDialog _dailyLogin;
    [SerializeField] private RewardsDialog _rewards;
    [SerializeField] private ModesDialog _modes;
    [SerializeField] private TowerDialog _tower;
    [Header("Motion")]
    [SerializeField] private float _fadeTime;
    [SerializeField] private float _popScale;

    private UiDialog _current;
    private Action _onClosed;
    // The dialogs under _current (OpenOver), the lowest first, and their own callbacks.
    private readonly List<UiDialog> _under = new List<UiDialog>();
    private readonly List<Action> _underOnClosed = new List<Action>();

    public bool IsOpen => _current != null;
    public ConfirmDialog Confirm => _confirm;
    public SettingsDialog Settings => _settings;
    public LevelDialog Level => _level;
    public ChestDialog Chests => _chests;
    public FoeDialog Foe => _foe;
    public ItemDialog Item => _item;
    public TalentDialog Talent => _talent;
    public ResumeDialog Resume => _resume;
    public AfkDialog Afk => _afk;
    public QuickPatrolDialog QuickPatrol => _quickPatrol;
    public DailyLoginDialog DailyLogin => _dailyLogin;
    public RewardsDialog Rewards => _rewards;
    public ModesDialog Modes => _modes;
    public TowerDialog Tower => _tower;

    public void Init(UiContext ctx)
    {
        _backdrop.onClick.AddListener(() => { if (_current != null && !_current.Modal) _current.Dismiss(); });
        foreach (var d in All()) { d.Init(ctx); d.gameObject.SetActive(false); }
        gameObject.SetActive(false);
    }

    private UiDialog[] All() => new UiDialog[] { _confirm, _settings, _level, _chests, _foe, _item, _talent, _resume, _dailyLogin, _afk, _quickPatrol, _rewards, _modes, _tower };

    // Called by each dialog's Show once its content is filled. onClosed runs after it closes (any way).
    public void Open(UiDialog dialog, Action onClosed = null)
    {
        if (_under.Count > 0) DropUnder(dialog);
        bool fresh = _current == null;
        if (_current != null && _current != dialog) _current.gameObject.SetActive(false);
        _current = dialog;
        _onClosed = onClosed;
        gameObject.SetActive(true);
        dialog.gameObject.SetActive(true);
        // rebuild the auto-sized panel now, so the pop starts from its final size
        LayoutRebuilder.ForceRebuildLayoutImmediate(dialog.Panel);
        if (!fresh) return;
        UiSfx.Play(UiSfx.Popup);
        DOTween.Kill(_group);
        DOTween.Kill(dialog.Panel);
        _group.alpha = 0f;
        _group.DOFade(1f, _fadeTime).SetUpdate(true).SetLink(gameObject);
        dialog.Panel.localScale = Vector3.one * _popScale;
        dialog.Panel.DOScale(1f, _fadeTime).SetEase(Ease.OutBack).SetUpdate(true).SetLink(dialog.gameObject);
    }

    // Opens the dialog over the one that is up, which stays as it is behind the backdrop (moved up right under the top
    // dialog, so a tap on it goes there) and comes back when this one closes. With nothing up, a plain Open. The
    // dialog brings its own entrance: no pop here. It must come after the ones under it among Dialogs' children.
    public void OpenOver(UiDialog dialog, Action onClosed = null)
    {
        if (_current == null || _current == dialog || _under.Contains(dialog))
        {
            Open(dialog, onClosed);
            return;
        }
        _under.Add(_current);
        _underOnClosed.Add(_onClosed);
        _current = dialog;
        _onClosed = onClosed;
        PlaceBackdrop();
        dialog.gameObject.SetActive(true);
        LayoutRebuilder.ForceRebuildLayoutImmediate(dialog.Panel);
    }

    // Right under the top dialog while others are under it (they are dimmed with the menu); the first child otherwise.
    private void PlaceBackdrop()
    {
        var backdrop = _backdrop.transform;
        if (_under.Count == 0)
        {
            backdrop.SetAsFirstSibling();
            return;
        }
        int at = _current.transform.GetSiblingIndex();
        backdrop.SetSiblingIndex(backdrop.GetSiblingIndex() < at ? at - 1 : at);
    }

    public void Close()
    {
        if (_current == null) return;
        _current.gameObject.SetActive(false);
        var then = _onClosed;
        int last = _under.Count - 1;
        if (last >= 0)
        {
            // back to the dialog underneath, with its own callback
            _current = _under[last];
            _onClosed = _underOnClosed[last];
            _under.RemoveAt(last);
            _underOnClosed.RemoveAt(last);
            PlaceBackdrop();
            then?.Invoke();
            return;
        }
        _current = null;
        _onClosed = null;
        DOTween.Kill(_group);
        gameObject.SetActive(false);
        then?.Invoke();
    }

    // Leaving the menu (a run starts) drops any popup without running its callback.
    public void CloseSilently()
    {
        _onClosed = null;
        for (int i = 0; i < _underOnClosed.Count; i++) _underOnClosed[i] = null;
        while (_current != null) Close();
    }

    // Another dialog takes the place of them all: the ones underneath go (but `keep`, the one opening), their callbacks
    // dropped as Open drops one.
    private void DropUnder(UiDialog keep)
    {
        for (int i = 0; i < _under.Count; i++)
            if (_under[i] != keep) _under[i].gameObject.SetActive(false);
        _under.Clear();
        _underOnClosed.Clear();
        _backdrop.transform.SetAsFirstSibling();
    }
}
