using UnityEngine;
using UnityEngine.UI;

// Puts a 720x1280 RectTransform exactly over the world frame that FrameCamera shows, so UI laid out in
// the demo's logical pixels (anchored top-left, y down) lines up with the field and the belly.
// Width-matching on tall screens, height-matching on wide ones; the top sits under the safe area.
// Stretched (the menu): the same top, but the bottom reaches down to _bottomGap above the screen bottom
// (the tab bar), so pages fill whatever height the screen has.
public class FrameRect : MonoBehaviour
{
    [SerializeField] private RectTransform _frame;
    [SerializeField] private CanvasScaler _scaler;
    [SerializeField] private bool _stretched;
    [SerializeField] private float _bottomGap;

    private Vector2Int _size;
    private Rect _safe;

    private void LateUpdate()
    {
        var size = new Vector2Int(Screen.width, Screen.height);
        var safe = Screen.safeArea;
        if (size == _size && safe == _safe) return;
        _size = size;
        _safe = safe;
        Fit();
    }

    private void Fit()
    {
        float aspect = (float)_size.x / Mathf.Max(1, _size.y);
        bool tall = aspect <= LogicalFrame.Width / LogicalFrame.Height;
        _scaler.matchWidthOrHeight = tall ? 0f : 1f;
        // Canvas units per screen pixel, the same scale FrameCamera gives the world.
        float k = tall ? LogicalFrame.Width / _size.x : LogicalFrame.Height / _size.y;
        float spare = Mathf.Max(0f, _size.y * k - LogicalFrame.Height);
        float topInset = Mathf.Min((_size.y - _safe.yMax) * k, spare);
        _frame.anchorMin = _frame.anchorMax = new Vector2(0.5f, 1f);
        _frame.pivot = new Vector2(0.5f, 1f);
        float height = _stretched ? _size.y * k - topInset - _bottomGap : LogicalFrame.Height;
        _frame.sizeDelta = new Vector2(LogicalFrame.Width, height);
        _frame.anchoredPosition = new Vector2(0f, -topInset);
    }
}
