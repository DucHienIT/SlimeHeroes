using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// One button of the bottom tab bar (demo .tab): icon + label (on the bottom bar, the label on the selected
// tab only), raised with a frame when selected, a lock and the unlock level (if any) while locked, a red counter badge
// (or a fixed mark, _badgeMark). The Encyclopedia's Items | Enemies switch uses it too, labels always on.
public class MenuTab : MonoBehaviour
{
    [SerializeField] private Button _button;
    [SerializeField] private RectTransform _body;
    [SerializeField] private GameObject _onFrame;
    [SerializeField] private Image _icon;
    [SerializeField] private TMP_Text _label;
    [SerializeField] private GameObject _badge;
    [SerializeField] private TMP_Text _badgeText;
    [Header("Look")]
    [SerializeField] private Sprite _iconSprite;
    [SerializeField] private Sprite _lockSprite;
    [SerializeField] private string _name;
    [SerializeField] private Color _labelOn;
    [SerializeField] private Color _labelOff;
    [SerializeField] private Color _labelLocked;
    [SerializeField] private Color _iconTint;
    [SerializeField] private Color _iconLockedTint;
    [SerializeField] private float _raise;
    [SerializeField] private float _iconOnScale;
    [SerializeField] private float _iconLockedScale;
    [SerializeField] private float _moveTime;
    // A badge that appears pops in.
    [SerializeField] private float _badgeTime;
    // Shown on the badge instead of the count when set (the Encyclopedia's "!").
    [SerializeField] private string _badgeMark;
    // The bottom bar: only the selected tab shows its label (it pops in); the others drop their icon to the
    // middle of the tab, at _iconOffY. The selected icon keeps its prefab place, above the label (on the bottom
    // bar that place sticks out over the tab's top edge).
    [SerializeField] private bool _labelOnlyOn;
    [SerializeField] private float _iconOffY;

    private bool _wasOn;
    private bool _iconOnYRead;
    private float _iconOnY;

    public Button Button => _button;
    public string Name => _name;
    // Where a feature's unlock reveal lands.
    public RectTransform IconRect => _icon.rectTransform;
    public Sprite IconSprite => _iconSprite;

    public void Set(bool on, bool locked, int unlockLevel, int badge)
    {
        _onFrame.SetActive(on);
        _icon.sprite = locked ? _lockSprite : _iconSprite;
        _icon.color = locked ? _iconLockedTint : _iconTint;
        _label.text = locked && unlockLevel > 0 ? "Lv " + unlockLevel : _name;
        _label.color = on ? _labelOn : locked ? _labelLocked : _labelOff;
        bool showLabel = on || !_labelOnlyOn;
        if (showLabel && !_label.gameObject.activeSelf && gameObject.activeInHierarchy) UiTween.Pop(_label.transform, _moveTime * 2f);
        _label.gameObject.SetActive(showLabel);
        if (badge > 0 && !_badge.activeSelf && gameObject.activeInHierarchy) UiTween.Pop(_badge.transform, _badgeTime);
        _badge.SetActive(badge > 0);
        if (badge > 0) _badgeText.text = !string.IsNullOrEmpty(_badgeMark) ? _badgeMark : badge > 9 ? "9+" : badge.ToString();

        var icon = _icon.rectTransform;
        if (!_iconOnYRead)
        {
            _iconOnY = icon.anchoredPosition.y;
            _iconOnYRead = true;
        }
        float y = on ? _raise : 0f;
        float iconY = showLabel ? _iconOnY : _iconOffY;
        float scale = on ? _iconOnScale : locked ? _iconLockedScale : 1f;
        DOTween.Kill(_body);
        DOTween.Kill(icon);
        if (on != _wasOn && gameObject.activeInHierarchy)
        {
            _body.DOAnchorPosY(y, _moveTime).SetEase(Ease.OutBack).SetUpdate(true).SetLink(gameObject);
            icon.DOScale(scale, _moveTime).SetEase(Ease.OutBack).SetUpdate(true).SetLink(gameObject);
            icon.DOAnchorPosY(iconY, _moveTime).SetEase(Ease.OutBack).SetUpdate(true).SetLink(gameObject);
        }
        else
        {
            _body.anchoredPosition = new Vector2(_body.anchoredPosition.x, y);
            icon.localScale = Vector3.one * scale;
            icon.anchoredPosition = new Vector2(icon.anchoredPosition.x, iconY);
        }
        _wasOn = on;
    }
}
