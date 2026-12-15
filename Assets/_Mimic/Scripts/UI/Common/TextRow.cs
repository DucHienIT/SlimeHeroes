using TMPro;
using UnityEngine;

// A list row that is a background plus one text (foe traits).
public class TextRow : MonoBehaviour
{
    [SerializeField] private TMP_Text _text;

    public void Set(string text) => _text.text = text;
}
