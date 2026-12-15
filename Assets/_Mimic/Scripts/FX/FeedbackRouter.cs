using System;
using UnityEngine;

// The ONE reader of Run.Feedback. Each view subscribes to the kinds it shows; the router dispatches
// every event once, plays the sounds and buzzes the phone itself, then clears the buffer. Nothing else may Clear it.
public class FeedbackRouter : MonoBehaviour
{
    [SerializeField] private MimicGameManager _game;
    [SerializeField] private AudioManager _audio;
    [SerializeField] private HapticTable _haptics;

    private static readonly int KindCount = Enum.GetValues(typeof(FxKind)).Length;
    private static readonly int BossAppearsKey = HapticTable.SoundCount, BossDownKey = HapticTable.SoundCount + 1;
    private readonly FxHandler[] _handlers = new FxHandler[KindCount];
    private string[] _sfxNames;
    // When each buzz may come again (unscaled time; one per sound, then the boss's two), and the buzz still going.
    private readonly float[] _buzzNext = new float[HapticTable.SoundCount + 2];
    private float _buzzEnd;
    private int _buzzStrength;

    private void Awake()
    {
        var names = Enum.GetNames(typeof(Sfx));
        _sfxNames = new string[names.Length];
        for (int i = 0; i < names.Length; i++) _sfxNames[i] = "sfx_" + names[i].ToLowerInvariant();
    }

    public void Subscribe(FxKind kind, FxHandler handler) => _handlers[(int)kind] += handler;
    public void Unsubscribe(FxKind kind, FxHandler handler) => _handlers[(int)kind] -= handler;

    private void LateUpdate()
    {
        var run = _game.Run;
        if (run == null) return;
        var fb = run.Feedback;
        for (int i = 0; i < fb.Count; i++)
        {
            var e = fb[i];
            if (e.Kind == FxKind.Sound)
            {
                PlaySound(e);
                if (_haptics != null) Buzz(_haptics.For((Sfx)e.Code), e.Code);
                continue;
            }
            if (_haptics != null)
            {
                if (e.Kind == FxKind.BossSpawned) Buzz(_haptics.BossAppears, BossAppearsKey);
                else if (e.Kind == FxKind.BossDown) Buzz(_haptics.BossDown, BossDownKey);
            }
            _handlers[(int)e.Kind]?.Invoke(in e);
        }
        fb.Clear();
    }

    private void PlaySound(in FxEvent e)
    {
        if (_audio == null) return;
        string name = _sfxNames[e.Code];
        if (e.Gap > 0f) _audio.PlayThrottled(name, e.Gap);
        else _audio.Play(name);
    }

    // Not within the row's Gap of its last buzz, and never over a stronger buzz still going (a new buzz cuts the old off).
    private void Buzz(in HapticTable.Buzz b, int key)
    {
        if (b.Ms <= 0) return;
        float now = Time.unscaledTime;
        if (now < _buzzNext[key]) return;
        if (now < _buzzEnd && b.Strength <= _buzzStrength) return;
        _buzzNext[key] = now + b.Gap;
        _buzzEnd = now + b.Ms * 0.001f;
        _buzzStrength = b.Strength;
        GameSettings.Vibrate(b.Ms, b.Strength);
    }
}
