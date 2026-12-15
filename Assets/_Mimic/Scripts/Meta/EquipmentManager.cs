using System;
using System.Collections.Generic;
using Imba.Equipment;
using Imba.Equipment.UI;
using UnityEngine;

// The bridge to the Imba Equipment module (Assets/Modules/Equipment, which never references the game): the
// Mimic is its one hero, upgrades are paid from the wallet (and the module's blueprints, which the game's rewards
// give), and its bag, slots and blueprints live in the save document
// (MetaSave.Equipment) instead of the module's own PlayerPrefs keys. Before the menu's equipment page is
// enabled the service is up (Awake, execution order -500); edit mode runs no Awake, so Service also starts
// it on first use.
//
// The module counts a hero's HP and damage. The Mimic's HP is its own (rules + hp talent), the gear's HP on top. The
// Mimic has no damage of its own (its items deal it), so the hero's damage is the gear's alone: Attack, added to every
// hit of every item (TalentEffects.Atk). A run takes the result with the talents (Apply).
[DefaultExecutionOrder(-500)]
public class EquipmentManager : MonoBehaviour, IEquipmentHeroProvider, ICurrencyProvider, IEquipmentStorage
{
    public const string MimicId = "mimic";
    private const string MimicName = "Mimic";

    [SerializeField] private EquipmentDatabase _equipment;
    [SerializeField] private MimicDatabase _database;
    [SerializeField] private SaveManager _save;
    [SerializeField] private WalletManager _coins;
    [SerializeField] private TalentManager _talents;
    [SerializeField] private EquipmentRewardsAsset _rewards;
    // The random-gear card of each rarity (Art/Ui/RandomGear: a baked tile, its own colour and "?"): Common, Rare, Epic,
    // Legendary, Immortal. An item not rolled yet: the daily chests' bubble, Daily Login's last day.
    [SerializeField] private Sprite[] _randomGearCards;

    private static readonly string[] Heroes = { MimicId };
    // GrantWin's pool of config rows of one rarity, reused.
    private readonly List<EquipmentInfData> _pool = new List<EquipmentInfData>();

    public event Action Changed;
    // An item went up a level (EquipmentService.ItemUpgraded): the daily quest "Upgrade equipment" counts it (QuestManager).
    public event Action Upgraded;
    // Three items were merged into one of the next rarity (EquipmentService.ItemMerged): the daily quest "Merge equipment".
    public event Action Merged;

    public EquipmentService Service =>
        EquipmentService.Instance != null && ReferenceEquals(EquipmentService.Instance.Heroes, this)
            ? EquipmentService.Instance
            : Init();

    private void Awake() => Init();

    private EquipmentService Init()
    {
        // The module keeps its "starter items given" flag in PlayerPrefs, outside the storage. The save document
        // decides instead: the starter items go out (and save the bag) once per save, so a fresh save gets them.
        PlayerPrefs.SetInt(_equipment.starterGivenKey, _save.Meta.Equipment.ContainsKey(_equipment.bagSaveKey) ? 1 : 0);
        var s = EquipmentService.Initialize(_equipment, this, this, null, this);
        Resync(s);
        s.Changed += () => Changed?.Invoke();
        s.ItemUpgraded += _ => Upgraded?.Invoke();
        s.ItemMerged += _ => Merged?.Invoke();
        EquipmentUIEvents.ButtonClicked -= OnButton;
        EquipmentUIEvents.ButtonClicked += OnButton;
        return s;
    }

    // The module bakes HP / damage into each saved item. The config decides instead (EquipmentService.ApplyStats: the
    // rarity's row, the rank-up gains up to it, the level times its level-up gain; weapon, ring and necklace grow
    // damage only, the other slots HP only), so a retuned config reaches old saves.
    private static void Resync(EquipmentService s)
    {
        foreach (var item in s.Bag) Resync(s, item);
        foreach (var item in s.GetHeroEquipment(MimicId).Equipment.Values) Resync(s, item);
        s.Save();
    }

    private static void Resync(EquipmentService s, EquipmentItemData item)
    {
        var info = s.GetInfo(item.Id);
        var rule = info != null ? s.GetRankUpInfo(info.Rarity) : null;
        if (rule == null) return;
        item.Level = Math.Min(item.Level, Math.Max(0, rule.UpgradeLvMax - 1));
        s.ApplyStats(item);
    }

    private void OnDestroy() => EquipmentUIEvents.ButtonClicked -= OnButton;

    private static void OnButton() => UiSfx.Play(UiSfx.Place);

    // True while some three items can merge.
    public bool CanMergeAny => Service.CanMergeAny();

    // The menu tab's red dot: a new item in the bag (not yet shown on the equipment screen), or three that can merge.
    public bool HasNews => Service.HasNew || Service.CanMergeAny();

    // What the equipment adds on top of the talents, into a run's snapshot. HP (flat + Max HP %) and Attack come
    // through the module's hero stats (its Damage % also scales the gear's Attack there, a point or so); every other
    // bonus is a percent added to the talent value it stands for, Damage % to the items' damage like the dmg talent. Attack rate and cooldown both mean "items charge faster" here (Spd), resources mean
    // better loot (Magnet: drops a star higher, never more of them).
    public TalentEffects Apply(TalentEffects fx)
    {
        var s = Service;
        fx.Hp += s.GetHeroHP(MimicId) - GetBaseHP(MimicId);
        fx.Atk += s.GetHeroDamage(MimicId);
        fx.Dmg += Bonus(s, TypeBonus.BonusDamage);
        fx.Spd += Bonus(s, TypeBonus.BonusAtkRate) + Bonus(s, TypeBonus.BonusReduceCooldown);
        fx.Range += Bonus(s, TypeBonus.BonusAtkRange);
        fx.CritRate += Bonus(s, TypeBonus.BonusCritChance);
        fx.CritDmg += Bonus(s, TypeBonus.BonusCritDamage);
        fx.Magnet += Bonus(s, TypeBonus.BonusResourceGenerate);
        fx.ShotSpd += Bonus(s, TypeBonus.BonusBulletSpd);
        fx.Defense += Bonus(s, TypeBonus.BonusReduceDmgFromMob);
        fx.Purse += Bonus(s, TypeBonus.BonusGoldFromBattle);
        return fx;
    }

    private static float Bonus(EquipmentService s, TypeBonus bonus) => s.GetTotalBonusPercent(MimicId, bonus) / 100f;

    // A won run's items (EquipmentRewardsAsset): the win's drop, the chapter mode's first-win item, and its
    // first-perfect-win item (once per mode, MetaSave.EquipmentPerfect). Into the bag, and onto `into` for the
    // result panel. firstWin: the mode had no win before this one; perfect: no HP lost on the last wave.
    public void GrantWin(string modeKey, bool firstWin, bool perfect, Rng rng, List<EquipmentGain> into)
    {
        var rolled = new List<EquipmentGain>();
        RollWin(modeKey, firstWin, perfect, rng, rolled);
        GiveWin(modeKey, rolled, into);
    }

    // GrantWin's items, rolled onto `into` but not given: the last wave drops them on the field as it is won
    // (RunManager.DropWinGear), and the win gives them (GiveWin).
    public void RollWin(string modeKey, bool firstWin, bool perfect, Rng rng, List<EquipmentGain> into)
    {
        var s = Service;
        int count = rng.WeightedIndex(_rewards.WinCountWeights) + 1;
        for (int i = 0; i < count; i++)
            Pick(s, (TypeRarity)rng.WeightedIndex(_rewards.WinRarityWeights), EquipmentGainKind.Win, rng, into);
        if (firstWin) Pick(s, _rewards.FirstWinRarity, EquipmentGainKind.FirstWin, rng, into);
        if (perfect && !_save.Meta.EquipmentPerfect.Contains(modeKey))
            Pick(s, _rewards.PerfectWinRarity, EquipmentGainKind.PerfectWin, rng, into);
    }

    // A won Tower floor's items (the upgrade material, TowerRules.Items / BossItems): each rarity by the floor's weights
    // (Common first; a boss floor has its own). Into the bag, and onto `into` for the result panel. Rolled and given at once,
    // not dropped on the field as a chapter's last wave does (RunManager.DropWinGear): a Tower floor is no "last wave".
    public void GrantTower(bool boss, Rng rng, List<EquipmentGain> into)
    {
        var t = _database.Data.Rules.Tower;
        var weights = boss && t.BossRarityWeights.Count > 0 ? t.BossRarityWeights : t.RarityWeights;
        if (weights.Count == 0) return;
        var s = Service;
        var rolled = new List<EquipmentGain>();
        for (int i = boss ? t.BossItems : t.Items; i > 0; i--)
            Pick(s, (TypeRarity)rng.WeightedIndex(weights), EquipmentGainKind.Tower, rng, rolled);
        GiveWin("tower", rolled, into);
    }

    // RollWin's items into the bag (the perfect one marks its mode as given), and onto `into` for the result panel.
    public void GiveWin(string modeKey, IReadOnlyList<EquipmentGain> gains, List<EquipmentGain> into)
    {
        var s = Service;
        for (int i = 0; i < gains.Count; i++)
        {
            var gain = gains[i];
            var info = s.GetInfo(gain.Id);
            if (info == null) continue;
            if (gain.Kind == EquipmentGainKind.PerfectWin) _save.Meta.EquipmentPerfect.Add(modeKey);
            s.AddToBag(s.CreateItem(info));
            into.Add(gain);
        }
    }

    private void Pick(EquipmentService s, TypeRarity rarity, EquipmentGainKind kind, Rng rng, List<EquipmentGain> into)
    {
        var pick = Roll(s, rarity, rng);
        if (pick != null) into.Add(new EquipmentGain { Id = pick.ID, Kind = kind });
    }

    // A dropped item's look on the field (LootView): its rarity's colour and its sub-tier stars (Epic1 = 1, ...).
    // False when no config row has the id.
    public bool Look(string id, out Color rarity, out int stars)
    {
        var s = Service;
        var info = s.GetInfo(id);
        if (info == null)
        {
            rarity = default;
            stars = 0;
            return false;
        }
        rarity = s.GetRarityColor(info.Rarity);
        stars = s.GetStar(info.Rarity);
        return true;
    }

    // One config row of the rarity, uniform among them (any slot); null when the rarity has none.
    private EquipmentInfData Roll(EquipmentService s, TypeRarity rarity, Rng rng)
    {
        _pool.Clear();
        foreach (var info in s.AllItems) if (info.Rarity == rarity) _pool.Add(info);
        return _pool.Count == 0 ? null : rng.Pick(_pool);
    }

    // ---- Blueprints (2026-12-04, the user's call): an item's level up costs coins and blueprints of its slot
    // (the module's UpgradeCostInfoConfig). Six types, one per slot; wins, the AFK pile and Daily Login give them.

    private static readonly TypeEquipment[] Slots = (TypeEquipment[])Enum.GetValues(typeof(TypeEquipment));

    // A win's count at a chapter reward multiplier (the chapter's, x Nightmare's).
    public int WinBlueprintCount(float rewardMul) => Math.Max(0, JsMath.Round(_rewards.WinBlueprints * rewardMul));

    // A won run's blueprints: rolled, into the store, and onto `into` for the result panel.
    public void GrantWinBlueprints(float rewardMul, Rng rng, List<BlueprintGain> into) =>
        GrantBlueprints(WinBlueprintCount(rewardMul), rng, into);

    // `count` blueprints, each of a type at random: into the store, and onto `into` for the result panel (a won Tower floor's, TowerRules.BlueprintsOf).
    public void GrantBlueprints(int count, Rng rng, List<BlueprintGain> into)
    {
        if (count <= 0) return;
        int from = into.Count;
        RollBlueprints(count, rng, into);
        GiveBlueprints(into, from);
    }

    // One blueprint's slot type, uniform among the slots.
    public static TypeEquipment RollBlueprintType(Rng rng) => Slots[rng.RangeInt(0, Slots.Length - 1)];

    // `count` blueprints, each of a type at random, stacked by type in slot order onto `into`.
    public static void RollBlueprints(int count, Rng rng, List<BlueprintGain> into)
    {
        if (count <= 0) return;
        var counts = new int[Slots.Length];
        for (int i = 0; i < count; i++) counts[(int)RollBlueprintType(rng)]++;
        Stack(counts, into);
    }

    // Counts by slot type (index = (int)TypeEquipment) as stacks, in slot order, the empty ones left out.
    public static void Stack(int[] counts, List<BlueprintGain> into)
    {
        for (int t = 0; t < counts.Length && t < Slots.Length; t++)
            if (counts[t] > 0) into.Add(new BlueprintGain { Type = Slots[t], Count = counts[t] });
    }

    // The stacks from `from` on, into the store (one save).
    public void GiveBlueprints(IReadOnlyList<BlueprintGain> gains, int from = 0)
    {
        var add = new List<KeyValuePair<TypeEquipment, int>>();
        for (int i = from; i < gains.Count; i++) add.Add(new KeyValuePair<TypeEquipment, int>(gains[i].Type, gains[i].Count));
        Service.AddBlueprints(add);
    }

    public int Blueprints(TypeEquipment type) => Service.GetBlueprints(type);
    public Sprite BlueprintIcon(TypeEquipment type) => Service.GetBlueprintInfo(type)?.Icon;
    // "Weapon Blueprint": the name a tap on its tile gives.
    public string BlueprintName(TypeEquipment type) => Service.GetBlueprintInfo(type)?.Name;
    // A blueprint of a slot not rolled yet (a Daily Login day before its claim).
    public Sprite GenericBlueprintIcon => Service.GenericBlueprintIcon;

    // The random-gear card of a rarity (null: none, the caller shows the generic gear picture). The Epic1 / Epic2 steps
    // wear Epic's, and so on.
    public Sprite RandomGearCard(TypeRarity rarity)
    {
        int tier;
        switch (rarity)
        {
            case TypeRarity.Common: tier = 0; break;
            case TypeRarity.Rare: tier = 1; break;
            case TypeRarity.Epic:
            case TypeRarity.Epic1:
            case TypeRarity.Epic2: tier = 2; break;
            case TypeRarity.Legendary:
            case TypeRarity.Legendary1:
            case TypeRarity.Legendary2: tier = 3; break;
            default: tier = 4; break;
        }
        return _randomGearCards != null && tier < _randomGearCards.Length ? _randomGearCards[tier] : null;
    }

    // Cheat: `each` of every type.
    public void CheatBlueprints(int each)
    {
        var counts = new int[Slots.Length];
        for (int t = 0; t < counts.Length; t++) counts[t] = each;
        var gains = new List<BlueprintGain>();
        Stack(counts, gains);
        GiveBlueprints(gains);
    }

    // A rarity by a won run's drop weights (EquipmentRewardsAsset.WinRarityWeights): AFK rewards roll theirs so.
    public TypeRarity RollWinRarity(Rng rng) => (TypeRarity)rng.WeightedIndex(_rewards.WinRarityWeights);

    // That roll's weights, by TypeRarity: the Quick Patrol popup shows each rarity's chance.
    public IReadOnlyList<float> WinRarityWeights => _rewards.WinRarityWeights;

    // The config id of one item of the rarity, picked by rng, without giving it (a reward shown before it is taken);
    // null when the rarity has none. Give hands it over.
    public string RollItem(TypeRarity rarity, Rng rng) => Roll(Service, rarity, rng)?.ID;

    // Into the bag (new, so the tab's dot comes on) by config id. False when no config row has it. The caller saves.
    public bool Give(string id)
    {
        var s = Service;
        var info = s.GetInfo(id);
        if (info == null) return false;
        s.AddToBag(s.CreateItem(info));
        return true;
    }

    // Cheats: an empty bag and empty slots (the starter items stay given).
    public void CheatClear()
    {
        _save.Meta.Equipment[_equipment.bagSaveKey] = "[]";
        _save.Meta.Equipment[_equipment.heroSaveKey] = "{}";
        _save.Write();
        Service.Load();
    }

    // ---- IEquipmentHeroProvider
    public IReadOnlyList<string> HeroIds => Heroes;

    public string GetHeroName(string heroId) => MimicName;

    public int GetBaseHP(string heroId) => JsMath.Round(_database.Data.Rules.Mimic.Hp + TalentValue("hp"));

    public int GetBaseDamage(string heroId) => 0;

    public bool IsHeroUnlocked(string heroId, out string lockMessage)
    {
        lockMessage = string.Empty;
        return true;
    }

    private float TalentValue(string id)
    {
        foreach (var d in _database.Data.Talents)
            if (d.Id == id) return d.Per * _talents.LevelOf(id);
        return 0f;
    }

    // ---- ICurrencyProvider
    public int Coins => _coins.Coins;

    public bool TrySpend(int amount)
    {
        if (!_coins.TrySpend(amount)) return false;
        _save.Write();
        return true;
    }

    // ---- IEquipmentStorage
    public string Load(string key) => _save.Meta.Equipment.TryGetValue(key, out var json) ? json : string.Empty;

    public void Save(string key, string json)
    {
        _save.Meta.Equipment[key] = json;
        _save.Write();
    }
}
