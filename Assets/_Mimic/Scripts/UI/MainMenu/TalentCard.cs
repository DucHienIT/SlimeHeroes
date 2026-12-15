using System;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// One card of the Talents grid (the old menu's TalentCard): a talent not drawn yet lies face down and
// takes no taps, since showing it would give away the draw order. A drawn one wears its grade on the
// frame, its icon, name and level badge, and opens its details.
public class TalentCard : MonoBehaviour
{
    [SerializeField] private Button _button;
    [SerializeField] private Image _fill;
    [SerializeField] private Image _frame;
    [SerializeField] private GameObject _faceDown;
    [SerializeField] private GameObject _face;
    [SerializeField] private Image _icon;
    [SerializeField] private TMP_Text _name;
    [SerializeField] private GameObject _levelBadge;
    [SerializeField] private Image _levelBg;
    [SerializeField] private TMP_Text _level;
    [Header("Look")]
    [SerializeField] private Color _fillOwned;
    [SerializeField] private Color _fillFaceDown;
    [SerializeField] private Color _frameFaceDown;
    [SerializeField] private Sprite _levelSprite;
    [SerializeField] private Sprite _maxSprite;
    [SerializeField] private Color _levelLabel;
    [SerializeField] private Color _maxLabel;
    [SerializeField] private float _punchScale;
    [SerializeField] private float _punchTime;

    private Action _onClick;

    private void Awake() => _button.onClick.AddListener(() => _onClick?.Invoke());

    public void Set(Sprite icon, string name, Color gradeColor, int level, int max, Action onClick)
    {
        bool owned = level > 0;
        _faceDown.SetActive(!owned);
        _face.SetActive(owned);
        _fill.color = owned ? _fillOwned : _fillFaceDown;
        _frame.color = owned ? gradeColor : _frameFaceDown;
        _button.interactable = owned;
        _onClick = owned ? onClick : null;
        if (!owned) return;

        _icon.sprite = icon;
        _name.text = name;
        ShowLevel(level, max);
    }

    public void ShowLevel(int level, int max)
    {
        bool maxed = level >= max;
        _levelBadge.SetActive(true);
        _levelBg.sprite = maxed ? _maxSprite : _levelSprite;
        _level.color = maxed ? _maxLabel : _levelLabel;
        _level.text = maxed ? "MAX" : "Lv " + level;
    }

    // The draw reveal hides the badge until the card has turned over.
    public void HideLevel() => _levelBadge.SetActive(false);

    public void Punch()
    {
        DOTween.Kill(transform);
        transform.localScale = Vector3.one;
        transform.DOPunchScale(Vector3.one * _punchScale, _punchTime, 8, 0.8f).SetUpdate(true).SetLink(gameObject);
    }
}
