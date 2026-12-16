using System;
using System.Collections.Generic;
using UnityEngine;

// How loud each sound plays, set by ear: AudioManager reads it on every Play. The demo's sounds are written at full
// scale (tools/mimic/audio/install_slime_audio.py peaks every one at -1 dBFS and sets its row), so this is the game's only mix.
// An asset, not fields on the AudioManager, so a level changed in Play mode stays. A clip with no row plays at full volume.
// A row at volume 0 turns the sound off: AudioManager plays nothing, while the sim still sends it, so its buzz stays.
[CreateAssetMenu(menuName = "Mimic/Sfx Mix", fileName = "SfxMix")]
public class SfxMix : ScriptableObject
{
    [Serializable]
    public struct Row
    {
        public AudioClip Clip;
        [Range(0f, 1f)] public float Volume;
        // Each play is pitched up or down by a random amount up to this (0.05 = 5%), so a sound heard many times in a
        // row does not repeat itself note for note.
        [Range(0f, 0.2f)] public float PitchJitter;
    }

    [SerializeField] private List<Row> _rows = new List<Row>();

    [NonSerialized] private Dictionary<AudioClip, Row> _byClip;

    private void OnValidate() => _byClip = null;

    public bool TryGet(AudioClip clip, out Row row)
    {
        if (_byClip == null)
        {
            _byClip = new Dictionary<AudioClip, Row>(_rows.Count);
            for (int i = 0; i < _rows.Count; i++)
                if (_rows[i].Clip != null) _byClip[_rows[i].Clip] = _rows[i];
        }
        return _byClip.TryGetValue(clip, out row);
    }
}
