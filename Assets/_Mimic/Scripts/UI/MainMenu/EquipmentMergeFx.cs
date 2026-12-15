using System;
using System.Collections.Generic;
using DG.Tweening;
using Imba.Equipment.UI;
using UnityEngine;

// The Equipment merge's effect (the user's call, 2026-11-12, after the talent level-up merge in TalentReveal): the
// module has no tween library, so it hands the animation to the game (IEquipmentMergeEffect,
// EquipmentUIEvents.MergeEffect, registered while the Equipment page is up).
// Gather: the three input cards swell, then fly one after another into the result slot and shrink into it; as the
// last lands the screen blinks (sfx merge), the result slot's card punches, and the merge happens. Reveal: the
// merge-complete popup's card pops in (sfx evolve). No glow or rays (the user's call, 2026-11-12: they looked off).
// A blocker takes every tap meanwhile. Leaving the page cuts the gather short: the cards go back and nothing is
// merged.
public class EquipmentMergeFx : MonoBehaviour, IEquipmentMergeEffect
{
    [Header("Rig (above the page's screen)")]
    [SerializeField] private GameObject _blocker;
    [SerializeField] private CanvasGroup _blink;

    [Header("Gather")]
    [SerializeField] private float _swellScale = 1.12f;
    [SerializeField] private float _swellTime = 0.15f;
    [SerializeField] private float _flyTime = 0.35f;
    [SerializeField] private float _flyStagger = 0.07f;
    [SerializeField] private float _flyScale = 0.55f;
    [SerializeField] private float _blinkIn = 0.06f;
    [SerializeField] private float _blinkAlpha = 0.85f;
    [SerializeField] private float _blinkOut = 0.45f;
    [SerializeField] private float _punch = 0.25f;
    // after the landing: the light is up when the popup opens
    [SerializeField] private float _mergeDelay = 0.2f;

    [Header("Reveal")]
    [SerializeField] private float _cardDelay = 0.3f;
    [SerializeField] private float _cardTime = 0.45f;

    private readonly List<RectTransform> _cards = new List<RectTransform>();
    private readonly List<Vector3> _cardPos = new List<Vector3>();
    private readonly List<Vector3> _cardScale = new List<Vector3>();
    private RectTransform _result;
    private Vector3 _resultScale;
    private Sequence _gather;
    private Tween _cardTween;

    private void OnEnable()
    {
        EquipmentUIEvents.MergeEffect = this;
        Hide();
    }

    private void OnDisable()
    {
        if (ReferenceEquals(EquipmentUIEvents.MergeEffect, this)) EquipmentUIEvents.MergeEffect = null;
        Stop();
    }

    public void PlayGather(IReadOnlyList<RectTransform> inputs, RectTransform result, Action merge)
    {
        Stop();
        _blocker.SetActive(true);
        for (int i = 0; i < inputs.Count; i++)
        {
            _cards.Add(inputs[i]);
            _cardPos.Add(inputs[i].localPosition);
            _cardScale.Add(inputs[i].localScale);
        }
        _result = result;
        _resultScale = result.localScale;

        var s = DOTween.Sequence().SetUpdate(true).SetLink(gameObject);
        float t = 0f;
        for (int i = 0; i < _cards.Count; i++)
            s.Insert(0f, _cards[i].DOScale(_cardScale[i] * _swellScale, _swellTime).SetEase(Ease.OutQuad));
        t += _swellTime;
        for (int i = 0; i < _cards.Count; i++)
        {
            float at = t + i * _flyStagger;
            s.Insert(at, _cards[i].DOMove(result.position, _flyTime).SetEase(Ease.InBack));
            s.Insert(at, _cards[i].DOScale(_cardScale[i] * _flyScale, _flyTime).SetEase(Ease.InQuad));
        }
        t += (_cards.Count - 1) * _flyStagger + _flyTime;

        s.InsertCallback(t, Land);
        s.Insert(t, _blink.DOFade(_blinkAlpha, _blinkIn).SetEase(Ease.OutQuad));
        s.Insert(t + _blinkIn, _blink.DOFade(0f, _blinkOut).SetEase(Ease.InQuad));
        s.Insert(t, result.DOPunchScale(Vector3.one * _punch, _mergeDelay + 0.1f, 6, 0.5f));
        s.InsertCallback(t + _mergeDelay, () =>
        {
            PutBack();
            _blocker.SetActive(false);
            merge();
        });
        _gather = s;
    }

    private void Land()
    {
        UiSfx.Play(UiSfx.Merge);
        for (int i = 0; i < _cards.Count; i++) _cards[i].localScale = Vector3.zero;
    }

    public void PlayReveal(RectTransform card)
    {
        UiSfx.Play(UiSfx.Evolve);
        _cardTween?.Kill();
        card.localScale = Vector3.zero;
        _cardTween = card.DOScale(1f, _cardTime).SetDelay(_cardDelay).SetEase(Ease.OutBack).SetUpdate(true)
            .SetLink(card.gameObject);
    }

    // The cards back where they were (the merge or the screen clears them next). Their tweens are the gather's,
    // done by now or killed with it.
    private void PutBack()
    {
        for (int i = 0; i < _cards.Count; i++)
        {
            if (_cards[i] == null) continue;
            _cards[i].localPosition = _cardPos[i];
            _cards[i].localScale = _cardScale[i];
        }
        _cards.Clear();
        _cardPos.Clear();
        _cardScale.Clear();
        if (_result == null) return;
        _result.localScale = _resultScale;
        _result = null;
    }

    private void Stop()
    {
        _gather?.Kill();
        _gather = null;
        PutBack();
        Hide();
    }

    private void Hide()
    {
        _blocker.SetActive(false);
        DOTween.Kill(_blink);
        _blink.alpha = 0f;
    }
}
