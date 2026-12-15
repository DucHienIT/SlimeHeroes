using System;
using System.Collections.Generic;
using UnityEngine;

// How the phone buzzes in a run: per sound the sim plays, plus the boss coming in and going down (they have no
// sound of their own). FeedbackRouter reads it, GameSettings.Vibrate gates it on the Vibration switch.
// A sound with no row does not buzz: hits, kills and shots would buzz through a whole fight.
[CreateAssetMenu(menuName = "Mimic/Haptics", fileName = "Haptics")]
public class HapticTable : ScriptableObject
{
    [Serializable]
    public struct Buzz
    {
        // How long (ms); 0 = no buzz.
        public int Ms;
        // How hard. A phone without amplitude control buzzes at full strength whatever this says.
        [Range(1, 255)] public int Strength;
        // The least time (s) between two buzzes of this row: a stream of hurts buzzes now and then, not without a break.
        public float Gap;
    }

    [Serializable]
    public struct Row
    {
        public Sfx Sound;
        public Buzz Buzz;
    }

    public static readonly int SoundCount = Enum.GetValues(typeof(Sfx)).Length;

    [SerializeField] private List<Row> _sounds = new List<Row>();
    [SerializeField] private Buzz _bossAppears;
    [SerializeField] private Buzz _bossDown;

    [NonSerialized] private Buzz[] _bySound;

    public Buzz BossAppears => _bossAppears;
    public Buzz BossDown => _bossDown;

    private void OnValidate() => _bySound = null;

    // The buzz of a sound (Ms 0 when it has no row).
    public Buzz For(Sfx sound)
    {
        if (_bySound == null)
        {
            _bySound = new Buzz[SoundCount];
            for (int i = 0; i < _sounds.Count; i++) _bySound[(int)_sounds[i].Sound] = _sounds[i].Buzz;
        }
        return _bySound[(int)sound];
    }
}
