using UnityEngine;

// A swap's two items move to their new places instead of jumping there (the user's call, 2026-11-11; not in the demo).
// BellyGestures.DropSwap starts each one's flight (ItemInstance.StartFly): the held item settles in from where its ghost
// was, the other hops over from its old cells on a bow, swelling a little at the top and turning from its old turn to
// its new one. The views that draw items where they lie (BellyView, TrayView, ShelfView) move the pose back along it,
// and draw a flying item in its own band (ItemView.SetFlying), over the belly, the tray and the shelf and under the
// drag: a tray item flying up into the belly would pass under the tray board.
// An evolution flies too (ItemInstance.StartFromBanner, the user's calls 2026-11-12): hidden where it lies while the
// evolve banner (star 4) or the top star's showcase shows it, then down from the picture there into its place (Arrive).
// So does a reward card's item (ItemInstance.StartFromCard, the user's call 2026-12-09): out of the card's picture,
// shrinking to its cells on the way.
public static class ItemFlight
{
    public const int Order = SortingBand.Drag - 40;
    // How much it swells at the top of a bow, per cell of bow.
    private const float SwellPerArc = 0.25f;
    // The evolve banner's picture (HudCanvas.prefab, Banner/Content/Icon) and the showcase's (Showcase/Stage/Icon):
    // their centres and square boxes, logical px. Keep them in step with the prefab.
    private const float BannerX = 360f;
    private const float BannerY = 610f;
    private const float BannerBox = 170f;
    public const float ShowcaseX = 360f;
    public const float ShowcaseY = 470f;
    public const float ShowcaseBox = 230f;
    // Down from the banner: the share of the flight it takes to come over its place, where it hangs HoverSwell bigger
    // than its cells; then it drops into them.
    private const float TravelShare = 0.7f;
    private const float HoverSwell = 0.35f;

    // Moves `pose` (where `it` lies now) to where its flight has it this frame: its grid's centre eased from where it
    // showed to where it lies, lifted on the bow, turned back by what is left of the turn. Out of a reward card
    // (ItemInstance.FlyBox) its size eases from the card's picture to its cells as well. False when it is not flying.
    public static bool Apply(ItemInstance it, ref ItemPose pose)
    {
        if (it.Fly <= 0f || it.FlyFor <= 0f) return false;
        if (it.FromBanner) return Arrive(it, ref pose);
        float u = 1f - it.Fly / it.FlyFor;
        float e = u * u * (3f - 2f * u);
        float arc = 4f * u * (1f - u);
        ShapeMath.Bounds(it.Cells, out int bw, out int bh);
        float tx = pose.X + bw * pose.Cell / 2f, ty = pose.Y + bh * pose.Cell / 2f;
        float cx = it.FlyX + (tx - it.FlyX) * e;
        float cy = it.FlyY + (ty - it.FlyY) * e - arc * it.FlyArc * pose.Cell;
        float from = it.FromCard ? it.FlyBox / Mathf.Max(bw, bh) : pose.Cell;
        float cell = (from + (pose.Cell - from) * e) * (1f + SwellPerArc * it.FlyArc * arc);
        pose.Cell = cell;
        pose.X = cx - bw * cell / 2f;
        pose.Y = cy - bh * cell / 2f;
        pose.Tilt += it.FlyTurn * (1f - e);
        return true;
    }

    // Out of the banner's (or the showcase's) picture as big as it showed there and upright, it comes down over its
    // place (smoothstep), turning to its own turn and shrinking to HoverSwell over its cells; then it drops into them,
    // faster and faster, and RunManager.Land slams it in.
    private static bool Arrive(ItemInstance it, ref ItemPose pose)
    {
        float u = 1f - it.Fly / it.FlyFor;
        ShapeMath.Bounds(it.Cells, out int bw, out int bh);
        float tx = pose.X + bw * pose.Cell / 2f, ty = pose.Y + bh * pose.Cell / 2f;
        float hover = pose.Cell * (1f + HoverSwell);
        float cx = tx, cy = ty, cell, turn = 0f;
        if (u < TravelShare)
        {
            float v = u / TravelShare, e = v * v * (3f - 2f * v);
            float ox = it.FromShowcase ? ShowcaseX : BannerX;
            float oy = it.FromShowcase ? ShowcaseY : BannerY;
            float from = (it.FromShowcase ? ShowcaseBox : BannerBox) / Mathf.Max(bw, bh);
            cx = ox + (tx - ox) * e;
            cy = oy + (ty - oy) * e;
            cell = from + (hover - from) * e;
            turn = it.FlyTurn * (1f - e);
        }
        else
        {
            float w = (u - TravelShare) / (1f - TravelShare);
            cell = hover + (pose.Cell - hover) * w * w;
        }
        pose.Cell = cell;
        pose.X = cx - bw * cell / 2f;
        pose.Y = cy - bh * cell / 2f;
        pose.Tilt += turn;
        return true;
    }

    // A belly item a foe took (FxKind.Stolen, the user's call 2026-11-13: a theft went unseen, the item just vanished)
    // flies this long (fight seconds, Run.Time) from the cells it left to the foe's hand, where FoeView then pops it in.
    public const float StealTime = 0.55f;
    // It rises out of its cells, swelling StealSwell, in the first StealLiftShare of the flight; then it is yanked up
    // to the hand, faster and faster, shrinking to the picture the foe carries and turning StealSpin degrees.
    private const float StealLiftShare = 0.25f;
    private const float StealSwell = 0.2f;
    private const float StealSpin = 25f;

    // Moves `pose` (where `it` lay in the belly) to where the theft has it at u (0..1 of StealTime): `to` is the foe's
    // hand (FoeView.CarryPoint), `toBox` the size of the picture there (FoeView.CarryBox), both logical px.
    public static void Steal(ItemInstance it, ref ItemPose pose, Vector2 to, float toBox, float u)
    {
        ShapeMath.Bounds(it.Cells, out int bw, out int bh);
        float cx = pose.X + bw * pose.Cell / 2f, cy = pose.Y + bh * pose.Cell / 2f;
        float lifted = pose.Cell * (1f + StealSwell);
        float cell, turn = 0f;
        if (u < StealLiftShare)
        {
            float v = u / StealLiftShare;
            cell = pose.Cell + (lifted - pose.Cell) * v * (2f - v);
        }
        else
        {
            float v = (u - StealLiftShare) / (1f - StealLiftShare), e = v * v;
            cell = lifted + (toBox / Mathf.Max(bw, bh) - lifted) * e;
            cx += (to.x - cx) * e;
            cy += (to.y - cy) * e;
            turn = StealSpin * e;
        }
        pose.Cell = cell;
        pose.X = cx - bw * cell / 2f;
        pose.Y = cy - bh * cell / 2f;
        pose.Tilt += turn;
    }
}
