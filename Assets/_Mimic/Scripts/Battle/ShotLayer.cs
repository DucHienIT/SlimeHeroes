using System.Collections.Generic;
using UnityEngine;

// Every projectile in flight, far ones first (demo: drawProjsFP sorts by y). The shots are prefabs pooled by
// BattleManager (Projectile + ShotView); this only orders and draws them. An item's shot (Projectile.From: an arrow, a
// thrown weapon) is drawn over the slime, as the item it leaves (SortingBand.ItemShots); a foe's under it.
public class ShotLayer : MonoBehaviour
{
    private readonly List<Projectile> _sorted = new List<Projectile>(64);
    private FieldIcons _icons;

    public void Init(FieldIcons icons) => _icons = icons;

    public void Tick(in FieldFrame f, IReadOnlyList<Projectile> shots)
    {
        _sorted.Clear();
        for (int i = 0; i < shots.Count; i++)
        {
            var p = shots[i];
            int at = _sorted.Count;
            while (at > 0 && _sorted[at - 1].Y > p.Y) at--;
            _sorted.Insert(at, p);
        }
        int band = SortingBand.FieldFx - SortingBand.Shots, itemBand = SortingBand.Chest - SortingBand.ItemShots;
        int foes = 0, items = 0;
        for (int i = 0; i < _sorted.Count; i++)
        {
            var p = _sorted[i];
            p.View.Show(f, p, _icons);
            p.View.SetOrder(p.From != null
                ? FieldSpace.Order(SortingBand.ItemShots, items++, itemBand)
                : FieldSpace.Order(SortingBand.Shots, foes++, band));
        }
    }
}
