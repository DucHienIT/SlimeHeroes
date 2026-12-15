using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// The Enemies page's frame (the demo's Bestiary): scroll view, summary line, chapter chips, titled sections.
public abstract class BookPage : MenuPage
{
    [SerializeField] private ScrollRect _scroll;
    [SerializeField] private TMP_Text _summary;
    [SerializeField] private ChipBar _chips;
    [SerializeField] private BookSection _sectionTemplate;

    private UiRows<BookSection> _sections;
    private int _used;

    protected override void OnInit() => _sections = new UiRows<BookSection>(_sectionTemplate);

    protected override void OnShown() => _scroll.verticalNormalizedPosition = 1f;

    public override void Refresh()
    {
        _chips.Set(Ctx, Menu.Lists, Menu.Filter, PickFilter);
        _used = Fill();
        _sections.Trim(_used);
    }

    protected override void Cascade(List<Transform> into)
    {
        for (int i = 0; i < _used; i++) _sections.Get(i).AddTiles(into);
    }

    private void PickFilter(string id)
    {
        if (Menu.Filter == id) return;
        UiSfx.Play(UiSfx.Tap);
        Menu.Filter = id;
        Refresh();
    }

    protected void SetSummary(string text) => _summary.text = text;

    protected BookSection Section(int index) => _sections.Get(index);

    // Fills the summary and the sections; returns how many sections it used.
    protected abstract int Fill();
}
