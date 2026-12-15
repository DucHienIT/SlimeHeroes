using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Imba.Equipment.UI
{
    /// <summary>Main equipment screen: hero preview + 6 slots + bag list.</summary>
    public class EquipmentUI : MonoBehaviour
    {
        [SerializeField] private RawImage heroImage;
        [Tooltip("SubWeapon, Ring, Necklace")]
        [SerializeField] private ItemEquipmentUI[] leftSlots;
        [Tooltip("Hat, Shirt, Gloves")]
        [SerializeField] private ItemEquipmentUI[] rightSlots;
        [SerializeField] private TextMeshProUGUI heroNameText;
        [SerializeField] private TextMeshProUGUI hpText;
        [SerializeField] private TextMeshProUGUI attackText;
        [SerializeField] private Button prevHeroButton;
        [SerializeField] private Button nextHeroButton;
        [SerializeField] private LockNotiUI lockNotiUI;
        [SerializeField] private Transform equipmentListContent;
        [SerializeField] private GameObject itemEquipmentPrefab;
        [SerializeField] private GameObject infoItemEquipmentPopup;
        [SerializeField] private GameObject mergePopup;
        [Tooltip("Optional red dot on the Merge button, shown when any item can be merged.")]
        [SerializeField] private EquipmentNoticeDot mergeNotice;
        [Tooltip("Optional: puts the strongest bag item on every slot it beats (EquipmentService.AutoEquip).")]
        [SerializeField] private Button autoEquipButton;
        [Tooltip("Optional red dot on the Auto Equip button, shown when some slot has a stronger item in the bag.")]
        [SerializeField] private EquipmentNoticeDot autoEquipNotice;

        private static readonly TypeEquipment[] LeftSlotTypes = { TypeEquipment.SubWeapon, TypeEquipment.Ring, TypeEquipment.Necklace };
        private static readonly TypeEquipment[] RightSlotTypes = { TypeEquipment.Hat, TypeEquipment.Shirt, TypeEquipment.Gloves };

        private readonly List<ItemEquipmentUI> _bagItems = new List<ItemEquipmentUI>();
        private int _heroIndex;
        // The stats last drawn and whose they were (null: none drawn this visit), so a change of them raises
        // EquipmentUIEvents.HeroStatsChanged (Mimic Gobble, 2026-12-07: the power up / down effect).
        private string _shownHero;
        private int _shownAttack, _shownHp;

        public string CurrentHeroId { get; private set; }

        private static EquipmentService Service => EquipmentService.Instance;

        private void Start()
        {
            if (infoItemEquipmentPopup != null) infoItemEquipmentPopup.SetActive(false);
            if (autoEquipButton != null) autoEquipButton.onClick.AddListener(AutoEquip);
        }

        // Leaving the screen (the game's menu switching tab) closes its popups, so it always comes back on the
        // equipment panel alone (Mimic Gobble, 2026-11-12), and takes the new dots off the cards it showed
        // (Mimic Gobble, 2026-12-03: a dot left on every untapped card read as stuck).
        private void OnDisable()
        {
            if (infoItemEquipmentPopup != null) infoItemEquipmentPopup.SetActive(false);
            if (mergePopup != null) mergePopup.SetActive(false);
            Service?.MarkNoticedSeen();
            _shownHero = null;
        }

        private void OnEnable()
        {
            if (Service == null)
            {
                Debug.LogError("[Equipment] EquipmentService.Initialize must be called before opening the equipment UI.");
                return;
            }
            _heroIndex = 0;
            Service.NoticeNew();
            var heroes = Service.Heroes.HeroIds;
            Setup(heroes.Count > 0 ? heroes[0] : "0");
            EquipmentUIEvents.RaiseScreenShown(true);
        }

        public void Setup(string heroId)
        {
            CurrentHeroId = heroId;
            UpdateUI();
        }

        public void UpdateUI()
        {
            if (Service == null || CurrentHeroId == null) return;
            UpdateHeroDisplay();
            PopulateEquipmentList();
            if (mergeNotice != null) mergeNotice.SetVisible(Service.CanMergeAny());
            if (autoEquipNotice != null) autoEquipNotice.SetVisible(Service.CanAutoEquip(CurrentHeroId));
        }

        private void UpdateHeroDisplay()
        {
            heroNameText.text = Service.Heroes.GetHeroName(CurrentHeroId);
            // HP: total max HP. Attack: what the gear adds.
            int hp = Service.GetHeroHP(CurrentHeroId);
            int attack = Service.GetHeroDamage(CurrentHeroId) - Service.Heroes.GetBaseDamage(CurrentHeroId);
            if (hpText != null) hpText.text = " " + hp;
            if (attackText != null) attackText.text = " " + attack;

            for (int i = 0; i < leftSlots.Length && i < LeftSlotTypes.Length; i++)
                UpdateSlot(leftSlots[i], LeftSlotTypes[i]);
            for (int i = 0; i < rightSlots.Length && i < RightSlotTypes.Length; i++)
                UpdateSlot(rightSlots[i], RightSlotTypes[i]);

            Service.HeroPreview?.ShowHero(CurrentHeroId);
            if (heroImage != null) heroImage.enabled = Service.HeroPreview != null;

            bool multipleHeroes = Service.Heroes.HeroIds.Count > 1;
            if (prevHeroButton != null) prevHeroButton.gameObject.SetActive(multipleHeroes);
            if (nextHeroButton != null) nextHeroButton.gameObject.SetActive(multipleHeroes);

            if (lockNotiUI != null)
            {
                if (Service.Heroes.IsHeroUnlocked(CurrentHeroId, out string lockMessage)) lockNotiUI.Hide();
                else lockNotiUI.Show(lockMessage);
            }

            bool sameHero = _shownHero == CurrentHeroId;
            int attackDelta = attack - _shownAttack, hpDelta = hp - _shownHp;
            _shownHero = CurrentHeroId;
            _shownAttack = attack;
            _shownHp = hp;
            if (sameHero && (attackDelta != 0 || hpDelta != 0))
                EquipmentUIEvents.RaiseHeroStatsChanged(new HeroStatsChange(attackDelta, hpDelta, attackText, hpText));
        }

        private void UpdateSlot(ItemEquipmentUI slot, TypeEquipment type)
        {
            if (slot != null)
                slot.SetItem(Service.GetEquipped(CurrentHeroId, type), true, OnItemClicked);
        }

        private void PopulateEquipmentList()
        {
            foreach (var item in _bagItems) Destroy(item.gameObject);
            _bagItems.Clear();

            foreach (var equip in Service.GetSortedBag())
            {
                var itemObj = Instantiate(itemEquipmentPrefab, equipmentListContent);
                itemObj.SetActive(true);
                var itemUI = itemObj.GetComponent<ItemEquipmentUI>();
                // The bag's cards wear the new dot alone; "can merge" is on the Merge button and in the merge popup.
                itemUI.SetItem(equip, false, OnItemClicked, isNew: equip.New);
                _bagItems.Add(itemUI);
            }
        }

        private void OnItemClicked(EquipmentItemData equipment, bool isEquipped)
        {
            // Its info opened: its card and its copies' cards drop the new dot.
            Service.MarkSeen(equipment);
            foreach (var card in _bagItems)
                if (card.ItemEquipmentData != null && card.ItemEquipmentData.Id == equipment.Id)
                    card.SetItem(card.ItemEquipmentData, false, OnItemClicked, isNew: card.ItemEquipmentData.New);
            infoItemEquipmentPopup.SetActive(true);
            infoItemEquipmentPopup.GetComponent<InfoItemEquipmentPopup>().Setup(equipment, isEquipped, this);
        }

        public void EquipItem(EquipmentItemData equipment)
        {
            var info = Service.GetInfo(equipment.Id);
            var previous = info != null ? Service.GetEquipped(CurrentHeroId, info.Type) : null;
            Service.Equip(CurrentHeroId, equipment);
            // The host's equip animation starts on the item's bag card, the one tapped to open the popup (Mimic Gobble,
            // 2026-12-07: from the popup's own card it read as coming from nowhere once the popup closed).
            RaiseEquipped(equipment, previous, BagCard(equipment));
            UpdateUI();
        }

        // Before the redraw, so the host's equip animation comes before the power effect (HeroStatsChanged) and finds the
        // bag cards still in place (Mimic Gobble, 2026-12-07).
        private void RaiseEquipped(EquipmentItemData item, EquipmentItemData previous, RectTransform from)
        {
            var info = Service.GetInfo(item.Id);
            if (info == null || Service.GetEquipped(CurrentHeroId, info.Type) != item) return;
            var slot = SlotOf(info.Type);
            if (slot != null)
                EquipmentUIEvents.RaiseItemEquipped(new ItemEquip(item, previous == item ? null : previous, from, (RectTransform)slot.transform));
        }

        private ItemEquipmentUI SlotOf(TypeEquipment type)
        {
            int i = System.Array.IndexOf(LeftSlotTypes, type);
            if (i >= 0) return i < leftSlots.Length ? leftSlots[i] : null;
            i = System.Array.IndexOf(RightSlotTypes, type);
            return i >= 0 && i < rightSlots.Length ? rightSlots[i] : null;
        }

        // The bag's card of an item (null: none shown).
        private RectTransform BagCard(EquipmentItemData item)
        {
            foreach (var card in _bagItems)
                if (card != null && card.ItemEquipmentData == item) return (RectTransform)card.transform;
            return null;
        }

        public void UnequipItem(EquipmentItemData equipment)
        {
            Service.Unequip(CurrentHeroId, equipment);
            UpdateUI();
        }

        public void PrevHero() => ChangeHero(-1);

        public void NextHero() => ChangeHero(1);

        private void ChangeHero(int step)
        {
            var heroes = Service.Heroes.HeroIds;
            if (heroes.Count == 0) return;
            EquipmentUIEvents.RaiseButtonClicked();
            _heroIndex = (_heroIndex + step + heroes.Count) % heroes.Count;
            CurrentHeroId = heroes[_heroIndex];
            UpdateHeroDisplay();
        }

        public void AutoEquip()
        {
            EquipmentUIEvents.RaiseButtonClicked();
            // What each slot held, so each slot it fills plays the equip animation from its item's bag card.
            int left = LeftSlotTypes.Length, n = left + RightSlotTypes.Length;
            var was = new EquipmentItemData[n];
            for (int i = 0; i < n; i++) was[i] = Service.GetEquipped(CurrentHeroId, i < left ? LeftSlotTypes[i] : RightSlotTypes[i - left]);
            if (Service.AutoEquip(CurrentHeroId) <= 0) return;
            for (int i = 0; i < n; i++)
            {
                var now = Service.GetEquipped(CurrentHeroId, i < left ? LeftSlotTypes[i] : RightSlotTypes[i - left]);
                if (now != null && now != was[i]) RaiseEquipped(now, was[i], BagCard(now));
            }
            UpdateUI();
        }

        public void OpenPoupMerge()
        {
            EquipmentUIEvents.RaiseButtonClicked();
            mergePopup.SetActive(true);
        }
    }
}
