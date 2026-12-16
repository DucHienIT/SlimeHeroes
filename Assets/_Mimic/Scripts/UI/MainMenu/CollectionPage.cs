using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

// The Encyclopedia's Items page: an album of collectible cards (2026-12-16; the old menu's Units page, UNLOCKED over TO
// BE UNLOCKED, before), one grid in the demo's item order (first chapter, then rarity), each card face up once the item
// was gobbled and face down before. A card shows the best star ever owned, and an evolved item its evolution name. Every star an item reaches pays coins once
// (CollectionManager): a card with coins waiting wears a red "!" and a tap collects them; COLLECT ALL (shown
// only while some wait) takes them all. Items have no level to buy.
public class CollectionPage : MenuPage
{
    private static readonly string[] RarityNames = { "STARTER", "COMMON", "RARE", "EPIC" };

    // An item's rarity on its card (the tag) and on the big card. Off since 2026-11-09 (the user's
    // call: items are not told apart by rarity for now); tick it to bring them back. The order still goes by rarity.
    [SerializeField] private bool _showRarity;
    [SerializeField] private ScrollRect _scroll;
    [SerializeField] private TMP_Text _summary;
    [FormerlySerializedAs("_unlocked")] [SerializeField] private ItemSection _cards;
    [Header("Rewards")]
    [SerializeField] private Button _collectAll;
    // The coins COLLECT ALL pays.
    [SerializeField] private TMP_Text _collectAllCoins;
    [SerializeField] private CoinBurst _burst;
    // COLLECT ALL pops in as it comes on.
    [SerializeField] private float _popTime;


    protected override void OnInit() => _collectAll.onClick.AddListener(CollectAll);

    protected override void OnShown() => _scroll.verticalNormalizedPosition = 1f;

    public override void Refresh()
    {
        var data = Ctx.Data;
        var items = Ctx.Collection;
        var order = Menu.Lists.ItemOrder;
        int evolveAt = data.Rules.Star.EvolveAt;
        int got = 0;
        for (int i = 0; i < order.Count; i++)
        {
            string id = order[i];
            var def = data.Item(id);
            int best = items.ItemBest(id);
            bool owned = best > 0;
            if (owned) got++;
            var card = _cards.Card(i);
            card.Set(owned ? NameAt(def, best, evolveAt) : "", best, owned ? Tag(def, best, evolveAt) : "",
                owned, Ctx.Palette.ItemType(def.Type), UiFormat.ChapterLabel(def.Chapter), items.ItemStarsUnpaid(id) > 0,
                () => Tap(id, card));
            if (owned) card.Art.Set(Ctx, def, true);
        }
        _cards.End(order.Count);
        _summary.text = "Found " + UiFormat.Hi(got + "/" + order.Count);

        bool waiting = items.UnpaidItems > 0;
        if (waiting && !_collectAll.gameObject.activeSelf && isActiveAndEnabled) UiTween.Pop(_collectAll.transform, _popTime);
        _collectAll.gameObject.SetActive(waiting);
        if (waiting) _collectAllCoins.text = UiFormat.N(items.UnpaidCoins);
    }

    protected override void Cascade(List<Transform> into)
    {
        _cards.AddCards(into);
    }

    // Coins waiting: collect them; else the item's details.
    private void Tap(string id, ItemCard card)
    {
        if (Ctx.Collection.ItemStarsUnpaid(id) > 0)
        {
            Collected(Ctx.Collection.CollectItem(id), (RectTransform)card.transform);
            return;
        }
        UiSfx.Play(UiSfx.Tap);
        var order = Menu.Lists.ItemOrder;
        Ctx.Dialogs.Item.Show(order, order.IndexOf(id), _showRarity, (RectTransform)card.transform);
    }

    private void CollectAll()
    {
        if (Ctx.Collection.UnpaidItems == 0) return;
        Collected(Ctx.Collection.CollectAllItems(), (RectTransform)_collectAll.transform);
    }

    // The coins fan up from where they were taken; the top bar counts up to the new total.
    private void Collected(int coins, RectTransform from)
    {
        UiSfx.Play(UiSfx.Coins);
        if (coins > 0) _burst.Play(from, coins);
    }

    // The evolution's name once the best star has evolved it, else the item's.
    public static string NameAt(ItemDef def, int best, int evolveAt)
    {
        if (best >= evolveAt)
            foreach (var evo in def.Evos) if (evo.Star == best) return evo.Name;
        return def.Name;
    }

    // "EVOLVED", else the rarity when it shows, else none.
    private string Tag(ItemDef def, int best, int evolveAt) =>
        best >= evolveAt ? "EVOLVED" : !_showRarity ? ""
        : def.Rarity >= 0 && def.Rarity < RarityNames.Length ? RarityNames[def.Rarity] : RarityNames[0];
}
