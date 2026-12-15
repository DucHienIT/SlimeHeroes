using System.Collections.Generic;
using UnityEngine;

// Rows of a list built from one inactive template child of the prefab: Get(i) reuses row i or clones
// the template next to it, Trim(n) hides the rows past n. Rows are never destroyed.
public class UiRows<T> where T : Component
{
    private readonly T _template;
    private readonly List<T> _rows = new List<T>();

    public UiRows(T template)
    {
        _template = template;
        _template.gameObject.SetActive(false);
    }

    public int Count => _rows.Count;

    public T Get(int index)
    {
        while (_rows.Count <= index) _rows.Add(Object.Instantiate(_template, _template.transform.parent));
        var row = _rows[index];
        if (!row.gameObject.activeSelf) row.gameObject.SetActive(true);
        return row;
    }

    public void Trim(int count)
    {
        for (int i = count; i < _rows.Count; i++)
            if (_rows[i].gameObject.activeSelf) _rows[i].gameObject.SetActive(false);
    }

    // The shown rows, in order (the page's cascade).
    public void AddShown(List<Transform> into)
    {
        foreach (var r in _rows) if (r.gameObject.activeSelf) into.Add(r.transform);
    }
}
