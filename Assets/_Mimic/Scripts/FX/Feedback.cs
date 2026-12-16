using System.Collections.Generic;

// Ring of FxEvents from the sim to the view. The view reads Events then calls Clear once a frame.
// Disabled (balance runs) it records nothing.
public class Feedback
{
    private const int Capacity = 1024;

    private readonly FxEvent[] _events = new FxEvent[Capacity];
    private readonly List<Cell> _cells = new List<Cell>(64);
    private int _count;

    public bool Enabled = true;

    public int Count => _count;
    public FxEvent this[int i] => _events[i];
    public IReadOnlyList<Cell> Cells => _cells;

    public void Clear()
    {
        _count = 0;
        _cells.Clear();
    }

    public void Push(in FxEvent e)
    {
        if (!Enabled) return;
        if (_count == Capacity) return;
        _events[_count++] = e;
    }

    public void PushCells(FxKind kind, IReadOnlyList<Cell> cells, Tint tint, int tintIndex)
    {
        if (!Enabled || _count == Capacity) return;
        var e = new FxEvent { Kind = kind, Tint = tint, TintIndex = tintIndex, CellStart = _cells.Count, CellCount = cells.Count };
        for (int i = 0; i < cells.Count; i++) _cells.Add(cells[i]);
        _events[_count++] = e;
    }

    // A foe took `it` out of the belly, where it lay at (gx, gy) (Bag.Remove has cleared its place): FxKind.Stolen.
    public void Stolen(ItemInstance it, int gx, int gy)
    {
        if (!Enabled || _count == Capacity) return;
        var cells = it.Cells;
        var e = new FxEvent { Kind = FxKind.Stolen, Item = it, ItemDef = it.Def, X = gx, Y = gy, CellStart = _cells.Count, CellCount = cells.Count };
        for (int i = 0; i < cells.Count; i++) _cells.Add(new Cell(gx + cells[i].X, gy + cells[i].Y));
        _events[_count++] = e;
    }

    // item: the item the number is about (an item's damage: Tint.ItemType colours it by the item's type).
    public void Float(FloatKind kind, float x, float y, float value, Tint tint, bool big = false, ItemDef item = null) =>
        Push(new FxEvent { Kind = FxKind.Float, Code = (int)kind, X = x, Y = y, Value = value, Tint = tint, Big = big, ItemDef = item });

    // A float over the belly: (x, y) is a screen point, not a point of the field.
    public void BellyFloat(FloatKind kind, float x, float y, Tint tint) =>
        Push(new FxEvent { Kind = FxKind.Float, Code = (int)kind, X = x, Y = y, Tint = tint, OnBelly = true });

    // (x, y): where the shelf drew the item, a screen point like BellyFloat's.
    public void Sold(float x, float y, int coins) =>
        Push(new FxEvent { Kind = FxKind.Sold, X = x, Y = y, Value = coins, OnBelly = true });

    // `it` made `coins` after a wave: where its picture sits in the belly, in cells (BellyLayout.IconPos), like Stolen's.
    public void Paid(ItemInstance it, int coins)
    {
        BellyLayout.IconPos(it.Cells, out float mx, out float my);
        Push(new FxEvent { Kind = FxKind.Paid, Item = it, ItemDef = it.Def, X = it.Gx + mx, Y = it.Gy + my, Value = coins, OnBelly = true });
    }

    public void Sound(Sfx sfx, float gap = 0.05f) =>
        Push(new FxEvent { Kind = FxKind.Sound, Code = (int)sfx, Gap = gap });

    public void Burst(float x, float y, Tint tint, int n, EnemyDef body = null) =>
        Push(new FxEvent { Kind = FxKind.Burst, X = x, Y = y, Tint = tint, Value = n, EnemyDef = body });

    public void Toast(ToastKind kind, ItemDef item = null, EnemyDef enemy = null, ChapterDef chapter = null, float value = 0f, string text = null) =>
        Push(new FxEvent { Kind = FxKind.Toast, Code = (int)kind, ItemDef = item, EnemyDef = enemy, Chapter = chapter, Value = value, Text = text });

    public void Say(SpeechKind kind) => Push(new FxEvent { Kind = FxKind.Speech, Code = (int)kind });

    public void Fx(FxKind kind, float x, float y, float r = 0f, Tint tint = Tint.Plain, bool evo = false) =>
        Push(new FxEvent { Kind = kind, X = x, Y = y, R = r, Tint = tint, Evo = evo });

    public void ItemFx(FxKind kind, ItemInstance it) => Push(new FxEvent { Kind = kind, Item = it, ItemDef = it.Def });

    // `it` landed in the belly (a drop, a swap: what it gives and what it gets), or a merge raised it (merged: Code 1,
    // only what it gives).
    public void Boost(ItemInstance it, bool merged) =>
        Push(new FxEvent { Kind = FxKind.Boost, Item = it, ItemDef = it.Def, Code = merged ? 1 : 0 });

    // from: the belly item it leaves from (a chain's first jump), drawn from where that item floats behind the slime.
    public void Line(FxKind kind, float x, float y, float x2, float y2, bool evo = false, Tint tint = Tint.Plain, ItemInstance from = null) =>
        Push(new FxEvent { Kind = kind, X = x, Y = y, X2 = x2, Y2 = y2, Evo = evo, Tint = tint, Item = from, ItemDef = from?.Def });

    public void Banner(BannerKind kind, ItemInstance it) =>
        Push(new FxEvent { Kind = FxKind.Banner, Code = (int)kind, Item = it, ItemDef = it.Def, Value = it.Star });
}
