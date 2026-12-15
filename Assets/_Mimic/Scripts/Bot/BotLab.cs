using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// BotLab.unity, the balance bench: in Play mode the greedy bot (GreedyBot) plays whole runs of the chosen chapters with
// no view, as fast as the frame budget allows, and reports the win rate and the waves the runs are lost at. The
// chapters, enemies and rules are the real assets, and ScriptableObject edits made in Play mode stay: retune a chapter,
// press RUN again. Settings changed on this component in Play mode are lost when Play stops, as with any component.
// The meta managers sit on an in-memory save (nothing reaches PlayerPrefs) with talents set by _talentSteps.
// One run = what the EditMode suite and Auto Play do: prep (tidy, take the shelf, tidy, FIGHT), a tidy every
// GreedyBot.BagEvery steps, the reward pick, until Over. See docs/Mimic/sim.md "Bot Lab".
[DefaultExecutionOrder(-100)]
public class BotLab : MonoBehaviour
{
    // A run that is not over by then is counted lost (about 3.7 h of game time; no real run comes near).
    private const int MaxSteps = 400000;
    // Steps between two looks at the clock.
    private const int StepsPerSlice = 200;
    private const int Waves = 10;

    [Header("Wiring")]
    [SerializeField] private MimicDatabase _database;
    [SerializeField] private SaveManager _save;
    [SerializeField] private UIManager _meta;
    [SerializeField] private RunManager _run;
    [SerializeField] private TMP_Text _report;
    [SerializeField] private Button _runButton;
    [SerializeField] private TMP_Text _runLabel;

    [Header("What the bot plays")]
    [SerializeField] private List<ChapterAsset> _chapters = new List<ChapterAsset>();
    [SerializeField, Min(1)] private int _runs = 80;
    [Tooltip("Run i of a chapter plays on seed i x 7919 + this. Same seed, same data: same result.")]
    [SerializeField] private int _seed = 1;
    [SerializeField] private bool _nightmare;
    [Tooltip("The first N steps of the talent DRAW path are owned (0 = a new player).")]
    [SerializeField, Min(0)] private int _talentSteps;
    [SerializeField] private bool _runOnPlay = true;
    [Tooltip("Milliseconds of each frame the bot may use.")]
    [SerializeField, Range(10, 200)] private int _frameBudgetMs = 60;

    private sealed class Row
    {
        public string Name;
        public int Index;
        public int Played, Wins, WavesCleared;
        // Sum of the wave each lost run ended on (1-based).
        public int LostWaveSum;
        public float WinHp;
        public readonly int[] LostAt = new int[Waves + 1];
    }

    private readonly List<Row> _rows = new List<Row>();
    private readonly StringBuilder _sb = new StringBuilder(1024);
    private readonly Stopwatch _clock = new Stopwatch();
    private GreedyBot _bot;
    private GameData _data;
    private bool _busy;
    private int _row;
    private int _steps;
    private bool _inRun;
    private float _seconds;

    public bool Busy => _busy;

    private void Awake()
    {
        // Before any meta manager reads the save (EquipmentManager does in its Awake).
        _save.UseInMemory(new SaveFile());
        _run.Feedback.Enabled = false;
        // No chapter's gift (RunManager.ChapterGift): the chapters were tuned on runs without one. It is the same item
        // every run of a chapter (ChapterDef.Gifts), so with it on every batch would still measure the same.
        _run.ChapterGiftsOff = true;
        _bot = new GreedyBot(_run);
        _runButton.onClick.AddListener(StartBatch);
    }

    private void Start()
    {
        if (_runOnPlay) StartBatch();
        else ShowReport();
    }

    [ContextMenu("Run")]
    public void StartBatch()
    {
        if (!Application.isPlaying || _busy) return;
        // Rebuilt every batch, so the last Inspector edits of the tables are read.
        _data = _database.Build();
        _rows.Clear();
        foreach (var c in _chapters)
        {
            if (c == null) continue;
            _rows.Add(new Row { Name = c.Chapter.Name, Index = _data.ChapterIndex(c.Chapter.Id) });
        }
        if (_rows.Count == 0)
        {
            _report.text = "Pick at least one chapter on the BotLab object.";
            return;
        }
        _run.Init(_data, _meta, new Rng(_seed));
        SetTalents();
        _row = 0;
        _inRun = false;
        _seconds = 0f;
        _busy = true;
        _runButton.interactable = false;
        _runLabel.text = "RUNNING";
    }

    private void SetTalents()
    {
        var owned = _save.Meta.Talents;
        owned.Clear();
        var path = _data.TalentPath;
        for (int i = 0; i < _talentSteps && i < path.Count; i++)
            owned[path[i]] = owned.TryGetValue(path[i], out int lv) ? lv + 1 : 1;
    }

    private void Update()
    {
        if (!_busy) return;
        _clock.Restart();
        while (_busy && _clock.ElapsedMilliseconds < _frameBudgetMs)
        {
            if (!_inRun) BeginRun();
            else PlaySlice();
        }
        _seconds += Time.unscaledDeltaTime;
        ShowReport();
    }

    private void BeginRun()
    {
        var row = _rows[_row];
        _run.Init(_data, _meta, new Rng(row.Played * 7919 + _seed));
        _run.NewRun(row.Index, _nightmare);
        _steps = 0;
        _inRun = true;
    }

    private void PlaySlice()
    {
        var run = _run;
        for (int i = 0; i < StepsPerSlice; i++)
        {
            if (run.Phase == RunPhase.Over || _steps >= MaxSteps)
            {
                EndRun();
                return;
            }
            if (run.Phase == RunPhase.Prep)
            {
                _bot.ManageBag();
                _bot.TakeShelf();
                _bot.ManageBag();
                run.StartWave();
            }
            if (run.Phase == RunPhase.Reward) _bot.PickReward();
            run.Tick(GreedyBot.Step);
            _steps++;
            if (_steps % GreedyBot.BagEvery == 0) _bot.ManageBag();
        }
    }

    private void EndRun()
    {
        var run = _run;
        var row = _rows[_row];
        row.Played++;
        if (run.Win)
        {
            row.Wins++;
            row.WavesCleared += Waves;
            row.WinHp += run.Hp / run.MaxHp;
        }
        else
        {
            int at = Mathf.Min(run.Wave + 1, Waves);
            row.WavesCleared += run.Wave;
            row.LostWaveSum += at;
            row.LostAt[at]++;
        }
        _inRun = false;
        if (row.Played < _runs) return;
        _row++;
        if (_row < _rows.Count) return;
        _busy = false;
        _runButton.interactable = true;
        _runLabel.text = "RUN";
        ShowReport();
        UnityEngine.Debug.Log("[BotLab]\n" + _report.text);
    }

    private void ShowReport()
    {
        var sb = _sb;
        sb.Clear();
        sb.Append(_runs).Append(" runs each, seed ").Append(_seed)
            .Append(_nightmare ? ", Nightmare" : ", normal")
            .Append(", talent steps ").Append(_talentSteps).Append('\n');
        if (_busy) sb.Append("running... ").Append(_seconds.ToString("0")).Append(" s\n");
        else if (_rows.Count == 0) sb.Append("press RUN\n");
        sb.Append('\n');
        for (int r = 0; r < _rows.Count; r++)
        {
            var row = _rows[r];
            sb.Append("<b>").Append(row.Name).Append("</b>");
            if (row.Played == 0)
            {
                sb.Append(r == _row && _busy ? "  ..." : "  waiting").Append("\n\n");
                continue;
            }
            float n = row.Played;
            sb.Append("  ").Append(row.Played).Append('/').Append(_runs).Append('\n');
            sb.Append("Win ").Append(Mathf.RoundToInt(100f * row.Wins / n)).Append('%')
                .Append("   Waves ").Append((row.WavesCleared / n).ToString("0.0"));
            if (row.Wins > 0) sb.Append("   HP left ").Append(Mathf.RoundToInt(100f * row.WinHp / row.Wins)).Append('%');
            sb.Append('\n');
            int lost = row.Played - row.Wins;
            sb.Append("Lost on wave ");
            if (lost > 0) sb.Append((row.LostWaveSum / (float)lost).ToString("0.0")).Append(" on average");
            else sb.Append('-');
            sb.Append('\n');
            sb.Append("Lost at:");
            bool any = false;
            for (int w = 1; w <= Waves; w++)
            {
                if (row.LostAt[w] == 0) continue;
                sb.Append("  w").Append(w).Append(' ').Append(row.LostAt[w]);
                any = true;
            }
            if (!any) sb.Append("  -");
            sb.Append("\n\n");
        }
        _report.text = sb.ToString();
    }
}
