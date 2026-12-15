using UnityEngine;

// Up to three toasts stacked under the top bar, newest last; a fourth pushes the oldest out.
public class HudToasts : MonoBehaviour
{
    [SerializeField] private HudToast[] _slots;
    [SerializeField] private float _life;
    [SerializeField] private float _top;
    [SerializeField] private float _topWithBoss;
    [SerializeField] private float _rowHeight;

    // Toast order, oldest first; holds indexes into _slots.
    private int[] _order;
    private int _count;

    private void Awake()
    {
        _order = new int[_slots.Length];
        foreach (var s in _slots) s.gameObject.SetActive(false);
    }

    public void Show(string text, Color color)
    {
        if (_count == _slots.Length) Drop(0);
        int free = 0;
        for (int i = 0; i < _slots.Length; i++) if (!_slots[i].Alive) { free = i; break; }
        _slots[free].Show(text, color, _life);
        _order[_count++] = free;
    }

    public void Tick(float dt, bool bossBar)
    {
        float top = bossBar ? _topWithBoss : _top;
        for (int i = 0; i < _count; i++) _slots[_order[i]].Tick(dt, top + i * _rowHeight);
        for (int i = _count - 1; i >= 0; i--) if (!_slots[_order[i]].Alive) Drop(i);
    }

    private void Drop(int at)
    {
        _slots[_order[at]].gameObject.SetActive(false);
        for (int i = at; i < _count - 1; i++) _order[i] = _order[i + 1];
        _count--;
    }
}
