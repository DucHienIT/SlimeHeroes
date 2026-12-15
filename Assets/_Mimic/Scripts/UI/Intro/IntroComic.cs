using System.Collections;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

// The first-launch intro: the comic of the sleeping Mimic woken by adventurers and charging them, told beat by beat.
// On each beat the camera frames that panel's shot, the panel comes in, lands (sound, flash, shake), its bits pop and
// its lights come up while the camera creeps in or pans over its hold. Then the camera takes its last look (the
// layout's End) and the Mimic bites into its first run: the Play page's bite (DiveCurtain), chapter 1.
// A tap cuts the current hold short; SKIP goes straight to the bite.
// The six panels are shared by three layouts (IntroLayout under Content); Tools > Mimic > Intro picks one.
// On UIRoot under the Dive and the popups, so both play over it. Scaled time: it runs on the menu (never paused),
// and its first beat starts on the game's first frames, when an unscaled tick can be seconds long.
// Music: the comic has its own track, played on the game's music source (AudioManager's looping AudioSource, so the
// Music switch still mutes it); it fades out under the bite and the game's track starts over as the run does.
public class IntroComic : MonoBehaviour
{
    public enum Layout { Page, Webtoon, OnePanel }

    [SerializeField] private Layout _layout;
    // In Layout order.
    [SerializeField] private IntroLayout[] _layouts;
    // In story order, one per slot of every layout.
    [SerializeField] private IntroPanel[] _panels;
    [Header("Parts")]
    // The whole intro (Play Now fades it out to the menu) and the comic over its dark ground (fades in from it).
    [SerializeField] private CanvasGroup _group;
    [SerializeField] private CanvasGroup _stage;
    // The 720x1280 frame a shot is fitted inside.
    [SerializeField] private RectTransform _view;
    // Shakes.
    [SerializeField] private RectTransform _camera;
    // Moved and scaled so a shot fills the view.
    [SerializeField] private RectTransform _content;
    // Two blurred copies of the panel behind the comic, cross-faded from panel to panel.
    [SerializeField] private Image[] _backs;
    [SerializeField] private AspectRatioFitter[] _backFits;
    [SerializeField] private Image _flash;
    // The whole screen: a tap cuts the hold short.
    [SerializeField] private Button _tap;
    [SerializeField] private Button _skip;
    [SerializeField] private DiveCurtain _dive;
    [Header("Motion (s)")]
    [SerializeField] private float _fadeIn;
    // Camera from one shot to the next.
    [SerializeField] private float _moveTime;
    // A panel's entrance.
    [SerializeField] private float _inTime;
    // Slide / Drop / leaving: how far a panel travels, as a share of its size.
    [SerializeField] private float _slide;
    // Over a hold with no pan the camera creeps in by this share.
    [SerializeField] private float _drift;
    // Camera to the End shot, then the look.
    [SerializeField] private float _endTime;
    [SerializeField] private float _endHold;
    // The blurred backdrop's alpha and its cross-fade.
    [SerializeField] private float _backAlpha;
    [SerializeField] private float _backFade;
    [SerializeField] private float _flashTime;
    [SerializeField] private float _shakeTime;
    [SerializeField] private int _shakeVibrato;
    // Play Now: the fade back to the menu.
    [SerializeField] private float _outTime;
    [Header("Music")]
    [SerializeField] private AudioClip _music;
    // Fades out over the bite in this time (Play Now: over _outTime).
    [SerializeField] private float _musicOut;

    private UiContext _ctx;
    // The game's music source while the comic has it, and what it played before.
    private AudioSource _track;
    private AudioClip _gameMusic;
    private float _volume;
    private Coroutine _run;
    private bool _hurry;
    private bool _preview;
    private int _back;
    // What the camera frames now, in Content's space.
    private Rect _shot;

    public bool Playing => gameObject.activeSelf;

    public Layout CurrentLayout
    {
        get => _layout;
        set => _layout = value;
    }

    // A brand new player: has never started a run (a run is counted and saved as it starts).
    public bool ForNewPlayer => _ctx.Chapters.Runs == 0;

    public void Init(UiContext ctx)
    {
        _ctx = ctx;
        _tap.onClick.AddListener(() => _hurry = true);
        _skip.onClick.AddListener(Skip);
        gameObject.SetActive(false);
    }

    // preview (Tools > Mimic > Intro > Play Now, from the menu): ends by fading back to the menu, no run.
    public void Play(bool preview = false)
    {
        gameObject.SetActive(true);
        Stop();
        _preview = preview;
        StartMusic();
        _run = StartCoroutine(Run());
    }

    private IEnumerator Run()
    {
        var layout = _layouts[(int)_layout];
        for (int i = 0; i < _panels.Length; i++) _panels[i].Place(layout.Slot(i));
        Frame(Of(layout.Shot(0)));
        _skip.gameObject.SetActive(true);
        _group.alpha = 1f;
        _stage.alpha = 0f;
        _stage.DOFade(1f, _fadeIn).SetId(this).SetLink(gameObject);
        yield return Wait(_fadeIn * 0.5f, false);

        for (int i = 0; i < _panels.Length; i++)
        {
            var panel = _panels[i];
            var shot = Of(layout.Shot(i));
            if (i > 0 && shot != Of(layout.Shot(i - 1)))
            {
                Move(shot, _moveTime, Ease.InOutCubic);
                yield return Wait(_moveTime, false);
            }
            // the same shot: the camera eases back from its creep while the panel comes in
            else if (i > 0) Move(shot, _inTime, Ease.InOutSine);
            if (i > 0 && layout.OnePanelAtATime) _panels[i - 1].Leave(_inTime, _slide);
            ShowBack(panel.Blur);
            panel.Enter(_inTime, _slide);
            yield return Wait(_inTime, false);

            Hit(panel);
            panel.Land();
            var pan = layout.Pan(i);
            if (pan != null) Move(Of(pan), panel.Hold, Ease.InOutSine);
            else Move(new Rect(shot.center - shot.size * 0.5f / (1f + _drift), shot.size / (1f + _drift)), panel.Hold, Ease.OutSine);
            yield return Wait(panel.Hold, true);
        }

        Move(Of(layout.End), _endTime, Ease.InOutCubic);
        yield return Wait(_endTime + _endHold, true);
        _run = null;
        Finish();
    }

    // Scaled time. hurry: a tap ends it early.
    private IEnumerator Wait(float time, bool hurry)
    {
        if (hurry) _hurry = false;
        for (float t = 0f; t < time; t += Time.deltaTime)
        {
            if (hurry && _hurry) break;
            yield return null;
        }
    }

    // A rect's place in Content's space (Content's children are anchored on its corner).
    private static Rect Of(RectTransform t)
    {
        var r = t.rect;
        r.position += t.anchoredPosition;
        return r;
    }

    // The camera fits the shot inside the view, centred.
    private void Frame(Rect shot)
    {
        _shot = shot;
        var view = _view.rect.size;
        float zoom = Mathf.Min(view.x / shot.width, view.y / shot.height);
        _content.localScale = new Vector3(zoom, zoom, 1f);
        _content.anchoredPosition = new Vector2(view.x * 0.5f, -view.y * 0.5f) - shot.center * zoom;
    }

    private void Move(Rect to, float time, Ease ease)
    {
        DOTween.Kill(_content);
        var from = _shot;
        DOVirtual.Float(0f, 1f, time, u => Frame(new Rect(Vector2.LerpUnclamped(from.position, to.position, u), Vector2.LerpUnclamped(from.size, to.size, u))))
            .SetEase(ease).SetId(_content).SetLink(gameObject);
    }

    private void Hit(IntroPanel panel)
    {
        if (!string.IsNullOrEmpty(panel.Sfx)) UiSfx.Play(panel.Sfx);
        if (panel.Flash.a > 0f)
        {
            DOTween.Kill(_flash);
            _flash.color = panel.Flash;
            _flash.DOFade(0f, _flashTime).SetEase(Ease.OutQuad).SetId(_flash).SetLink(gameObject);
        }
        if (panel.Shake > 0f)
        {
            DOTween.Kill(_camera);
            _camera.anchoredPosition = Vector2.zero;
            _camera.DOShakeAnchorPos(_shakeTime, panel.Shake, _shakeVibrato, 90f, false, true).SetId(_camera).SetLink(gameObject);
        }
    }

    // The new panel's blur fades up as the old one's fades out.
    private void ShowBack(Sprite blur)
    {
        if (blur == null || _backs[_back].sprite == blur) return;
        var old = _backs[_back];
        _back = 1 - _back;
        var now = _backs[_back];
        now.sprite = blur;
        _backFits[_back].aspectRatio = blur.rect.width / blur.rect.height;
        DOTween.Kill(old);
        DOTween.Kill(now);
        SetAlpha(now, 0f);
        old.DOFade(0f, _backFade).SetId(old).SetLink(gameObject);
        now.DOFade(_backAlpha, _backFade).SetId(now).SetLink(gameObject);
    }

    private void Skip()
    {
        if (_run == null) return;
        StopCoroutine(_run);
        _run = null;
        UiSfx.Play(UiSfx.Tap);
        Finish();
    }

    // The comic stays up until the bite covers it, and the run starts in the dark.
    private void Finish()
    {
        _skip.gameObject.SetActive(false);
        if (_preview)
        {
            FadeMusic(_outTime);
            _group.DOFade(0f, _outTime).SetId(this).SetLink(gameObject).OnComplete(Hide);
            return;
        }
        FadeMusic(_musicOut);
        var first = _ctx.Data.Chapters[0];
        _dive.Play(_ctx.Art.Scene(first.Id), () =>
        {
            Hide();
            _ctx.Game.StartRun(0, false);
        });
    }

    private void Hide()
    {
        Stop();
        EndMusic();
        gameObject.SetActive(false);
    }

    // AudioManager's own AudioSource is the music (its one-shots are added after it). A replay keeps the game's track.
    private void StartMusic()
    {
        if (_music == null) return;
        if (_track == null)
        {
            var audio = AudioManager.Instance;
            _track = audio != null ? audio.GetComponent<AudioSource>() : null;
            if (_track == null) return;
            _gameMusic = _track.clip;
            _volume = _track.volume;
        }
        DOTween.Kill(_track);
        _track.volume = _volume;
        _track.clip = _music;
        _track.Play();
    }

    private void FadeMusic(float time)
    {
        if (_track == null) return;
        DOTween.Kill(_track);
        _track.DOFade(0f, time).SetId(_track).SetLink(gameObject);
    }

    // The game's track again, from its start.
    private void EndMusic()
    {
        if (_track == null) return;
        DOTween.Kill(_track);
        _track.volume = _volume;
        _track.clip = _gameMusic;
        if (_gameMusic != null) _track.Play();
        else _track.Stop();
        _track = null;
    }

    private void Stop()
    {
        if (_run != null) StopCoroutine(_run);
        _run = null;
        _hurry = false;
        DOTween.Kill(this);
        DOTween.Kill(_content);
        DOTween.Kill(_camera);
        DOTween.Kill(_flash);
        _camera.anchoredPosition = Vector2.zero;
        SetAlpha(_flash, 0f);
        foreach (var b in _backs)
        {
            DOTween.Kill(b);
            b.sprite = null;
            SetAlpha(b, 0f);
        }
        foreach (var p in _panels) p.Hide();
    }

    private static void SetAlpha(Graphic g, float a)
    {
        var c = g.color;
        c.a = a;
        g.color = c;
    }
}
