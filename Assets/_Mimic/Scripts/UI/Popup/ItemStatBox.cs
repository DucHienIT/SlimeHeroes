using TMPro;
using UnityEngine;
using UnityEngine.UI;

// One of ItemDialog's number boxes: an icon and a big number, what it is under them ("21" / "Damage").
public class ItemStatBox : MonoBehaviour
{
    [SerializeField] private Image _icon;
    [SerializeField] private TMP_Text _value;
    [SerializeField] private TMP_Text _label;

    public void Set(Sprite icon, string value, string label)
    {
        _icon.sprite = icon;
        _value.text = value;
        _label.text = label;
        if (!gameObject.activeSelf) gameObject.SetActive(true);
    }

    public void Hide()
    {
        if (gameObject.activeSelf) gameObject.SetActive(false);
    }
}
