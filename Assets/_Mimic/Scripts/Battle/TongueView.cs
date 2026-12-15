using UnityEngine;
using UnityEngine.Rendering;

// The Mimic's own tongue shooting out from under the view to grab a dropped item (demo: drawFloorLootFP):
// a tapering tube of circles along a bezier, every outline first, then every fill.
public class TongueView : MonoBehaviour
{
    private const float OutlineSpriteR = 49f;
    private const float FillSpriteR = 46f;

    [SerializeField] private SortingGroup _group;
    [SerializeField] private SpriteRenderer[] _outlines;
    [SerializeField] private SpriteRenderer[] _fills;

    [Header("Shape")]
    [SerializeField] private float _rootR;
    [SerializeField] private float _tipR;
    // The tip grows with the target's sprite scale k.
    [SerializeField] private float _tipGrow;
    [SerializeField] private float _outlinePad;
    [SerializeField] private float _rootDrop;
    [SerializeField] private float _tipLift;
    [SerializeField] private float _bendX;
    [SerializeField] private float _bendY;
    // Share of the tongue leg spent reaching; the rest it holds the item.
    [SerializeField] private float _reach;

    public void SetOrder(int order) => _group.sortingOrder = order;

    public void Show(in FieldFrame f, FloorLoot fl)
    {
        float bot = f.R.Fpv.ViewBot;
        float x0 = f.R.Layout.W / 2f, y0 = bot + _rootDrop;
        var p = f.Project(fl.X, fl.Y);
        float t = fl.P < _reach ? fl.P / _reach : 1f;
        float tx = Mathf.Lerp(x0, p.X, t), ty = Mathf.Lerp(y0, p.Y - _tipLift * p.K, t);
        float cx = (x0 + tx) / 2f + _bendX, cy = (bot + ty) / 2f + _bendY;
        int n = _fills.Length;
        for (int i = 0; i < n; i++)
        {
            float u = n > 1 ? i / (float)(n - 1) : 1f, iu = 1f - u;
            float x = iu * iu * x0 + 2f * iu * u * cx + u * u * tx;
            float y = iu * iu * y0 + 2f * iu * u * cy + u * u * ty;
            float r = Mathf.Lerp(_rootR, _tipR + _tipGrow * p.K, u);
            var at = FieldSpace.Screen(x, y);
            _outlines[i].transform.localPosition = at;
            _outlines[i].transform.localScale = FieldSpace.Scale((r + _outlinePad) / OutlineSpriteR);
            _fills[i].transform.localPosition = at;
            _fills[i].transform.localScale = FieldSpace.Scale(r / FillSpriteR);
        }
    }
}
