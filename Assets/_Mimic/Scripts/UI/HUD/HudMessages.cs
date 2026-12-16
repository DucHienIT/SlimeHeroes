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
    [SerializeField] private string _waveRibbon;
    [SerializeField] private string _fight;
    [SerializeField] private string _fightSub;
    // FIGHT's other side, flipped up by a press while loot still lies on the shelf (HudWavePreview).
    [SerializeField] private string _recycleFight;

    public string Wave(int wave, int count) => _wave.Replace("{n}", wave.ToString()).Replace("{count}", count.ToString());
    public string WaveRibbon(int wave, int count) => _waveRibbon.Replace("{n}", wave.ToString()).Replace("{count}", count.ToString());
    public string Fight => _fight;
    public string FightSub(int wave) => _fightSub.Replace("{n}", wave.ToString());
    public string RecycleFight => _recycleFight;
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
