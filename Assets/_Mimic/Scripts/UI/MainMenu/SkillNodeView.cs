using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

// One node of the skill tree, and the big copy on the picked skill's card: its skill's icon on a frame coloured by its
// state (locked, the next to unlock, unlocked), a lock or a check in its corner, and a glowing ring when it is the one
// picked. The next node to unlock breathes, so the eye finds it.
public class SkillNodeView : MonoBehaviour
{
    // None on the card's copy.
    [SerializeField] private Button _button;
    [SerializeField] private Image _fill;
    [SerializeField] private Image _icon;
    [SerializeField] private GameObject _lock;
    [SerializeField] private GameObject _check;
    [SerializeField] private GameObject _pick;
    [Header("Look")]
    [SerializeField] private Color _fillLocked;
    [SerializeField] private Color _fillOpen;
    [SerializeField] private Color _fillDone;
    // A locked node's icon is dimmed.
    [SerializeField] private Color _iconLocked;
    [SerializeField] private Color _iconLit;
    // The next node's breath: up to this scale and back, over this long each way.
    [SerializeField] private float _breathScale;
    [SerializeField] private float _breathTime;

    private Action _onTap;
    private Tween _breath;

    public RectTransform Rect => (RectTransform)transform;

    private void Awake()
    {
        if (_button != null) _button.onClick.AddListener(() => _onTap?.Invoke());
    }

    public void Set(UiContext ctx, TreeSkillDef skill, SkillTreeManager.State state, bool picked, Action onTap)
    {
        _icon.sprite = skill != null ? ctx.Art.Skill(skill.Id) : null;
        _icon.color = state == SkillTreeManager.State.Locked ? _iconLocked : _iconLit;
        _fill.color = state == SkillTreeManager.State.Done ? _fillDone : state == SkillTreeManager.State.Open ? _fillOpen : _fillLocked;
        _lock.SetActive(state == SkillTreeManager.State.Locked);
        _check.SetActive(state == SkillTreeManager.State.Done);
        _pick.SetActive(picked);
        _onTap = onTap;
        Breathe(state == SkillTreeManager.State.Open && _breathScale > 1f && isActiveAndEnabled);
    }

    private void Breathe(bool on)
    {
        bool running = _breath != null && _breath.IsActive();
        if (on == running) return;
        if (!on)
        {
            _breath.Kill();
            _breath = null;
            transform.localScale = Vector3.one;
            return;
        }
        transform.localScale = Vector3.one;
        _breath = transform.DOScale(_breathScale, _breathTime).SetLoops(-1, LoopType.Yoyo).SetEase(Ease.InOutSine)
            .SetUpdate(true).SetLink(gameObject);
    }

    // A pop (UiTween.Pop) kills the breath with every tween on the transform: it starts again on the next Set.
    private void OnDisable()
    {
        if (_breath != null) _breath.Kill();
        _breath = null;
        transform.localScale = Vector3.one;
    }
}
