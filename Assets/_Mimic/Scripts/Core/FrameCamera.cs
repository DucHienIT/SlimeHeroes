using UnityEngine;

// Fits the 720x1280 logical frame to any screen: the full width always shows, the frame's top sits under
// the safe area (notch), and extra height on tall phones goes below the shelf. On screens wider than 9:16
// the frame fills the height and the sides show the stage background.
[RequireComponent(typeof(Camera))]
public class FrameCamera : MonoBehaviour
{
    [SerializeField] private Camera _camera;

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
        float halfW = LogicalFrame.Width / 2f / LogicalFrame.PixelsPerUnit;
        float halfH = LogicalFrame.Height / 2f / LogicalFrame.PixelsPerUnit;
        float aspect = (float)_size.x / Mathf.Max(1, _size.y);
        float ortho = Mathf.Max(halfH, halfW / aspect);
        // Screen pixels of notch above the safe area, in world units.
        float topInset = (_size.y - _safe.yMax) * (2f * ortho / Mathf.Max(1, _size.y));
        // Spare height above + below the frame; the inset may use all of it, never more.
        float spare = 2f * (ortho - halfH);
        // Frame top (world halfH) lands topInset below the screen top: camY + ortho - inset = halfH.
        float y = halfH - ortho + Mathf.Min(topInset, spare);
        _camera.orthographic = true;
        _camera.orthographicSize = ortho;
        var p = transform.localPosition;
        transform.localPosition = new Vector3(0f, y, p.z);
    }
}
