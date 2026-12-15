using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Imba.Equipment.UI
{
    /// <summary>Merge screen: pick 3 identical items → preview result → merge.
    /// slots[0] = result preview, slots[1..3] = inputs.</summary>
    public class MergeUI : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI hpText;
        [SerializeField] private TextMeshProUGUI damageText;
        [SerializeField] private ItemEquipmentUI[] slots;
        [SerializeField] private GameObject[] slotsBG;
        [SerializeField] private Transform availableItemsContent;
        [SerializeField] private Button mergeButton;
        [SerializeField] private Button backButton;
        [SerializeField] private GameObject itemEquipmentPrefab;
        [SerializeField] private EquipmentUI equipmentUI;
        [SerializeField] private MergeCompletePopup mergeCompletePopup;

        private const int InputCount = 3;
        private readonly EquipmentItemData[] _inputs = new EquipmentItemData[InputCount + 1]; // index 1..3 used
        private readonly List<ItemEquipmentUI> _listItems = new List<ItemEquipmentUI>();
        private List<EquipmentItemData> _available = new List<EquipmentItemData>();
        private readonly List<RectTransform> _gathering = new List<RectTransform>();
        // The host's merge effect is playing: the merge happens when it calls back.
        private bool _merging;

        private static EquipmentService Service => EquipmentService.Instance;

        private void OnEnable()
        {
            ResetSelection();
            EquipmentUIEvents.RaiseScreenShown(false);
        }

        private void OnDisable()
        {
            if (mergeCompletePopup != null) mergeCompletePopup.gameObject.SetActive(false);
            // Refresh the equipment screen behind (skipped while the scene is unloading).
            if (equipmentUI != null && equipmentUI.isActiveAndEnabled) equipmentUI.UpdateUI();
        }

        private void ResetSelection()
        {
            _merging = false;
            for (int i = 1; i <= InputCount; i++) _inputs[i] = null;
            _available = Service.Bag.Where(i => i != null && !EquipmentService.IsMaxRarity(i.Rarity)).ToList();

            foreach (var slot in slots) slot.Clear();
            slotsBG[0].SetActive(true);
            slotsBG[1].SetActive(true);
            slotsBG[2].SetActive(false);
            slotsBG[3].SetActive(false);
            ShowPreview(null);
            PopulateList();
            UpdateMergeButton();
        }

        private void PopulateList()
        {
            foreach (var item in _listItems) Destroy(item.gameObject);
            _listItems.Clear();

            var first = _inputs[1];
            // The items with three copies first (they wear the merge dot), the rest after in the bag's order, so
            // the ones still short of three stay in sight (Mimic Gobble, 2026-11-12).
            foreach (var equip in Service.Sort(_available).OrderByDescending(i => Service.CanMerge(i.Id)))
            {
                if (first != null && !Service.IsMergeCompatible(equip, first)) continue;
                var itemObj = Instantiate(itemEquipmentPrefab, availableItemsContent);
                itemObj.SetActive(true);
                var itemUI = itemObj.GetComponent<ItemEquipmentUI>();
                itemUI.SetItem(equip, false, OnSelectItem, showMergeNotice: true);
                _listItems.Add(itemUI);
            }
        }

        private void OnSelectItem(EquipmentItemData item, bool _)
        {
            for (int i = 1; i <= InputCount; i++)
            {
                if (_inputs[i] != null) continue;
                if (i > 1 && !Service.IsMergeCompatible(item, _inputs[1])) return;
                AssignToSlot(i, item);
                return;
            }
        }

        private void AssignToSlot(int index, EquipmentItemData item)
        {
            _available.Remove(item);
            _inputs[index] = item;
            slots[index].SetItem(item, true, OnRemoveFromSlot);
            if (index == 1)
            {
                slotsBG[2].SetActive(true);
                slotsBG[3].SetActive(true);
            }
            ShowPreview(Service.PreviewMerge(_inputs.Skip(1)));
            PopulateList();
            UpdateMergeButton();
        }

        private void OnRemoveFromSlot(EquipmentItemData item, bool _)
        {
            int index = System.Array.IndexOf(_inputs, item);
            if (index < 1) return;

            if (index == 1)
            {
                // Removing the first item resets the whole selection.
                ResetSelection();
                return;
            }

            _inputs[index] = null;
            _available.Add(item);
            slots[index].Clear();
            ShowPreview(Service.PreviewMerge(_inputs.Skip(1)));
            PopulateList();
            UpdateMergeButton();
        }

        private void ShowPreview(EquipmentItemData result)
        {
            InfoItemEquipmentPopup.ShowStat(damageText, hpText, result);
            if (result != null) slots[0].SetItem(result, false, null);
            else slots[0].Clear();
        }

        private void UpdateMergeButton()
        {
            bool canMerge = _inputs.Skip(1).All(i => i != null) &&
                            _inputs.Skip(2).All(i => Service.IsMergeCompatible(i, _inputs[1]));
            mergeButton.gameObject.SetActive(canMerge);
        }

        public void OnMergeButtonClicked()
        {
            if (_merging) return;
            EquipmentUIEvents.RaiseButtonClicked();
            var effect = EquipmentUIEvents.MergeEffect;
            if (effect == null)
            {
                DoMerge();
                return;
            }
            _merging = true;
            mergeButton.gameObject.SetActive(false);
            _gathering.Clear();
            for (int i = 1; i <= InputCount; i++) _gathering.Add((RectTransform)slots[i].transform);
            effect.PlayGather(_gathering, (RectTransform)slots[0].transform, () =>
            {
                if (!_merging || !isActiveAndEnabled) return;
                _merging = false;
                DoMerge();
            });
        }

        private void DoMerge()
        {
            var result = Service.Merge(_inputs.Skip(1).ToList());
            if (result == null)
            {
                UpdateMergeButton();
                return;
            }
            ResetSelection();
            mergeCompletePopup.Setup(result);
            EquipmentUIEvents.MergeEffect?.PlayReveal(mergeCompletePopup.Card);
        }

        public void OnBackMergeButtonClicked()
        {
            if (_merging) return;
            EquipmentUIEvents.RaiseButtonClicked();
            gameObject.SetActive(false);
        }
    }
}
