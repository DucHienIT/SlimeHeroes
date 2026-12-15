using System.Collections.Generic;
using UnityEngine;

// One section of the Items tab (the old Units page's UNLOCKED / TO BE UNLOCKED): a ribbon header over a
// grid of ItemCards. Hidden when it has no card.
public class ItemSection : MonoBehaviour
{
    [SerializeField] private ItemCard _cardTemplate;

    private UiRows<ItemCard> _cards;

    public ItemCard Card(int index)
    {
        if (_cards == null) _cards = new UiRows<ItemCard>(_cardTemplate);
        return _cards.Get(index);
    }

    public void AddCards(List<Transform> into)
    {
        if (gameObject.activeSelf) _cards?.AddShown(into);
    }

    public void End(int count)
    {
        if (_cards == null) _cards = new UiRows<ItemCard>(_cardTemplate);
        _cards.Trim(count);
        gameObject.SetActive(count > 0);
    }
}
