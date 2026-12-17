using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

// One chapter in the chest popup's list (2026-12-17: a dark card): the chapter's name over its track, a jelly bar filled
// to the best wave reached with the chests standing on it, one per chest (ChestManager.ChestWave). The rows are copies of
// one authored row, made as the list grows (UiRows).
public class ChestRow : MonoBehaviour
{
    // the gold glow round the card while a chest of the chapter is ready
    [SerializeField] private GameObject _glow;
    [SerializeField] private TMP_Text _title;
    [SerializeField] private UiBar _bar;
    [SerializeField] private ChestNode[] _nodes;
    [Header("Look")]
    // the name turns gold while a chest of the chapter is ready
    [SerializeField] private Color _titleIdle;
    [SerializeField] private Color _titleReady;

    // The chapter's chest waves (ChestManager.ChestWave).
    private readonly List<int> _at = new List<int>();
    private Action<ChestRow, int> _onTap;
    private bool _wired;

    public int Chapter { get; private set; }
    // Chests ready in the row as last drawn.
    public int Ready { get; private set; }
    public RectTransform Rect => (RectTransform)transform;

    public ChestNode Node(int chest) => _nodes[chest];

    // A chest just opened pops (an open opens all the chapter's ready chests, one after another).
    public void PopArt(int chest, float time, float delay) => UiTween.Pop(_nodes[chest].Art, time, delay, 0.8f);

    // onTap gets the row and the chest tapped: what a tap does is the popup's (it opens, or says how to).
    public void Bind(UiContext ctx, int chapter, bool hard, Action<ChestRow, int> onTap)
    {
        if (!_wired)
        {
            _wired = true;
            for (int i = 0; i < _nodes.Length; i++)
            {
                int index = i;
                _nodes[i].Button.onClick.AddListener(() => _onTap?.Invoke(this, index));
            }
        }
        _onTap = onTap;
        Chapter = chapter;

        var ch = ctx.Data.Chapters[chapter];
        var chests = ctx.Chests;
        int best = ctx.Chapters.Best(ch, hard).Wave;
        int count = Mathf.Min(chests.Count, _nodes.Length);
        _at.Clear();
        for (int i = 0; i < count; i++) _at.Add(chests.ChestWave(ch, hard, i));
        _bar.Set(TrackFill(best, _at, count, ch.Played(hard).Waves.Count));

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

    // The chests stand in equal columns over the bar, so chest i sits over the middle of its column.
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
