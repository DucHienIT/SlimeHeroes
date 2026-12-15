using System.Collections.Generic;
using UnityEngine;

public class AudioManager : MonoBehaviour
{
    private static AudioManager instance;
    private readonly Dictionary<string, float> lastPlayed = new Dictionary<string, float>();

    /// <summary>
    /// Self-healing accessor. The cached reference can end up pointing at a destroyed
    /// AudioManager (a duplicate that removed itself on a scene load, or the survivor after a
    /// teardown), and reading a serialized field off a destroyed component throws
    /// MissingReferenceException — "the variable audioClips of AudioManager doesn't exist
    /// anymore". Unity's == operator reports destroyed objects as null, so re-resolving here
    /// turns that crash into a normal lookup.
    /// </summary>
    public static AudioManager Instance
    {
        get
        {
            if (instance == null) instance = FindFirstObjectByType<AudioManager>();
            return instance;
        }
    }

    public AudioClip[] audioClips;

    // How loud each clip plays (Mimic: Data/SfxMix). None: every clip at full volume.
    [SerializeField] private SfxMix _mix;

    [Tooltip("WebGL only: clips longer than this are not auto-played, because mobile Safari " +
             "cannot decode them. Set to 0 to disable the guard.")]
    public float webglMaxAutoPlaySeconds = 30f;

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            // Without the return this kept running and called DontDestroyOnLoad on an object
            // that was already on its way out.
            Destroy(gameObject);
            return;
        }

        instance = this;
        DontDestroyOnLoad(gameObject);
        SetMusicMuted(!GameSettings.MusicOn);

#if UNITY_WEBGL
        SilenceLongAutoPlayClips();
#endif
    }

#if UNITY_WEBGL
    /// <summary>
    /// Unity WebGL hands every AudioClip to the browser's decodeAudioData, which expands it to
    /// 32-bit float PCM. A multi-minute stereo track becomes tens of megabytes, and mobile Safari
    /// answers with "EncodingError: Decoding failed" and takes the whole player down with it.
    /// Unity forces AAC on WebGL and ignores per-platform sample-rate and load-type overrides,
    /// so the size cannot be trimmed at import — the only reliable fix is to never play it.
    /// Short sound effects are unaffected; they decode to a couple of megabytes in total.
    /// </summary>
    private void SilenceLongAutoPlayClips()
    {
        if (webglMaxAutoPlaySeconds <= 0f) return;

        AudioSource[] sources = GetComponents<AudioSource>();
        for (int i = 0; i < sources.Length; i++)
        {
            AudioSource src = sources[i];
            if (src == null || src.clip == null) continue;
            if (src.clip.length < webglMaxAutoPlaySeconds) continue;

            Debug.Log("WebGL: skipping '" + src.clip.name + "' (" + src.clip.length.ToString("0")
                      + "s) — too long for the browser audio decoder");

            src.playOnAwake = false;
            src.Stop();
            src.clip = null;
        }
    }
#endif

    private void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    /// <summary>
    /// Plays a clip at most once every <paramref name="minInterval"/> seconds. Use this for
    /// sounds that several objects can trigger in the same frame — a dozen copies of the same
    /// clip started together do not sound twelve times louder, they phase into noise.
    /// </summary>
    public void PlayThrottled(string name, float minInterval)
    {
        if (this == null) return;

        float last;
        if (lastPlayed.TryGetValue(name, out last) && Time.unscaledTime - last < minInterval)
            return;

        lastPlayed[name] = Time.unscaledTime;
        Play(name);
    }

    /// <summary>
    /// Music = the persistent AudioSources living on this object (the play-on-awake tracks).
    /// Muting instead of stopping means switching music back on resumes seamlessly. This also
    /// touches any in-flight one-shot from <see cref="Play"/> for a moment — harmless, they
    /// destroy themselves within seconds.
    /// </summary>
    public void SetMusicMuted(bool muted)
    {
        AudioSource[] sources = GetComponents<AudioSource>();
        for (int i = 0; i < sources.Length; i++)
            if (sources[i] != null) sources[i].mute = muted;
    }

    public void Play(string name)
    {
        // The component itself may already be gone when a queued tween or Invoke fires.
        if (this == null) return;
        if (!GameSettings.SfxOn) return;

        if (audioClips == null || audioClips.Length == 0)
        {
            Debug.LogWarning("AudioManager has no audio clips assigned");
            return;
        }

        AudioClip clip = null;
        for (int i = 0; i < audioClips.Length; i++)
        {
            // An empty or broken slot must not take the whole lookup down with it.
            if (audioClips[i] == null) continue;
            if (audioClips[i].name != name) continue;

            clip = audioClips[i];
            break;
        }

        if (clip == null)
        {
            Debug.LogWarning("Clip not found: " + name);
            return;
        }

        // A mix row at volume 0 turns the sound off (SfxMix).
        SfxMix.Row level = default(SfxMix.Row);
        bool mixed = _mix != null && _mix.TryGet(clip, out level);
        if (mixed && level.Volume <= 0f) return;

        AudioSource tempAudioSource = gameObject.AddComponent<AudioSource>();

        if (name == "Coin")
            tempAudioSource.volume = .2f;

        if (mixed)
        {
            tempAudioSource.volume = level.Volume;
            tempAudioSource.pitch = 1f + Random.Range(-level.PitchJitter, level.PitchJitter);
        }

        tempAudioSource.clip = clip;
        tempAudioSource.Play();
        // a lower pitch plays the clip for longer
        Destroy(tempAudioSource, clip.length / tempAudioSource.pitch);
    }
}
