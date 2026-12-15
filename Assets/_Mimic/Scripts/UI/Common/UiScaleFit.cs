using UnityEngine;

// Fills the parent with UI laid out for another reference width (the Equipment module's screen is made for
// 1080 wide, this canvas is 720): scaled by parent width / _refWidth, sized so the scaled rect covers the
// parent exactly. Sits on a centred RectTransform; follows the parent's size (the menu frame stretches).
[ExecuteAlways]
[RequireComponent(typeof(RectTransform))]
public class UiScaleFit : MonoBehaviour
{
    [SerializeField] private float _refWidth;

    private Vector2 _parentSize;

    private void OnEnable()
    {
        _parentSize = Vector2.zero;
        Fit();
    }

    private void LateUpdate() => Fit();

    private void Fit()
    {
        var rt = (RectTransform)transform;
        var parent = rt.parent as RectTransform;
        if (parent == null || _refWidth <= 0f) return;
        var size = parent.rect.size;
        if (size == _parentSize || size.x <= 0f) return;
        _parentSize = size;
        float k = size.x / _refWidth;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = size / k;
        rt.localScale = new Vector3(k, k, 1f);
    }
}
