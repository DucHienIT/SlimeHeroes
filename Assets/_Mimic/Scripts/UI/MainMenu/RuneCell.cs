using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// One stack of the Rune page's bag: the rune, how many ("x3"), and a red "!" when there is something to do with it: a fuse,
// or it beats the slotted rune of its kind.
public class RuneCell : MonoBehaviour
{
    [SerializeField] private Button _button;
    [SerializeField] private RuneIcon _icon;
    [SerializeField] private TMP_Text _count;
    [SerializeField] private GameObject _badge;

    private Action _onTap;

    private void Awake() => _button.onClick.AddListener(() => _onTap?.Invoke());

    public void Set(UiContext ctx, RuneManager.Stack s, bool news, Action onTap)
    {
        _icon.Set(ctx, s.Def, s.Tier);
        _count.gameObject.SetActive(s.Count > 1);
        _count.text = "x" + s.Count;
        _badge.SetActive(news);
        _onTap = onTap;
    }
}
