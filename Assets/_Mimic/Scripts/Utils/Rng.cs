using System;
using System.Collections.Generic;

// The demo's U.rand / randi / pick / wpick / shuffle over one seedable source.
public class Rng
{
    private readonly Random _r;

    public Rng(int seed) { _r = new Random(seed); }
    public Rng() { _r = new Random(); }

    public float Next() => (float)_r.NextDouble();
    public float Range(float a, float b) => a + Next() * (b - a);
    public int RangeInt(int a, int b) => a + (int)Math.Floor(Next() * (b - a + 1));
    public bool Chance(float p) => Next() < p;

    public T Pick<T>(IList<T> list) => list[(int)Math.Floor(Next() * list.Count)];

    public T WeightedPick<T>(IList<T> list, Func<T, float> weight)
    {
        float total = 0f;
        for (int i = 0; i < list.Count; i++) total += Math.Max(0f, weight(list[i]));
        if (total <= 0f) return list[0];
        float r = Next() * total;
        for (int i = 0; i < list.Count; i++)
        {
            r -= Math.Max(0f, weight(list[i]));
            if (r <= 0f) return list[i];
        }
        return list[list.Count - 1];
    }

    // Index picked by weight (same walk as WeightedPick, without a delegate); negative weights count as 0.
    public int WeightedIndex(List<float> weights)
    {
        float total = 0f;
        for (int i = 0; i < weights.Count; i++) total += Math.Max(0f, weights[i]);
        if (total <= 0f) return 0;
        float r = Next() * total;
        for (int i = 0; i < weights.Count; i++)
        {
            r -= Math.Max(0f, weights[i]);
            if (r <= 0f) return i;
        }
        return weights.Count - 1;
    }

    public void Shuffle<T>(IList<T> a)
    {
        for (int i = a.Count - 1; i > 0; i--)
        {
            int j = (int)Math.Floor(Next() * (i + 1));
            T t = a[i]; a[i] = a[j]; a[j] = t;
        }
    }
}
