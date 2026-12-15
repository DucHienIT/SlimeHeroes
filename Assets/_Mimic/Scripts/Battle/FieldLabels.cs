using System;
using UnityEngine;

// What each floating text says and how big it is (demo: the G.text call sites in combat.js / game.js / ui.js).
// Rows are indexed by FloatKind. A row that shows the number writes it where {0} is.
[CreateAssetMenu(menuName = "Mimic/Field/Labels", fileName = "FieldLabels")]
public class FieldLabels : ScriptableObject
{
    [Serializable]
    public struct Label
    {
        public FloatKind Kind;
        public string Text;
        public bool ShowsValue;
        // The coin icon follows the text (no emoji in TMP).
        public bool Coin;
        public float Size;
        public float BigSize;
        // Not drawn at all (the word shouts over the foes were hard to read in the crowd).
        public bool Hidden;
    }

    [SerializeField] private Label[] _labels;

    public Label Get(FloatKind k) => _labels[(int)k];

    public int Count => _labels.Length;

#if UNITY_EDITOR
    public void Fill(Label[] labels) => _labels = labels;
#endif
}
