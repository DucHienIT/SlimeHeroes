using System.Collections.Generic;
using Imba.Equipment;
using Imba.Equipment.UI;
using UnityEngine;

// The Equipment tab (where the Items tab was; the items moved to the Encyclopedia): holds the Imba Equipment
// module's screen (Modules/Equipment/Prefabs/EquipmentScreen.prefab), which draws itself from EquipmentService
// when it is enabled and after each of its own actions (equip, merge, level up). EquipmentManager has the
// service up before this page ever shows, so there is nothing to redraw here. Coming in, the screen's pieces
// and then its bag's cards pop in one by one, as the other tabs' cards do.
public class EquipmentPage : MenuPage
{
    // The screen's fixed pieces in cascade order, top to bottom: the Mimic, the slots row by row, the stats, the
    // name, the EQUIPMENT band.
    [SerializeField] private Transform[] _pieces;
    // The bag list's content: its cards come in after the pieces, in list order.
    [SerializeField] private Transform _bag;

    public override void Refresh() { }

    private void OnEnable() => EquipmentUIEvents.UpgradeFailed += OnUpgradeFailed;
    private void OnDisable() => EquipmentUIEvents.UpgradeFailed -= OnUpgradeFailed;

    // The item popup's Level Up refused: say what is short.
    private void OnUpgradeFailed(UpgradeResult result)
    {
        if (Ctx == null) return;
        string why = result == UpgradeResult.NotEnoughBlueprints ? "Not enough blueprints"
            : result == UpgradeResult.NotEnoughCoins ? "Not enough coins" : null;
        if (why == null) return;
        UiSfx.Play(UiSfx.Denied);
        Ctx.Toast.Show(why, true);
    }

    protected override void Cascade(List<Transform> into)
    {
        foreach (var p in _pieces) if (p.gameObject.activeInHierarchy) into.Add(p);
        // The screen rebuilt its bag as it was enabled: the cards just made are the last Bag.Count active children
        // (the ones they replaced are destroyed only at the end of the frame).
        int first = into.Count;
        int count = Ctx.Equipment.Service.Bag.Count;
        for (int i = _bag.childCount - 1; i >= 0 && into.Count - first < count; i--)
        {
            var card = _bag.GetChild(i);
            if (card.gameObject.activeSelf) into.Insert(first, card);
        }
    }
}
