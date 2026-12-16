using UnityEngine;

// Not in the demo: the loot the last wave left on the floor, shown big on a board under the belly between waves
// (BellyLayout.LayShelf: no slots, the items lie in a messy pile at the belly's cell size, partly over each other, as
// bare pictures without their tile blocks) so a finger can take it. Since 2026-12-15 (the user's call, with the loot
// tray gone) the board sits where the tray was, at the screen's bottom (BellyFrame.ShelfY), and shows whenever the belly
// does; at FIGHT it shrinks away with the board (BellyView) and grows back when the fight ends. Its items show in prep
// only. BellyGestures picks from the same layout; the field's LootLayer hides these floor items meanwhile. An item being
// dragged off leaves its place empty until the drop: moved on the shelf it lies on top where it was let go
// (LootManager.Reshelve), let go on a shelf twin it merges into it (the twin glows meanwhile), and let go with no place
// for it, back in its place. A belly item can be put on it too (BellyGestures).
public class ShelfView : MonoBehaviour
{
    [SerializeField] private GameObject _content;
    [SerializeField] private SpriteRenderer _board;
    // One per shelf place (BellyLayout.ShelfCapacity), each drawn over the ones before it.
    [SerializeField] private ItemView[] _items;

    private readonly ShelfSpot[] _spots = new ShelfSpot[BellyLayout.ShelfCapacity];
    private int _laidOut = -1;
    private float _shownSize = -1f;

    // size: how much of the board shows (1 between waves, 0 in a fight; BellyView). mergeInto: the item a drop would
    // merge into (BellyGestures.Merge), which glows if it lies here.
    public void Tick(RunManager run, BellyFrame fr, float size, ItemInstance mergeInto, float time)
    {
        bool on = size > 0f;
        if (_content.activeSelf != on) _content.SetActive(on);
        if (!on) return;
        if (fr.Version != _laidOut || size != _shownSize) Place(fr, size);
        var floor = run.Combat.Floor;
        int n = run.Phase == RunPhase.Prep ? BellyLayout.LayShelf(fr, floor, _spots) : 0;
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
                // A kind never had, among the dropped loot (the kit's, a reward's, one put down are the player's own).
                New = !floor[i].Own && run.IsNewItem(floor[i].Item.Id),
            };
            // A swap's other item flies here from the belly, a reward's out of its card (ItemFlight).
            _items[i].SetFlying(ItemFlight.Apply(floor[i].Item, ref pose));
            _items[i].Render(floor[i].Item, stars, time, pose);
        }
    }

    // The board on the frame's shelf (its items are placed in the same space), shrunk to `size` about its middle.
    private void Place(BellyFrame fr, float size)
    {
        _laidOut = fr.Version;
        _shownSize = size;
        SpriteFit.Board(_board, LogicalFrame.Width / 2f, fr.ShelfY, BellyFrame.ShelfWidth, fr.ShelfH);
        var middle = LogicalFrame.ToWorld(LogicalFrame.Width / 2f, fr.ShelfY + fr.ShelfH / 2f);
        var t = _content.transform;
        t.localScale = new Vector3(size, size, 1f);
        t.localPosition = middle * (1f - size);
    }
}
