using System;

// Every balance number that is not a per-content table (items, foes, chapters ...).
[Serializable]
public class Rules
{
    public LayoutRules Layout = new LayoutRules();
    public FpvRules Fpv = new FpvRules();
    public MimicRules Mimic = new MimicRules();
    public StarRules Star = new StarRules();
    public ScaleRules Scale = new ScaleRules();
    public HexRules Hex = new HexRules();
    public ThiefRules Thief = new ThiefRules();
    public SpitRules Spit = new SpitRules();
    public LootRules Loot = new LootRules();
    public HardRules Hard = new HardRules();
    public LoopRules Loop = new LoopRules();
    public MutationValues MutVal = new MutationValues();
    public RewardRules Reward = new RewardRules();
    public MetaRules Meta = new MetaRules();
    public CombatTuning Combat = new CombatTuning();
    public HasteRules Haste = new HasteRules();
    public SlotAdRules SlotAd = new SlotAdRules();
    public AfkRules Afk = new AfkRules();
    public TowerRules Tower = new TowerRules();
}
