using TMPro;
using UnityEngine;
using UnityEngine.UI;

// The slime's total HP, on the HUD's top bar under the wave pill, the slime's own picture on its left end (the
// third-person fight's concept, 2026-12-15; it was on the belly under the stats bar from 2026-11-05, after Bag Master
// Isekai): the fill (_lowSprite below _lowHpRatio), the damage ghost draining after a hit, and one line on the bar,
// the current HP (no max: the user's call, 2026-11-06) then, while the slime has a shield, "(" + a shield icon + "n"
// + ")" (the shield has no strip on the bar), the whole line centred on _lineX. Laid out in the prefab; HudView ticks it.
public class HudHp : MonoBehaviour
{
    [SerializeField] private RectTransform _fill;
    [SerializeField] private Image _fillImage;
    [SerializeField] private Sprite _sprite;
    [SerializeField] private Sprite _lowSprite;
    [SerializeField] private RectTransform _ghost;
    // The current HP, left-aligned, pivot on its left edge.
    [SerializeField] private TMP_Text _label;
    // "(", the shield icon, _shieldText and _shieldClose, pivot on its left edge; on only while the slime has a shield.
    [SerializeField] private GameObject _shieldTag;
    // The shield's amount, left-aligned after the icon (its x in _shieldTag is the room "(" and the icon take), and the
    // ")" put right after it. The brackets' colour is the prefab's.
    [SerializeField] private TMP_Text _shieldText;
    [SerializeField] private TMP_Text _shieldClose;
    // The fill's width at full HP (canvas units), and the least it shows while the slime lives.
    [SerializeField] private float _width;
    [SerializeField] private float _minWidth;
    [SerializeField] private float _lowHpRatio;
    // Share of max HP the damage ghost drains per second.
    [SerializeField] private float _ghostDrain;
    // The line's centre on the bar, and the room between the HP and "(" (canvas units).
    [SerializeField] private float _lineX;
    [SerializeField] private float _shieldGap;

    private float _ghostHp;
    private int _shownHp = -1, _shownShield = -1;

    // dt: screen time, so the damage ghost drains at one pace whatever the fight's speed.
    public void Tick(RunManager run, float dt)
    {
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
