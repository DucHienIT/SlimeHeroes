// One of the cards offered after a wave.
public class RewardCard
{
    public RewardKind Kind;
    // Item id or mutation id.
    public string Id;
    public int Star;
    // A copy of an item already owned, offered so it can be merged.
    public bool Owned;
}
