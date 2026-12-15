using UnityEngine;

// One way to lay the intro comic out on a tall screen. Every rect here is an empty RectTransform under the intro's
// Content (anchored top-left, in the comic's pixels), so a layout is edited as rects in the Scene view:
//   Slots  where each panel sits, in story order (a panel is scaled to its slot's width);
//   Shots  what the camera frames on each panel's beat, fitted inside the 720x1280 view (the same shot twice: it stays);
//   Pans   where the camera drifts over that beat's hold (empty: it creeps in a little);
//   End    the last look before the bite.
// One panel at a time: a landing panel sends the one before it off, instead of building up a page.
public class IntroLayout : MonoBehaviour
{
    [SerializeField] private RectTransform[] _slots;
    [SerializeField] private RectTransform[] _shots;
    [SerializeField] private RectTransform[] _pans;
    [SerializeField] private RectTransform _end;
    [SerializeField] private bool _onePanelAtATime;

    public RectTransform Slot(int i) => _slots[i];
    public RectTransform Shot(int i) => _shots[i];
    public RectTransform Pan(int i) => i < _pans.Length ? _pans[i] : null;
    public RectTransform End => _end;
    public bool OnePanelAtATime => _onePanelAtATime;
    public int Count => _slots.Length;
}
