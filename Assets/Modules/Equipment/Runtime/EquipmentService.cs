using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using UnityEngine;

namespace Imba.Equipment
{
    /// <summary>
    /// Owns all equipment state (bag + items equipped per hero) and rules (equip, merge, upgrade, stats).
    /// The host game calls <see cref="Initialize"/> once at startup, before any equipment UI is enabled.
    ///
    /// Item id convention (ButtonClash data): "TTRRNN" — TT = slot type, RR = rarity index, NN = item number.
    /// Merging bumps RR; the icon is shared by NN (see <see cref="EquipmentIconDatabase.imageKeyLength"/>).
    /// If ids don't follow it, merge falls back to "same Name, next Rarity" in the item config.
    /// </summary>
    public class EquipmentService
    {
        public static EquipmentService Instance { get; private set; }

        public EquipmentDatabase Database { get; }
        public IEquipmentHeroProvider Heroes { get; }
        public ICurrencyProvider Currency { get; }
        public IEquipmentIconProvider Icons { get; set; }
        public IEquipmentHeroPreview HeroPreview { get; set; }

        /// <summary>Raised after any change to bag/equipped items (equip, merge, upgrade, add, load).</summary>
        public event Action Changed;
        public event Action<string, EquipmentItemData> ItemEquipped;
        public event Action<string, EquipmentItemData> ItemUnequipped;
        public event Action<EquipmentItemData> ItemMerged;
        public event Action<EquipmentItemData> ItemUpgraded;

        private readonly IEquipmentStorage _storage;
        private readonly Dictionary<string, EquipmentInfData> _infoById = new Dictionary<string, EquipmentInfData>();
        private List<EquipmentItemData> _bag = new List<EquipmentItemData>();
        private Dictionary<string, EquipmentHeroData> _heroes = new Dictionary<string, EquipmentHeroData>();
        // Blueprints owned, keyed by TypeEquipment name (like EquipmentHeroData.Equipment).
        private Dictionary<string, int> _blueprints = new Dictionary<string, int>();

        public IReadOnlyList<EquipmentItemData> Bag => _bag;

        public static EquipmentService Initialize(
            EquipmentDatabase database,
            IEquipmentHeroProvider heroes,
            ICurrencyProvider currency,
            IEquipmentIconProvider icons = null,
            IEquipmentStorage storage = null)
        {
            Instance = new EquipmentService(database, heroes, currency, icons, storage);
            Instance.Load();
            return Instance;
        }

        private EquipmentService(EquipmentDatabase database, IEquipmentHeroProvider heroes, ICurrencyProvider currency,
            IEquipmentIconProvider icons, IEquipmentStorage storage)
        {
            Database = database ? database : throw new ArgumentNullException(nameof(database));
            Heroes = heroes ?? throw new ArgumentNullException(nameof(heroes));
            Currency = currency ?? throw new ArgumentNullException(nameof(currency));
            Icons = icons ?? database.icons;
            _storage = storage ?? new PlayerPrefsEquipmentStorage();

            if (database.items != null)
                foreach (var info in database.items.Data)
                    if (info != null && !string.IsNullOrEmpty(info.ID))
                        _infoById[info.ID] = info;
        }

        #region Save / Load

        public void Load()
        {
            _bag = Deserialize<List<EquipmentItemData>>(Database.bagSaveKey) ?? new List<EquipmentItemData>();
            _heroes = Deserialize<Dictionary<string, EquipmentHeroData>>(Database.heroSaveKey)
                      ?? new Dictionary<string, EquipmentHeroData>();
            _blueprints = Deserialize<Dictionary<string, int>>(Database.blueprintSaveKey) ?? new Dictionary<string, int>();

            // Drop corrupted entries and resync rarity from config.
            _bag.RemoveAll(i => !IsValid(i));
            _bag.ForEach(Normalize);
            foreach (var hero in _heroes.Values)
            {
                if (hero.Equipment == null) hero.Equipment = new Dictionary<string, EquipmentItemData>();
                foreach (var key in hero.Equipment.Keys.ToList())
                {
                    if (IsValid(hero.Equipment[key])) Normalize(hero.Equipment[key]);
                    else hero.Equipment.Remove(key);
                }
            }

            GiveStarterItemsOnce();
            Changed?.Invoke();
        }

        public void Save()
        {
            _storage.Save(Database.bagSaveKey, JsonConvert.SerializeObject(_bag));
            _storage.Save(Database.heroSaveKey, JsonConvert.SerializeObject(_heroes));
            _storage.Save(Database.blueprintSaveKey, JsonConvert.SerializeObject(_blueprints));
        }

        private T Deserialize<T>(string key) where T : class
        {
            string json = _storage.Load(key);
            if (string.IsNullOrEmpty(json)) return null;
            try { return JsonConvert.DeserializeObject<T>(json); }
            catch (Exception e)
            {
                Debug.LogError($"[Equipment] Corrupted save '{key}', resetting. {e.Message}");
                return null;
            }
        }

        private void GiveStarterItemsOnce()
        {
            if (Database.starterItemIds == null || Database.starterItemIds.Count == 0) return;
            if (PlayerPrefs.GetInt(Database.starterGivenKey, 0) == 1) return;
            PlayerPrefs.SetInt(Database.starterGivenKey, 1);
            AddToBag(Database.starterItemIds.Select(GetInfo).Where(i => i != null));
        }

        #endregion

        #region Config lookups

        public EquipmentInfData GetInfo(string id) =>
            id != null && _infoById.TryGetValue(id, out var info) ? info : null;

        public IReadOnlyList<EquipmentInfData> AllItems =>
            Database.items != null ? Database.items.Data : (IReadOnlyList<EquipmentInfData>)Array.Empty<EquipmentInfData>();

        public TypeEquipment GetEquipmentType(string id) => GetInfo(id)?.Type ?? TypeEquipment.SubWeapon;

        public Color GetRarityColor(TypeRarity rarity) =>
            Database.rarityColors != null ? Database.rarityColors.GetColor(rarity) : Color.white;

        public RankUpBonusInfoData GetRankUpInfo(TypeRarity rarity) =>
            Database.rankUp != null ? Database.rankUp.Data.FirstOrDefault(r => r.Rarity == rarity) : null;

        /// <summary>Sub-tier stars shown on the item card (Epic1 = 1 star, Epic2 = 2 stars...).</summary>
        public int GetStar(TypeRarity rarity)
        {
            switch (rarity)
            {
                case TypeRarity.Epic1:
                case TypeRarity.Legendary1:
                case TypeRarity.Immortal1:
                    return 1;
                case TypeRarity.Epic2:
                case TypeRarity.Legendary2:
                case TypeRarity.Immortal2:
                    return 2;
            }
            return 0;
        }

        public static bool IsMaxRarity(TypeRarity rarity) => rarity == EnumMax<TypeRarity>();

        public static TypeRarity GetNextRarity(TypeRarity rarity) => IsMaxRarity(rarity) ? rarity : rarity + 1;

        public void LoadIcon(string itemId, Action<Sprite> onLoaded)
        {
            if (Icons == null) { onLoaded?.Invoke(null); return; }
            Icons.LoadIcon(itemId, onLoaded);
        }

        #endregion

        #region Bag

        public EquipmentItemData CreateItem(EquipmentInfData info)
        {
            var item = new EquipmentItemData { Id = info.ID, Level = 0 };
            ApplyStats(item);
            return item;
        }

        /// <summary>The slot's items grow Damage on level up and merge; the other slots grow HP
        /// (<see cref="EquipmentDatabase.damageSlots"/>).</summary>
        public bool GrowsDamage(TypeEquipment slot) => Database.damageSlots != null && Database.damageSlots.Contains(slot);

        /// <summary>Sets the item's rarity, HP and Damage from the config and its level: its rarity's row, plus the
        /// rank-up gain of every rarity up its chain to its own (so a merged item equals a dropped one), plus its level
        /// times its rarity's level gain. A damage slot gains Damage only, any other slot HP only.</summary>
        public void ApplyStats(EquipmentItemData item)
        {
            var info = item != null ? GetInfo(item.Id) : null;
            if (info == null) return;
            bool damage = GrowsDamage(info.Type);
            int gain = 0;
            if (Database.rankUp != null)
                foreach (var rule in Database.rankUp.Data)
                    if (rule.Rarity <= info.Rarity)
                        gain += damage ? rule.DamageRankUp : rule.HPRankUp;
            var own = GetRankUpInfo(info.Rarity);
            if (own != null) gain += item.Level * (damage ? own.DamageLevelUp : own.HPLevelUp);
            item.Rarity = info.Rarity;
            item.Damage = info.Damage + (damage ? gain : 0);
            item.HP = info.HP + (damage ? 0 : gain);
        }

        public void AddToBag(IEnumerable<EquipmentInfData> items)
        {
            foreach (var info in items)
                if (info != null)
                {
                    var item = CreateItem(info);
                    item.New = true;
                    _bag.Add(item);
                }
            Save();
            Changed?.Invoke();
        }

        public void AddToBag(EquipmentItemData item)
        {
            if (!IsValid(item)) return;
            Normalize(item);
            item.New = true;
            _bag.Add(item);
            Save();
            Changed?.Invoke();
        }

        /// <summary>Rarity desc, then rarity index in id, then level desc, then slot type.</summary>
        public List<EquipmentItemData> Sort(IEnumerable<EquipmentItemData> items) =>
            items.Where(IsValid)
                .OrderByDescending(i => i.Rarity)
                .ThenBy(i => IdPart(i.Id, 2))
                .ThenByDescending(i => i.Level)
                .ThenBy(i => IdPart(i.Id, 0))
                .ToList();

        public List<EquipmentItemData> GetSortedBag() => Sort(_bag);

        /// <summary>Some new bag item came in since the equipment screen was last opened (the game's menu tab dot).</summary>
        public bool HasNew => _bag.Any(i => IsValid(i) && i.New && !i.Noticed);

        /// <summary>The equipment screen opened: the new items stop counting for <see cref="HasNew"/> (their cards keep
        /// their dots until <see cref="MarkSeen"/>).</summary>
        public void NoticeNew()
        {
            bool any = false;
            foreach (var item in _bag)
                if (IsValid(item) && item.New && !item.Noticed)
                {
                    item.Noticed = true;
                    any = true;
                }
            if (!any) return;
            Save();
            Changed?.Invoke();
        }

        /// <summary>The equipment screen closed: every new item it showed (<see cref="EquipmentItemData.Noticed"/>) is not
        /// new any more, so its card's dot goes. One that came in while the screen was open keeps its dot.</summary>
        public void MarkNoticedSeen()
        {
            bool any = false;
            foreach (var item in _bag)
                if (IsValid(item) && item.New && item.Noticed)
                {
                    item.New = false;
                    any = true;
                }
            if (!any) return;
            Save();
            Changed?.Invoke();
        }

        /// <summary>The item's info was opened: it and every copy of it (same id) in the bag are not new any more.</summary>
        public void MarkSeen(EquipmentItemData item)
        {
            if (!IsValid(item)) return;
            bool any = item.New;
            item.New = false;
            foreach (var copy in _bag)
                if (IsValid(copy) && copy.New && copy.Id == item.Id)
                {
                    copy.New = false;
                    any = true;
                }
            if (!any) return;
            Save();
            Changed?.Invoke();
        }

        #endregion

        #region Equip

        public EquipmentHeroData GetHeroEquipment(string heroId)
        {
            if (!_heroes.TryGetValue(heroId, out var data) || data == null)
            {
                data = new EquipmentHeroData();
                _heroes[heroId] = data;
            }
            return data;
        }

        public EquipmentItemData GetEquipped(string heroId, TypeEquipment slot) =>
            GetHeroEquipment(heroId).Equipment.TryGetValue(slot.ToString(), out var item) && IsValid(item) ? item : null;

        public bool IsEquipped(string heroId, EquipmentItemData item) =>
            item != null && GetHeroEquipment(heroId).Equipment.Values.Contains(item);

        /// <summary>Moves <paramref name="item"/> from the bag to its slot; the item already in that slot goes back to the bag.</summary>
        public void Equip(string heroId, EquipmentItemData item)
        {
            if (!IsValid(item)) return;
            var hero = GetHeroEquipment(heroId);
            string key = GetEquipmentType(item.Id).ToString();
            if (hero.Equipment.TryGetValue(key, out var previous) && IsValid(previous))
                _bag.Add(previous);
            hero.Equipment[key] = item;
            item.New = false;
            _bag.Remove(item);
            Save();
            ItemEquipped?.Invoke(heroId, item);
            Changed?.Invoke();
        }

        public void Unequip(string heroId, EquipmentItemData item)
        {
            if (!IsValid(item)) return;
            var hero = GetHeroEquipment(heroId);
            string key = GetEquipmentType(item.Id).ToString();
            if (hero.Equipment.TryGetValue(key, out var current) && current == item)
                hero.Equipment.Remove(key);
            if (!_bag.Contains(item)) _bag.Add(item);
            Save();
            ItemUnequipped?.Invoke(heroId, item);
            Changed?.Invoke();
        }

        /// <summary>Which of two items of one slot is the stronger: Damage, then HP, then rarity, then level
        /// (&gt; 0: <paramref name="a"/>). Ties are not stronger, so auto equip keeps what is on.</summary>
        public static int CompareStrength(EquipmentItemData a, EquipmentItemData b)
        {
            if (a == null || b == null) return a != null ? 1 : b != null ? -1 : 0;
            if (a.Damage != b.Damage) return a.Damage.CompareTo(b.Damage);
            if (a.HP != b.HP) return a.HP.CompareTo(b.HP);
            if (a.Rarity != b.Rarity) return a.Rarity.CompareTo(b.Rarity);
            return a.Level.CompareTo(b.Level);
        }

        /// <summary>The bag's strongest item for <paramref name="slot"/> if it beats what the hero wears there (or
        /// the slot is empty), else null.</summary>
        public EquipmentItemData GetBetter(string heroId, TypeEquipment slot)
        {
            EquipmentItemData best = GetEquipped(heroId, slot), pick = null;
            foreach (var item in _bag)
            {
                if (!IsValid(item) || GetEquipmentType(item.Id) != slot) continue;
                if (CompareStrength(item, best) > 0)
                {
                    best = item;
                    pick = item;
                }
            }
            return pick;
        }

        /// <summary>Some slot has a stronger item in the bag than the one on (or none on).</summary>
        public bool CanAutoEquip(string heroId)
        {
            foreach (TypeEquipment slot in Enum.GetValues(typeof(TypeEquipment)))
                if (GetBetter(heroId, slot) != null) return true;
            return false;
        }

        /// <summary>Puts the strongest bag item on every slot it beats (an empty slot takes the best there is); what
        /// it replaces goes back to the bag. Returns how many it put on.</summary>
        public int AutoEquip(string heroId)
        {
            var hero = GetHeroEquipment(heroId);
            int count = 0;
            foreach (TypeEquipment slot in Enum.GetValues(typeof(TypeEquipment)))
            {
                var item = GetBetter(heroId, slot);
                if (item == null) continue;
                string key = slot.ToString();
                if (hero.Equipment.TryGetValue(key, out var previous) && IsValid(previous)) _bag.Add(previous);
                hero.Equipment[key] = item;
                item.New = false;
                _bag.Remove(item);
                count++;
                ItemEquipped?.Invoke(heroId, item);
            }
            if (count == 0) return 0;
            Save();
            Changed?.Invoke();
            return count;
        }

        #endregion

        #region Merge

        public bool CanMergeAny() =>
            _bag.Where(i => IsValid(i) && !IsMaxRarity(i.Rarity))
                .GroupBy(i => i.Id)
                .Any(g => g.Count() >= Database.mergeCount);

        public bool CanMerge(string itemId)
        {
            var info = GetInfo(itemId);
            if (info == null || IsMaxRarity(info.Rarity)) return false;
            return _bag.Count(i => i != null && i.Id == itemId) >= Database.mergeCount;
        }

        /// <summary>Items can be merged together only if they are the exact same item (same id).</summary>
        public bool IsMergeCompatible(EquipmentItemData a, EquipmentItemData b) =>
            a != null && b != null && a.Id == b.Id && !IsMaxRarity(a.Rarity);

        /// <summary>The item produced by merging <paramref name="inputs"/> (null entries ignored), without changing state.
        /// It keeps the highest level among inputs and gains the rank-up stats of the new rarity.</summary>
        public EquipmentItemData PreviewMerge(IEnumerable<EquipmentItemData> inputs)
        {
            var list = inputs.Where(IsValid).ToList();
            if (list.Count == 0) return null;

            var highest = list.OrderByDescending(i => i.Level).First();
            var resultInfo = GetMergeResultInfo(highest.Id);
            if (resultInfo == null) return null;

            // The new rarity's stats at the kept item's level (ApplyStats): its row, the rank-up gains up to it (the
            // new rarity's on top of what the inputs had) and the level at the new rarity's gain.
            var result = new EquipmentItemData { Id = resultInfo.ID, Level = highest.Level };
            ApplyStats(result);
            return result;
        }

        /// <summary>Consumes exactly <see cref="EquipmentDatabase.mergeCount"/> identical bag items and adds the result to the bag.</summary>
        public EquipmentItemData Merge(IList<EquipmentItemData> inputs)
        {
            var list = inputs.Where(IsValid).ToList();
            if (list.Count != Database.mergeCount || list.Any(i => !IsMergeCompatible(i, list[0])) ||
                list.Any(i => !_bag.Contains(i)))
            {
                Debug.LogWarning("[Equipment] Invalid merge inputs.");
                return null;
            }

            var result = PreviewMerge(list);
            if (result == null) return null;

            foreach (var item in list) _bag.Remove(item);
            _bag.Add(result);
            Save();
            ItemMerged?.Invoke(result);
            Changed?.Invoke();
            return result;
        }

        private EquipmentInfData GetMergeResultInfo(string id)
        {
            var info = GetInfo(id);
            if (info == null || IsMaxRarity(info.Rarity)) return null;
            var nextRarity = GetNextRarity(info.Rarity);

            // 1) id convention TTRRNN: bump RR
            if (id.Length >= 4 && int.TryParse(id.Substring(2, 2), out int rr))
            {
                var byId = GetInfo(id.Substring(0, 2) + (rr + 1).ToString("D2") + id.Substring(4));
                if (byId != null && byId.Rarity == nextRarity) return byId;
            }
            // 2) fallback: same name, next rarity
            return AllItems.FirstOrDefault(i => i.Name == info.Name && i.Rarity == nextRarity);
        }

        #endregion

        #region Upgrade

        public int GetMaxLevel(EquipmentItemData item) => GetRankUpInfo(item.Rarity)?.UpgradeLvMax ?? 0;

        /// <summary>Levels are 0-based internally and displayed as Level + 1.</summary>
        public bool IsMaxLevel(EquipmentItemData item) => item.Level + 1 >= GetMaxLevel(item);

        /// <summary>Cost to go from display level (Level+1) to (Level+2).</summary>
        public int GetUpgradePrice(EquipmentItemData item) => GetUpgradeRow(item)?.Coin ?? 0;

        /// <summary>Blueprints of the item's slot it takes to go from display level (Level+1) to (Level+2).</summary>
        public int GetUpgradeBlueprints(EquipmentItemData item) => GetUpgradeRow(item)?.Blueprint ?? 0;

        private UpgradeCostData GetUpgradeRow(EquipmentItemData item)
        {
            if (Database.upgradeCost == null || item == null) return null;
            int targetLevel = item.Level + 2;
            return Database.upgradeCost.Data.FirstOrDefault(c => c.Level == targetLevel);
        }

        /// <summary>Spends the coins and the slot's blueprints of one level. Checks both before spending either.</summary>
        public UpgradeResult TryUpgrade(EquipmentItemData item)
        {
            if (!IsValid(item)) return UpgradeResult.InvalidItem;
            if (IsMaxLevel(item)) return UpgradeResult.MaxLevel;
            var slot = GetEquipmentType(item.Id);
            int blueprints = GetUpgradeBlueprints(item);
            if (GetBlueprints(slot) < blueprints) return UpgradeResult.NotEnoughBlueprints;
            if (!Currency.TrySpend(GetUpgradePrice(item))) return UpgradeResult.NotEnoughCoins;

            if (blueprints > 0) _blueprints[slot.ToString()] = GetBlueprints(slot) - blueprints;
            item.Level++;
            ApplyStats(item);
            Save();
            ItemUpgraded?.Invoke(item);
            Changed?.Invoke();
            return UpgradeResult.Success;
        }

        #endregion

        #region Blueprints

        /// <summary>Blueprints owned of one slot's type.</summary>
        public int GetBlueprints(TypeEquipment type) =>
            _blueprints.TryGetValue(type.ToString(), out int count) ? count : 0;

        /// <summary>Adds (or, negative, takes) blueprints of one slot's type, never below 0; saves.</summary>
        public void AddBlueprints(TypeEquipment type, int count) =>
            AddBlueprints(new[] { new KeyValuePair<TypeEquipment, int>(type, count) });

        /// <summary>Several types at once (a reward's stacks), one save.</summary>
        public void AddBlueprints(IEnumerable<KeyValuePair<TypeEquipment, int>> gains)
        {
            bool any = false;
            foreach (var g in gains)
            {
                if (g.Value == 0) continue;
                _blueprints[g.Key.ToString()] = Math.Max(0, GetBlueprints(g.Key) + g.Value);
                any = true;
            }
            if (!any) return;
            Save();
            Changed?.Invoke();
        }

        /// <summary>The type's name and icon; null when the config has none.</summary>
        public BlueprintInfoData GetBlueprintInfo(TypeEquipment type) =>
            Database.blueprints != null ? Database.blueprints.Data.FirstOrDefault(b => b != null && b.Type == type) : null;

        /// <summary>The icon of a blueprint of a slot not known yet (a reward before it is rolled).</summary>
        public Sprite GenericBlueprintIcon => Database.blueprints != null ? Database.blueprints.Generic : null;

        #endregion

        #region Bonuses & stats

        /// <summary>Config rows of the same item (same Name) split into unlocked (rarity ≤ item's) and locked.</summary>
        public (List<EquipmentInfData> Active, List<EquipmentInfData> Locked) GetActiveAndLocked(EquipmentInfData info)
        {
            var related = AllItems.Where(i => i.Name == info.Name).ToList();
            return (related.Where(i => i.Rarity <= info.Rarity).ToList(),
                    related.Where(i => i.Rarity > info.Rarity).ToList());
        }

        /// <summary>Display lines for every non-zero bonus of the item's rarity chain.</summary>
        public List<BonusItemData> GetBonusLines(EquipmentInfData info)
        {
            var (active, locked) = GetActiveAndLocked(info);
            var lines = new List<BonusItemData>();
            AddLines(active, BonusItemType.Active, lines);
            AddLines(locked, BonusItemType.Lock, lines);
            return lines;
        }

        private void AddLines(List<EquipmentInfData> rows, BonusItemType type, List<BonusItemData> lines)
        {
            foreach (var row in rows)
                foreach (TypeBonus bonus in Enum.GetValues(typeof(TypeBonus)))
                {
                    float value = row.GetBonus(bonus);
                    if (value == 0) continue;
                    lines.Add(new BonusItemData
                    {
                        Type = type,
                        TextInfo = string.Format(Database.GetBonusFormat(bonus), value),
                        Rarity = row.Rarity
                    });
                }
        }

        /// <summary>Sum of unlocked % bonuses of one type across all items equipped on the hero.</summary>
        public float GetTotalBonusPercent(string heroId, TypeBonus bonus) =>
            EquippedInfos(heroId).Sum(info => GetActiveAndLocked(info).Active.Sum(r => r.GetBonus(bonus)));

        /// <summary>Base HP (from the hero provider) + equipment flat HP + equipment Max HP %.</summary>
        public int GetHeroHP(string heroId) =>
            ApplyEquipment(heroId, Heroes.GetBaseHP(heroId), i => i.HP, TypeBonus.BonusMaxHP);

        /// <summary>Base damage (from the hero provider) + equipment flat damage + equipment Damage %.</summary>
        public int GetHeroDamage(string heroId) =>
            ApplyEquipment(heroId, Heroes.GetBaseDamage(heroId), i => i.Damage, TypeBonus.BonusDamage);

        private int ApplyEquipment(string heroId, int baseValue, Func<EquipmentItemData, int> flat, TypeBonus percentBonus)
        {
            var equipped = GetHeroEquipment(heroId).Equipment.Values.Where(IsValid).ToList();
            int total = baseValue + equipped.Sum(flat);
            int result = total;
            foreach (var item in equipped)
            {
                var info = GetInfo(item.Id);
                if (info == null) continue;
                float percent = GetActiveAndLocked(info).Active.Sum(r => r.GetBonus(percentBonus));
                result += Mathf.RoundToInt(percent / 100f * total);
            }
            return result;
        }

        private IEnumerable<EquipmentInfData> EquippedInfos(string heroId) =>
            GetHeroEquipment(heroId).Equipment.Values.Where(IsValid).Select(i => GetInfo(i.Id)).Where(i => i != null);

        #endregion

        #region Helpers

        private bool IsValid(EquipmentItemData item) => item != null && !string.IsNullOrEmpty(item.Id);

        private void Normalize(EquipmentItemData item)
        {
            var info = GetInfo(item.Id);
            if (info != null) item.Rarity = info.Rarity;
        }

        private static int IdPart(string id, int start) =>
            id != null && id.Length >= start + 2 && int.TryParse(id.Substring(start, 2), out int v) ? v : 0;

        private static T EnumMax<T>() where T : Enum => Enum.GetValues(typeof(T)).Cast<T>().Max();

        #endregion
    }
}
