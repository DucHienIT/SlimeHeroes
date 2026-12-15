using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;

// A button that reports being HELD, not clicked: the eye under the reward cards (Route Raid's peek, the user's call,
// 2026-11-12). While the finger is down the cards make way for the belly and the field; they come back as it lifts.
// Unity sends pointer-up to whoever took the pointer-down, so a finger that slid off still lets go here. Switched
// off (a card taken, the overlay gone) counts as letting go: a finger down then would never deliver its up.
public class PeekButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
{
    // How far it sinks while held (its own scale times this), over _time: the press has to be felt.
    [SerializeField] private float _heldScale;
    [SerializeField] private float _time;

    private bool _down;

    public event Action<bool> Held;

    public void OnPointerDown(PointerEventData e) => Set(true);

    public void OnPointerUp(PointerEventData e) => Set(false);

    private void OnDisable() => Set(false);

    private void Set(bool on)
    {
        if (_down == on) return;
        _down = on;
        DOTween.Kill(transform);
        float want = on ? _heldScale : 1f;
        // OnDisable comes through here: a tween on an object being switched off would never run.
        if (isActiveAndEnabled) transform.DOScale(want, _time).SetUpdate(true).SetLink(gameObject);
        else transform.localScale = Vector3.one * want;
        Held?.Invoke(on);
    }
}
