using UnityEngine;

// How the intro comic is laid out on a tall screen: its strip of pages, one under the other. Every rect here is an
// empty RectTransform under the intro's Content (anchored top-left, in logical px of the 720x1280 view, y down), so
// the layout is edited as rects in the Scene view (tools/mimic/intro/make_intro.py prints the numbers):
//   Slots  where each panel sits, in story order (a panel takes its slot's place, width and tilt);
//   Shots  what the camera frames on each panel's beat, fitted inside the view (the same rect again: it stays);
//   Pans   where the camera drifts over that beat's hold (empty: it creeps in a little);
//   End    the last look before the dive.
public class IntroLayout : MonoBehaviour
{
    [SerializeField] private RectTransform[] _slots;
    [SerializeField] private RectTransform[] _shots;
    [SerializeField] private RectTransform[] _pans;
    [SerializeField] private RectTransform _end;

    public RectTransform Slot(int i) => _slots[i];
    public RectTransform Shot(int i) => _shots[i];
    public RectTransform Pan(int i) => i < _pans.Length ? _pans[i] : null;
    public RectTransform End => _end;
    public int Count => _slots.Length;
}
