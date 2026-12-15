using UnityEngine;

// A horizontal fill: the fill rect is anchored to the left of its track and stretched to the value.
public class UiBar : MonoBehaviour
{
    [SerializeField] private RectTransform _fill;

    public void Set(float value01)
    {
        float v = Mathf.Clamp01(value01);
        _fill.anchorMin = new Vector2(0f, 0f);
        _fill.anchorMax = new Vector2(v, 1f);
        _fill.offsetMin = Vector2.zero;
        _fill.offsetMax = Vector2.zero;
        bool show = v > 0f;
        if (_fill.gameObject.activeSelf != show) _fill.gameObject.SetActive(show);
    }
}
