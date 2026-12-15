using UnityEngine;
using UnityEngine.UI;

// A row of up to five star icons (the demo's "★★★" text; UI text is ASCII, so stars are Images).
public class StarRow : MonoBehaviour
{
    [SerializeField] private Image[] _stars;

    public void Set(int count)
    {
        for (int i = 0; i < _stars.Length; i++)
        {
            bool on = i < count;
            if (_stars[i].gameObject.activeSelf != on) _stars[i].gameObject.SetActive(on);
        }
    }
}
