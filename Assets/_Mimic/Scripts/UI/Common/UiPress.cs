using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Press feedback for a button (the demo's :active rules): it shrinks a little while held. Scale only,
// because layout groups own the position of most buttons.
public class UiPress : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
{
    [SerializeField] private Button _button;
    [SerializeField] private float _pressedScale;
    [SerializeField] private float _time;

    private bool _down;

    public void OnPointerDown(PointerEventData e)
    {
        if (!_button.interactable) return;
        _down = true;
        DOTween.Kill(transform);
        transform.DOScale(_pressedScale, _time).SetUpdate(true).SetLink(gameObject);
    }

    public void OnPointerUp(PointerEventData e)
    {
        if (!_down) return;
        _down = false;
        DOTween.Kill(transform);
        transform.DOScale(1f, _time).SetUpdate(true).SetLink(gameObject);
    }

    private void OnDisable()
    {
        if (!_down) return;
        _down = false;
        DOTween.Kill(transform);
        transform.localScale = Vector3.one;
    }
}
