using System.Collections.Generic;
using UnityEngine;

// Views for a sim list that has no add/remove events (shots, fire pools, floor loot): slot i shows item i this
// frame. The items keep all their state in the sim, so a view never needs to follow one item.
public class ViewSlots<T> where T : Component
{
    private readonly ViewPool<T> _pool;
    private readonly List<T> _live;

    public ViewSlots(T prefab, Transform parent, int prewarm)
    {
        _pool = new ViewPool<T>(prefab, parent, prewarm);
        _live = new List<T>(prewarm);
    }

    public T this[int i] => _live[i];

    public void Resize(int n)
    {
        while (_live.Count < n) _live.Add(_pool.Get());
        while (_live.Count > n)
        {
            int last = _live.Count - 1;
            _pool.Release(_live[last]);
            _live.RemoveAt(last);
        }
    }
}
