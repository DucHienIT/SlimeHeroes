using UnityEngine;
using UnityEngine.UI;

// The numbered circles over a Tower climb's draft (the reference's "Select a Buff" 1 2 3 4 5): one for each pick the climb
// gives, lit up to the one being made, the rest dimmed. A circle past the picks is hidden. RewardOverlay sets it; a chapter
// run's draft hides the row.
public class PickDots : MonoBehaviour
{
    [SerializeField] private Graphic[] _dots;
    [SerializeField] private Color _lit;
    [SerializeField] private Color _dim;

    // total picks the climb gives, current the one being made (1-based).
    public void Set(int total, int current)
    {
        for (int i = 0; i < _dots.Length; i++)
        {
            _dots[i].gameObject.SetActive(i < total);
            _dots[i].color = i < current ? _lit : _dim;
        }
    }
}
