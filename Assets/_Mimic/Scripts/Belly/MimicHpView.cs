using TMPro;
using UnityEngine;
using UnityEngine.UI;

// The Mimic's total HP, on a bar right under the stats bar, over the chest (the user's call, 2026-11-05, after Bag
// Master Isekai; it was on the HUD's top bar): the heart, the fill (_lowSprite below _lowHpRatio), the damage ghost
// draining after a hit, and one big line on the bar (it may run past it), the current HP alone (no max: the user's
// call, 2026-11-06) then, while the Mimic has a shield, "(" + a shield icon + "n" + ")" (as Bag Master Isekai shows
// it; the shield has no strip on the bar), the whole line centred on _lineX. It keeps the HUD's pack art on a world-space canvas in the stats bar's sorting band,
// so the dragged item and the info card draw over it. It sits on BellyFrame.HpY.
public class MimicHpView : MonoBehaviour
{
    [SerializeField] private RectTransform _fill;
    [SerializeField] private Image _fillImage;
    [SerializeField] private Sprite _sprite;
    [SerializeField] private Sprite _lowSprite;
    [SerializeField] private RectTransform _ghost;
    // The current HP, left-aligned, pivot on its left edge.
    [SerializeField] private TMP_Text _label;
    // "(", the shield icon, _shieldText and _shieldClose, pivot on its left edge; on only while the Mimic has a shield.
    [SerializeField] private GameObject _shieldTag;
    // The shield's amount, left-aligned after the icon (its x in _shieldTag is the room "(" and the icon take), and the
    // ")" put right after it. The brackets' colour is the prefab's.
    [SerializeField] private TMP_Text _shieldText;
    [SerializeField] private TMP_Text _shieldClose;
    // The fill's width at full HP (canvas units), and the least it shows while the Mimic lives.
    [SerializeField] private float _width;
    [SerializeField] private float _minWidth;
    [SerializeField] private float _lowHpRatio;
    // Share of max HP the damage ghost drains per second.
    [SerializeField] private float _ghostDrain;
    // The line's centre on the bar, and the room between the HP and "(" (canvas units).
    [SerializeField] private float _lineX;
    [SerializeField] private float _shieldGap;

    private float _ghostHp;
    private int _laidOut = -1, _shownHp = -1, _shownShield = -1;

    public void Tick(RunManager run, BellyFrame fr, float dt)
    {
        if (fr.Version != _laidOut)
        {
            _laidOut = fr.Version;
            transform.localPosition = LogicalFrame.ToWorld(LogicalFrame.Width / 2f, fr.HpY);
        }
        float max = Mathf.Max(1f, run.MaxHp);
        _ghostHp = Mathf.Max(run.Hp, _ghostHp - dt * max * _ghostDrain);
        SetWidth(_fill, run.Hp > 0 ? Mathf.Max(_minWidth, _width * run.Hp / max) : 0f);
        SetWidth(_ghost, _ghostHp > run.Hp ? _width * _ghostHp / max : 0f);
        var sprite = run.Hp / max < _lowHpRatio ? _lowSprite : _sprite;
        if (_fillImage.sprite != sprite) _fillImage.sprite = sprite;

        int hp = Mathf.CeilToInt(run.Hp), sh = Mathf.CeilToInt(run.Shield);
        bool changed = false;
        if (hp != _shownHp)
        {
            _shownHp = hp;
            _label.SetText("{0}", hp);
            changed = true;
        }
        if (sh != _shownShield)
        {
            _shownShield = sh;
            _shieldTag.SetActive(sh > 0);
            if (sh > 0) _shieldText.SetText("{0}", sh);
            changed = true;
        }
        if (changed) LayLine(sh > 0);
    }

    // Centres the HP and the shield part as one line (measured only when a text changes).
    private void LayLine(bool shield)
    {
        float hpW = _label.preferredWidth;
        float w = hpW;
        if (shield)
        {
            float valueEnd = _shieldText.rectTransform.anchoredPosition.x + _shieldText.preferredWidth;
            SetX(_shieldClose.rectTransform, valueEnd);
            w += _shieldGap + valueEnd + _shieldClose.preferredWidth;
        }
        float x = _lineX - w / 2f;
        SetX(_label.rectTransform, x);
        if (shield) SetX((RectTransform)_shieldTag.transform, x + hpW + _shieldGap);
    }

    private static void SetX(RectTransform rt, float x)
    {
        var p = rt.anchoredPosition;
        if (Mathf.Approximately(p.x, x)) return;
        rt.anchoredPosition = new Vector2(x, p.y);
    }

    private static void SetWidth(RectTransform rt, float w)
    {
        var s = rt.sizeDelta;
        if (Mathf.Approximately(s.x, w)) return;
        rt.sizeDelta = new Vector2(w, s.y);
    }
}
