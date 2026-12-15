using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

// An on/off switch row (demo .trow + .sw) on the pack's Switch_01: the ON face (green, "ON", knob right) or the
// OFF face (dark, "OFF", knob left). On a flip the shown face's knob slides in from the other side.
public class UiSwitch : MonoBehaviour
{
    [SerializeField] private Button _button;
    [SerializeField] private GameObject _on;
    [SerializeField] private GameObject _off;
    [SerializeField] private RectTransform _onKnob;
    [SerializeField] private RectTransform _offKnob;
    [Header("Look")]
    // The knobs' anchored x at rest; both faces share one frame, so either x fits either knob.
    [SerializeField] private float _knobOnX;
    [SerializeField] private float _knobOffX;
    [SerializeField] private float _slideTime;

    public Button Button => _button;

    public void Set(bool on, bool animate)
    {
        _on.SetActive(on);
        _off.SetActive(!on);
        var knob = on ? _onKnob : _offKnob;
        float to = on ? _knobOnX : _knobOffX;
        DOTween.Kill(knob);
        knob.anchoredPosition = new Vector2(animate ? (on ? _knobOffX : _knobOnX) : to, knob.anchoredPosition.y);
        if (animate) knob.DOAnchorPosX(to, _slideTime).SetUpdate(true).SetLink(gameObject);
    }
}
