using System;
using UnityEngine;
using UnityEngine.EventSystems;

// The chapter picture: a horizontal swipe changes chapter, a tap is a click (demo menu.js .dio).
// A swipe is more than MinSwipe canvas units sideways and mostly horizontal.
[RequireComponent(typeof(RectTransform))]
public class SwipeArea : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerClickHandler
{
    [SerializeField] private RectTransform _rect;
    [SerializeField] private float _minSwipe;
    [SerializeField] private float _horizontalRatio;

    private Vector2 _down;
    private bool _swiped;

    // -1 = swipe right (previous), +1 = swipe left (next)
    public event Action<int> Swiped;
    public event Action Clicked;

    public void OnPointerDown(PointerEventData e)
    {
        _swiped = false;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(_rect, e.position, e.pressEventCamera, out _down);
    }

    public void OnPointerUp(PointerEventData e)
    {
        RectTransformUtility.ScreenPointToLocalPointInRectangle(_rect, e.position, e.pressEventCamera, out Vector2 up);
        Vector2 d = up - _down;
        if (Mathf.Abs(d.x) > _minSwipe && Mathf.Abs(d.x) > Mathf.Abs(d.y) * _horizontalRatio)
        {
            _swiped = true;
            Swiped?.Invoke(d.x < 0f ? 1 : -1);
        }
    }

    public void OnPointerClick(PointerEventData e)
    {
        if (_swiped || e.dragging) return;
        Clicked?.Invoke();
    }
}
