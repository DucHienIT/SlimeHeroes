using DG.Tweening;
using UnityEngine;

// Small shared UI tweens, in unscaled time (a popup may sit over a paused run) and linked to their object.
public static class UiTween
{
    // Grows t from `from` (0: nothing) to its size, overshooting a little, after delay. Scale only, so it suits a
    // layout child (a card in a grid, a badge).
    public static Tween Pop(Transform t, float time, float delay = 0f, float from = 0f)
    {
        DOTween.Kill(t);
        t.localScale = Vector3.one * from;
        return t.DOScale(1f, time).SetDelay(delay).SetEase(Ease.OutBack).SetUpdate(true).SetLink(t.gameObject);
    }
}
