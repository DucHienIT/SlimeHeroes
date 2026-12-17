using UnityEngine;

// The account's unlock news queue, which the menu pops (MenuScreen.NextNews). The account level and its XP (demo
// meta.js addXp) went on 2026-12-16 (the user's call: no longer needed); runs pay coins only.
public class AccountManager : MonoBehaviour
{
    [SerializeField] private SaveManager _save;

    private MetaSave P => _save.Meta;

    public void AddNews(NewsItem item) => P.News.Add(item);

    // Unlock news still waiting on the menu, oldest first. The menu picks what it can show now (MenuScreen.NextNews): a
    // Nightmare's waits for the Play tab and the first-run guide's end, so it is not always the first one.
    public int NewsCount => P.News.Count;

    public NewsItem NewsAt(int i) => P.News[i];

    // Takes news i off the queue: shown, or dropped.
    public void DropNews(int i)
    {
        P.News.RemoveAt(i);
        _save.Write();
    }

    public bool HasNews(NewsKind kind, string id)
    {
        for (int i = 0; i < P.News.Count; i++)
            if (P.News[i].Kind == kind && P.News[i].Id == id) return true;
        return false;
    }
}
