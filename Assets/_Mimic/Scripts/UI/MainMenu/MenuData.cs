using System.Collections.Generic;
using System.Text;

// Lists the Bestiary and Collection derive from the content (demo menu.js foeByChapter, itemOrder,
// the chapters a foe appears in). Built once per GameData; the content does not change at runtime.
public class MenuData
{
    private readonly GameData _data;

    // The chapters the Enemies page lists, in play order: each one that brings a foe no earlier chapter has (the
    // first round's chapters, then chapter 5, the crypt's loop, for the Legendary Hero: only its later waves have
    // him since chapter 1 is cut to 5 waves). FoesByChapter[i] is FoeChapters[i]'s foes in order of first
    // appearance (summoned ones included), bosses last.
    public readonly List<int> FoeChapters = new List<int>();
    public readonly List<List<string>> FoesByChapter = new List<List<string>>();
    public readonly List<string> ItemOrder = new List<string>();
    public readonly int FoeTotal;

    public MenuData(GameData data)
    {
        _data = data;
        var seen = new HashSet<string>();
        for (int ci = 0; ci < data.Chapters.Count; ci++)
        {
            var ch = data.Chapters[ci];
            var list = new List<string>();
            void Add(string t)
            {
                if (!string.IsNullOrEmpty(t) && seen.Add(t)) list.Add(t);
            }
            foreach (var w in ch.Waves)
                foreach (var s in w.Spawns)
                {
                    Add(s.Type);
                    Add(data.Enemy(s.Type).SplitType);
                    foreach (var k in data.Enemy(s.Type).Skills)
                    {
                        Add(k.SummonType);
                        foreach (var x in k.Types) Add(x);
                    }
                }
            if (ci >= data.Authored && list.Count == 0) continue;
            // stable: regular foes first, bosses after, each in appearance order
            var bosses = list.FindAll(t => data.Enemy(t).Boss);
            list.RemoveAll(t => data.Enemy(t).Boss);
            list.AddRange(bosses);
            FoeChapters.Add(ci);
            FoesByChapter.Add(list);
            FoeTotal += list.Count;
        }

        foreach (var it in data.Items) ItemOrder.Add(it.Id);
        // by first chapter, then rarity; List.Sort is not stable, so the original index breaks ties
        var index = new Dictionary<string, int>();
        for (int i = 0; i < ItemOrder.Count; i++) index[ItemOrder[i]] = i;
        ItemOrder.Sort((a, b) =>
        {
            ItemDef da = data.Item(a), db = data.Item(b);
            int c = da.Chapter.CompareTo(db.Chapter);
            if (c == 0) c = da.Rarity.CompareTo(db.Rarity);
            return c != 0 ? c : index[a].CompareTo(index[b]);
        });
    }

    // "Chapter 1, Chapter 3": every chapter with a wave that spawns it, or a foe that summons it or splits into it. A loop
    // chapter only when the chapter it replays did not (the Legendary Hero: "Chapter 5"); the loops after the first add nothing.
    public string Where(string type)
    {
        var sb = new StringBuilder();
        var listed = new HashSet<string>();
        int end = System.Math.Min(_data.Chapters.Count, 2 * _data.Authored);
        for (int ci = 0; ci < end; ci++)
        {
            var ch = _data.Chapters[ci];
            if (listed.Contains(ch.ArtId)) continue;
            for (int wi = 0; wi < ch.Waves.Count; wi++)
            {
                if (!WaveHas(ch.Waves[wi], type)) continue;
                if (sb.Length > 0) sb.Append(", ");
                sb.Append(UiFormat.ChapterLabel(ci));
                listed.Add(ch.ArtId);
                break;
            }
        }
        return sb.ToString();
    }

    private bool WaveHas(WaveDef w, string type)
    {
        foreach (var s in w.Spawns)
        {
            if (s.Type == type || _data.Enemy(s.Type).SplitType == type) return true;
            foreach (var k in _data.Enemy(s.Type).Skills)
                if (k.SummonType == type || k.Types.Contains(type)) return true;
        }
        return false;
    }
}
