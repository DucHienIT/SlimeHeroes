using System.Collections.Generic;
using UnityEngine;

// Pooled copies of one prefab under one parent (views, and the field's shots, fire pools and floor loot).
// Prewarmed before the fight; running dry instantiates one more and warns, so the prewarm count can be tuned.
public class ViewPool<T> where T : Component
{
    private readonly T _prefab;
    private readonly Transform _parent;
    private readonly Stack<T> _free;
    private readonly string _label;

    public ViewPool(T prefab, Transform parent, int prewarm)
    {
        _prefab = prefab;
        _parent = parent;
        _free = new Stack<T>(prewarm);
        _label = prefab.name;
        for (int i = 0; i < prewarm; i++) _free.Push(Make());
    }

    public T Get()
    {
        T v;
        if (_free.Count > 0) v = _free.Pop();
        else
        {
            Debug.LogWarning("[Field] pool " + _label + " ran dry, raise its prewarm count");
            v = Make();
        }
        v.gameObject.SetActive(true);
        return v;
    }

    public void Release(T v)
    {
        v.gameObject.SetActive(false);
        _free.Push(v);
    }

    private T Make()
    {
        var v = Object.Instantiate(_prefab, _parent);
        v.gameObject.SetActive(false);
        return v;
    }
}
