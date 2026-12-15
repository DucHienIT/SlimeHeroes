using System;
using UnityEngine;

// Every word the in-run HUD shows: toast templates, the Mimic's lines, banner titles, labels.
// Tokens: {item} {enemy} {chapter} {n} {text}. Filled by the HUD builder, tuned here.
[CreateAssetMenu(menuName = "Mimic/Hud Messages", fileName = "HudMessages")]
public class HudMessages : ScriptableObject
{
    [Serializable]
    public struct Lines
    {
        public string[] Options;
    }

    // Indexed by ToastKind.
    [SerializeField] private string[] _toasts;
    [SerializeField] private string _nightmareSuffix;
    // Indexed by SpeechKind; one line is picked at random.
    [SerializeField] private Lines[] _speech;
    // Indexed by BannerKind.
    [SerializeField] private string[] _bannerTitles;
    // The top bar's wave line: {n} {count}.
    [SerializeField] private string _wave;
    // The same on a Tower floor: {n} the floor.
    [SerializeField] private string _floor = "FLOOR {n}";
    [SerializeField] private string _waveRibbon;
    [SerializeField] private string _fight;
    [SerializeField] private string _fightSub;
    // FIGHT's other side, flipped up by a press while loot still lies on the shelf (HudWavePreview).
    [SerializeField] private string _recycleFight;
    // The Rapid Fire booster (HudHaste): the button's tag, its burst's title and line ({x}: how many times faster the
    // items charge), the seconds left on the tag ({0}, TMP SetText), and the toast when no video shows.
    [SerializeField] private string _hasteTag;
    [SerializeField] private string _hasteTitle;
    [SerializeField] private string _hasteLine;
    [SerializeField] private string _hasteSeconds;
    [SerializeField] private string _hasteNoAd;
    // The free belly slots' button beside FIGHT (HudWavePreview): {n} cells, and its words for one cell.
    [SerializeField] private string _slotAd;
    [SerializeField] private string _slotAdOne;
    // x2 speed's time left, under the speed button (HudTopBar): whole minutes, then the last minute's seconds (TMP SetText
    // formats, {0} the number).
    [SerializeField] private string _speedMinutes = "{0}m";
    [SerializeField] private string _speedSeconds = "{0}s";

    public string Wave(int wave, int count) => _wave.Replace("{n}", wave.ToString()).Replace("{count}", count.ToString());
    public string Floor(int floor) => _floor.Replace("{n}", floor.ToString());
    public string WaveRibbon(int wave, int count) => _waveRibbon.Replace("{n}", wave.ToString()).Replace("{count}", count.ToString());
    public string Fight => _fight;
    public string FightSub(int wave) => _fightSub.Replace("{n}", wave.ToString());
    public string RecycleFight => _recycleFight;
    public string HasteTag => _hasteTag;
    public string HasteTitle => _hasteTitle;
    public string HasteSeconds => _hasteSeconds;
    // The toast when a rewarded ad does not show (the booster's, the free slots').
    public string HasteNoAd => _hasteNoAd;
    public string SpeedMinutes => _speedMinutes;
    public string SpeedSeconds => _speedSeconds;
    public string SlotAd(int cells) => cells == 1 ? _slotAdOne : _slotAd.Replace("{n}", cells.ToString());
    public string HasteLine(float cdMul) =>
        _hasteLine.Replace("{x}", (cdMul > 0f ? 1f / cdMul : 1f).ToString("0.#", System.Globalization.CultureInfo.InvariantCulture));
    public string NightmareSuffix => _nightmareSuffix;
    public string BannerTitle(BannerKind k) => _bannerTitles[(int)k];

    public string Speech(SpeechKind k)
    {
        var o = _speech[(int)k].Options;
        return o[UnityEngine.Random.Range(0, o.Length)];
    }

    public string Toast(in FxEvent e, int chapterNumber)
    {
        string s = _toasts[e.Code];
        if (s.Contains("{item}")) s = s.Replace("{item}", e.ItemDef != null ? e.ItemDef.Name : "");
        if (s.Contains("{enemy}")) s = s.Replace("{enemy}", e.EnemyDef != null ? e.EnemyDef.Name : "");
        if (s.Contains("{chapter}")) s = s.Replace("{chapter}", e.Chapter != null ? e.Chapter.Name : "");
        if (s.Contains("{text}")) s = s.Replace("{text}", e.Text ?? "");
        if (s.Contains("{chapterNo}")) s = s.Replace("{chapterNo}", chapterNumber.ToString());
        if (s.Contains("{n}")) s = s.Replace("{n}", ((int)e.Value).ToString());
        if ((ToastKind)e.Code == ToastKind.RunStart && e.Value > 0) s += _nightmareSuffix;
        return s;
    }

#if UNITY_EDITOR
    public void Fill(string[] toasts, string nightmare, Lines[] speech, string[] banners, string wave,
        string waveRibbon, string fight, string fightSub)
    {
        _toasts = toasts; _nightmareSuffix = nightmare; _speech = speech; _bannerTitles = banners; _wave = wave;
        _waveRibbon = waveRibbon; _fight = fight; _fightSub = fightSub;
    }
#endif
}
