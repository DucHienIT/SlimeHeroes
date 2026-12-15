using System.Collections.Generic;
using UnityEngine;

// Every adventurer on the field, far ones drawn first (demo: drawEnemiesFP sorts by y). The foes are prefabs
// pooled by EnemyManager (Enemy + FoeView); a view is bound to its foe's art the first frame it shows a new one.
// A foe with a hex of its own still to land on the belly shows it casting (FoeView), in that hex's rune and colour.
public class FoeLayer : MonoBehaviour
{
    [SerializeField] private FoeArtTable _art;
    // The hexes' rune rings, the same the belly's warnings turn.
    [SerializeField] private BellyArt _hexArt;

    private readonly List<FoeView> _drawn = new List<FoeView>(64);
    private FieldIcons _icons;
    private MimicPalette _palette;

    public void Init(FieldIcons icons, MimicPalette palette)
    {
        _icons = icons;
        _palette = palette;
    }

    public void Tick(in FieldFrame f, IReadOnlyList<Enemy> enemies, IReadOnlyList<Hex> hexes)
    {
        _drawn.Clear();
        for (int i = 0; i < enemies.Count; i++)
        {
            var e = enemies[i];
            var v = e.View;
            if (v.Enemy != e || v.BoundUid != e.Uid) v.Bind(e, _art.Get(e.Def.Id), _icons);
            var cast = CastBy(e, hexes);
            if (cast != null) v.Show(f, cast, _hexArt.Tele(cast.Tele.Id).Rune, _palette.Hex(cast.Tele.Id));
            else v.Show(f, null, null, default);
            InsertByDepth(v);
        }
        int band = SortingBand.Shots - SortingBand.Field;
        for (int i = 0; i < _drawn.Count; i++) _drawn[i].SetOrder(FieldSpace.Order(SortingBand.Field, i, band));
    }

    // The foe's hex that lands first, if it has any waiting.
    private static Hex CastBy(Enemy e, IReadOnlyList<Hex> hexes)
    {
        Hex best = null;
        for (int i = 0; i < hexes.Count; i++)
        {
            var h = hexes[i];
            if (h.Caster != e || h.Done) continue;
            if (best == null || h.Dur - h.T < best.Dur - best.T) best = h;
        }
        return best;
    }

    private void InsertByDepth(FoeView v)
    {
        float y = v.Enemy.Y;
        int i = _drawn.Count;
        while (i > 0 && _drawn[i - 1].Enemy.Y > y) i--;
        _drawn.Insert(i, v);
    }
}
