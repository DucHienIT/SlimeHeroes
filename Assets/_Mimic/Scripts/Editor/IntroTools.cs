using UnityEditor;
using UnityEngine;

// Tools > Mimic > Intro: which layout the first-launch intro plays (written into UIRoot.prefab, so a build gets it,
// and into the running game in Play mode), and Play Now to watch it from the menu in Play mode (it fades back to the
// menu, no run). To see it as a new player does, with the bite into chapter 1:
// Edit > Clear All PlayerPrefs, then Play.
// Webtoon and One Panel are hidden for now (2026-11-25, the user's call: Page only). Their rects stay in UIRoot.prefab;
// add MIMIC_INTRO_LAYOUTS to the Scripting Define Symbols to get their menu items back.
public static class IntroTools
{
    private const string Root = "Tools/Mimic/Intro/";
    private const string PrefabPath = "Assets/_Mimic/Prefabs/UI/UIRoot.prefab";
    private const string Page = Root + "Layout: Page";
#if MIMIC_INTRO_LAYOUTS
    private const string Webtoon = Root + "Layout: Webtoon";
    private const string OnePanel = Root + "Layout: One Panel";
#endif
    private const string PlayNow = Root + "Play Now";

    [MenuItem(Page, false, 0)]
    private static void UsePage() => Use(IntroComic.Layout.Page);

#if MIMIC_INTRO_LAYOUTS
    [MenuItem(Webtoon, false, 1)]
    private static void UseWebtoon() => Use(IntroComic.Layout.Webtoon);

    [MenuItem(OnePanel, false, 2)]
    private static void UseOnePanel() => Use(IntroComic.Layout.OnePanel);

    [MenuItem(Webtoon, true)]
    [MenuItem(OnePanel, true)]
#endif
    [MenuItem(Page, true)]
    private static bool Checks()
    {
        var intro = PrefabIntro();
        if (intro == null) return false;
        Menu.SetChecked(Page, intro.CurrentLayout == IntroComic.Layout.Page);
#if MIMIC_INTRO_LAYOUTS
        Menu.SetChecked(Webtoon, intro.CurrentLayout == IntroComic.Layout.Webtoon);
        Menu.SetChecked(OnePanel, intro.CurrentLayout == IntroComic.Layout.OnePanel);
#endif
        return true;
    }

    [MenuItem(PlayNow, false, 20)]
    private static void Play()
    {
        var live = LiveIntro();
        live.CurrentLayout = PrefabIntro().CurrentLayout;
        live.Play(true);
    }

    [MenuItem(PlayNow, true)]
    private static bool CanPlay()
    {
        if (!Application.isPlaying) return false;
        var game = Object.FindFirstObjectByType<MimicGameManager>();
        var live = LiveIntro();
        return game != null && game.Run != null && game.Phase == RunPhase.Menu && live != null && !live.Playing;
    }

    private static void Use(IntroComic.Layout layout)
    {
        var root = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        var so = new SerializedObject(root.GetComponentInChildren<IntroComic>(true));
        so.FindProperty("_layout").enumValueIndex = (int)layout;
        so.ApplyModifiedPropertiesWithoutUndo();
        PrefabUtility.SavePrefabAsset(root);
        if (Application.isPlaying && LiveIntro() is IntroComic live) live.CurrentLayout = layout;
    }

    private static IntroComic PrefabIntro()
    {
        var root = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        return root != null ? root.GetComponentInChildren<IntroComic>(true) : null;
    }

    private static IntroComic LiveIntro() => Object.FindFirstObjectByType<IntroComic>(FindObjectsInactive.Include);
}
