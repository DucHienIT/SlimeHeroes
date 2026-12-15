using UnityEngine;

// Prep only, not in the demo: the loot the last wave left on the floor, shown big on a second tray board in the
// field (BellyLayout.LayShelf: no slots, the items lie in a messy pile at the belly's cell size, partly over each
// other, as bare pictures without their tile blocks) so a finger can take it. BellyGestures picks from the same
// layout; the field's LootLayer hides these floor items meanwhile. An item being dragged off leaves its place empty
// until the drop: moved on the shelf it lies on top where it was let go (LootManager.Reshelve), let go on a shelf
// twin it merges into it (the twin glows meanwhile), and let go with no place for it, back in its place. Empty, it is hidden: a belly or tray item can be put on it too (BellyGestures),
// and the board shows for one only once it is taken up over the field (BellyGestures.ShelfWanted), not while it is
// moved about in the belly or the tray.
public class ShelfView : MonoBehaviour
{
    [SerializeField] private GameObject _content;
    [SerializeField] private SpriteRenderer _board;
    // One per shelf place (BellyLayout.ShelfCapacity), each drawn over the ones before it.
    [SerializeField] private ItemView[] _items;

    private readonly ShelfSpot[] _spots = new ShelfSpot[BellyLayout.ShelfCapacity];

    // open: a belly or tray item is taken up over the field, which the shelf could take. mergeInto: the item a drop
    // would merge into (BellyGestures.Merge), which glows if it lies here.
    public void Tick(RunManager run, BellyFrame fr, bool open, ItemInstance mergeInto, float time)
    {
        var floor = run.Combat.Floor;
        bool on = run.Phase == RunPhase.Prep && (floor.Count > 0 || open);
        if (_content.activeSelf != on)
        {
            _content.SetActive(on);
            if (on) PlaceBoard();
        }
        if (!on) return;
        int n = BellyLayout.LayShelf(fr.Cell, floor, _spots);
        var stars = run.Data.Rules.Star;
        for (int i = 0; i < _items.Length; i++)
        {
            // Up in the evolve banner after a merge here: it comes down to its place from there (ItemFlight).
            if (i >= n || floor[i].State == FloorState.Held || floor[i].Item.InBanner) { _items[i].Hide(); continue; }
            var s = _spots[i];
            var pose = new ItemPose
            {
                X = s.X - s.Bw * s.Cell / 2f, Y = s.Y - s.Bh * s.Cell / 2f, Cell = s.Cell, Tilt = s.Tilt, Alpha = 1f, Charge = -1f, Bare = true,
                MergeGlow = mergeInto != null && floor[i].Item == mergeInto,
                New = run.IsNewItem(floor[i].Item.Id),
            };
            // A swap's other item flies here from the belly or the tray (ItemFlight).
            _items[i].SetFlying(ItemFlight.Apply(floor[i].Item, ref pose));
            _items[i].Render(floor[i].Item, stars, time, pose);
        }
    }

    private void PlaceBoard() =>
        SpriteFit.Board(_board, LogicalFrame.Width / 2f, BellyLayout.ShelfTop, BellyLayout.ShelfWidth, BellyLayout.ShelfHeight);
}
