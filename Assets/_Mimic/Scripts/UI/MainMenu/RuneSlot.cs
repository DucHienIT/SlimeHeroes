using TMPro;
using UnityEngine;
using UnityEngine.UI;

// One of the Rune page's slots: its rune and what it gives ("+8%"), empty ("+"), or locked with the level it opens at.
public class RuneSlot : MonoBehaviour
{
    [SerializeField] private Button _button;
    [SerializeField] private RuneIcon _icon;
    [SerializeField] private TMP_Text _value;
    [SerializeField] private GameObject _empty;
    [SerializeField] private GameObject _lock;
    [SerializeField] private TMP_Text _lockText;

    public Button Button => _button;
    public RectTransform IconRect => (RectTransform)_icon.transform;

    public void Set(UiContext ctx, int slot)
    {
        var runes = ctx.Runes;
        bool open = runes.SlotOpen(slot);
        RuneDef def = null;
        int tier = 0;
        bool full = open && runes.Slotted(slot, out def, out tier);
        _lock.SetActive(!open);
        if (!open) _lockText.text = "Ch " + runes.SlotChapter(slot);
        _empty.SetActive(open && !full);
        _icon.gameObject.SetActive(full);
        _value.gameObject.SetActive(full);
        if (!full) return;
        _icon.Set(ctx, def, tier);
        _value.text = RuneText.Short(def, tier);
    }
}
