using System;
using System.Collections.Generic;

// The demo's greedy bot (tools/sim.js), cut to the game as it is since 2026-12-15 (no loot tray, nothing touched in a
// fight): between waves it takes the shelf (merges, places), and it picks owned items, then the preferred mutations. The EditMode suite plays whole runs with it, BotLab.unity
// (BotLab) measures win rates with it, and Tools > Mimic > Auto Play (MimicAutoPlay) plays the real game with it.
public class GreedyBot
{
    // The sim step and how often the bot looks at its bag, as in the demo's sim (every 15 steps of 1/30 s).
    public const float Step = 1f / 30f;
    public const int BagEvery = 15;
    // A finger's drop into the belly opens the mouth this much (BellyGestures.PlaceMouthOpen).
    private const float PlaceMouthOpen = 0.4f;

    private static readonly string[] MutPref = { "grow", "gut", "hide", "shark", "greed", "burp", "nap", "critrate", "critdmg", "thorns", "magnet", "owl" };

    private readonly RunManager _run;

    public GreedyBot(RunManager run) { _run = run; }

    // The bag's turn (every BagEvery steps, and between waves): in a fight there is nothing to do (the items fight on
    // their own behind the slime, and no finger touches them); between waves it takes the shelf (TakeShelf).
    public void ManageBag() => TakeShelf();

    // In the prep phase, the shelf's items go where a finger would take them: onto a twin in the belly, into the belly.
    // What finds no room stays, and the FIGHT press sells it. Every drop of a wave, the reward's item and the kit's loose
    // items land on the shelf, so this is all the loot a run gets.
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
            var twin = Twin(it, run.Bag.Items);
            // As a finger does it (BellyGestures): hold the place, drop the item, and the place goes only if it landed.
            if (!loot.Hold(f)) continue;
            bool landed = twin != null ? run.TryMerge(it, twin) : Place(it);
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
