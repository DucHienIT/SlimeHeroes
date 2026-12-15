using System;
using System.Collections.Generic;

// The demo's greedy bot (tools/sim.js): merges and places tray items, spits what does not fit at the front foe, and
// picks owned items, then the preferred mutations. The EditMode suite plays whole runs with it, BotLab.unity
// (BotLab) measures win rates with it, and Tools > Mimic > Auto Play (MimicAutoPlay) plays the real game with it.
public class GreedyBot
{
    // The sim step and how often the bot tidies its bag, as in the demo's sim (every 15 steps of 1/30 s).
    public const float Step = 1f / 30f;
    public const int BagEvery = 15;
    // A finger's drop into the belly opens the mouth this much (BellyGestures.PlaceMouthOpen).
    private const float PlaceMouthOpen = 0.4f;

    private static readonly string[] MutPref = { "grow", "gut", "hide", "shark", "greed", "burp", "nap", "acid", "critrate", "critdmg", "tongue", "thorns", "magnet", "owl", "chew" };

    private readonly RunManager _run;
    private readonly List<Enemy> _live = new List<Enemy>(32);

    public GreedyBot(RunManager run) { _run = run; }

    public void ManageBag()
    {
        var run = _run;
        // Last first: an item leaving the tray does not move the ones before it.
        var tray = run.Tray.Items;
        for (int i = tray.Count - 1; i >= 0; i--)
        {
            var it = tray[i];
            var twin = Twin(it, run.Bag.Items);
            if (twin != null) { run.TryMerge(it, twin); continue; }
            if (Place(it)) { run.Tray.Remove(it); continue; }
            if (run.Phase != RunPhase.Fight) continue;
            run.Combat.FillLive(_live);
            var f = BattleManager.Front(_live);
            if (f == null) continue;
            run.Tray.Remove(it);
            run.Spit(it, f.X, f.Y);
        }
    }

    // In the prep phase, the shelf's items go where a finger would take them: onto a twin in the belly or the tray,
    // into the belly, into the tray. What finds no room stays, and the FIGHT press sells it. Every drop of a wave lands
    // on the shelf, so this is all the loot a run gets. The tests leave the shelf alone.
    public void TakeShelf()
    {
        var run = _run;
        if (run.Phase != RunPhase.Prep) return;
        var floor = run.Combat.Floor;
        var loot = run.Combat.Loot;
        // Last first: a place taken off the floor does not move the ones before it.
        for (int i = floor.Count - 1; i >= 0; i--)
        {
            var f = floor[i];
            var it = f.Item;
            if (it == null || f.State != FloorState.Floor) continue;
            var twin = Twin(it, run.Bag.Items) ?? Twin(it, run.Tray.Items);
            // As a finger does it (BellyGestures): hold the place, drop the item, and the place goes only if it landed.
            if (!loot.Hold(f)) continue;
            bool landed = twin != null ? run.TryMerge(it, twin) : Place(it) || run.AddToTray(it);
            if (landed) loot.Take(f);
            else loot.PutBack(f, it);
        }
    }

    // Index loop: a foreach over an IReadOnlyList boxes its enumerator.
    private ItemInstance Twin(ItemInstance it, IReadOnlyList<ItemInstance> items)
    {
        for (int i = 0; i < items.Count; i++) if (_run.CanMerge(it, items[i])) return items[i];
        return null;
    }

    // The first belly spot it fits, with what a finger's drop gives there (BellyGestures.Drop).
    private bool Place(ItemInstance it)
    {
        if (!_run.AutoPlace(it)) return false;
        _run.Feedback.Sound(Sfx.Place);
        _run.Feedback.Boost(it, false);
        _run.MouthOpen = PlaceMouthOpen;
        return true;
    }

    public void PickReward()
    {
        var cards = _run.Rewards;
        int owned = -1, pick = -1, best = 99;
        for (int i = 0; i < cards.Count; i++) if (cards[i].Owned && owned < 0) owned = i;
        for (int i = 0; i < cards.Count; i++) if (cards[i].Kind == RewardKind.Item && pick < 0) pick = i;
        for (int i = 0; i < cards.Count; i++)
        {
            if (cards[i].Kind != RewardKind.Mutation) continue;
            int p = Array.IndexOf(MutPref, cards[i].Id);
            if (p < best) { best = p; if (p < 4 || pick < 0) pick = i; }
        }
        _run.PickReward(owned >= 0 ? owned : Math.Max(0, pick));
    }
}
