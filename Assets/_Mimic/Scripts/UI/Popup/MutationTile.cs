using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// One mutation the run has, on the pause panel: its icon and its level as the reward card's gems (a slot per
// level up to the max, filled up to the level; "Lv N" when the max has more levels than slots). The ring shows
// while it is the one described under the grid. A tap picks it.
public class MutationTile : MonoBehaviour
{
    [SerializeField] private Button _button;
    [SerializeField] private Image _icon;
    [SerializeField] private GameObject _selected;
    [SerializeField] private GameObject _gems;
    [SerializeField] private GameObject[] _gemSlots;
    [SerializeField] private GameObject[] _gemFills;
    [SerializeField] private TMP_Text _level;

    private Action<MutationTile> _onTap;

    public MutationDef Def { get; private set; }

    private void Awake() => _button.onClick.AddListener(() => _onTap?.Invoke(this));

    public void Set(MutationDef def, Sprite icon, int level, Action<MutationTile> onTap)
    {
        Def = def;
        _onTap = onTap;
        _icon.sprite = icon;
        bool gems = def.Max > 1 && def.Max <= _gemSlots.Length;
        _gems.SetActive(gems);
        if (gems)
            for (int i = 0; i < _gemSlots.Length; i++)
            {
                _gemSlots[i].SetActive(i < def.Max);
                _gemFills[i].SetActive(i < level);
            }
        _level.gameObject.SetActive(!gems && level > 1);
        if (!gems) _level.text = "Lv " + level;
    }

    public void SetSelected(bool on) => _selected.SetActive(on);
}
