using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// The Encyclopedia's Enemies page (the demo's Bestiary, Menu.foeHTML): every foe by the chapter it first appears in
// (MenuData.FoeChapters: the loops add only the chapter that brings a foe of its own). Every foe met pays coins once
// (CollectionManager), as the Items page's stars do: a tile with coins waiting wears a red "!" and a tap collects
// them; COLLECT ALL (shown only while some wait) takes them all.
public class BestiaryPage : BookPage
{
    [Header("Rewards")]
    [SerializeField] private Button _collectAll;
    // The coins COLLECT ALL pays.
    [SerializeField] private TMP_Text _collectAllCoins;
    [SerializeField] private CoinBurst _burst;
    // COLLECT ALL pops in as it comes on.
    [SerializeField] private float _popTime;

    // The tiles in the order they show (under the chapter filter): the foe popup pages through it.
    private readonly List<string> _shown = new List<string>(80);

    protected override void OnInit()
    {
        base.OnInit();
        _collectAll.onClick.AddListener(CollectAll);
    }

    public override void Refresh()
    {
        base.Refresh();
        var foes = Ctx.Collection;
        bool waiting = foes.UnpaidFoes > 0;
        if (waiting && !_collectAll.gameObject.activeSelf && isActiveAndEnabled) UiTween.Pop(_collectAll.transform, _popTime);
        _collectAll.gameObject.SetActive(waiting);
        if (waiting) _collectAllCoins.text = UiFormat.N(foes.UnpaidFoeCoins);
    }

    protected override int Fill()
    {
        var data = Ctx.Data;
        var foes = Ctx.Collection;
        var lists = Menu.Lists;
        SetSummary("Met " + UiFormat.Hi(foes.FoesMet + "/" + lists.FoeTotal));

        int used = 0;
        _shown.Clear();
        for (int si = 0; si < lists.FoeChapters.Count; si++)
        {
            int ci = lists.FoeChapters[si];
            var ch = data.Chapters[ci];
            if (Menu.Filter != "" && Menu.Filter != ch.Id) continue;
            var section = Section(used++);
            section.Begin(UiFormat.ChapterLabel(ci));
            var list = lists.FoesByChapter[si];
            for (int i = 0; i < list.Count; i++)
            {
                string type = list[i];
                _shown.Add(type);
                var e = data.Enemy(type);
                bool known = foes.FoeSeen(type);
                var tile = section.Tile(i);
                tile.SetFoe(Ctx.Icons.Get("enemy", type), known ? e.Name : "", known, e.Boss, foes.FoeUnpaid(type),
                    () => Tap(type, tile));
            }
            section.End(list.Count);
        }
        return used;
    }

    // Coins waiting: collect them; else the foe's details.
    private void Tap(string type, BookTile tile)
    {
        if (Ctx.Collection.FoeUnpaid(type))
        {
            Collected(Ctx.Collection.CollectFoe(type), (RectTransform)tile.transform);
            return;
        }
        UiSfx.Play(UiSfx.Tap);
        Ctx.Dialogs.Foe.Show(Menu.Lists, _shown, _shown.IndexOf(type), (RectTransform)tile.transform);
    }

    private void CollectAll()
    {
        if (Ctx.Collection.UnpaidFoes == 0) return;
        Collected(Ctx.Collection.CollectAllFoes(), (RectTransform)_collectAll.transform);
    }

    // The coins fan up from where they were taken; the top bar counts up to the new total.
    private void Collected(int coins, RectTransform from)
    {
        UiSfx.Play(UiSfx.Coins);
        if (coins > 0) _burst.Play(from, coins);
    }
}
