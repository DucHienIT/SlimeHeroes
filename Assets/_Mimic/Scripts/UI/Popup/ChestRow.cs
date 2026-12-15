using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// One chapter in the chest popup's list (Route Raid's StageChestChapterRowUI): the chapter's name over one column per
// chest (ChestManager.ChestWave), each locked (its coins), ready (OPEN) or opened, on a bar filled to the best wave
// reached with a marker under each chest. The rows are copies of one authored row, made as the list grows (UiRows).
public class ChestRow : MonoBehaviour
{
    // the gold glow round the card while a chest of the chapter is ready (as a ready quest card's)
    [SerializeField] private GameObject _glow;
    [SerializeField] private TMP_Text _title;
    [SerializeField] private UiBar _bar;
    [SerializeField] private Image _tickTemplate;
    [SerializeField] private ChestNode[] _nodes;
    [Header("Look")]
    // the name turns gold while a chest of the chapter is ready
    [SerializeField] private Color _titleIdle;
    [SerializeField] private Color _titleReady;
    [SerializeField] private Color _tickOn;
    [SerializeField] private Color _tickOff;

    private UiRows<Image> _ticks;
    // The chapter's chest waves (ChestManager.ChestWave).
    private readonly List<int> _at = new List<int>();
    private Action<ChestRow, int> _onOpen;

    public int Chapter { get; private set; }
    // Chests ready in the row as last drawn.
    public int Ready { get; private set; }
    public RectTransform Rect => (RectTransform)transform;

    // A chest just opened pops (the popup's OPEN opens them all, one after another).
    public void PopArt(int chest, float time, float delay) => UiTween.Pop(_nodes[chest].Art, time, delay, 0.8f);

    // onOpen gets the row and the chest tapped: opening is the popup's (it pays, bursts and redraws).
    public void Bind(UiContext ctx, int chapter, bool hard, Action<ChestRow, int> onOpen)
    {
        if (_ticks == null)
        {
            _ticks = new UiRows<Image>(_tickTemplate);
            for (int i = 0; i < _nodes.Length; i++)
            {
                int index = i;
                _nodes[i].Button.onClick.AddListener(() => _onOpen?.Invoke(this, index));
            }
        }
        _onOpen = onOpen;
        Chapter = chapter;

        var ch = ctx.Data.Chapters[chapter];
        var chests = ctx.Chests;
        int best = ctx.Chapters.Best(ch, hard).Wave;
        int count = Mathf.Min(chests.Count, _nodes.Length);
        _at.Clear();
        for (int i = 0; i < count; i++) _at.Add(chests.ChestWave(ch, hard, i));
        float width = ((RectTransform)_bar.transform).rect.width;

        _bar.Set(TrackFill(best, _at, count, ch.Played(hard).Waves.Count));
        for (int i = 0; i < count; i++)
        {
            var tick = _ticks.Get(i);
            tick.rectTransform.anchoredPosition = new Vector2(width * Knot(i, count), tick.rectTransform.anchoredPosition.y);
            tick.color = best >= _at[i] ? _tickOn : _tickOff;
        }
        _ticks.Trim(count);

        Ready = 0;
        for (int i = 0; i < _nodes.Length; i++)
        {
            bool used = i < count;
            _nodes[i].gameObject.SetActive(used);
            if (!used) continue;
            var state = chests.StateOf(ch, hard, i);
            if (state == ChestState.Ready) Ready++;
            _nodes[i].Set(state, _at[i], chests.ChestCoins(ch, hard, i));
        }

        _glow.SetActive(Ready > 0);
        _title.text = UiFormat.ChapterLabel(chapter) + " - " + ch.Name;
        _title.color = Ready > 0 ? _titleReady : _titleIdle;
    }

    // The chests stand in equal columns, so chest i's marker sits in the middle of its column.
    private static float Knot(int i, int count) => (i + 0.5f) / count;

    // The bar is drawn to the columns, not to wave scale: wave 0 at its left end, each chest's wave
    // under that chest, the chapter's last wave at its right end, straight lines in between.
    private static float TrackFill(int best, List<int> at, int count, int waves)
    {
        if (best >= waves) return 1f;
        float prevX = 0f;
        int prevWave = 0;
        for (int i = 0; i <= count; i++)
        {
            float x = i < count ? Knot(i, count) : 1f;
            int wave = i < count ? at[i] : waves;
            if (best <= wave)
                return wave > prevWave ? prevX + (x - prevX) * (best - prevWave) / (wave - prevWave) : x;
            prevX = x;
            prevWave = wave;
        }
        return 1f;
    }
}
