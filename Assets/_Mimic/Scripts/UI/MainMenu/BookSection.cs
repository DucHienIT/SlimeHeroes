using System.Collections.Generic;
using TMPro;
using UnityEngine;

// A titled grid of BookTiles (one chapter of the Bestiary; the Collection uses one without a title).
public class BookSection : MonoBehaviour
{
    [SerializeField] private TMP_Text _title;
    [SerializeField] private BookTile _tileTemplate;

    private UiRows<BookTile> _tiles;

    public void Begin(string title)
    {
        if (_tiles == null) _tiles = new UiRows<BookTile>(_tileTemplate);
        _title.gameObject.SetActive(!string.IsNullOrEmpty(title));
        _title.text = title;
    }

    public BookTile Tile(int index) => _tiles.Get(index);

    public void End(int count) => _tiles.Trim(count);

    public void AddTiles(List<Transform> into) => _tiles?.AddShown(into);
}
