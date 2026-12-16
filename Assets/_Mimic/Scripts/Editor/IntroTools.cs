using UnityEditor;
using UnityEngine;

// Tools > Mimic > Intro > Play Now: watch the first-launch intro from the menu in Play mode (it fades back to the menu,
// no run). To see it as a new player does, with the dive into chapter 1: Edit > Clear All PlayerPrefs, then Play.
public static class IntroTools
{
    private const string PlayNow = "Tools/Mimic/Intro/Play Now";

    [MenuItem(PlayNow, false, 20)]
    private static void Play() => LiveIntro().Play(true);

    [MenuItem(PlayNow, true)]
    private static bool CanPlay()
    {
        if (!Application.isPlaying) return false;
        var game = Object.FindFirstObjectByType<MimicGameManager>();
        var live = LiveIntro();
        return game != null && game.Run != null && game.Phase == RunPhase.Menu && live != null && !live.Playing;
    }

    private static IntroComic LiveIntro() => Object.FindFirstObjectByType<IntroComic>(FindObjectsInactive.Include);
}
