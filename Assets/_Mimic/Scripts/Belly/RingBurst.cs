using UnityEngine;

// A glowing ring that widens and fades with eight dots flying out (demo: R.ringBurst).
public class RingBurst : MonoBehaviour
{
    private const float RingSpriteRadius = 50f;
    private const float DotSpriteRadius = 16f;

    [SerializeField] private SpriteRenderer _ring;
    [SerializeField] private SpriteRenderer[] _dots;

    public bool InUse { get; private set; }

    public void Hide()
    {
        InUse = false;
        if (gameObject.activeSelf) gameObject.SetActive(false);
    }

    // a: 1 at the start, 0 at the end. Logical px. The order puts the burst in the belly or in the tray band.
    public void Draw(float x, float y, float a, Color color, int sortingOrder)
    {
        InUse = true;
        if (!gameObject.activeSelf) gameObject.SetActive(true);
        transform.localPosition = LogicalFrame.ToWorld(x, y);
        var c = color;
        c.a *= a;
        float r = (30f + (1f - a) * 50f) / RingSpriteRadius;
        _ring.transform.localScale = new Vector3(r, r, 1f);
        _ring.color = c;
        _ring.sortingOrder = sortingOrder;
        float rr = 30f + (1f - a) * 70f, dot = (3.5f * a + 1f) / DotSpriteRadius;
        for (int i = 0; i < _dots.Length; i++)
        {
            float an = i * Mathf.PI / 4f + (1f - a);
            var t = _dots[i].transform;
            t.localPosition = new Vector3(LogicalFrame.Units(Mathf.Cos(an) * rr), -LogicalFrame.Units(Mathf.Sin(an) * rr), 0f);
            t.localScale = new Vector3(dot, dot, 1f);
            _dots[i].color = c;
            _dots[i].sortingOrder = sortingOrder + 1;
        }
    }
}
