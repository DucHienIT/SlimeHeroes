using TMPro;
using UnityEngine;

// The boss panel under the top bar while a boss is on the field (demo: R.drawHud boss bar).
public class HudBossBar : MonoBehaviour
{
    [SerializeField] private GameObject _panel;
    [SerializeField] private RectTransform _fill;
    [SerializeField] private TMP_Text _label;
    [SerializeField] private float _fillWidth;
    [SerializeField] private float _fillMinWidth;

    private Enemy _shownBoss;

    public bool Visible => _panel.activeSelf;

    // The bar shows the boss's name only; its HP is the fill, never a number.
    public void Tick(RunManager run)
    {
        var b = run.Boss;
        bool show = b != null && !b.Dead && run.Phase == RunPhase.Fight;
        if (_panel.activeSelf != show) _panel.SetActive(show);
        if (!show) { _shownBoss = null; return; }
        _fill.sizeDelta = new Vector2(Mathf.Max(_fillMinWidth, _fillWidth * b.Hp / b.MaxHp), _fill.sizeDelta.y);
        if (b == _shownBoss) return;
        _shownBoss = b;
        _label.text = b.Def.Name;
    }
}
