using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// A frame of the run drawn by the real prefabs (field, belly, HUD) into a PNG without Play mode, to check a layout or a
// look offline (Tools ▸ Mimic ▸ Fight Snapshot). The views stand in a preview scene on a run built the way the EditMode
// tests build one (MetaRig + GameRig, an in-memory save) and stepped into a wave; the open scene and the save are never
// touched. Edit mode runs no Awake / Start / LateUpdate, so the views' own are called by reflection. The feedback router
// is left out (it plays sounds), so one-shot effects (sparks, toasts, banners) do not show; the floating texts (damage
// numbers) are handed to the field by hand. Writes
// Captures/fight_<prep|fight>.png; RenderStrip draws the FIGHT press frame by frame.
public static class FightSnapshot
{
    private const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    private const float Dt = 1f / 60f;

    [MenuItem("Tools/Mimic/Fight Snapshot/Prep")]
    private static void MenuPrep() => Debug.Log(Render(false));

    [MenuItem("Tools/Mimic/Fight Snapshot/Fight")]
    private static void MenuFight() => Debug.Log(Render(true));

    // fight: a wave fought for `seconds`, else the run's first prep. width x height: the screen (720 x 1280 = 9:16;
    // taller shows the spare height below the frame, as FrameCamera does). give: item ids put into the belly's free cells
    // as the wave starts (star 2), to see a fuller one.
    public static string Render(bool fight, int chapter = 0, float seconds = 6f, int width = 720, int height = 1280, string path = null,
        string[] give = null)
    {
        if (EditorApplication.isPlaying) return "[FightSnapshot] leave Play mode first";
        path = path ?? "Captures/fight_" + (fight ? "fight" : "prep") + ".png";
        var rig = new Rig(chapter, width, height);
        try
        {
            var run = rig.Run;
            if (fight)
            {
                rig.StartWave(give);
                int n = Mathf.RoundToInt(seconds / Dt);
                for (int i = 0; i < n; i++) rig.Frame(true);
                // The items' way back runs on screen time (Time.deltaTime), which edit mode may not advance; the way out
                // is the sim's. Drawn twice so the field (drawn first) has the slime where the belly put it.
                Set(rig.Belly, "_fightT", 1f);
                rig.Frame(false);
                rig.Frame(false);
            }
            var shot = rig.Shoot();
            Write(shot, path);
            UnityEngine.Object.DestroyImmediate(shot);
            return "[FightSnapshot] " + path + ": chapter " + (chapter + 1) + ", " + run.Phase + ", wave " + (run.Wave + 1)
                   + ", " + run.Combat.Enemies.Count + " foes, HP " + Mathf.CeilToInt(run.Hp);
        }
        finally
        {
            rig.Dispose();
        }
    }

    // The FIGHT press frame by frame, into one strip: the prep just before it, then the moments `times` (seconds of the
    // sim after it), side by side, each width x height. wave: the wave pressed for (0-based; from the second on, the walk
    // to the next tunnel follows the slime's way into the fight).
    public static string RenderStrip(int chapter, int wave, float[] times, int width = 360, int height = 640, string path = null,
        string[] give = null)
    {
        if (EditorApplication.isPlaying) return "[FightSnapshot] leave Play mode first";
        path = path ?? "Captures/fight_strip.png";
        var rig = new Rig(chapter, width, height);
        var strip = new Texture2D(width * (times.Length + 1), height, TextureFormat.RGB24, false);
        try
        {
            var run = rig.Run;
            typeof(RunManager).GetProperty("Wave").GetSetMethod(true).Invoke(run, new object[] { wave });
            for (int i = 0; i < 2; i++) rig.Frame(false);
            Paste(strip, rig.Shoot(), 0, width, height);
            rig.StartWave(give);
            float t = 0f;
            for (int k = 0; k < times.Length; k++)
            {
                for (; t < times[k] - Dt / 2f; t += Dt) rig.Frame(true);
                Paste(strip, rig.Shoot(), k + 1, width, height);
            }
            Write(strip, path);
            return "[FightSnapshot] " + path + ": chapter " + (chapter + 1) + ", wave " + (wave + 1) + ", prep + "
                   + times.Length + " frames";
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(strip);
            rig.Dispose();
        }
    }

    // One item's attack frame by frame, into one strip: the fight (chapter's first wave, `give` added) played until the
    // belly's item `id` fires (its pop: ItemFiring sets it to 1 as it does), then the moments `after` (seconds of the sim
    // past it), side by side. A melee strike, a cleave's slash, a recoil: to check an attack's look offline.
    public static string RenderAttack(int chapter, string id, float[] after, int width = 360, int height = 640, string path = null,
        string[] give = null, float maxSeconds = 60f)
    {
        if (EditorApplication.isPlaying) return "[FightSnapshot] leave Play mode first";
        path = path ?? "Captures/attack_" + id + ".png";
        var rig = new Rig(chapter, width, height);
        var strip = new Texture2D(width * after.Length, height, TextureFormat.RGB24, false);
        try
        {
            var run = rig.Run;
            rig.StartWave(give);
            ItemInstance it = null;
            foreach (var b in run.Bag.Items) if (b.Id == id) it = b;
            if (it == null) return "[FightSnapshot] no " + id + " in the belly";
            float t = 0f;
            for (; t < maxSeconds && !(run.Phase == RunPhase.Fight && it.Pop >= 0.99f); t += Dt) rig.Frame(true);
            if (t >= maxSeconds) return "[FightSnapshot] " + id + " did not attack in " + maxSeconds + " s";
            float s = 0f;
            for (int k = 0; k < after.Length; k++)
            {
                for (; s < after[k] - Dt / 2f; s += Dt) rig.Frame(true);
                Paste(strip, rig.Shoot(), k, width, height);
            }
            Write(strip, path);
            return "[FightSnapshot] " + path + ": " + id + " fired at " + t.ToString("0.00") + " s, " + after.Length + " frames";
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(strip);
            rig.Dispose();
        }
    }

    private static void Paste(Texture2D strip, Texture2D shot, int slot, int width, int height)
    {
        strip.SetPixels(slot * width, 0, width, height, shot.GetPixels());
        UnityEngine.Object.DestroyImmediate(shot);
    }

    private static void Write(Texture2D tex, string path)
    {
        tex.Apply();
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        File.WriteAllBytes(path, ImageConversion.EncodeToPNG(tex));
    }

    // The views and a run in a preview scene, the run's arrival played out.
    private sealed class Rig : IDisposable
    {
        public readonly Scene Scene;
        public readonly RunManager Run;
        public readonly FieldView Field;
        public readonly BellyView Belly;
        public readonly HudView Hud;
        private readonly RenderTexture _rt;
        private readonly Camera _cam;
        private readonly int _width, _height;

        public Rig(int chapter, int width, int height)
        {
            _width = width;
            _height = height;
            Scene = EditorSceneManager.NewPreviewScene();
            _rt = new RenderTexture(width, height, 24);
            var db = AssetDatabase.LoadAssetAtPath<MimicDatabase>("Assets/_Mimic/Data/MimicDatabase.asset");
            Field = Spawn<FieldView>("Assets/_Mimic/Prefabs/Battle/FieldView.prefab", Scene);
            Belly = Spawn<BellyView>("Assets/_Mimic/Prefabs/Belly/BellyView.prefab", Scene);
            Hud = Spawn<HudView>("Assets/_Mimic/Prefabs/UI/HUD/HudCanvas.prefab", Scene);
            var meta = MetaRig.Build(Scene, null);
            EmptyTables(meta.gameObject);
            Run = GameRig.Build(Scene, db.Data, meta, new Rng(7), Field);

            var go = new GameObject("Game");
            SceneManager.MoveGameObjectToScene(go, Scene);
            var game = go.AddComponent<MimicGameManager>();
            Set(game, "_database", db);
            Set(game, "_ui", meta);
            Set(game, "_run", Run);
            typeof(MimicGameManager).GetProperty("Data").GetSetMethod(true).Invoke(game, new object[] { db.Data });
            var router = go.AddComponent<FeedbackRouter>();
            var eye = go.AddComponent<FpvEye>();
            _cam = MakeCamera(Scene, _rt, width, height);

            Set(Field, "_game", game);
            Set(Field, "_router", router);
            Set(Field, "_eye", eye);
            Call(Field, "Awake");
            Set(Belly, "_game", game);
            Set(Belly, "_router", router);
            Set(Belly, "_eye", eye);
            Set(Belly, "_camera", _cam);
            Call(Belly, "Awake");
            foreach (var v in Belly.GetComponentsInChildren<ItemView>(true)) Call(v, "Awake");
            foreach (var v in Belly.GetComponentsInChildren<BellyFxView>(true)) Call(v, "Awake");
            Set(Hud, "_game", game);
            Set(Hud, "_router", router);
            // the HUD's parts set themselves up in Awake (the toasts start hidden there)
            foreach (var part in Hud.GetComponentsInChildren<MonoBehaviour>(true))
                if (part.GetType().Name.StartsWith("Hud") && part.GetType().GetMethod("Awake", Any) != null) Call(part, "Awake");
            HudOnCamera(Hud, _cam, width);

            Run.NewRun(chapter, false);
            Call(Field, "Start");
            Call(Belly, "Start");
            Call(Hud, "Start");
            // the arrival's walk out of the dark plays out first
            for (int i = 0; i < 90; i++) Frame(false);
        }

        // The start kit goes from the shelf into the belly, as a player (the bot) would put it, and the wave starts;
        // `give` (item ids, star 2) goes into the belly's free cells.
        public void StartWave(string[] give)
        {
            new GreedyBot(Run).ManageBag();
            Run.StartWave();
            if (give == null) return;
            foreach (var id in give)
                if (!Run.CheatGive(Run.MakeItem(id, 2))) break;
        }

        public void Frame(bool tick) => FightSnapshot.Frame(Run, Field, Belly, Hud, tick);

        public Texture2D Shoot()
        {
            // tweens (fade-ins, pops) do not run in edit mode: as they end
            DG.Tweening.DOTween.CompleteAll(true);
            SortingGroup.UpdateAllSortingGroups();
            Canvas.ForceUpdateCanvases();
            _cam.Render();
            var prev = RenderTexture.active;
            RenderTexture.active = _rt;
            var tex = new Texture2D(_width, _height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, _width, _height), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;
            return tex;
        }

        public void Dispose()
        {
            EditorSceneManager.ClosePreviewScene(Scene);
            _rt.Release();
            UnityEngine.Object.DestroyImmediate(_rt);
        }
    }

    // One frame: the sim (in a fight), its floating texts to the field, then the views in their LateUpdate order. The
    // feedback is dropped, as the router would after dispatching it.
    private static void Frame(RunManager run, FieldView field, BellyView belly, HudView hud, bool tick)
    {
        if (tick) run.Tick(Dt);
        var fb = run.Feedback;
        var onFeedback = typeof(FieldView).GetMethod("OnFeedback", Any);
        for (int i = 0; i < fb.Count; i++)
            if (fb[i].Kind == FxKind.Float) onFeedback.Invoke(field, new object[] { fb[i] });
        Call(field, "Draw", Dt);
        Call(belly, "LateUpdate");
        Call(hud, "LateUpdate");
        run.Feedback.Clear();
    }

    private static Camera MakeCamera(Scene scene, RenderTexture rt, int width, int height)
    {
        var go = new GameObject("Camera");
        SceneManager.MoveGameObjectToScene(go, scene);
        var cam = go.AddComponent<Camera>();
        cam.scene = scene;
        cam.orthographic = true;
        // The full width shows; the frame's top on the image's top and any spare height below it (FrameCamera).
        float halfW = LogicalFrame.Width / 2f / LogicalFrame.PixelsPerUnit, halfH = LogicalFrame.Height / 2f / LogicalFrame.PixelsPerUnit;
        float ortho = Mathf.Max(halfH, halfW * height / width);
        cam.orthographicSize = ortho;
        go.transform.position = new Vector3(0f, halfH - ortho, -10f);
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.black;
        cam.targetTexture = rt;
        return cam;
    }

    // The HUD is a Screen Space Overlay canvas, which a camera never draws: on the snapshot's camera instead, at the
    // scale its CanvasScaler and FrameRect would give it (720 canvas units across), sorted over every world sprite as an
    // overlay is.
    private static void HudOnCamera(HudView hud, Camera cam, int width)
    {
        var canvas = hud.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceCamera;
        canvas.sortingOrder = short.MaxValue;
        canvas.worldCamera = cam;
        canvas.planeDistance = 5f;
        var scaler = hud.GetComponent<CanvasScaler>();
        if (scaler != null) scaler.enabled = false;
        canvas.scaleFactor = width / LogicalFrame.Width;
        var fit = hud.GetComponent<FrameRect>();
        if (fit == null) return;
        var frame = (RectTransform)typeof(FrameRect).GetField("_frame", Any).GetValue(fit);
        frame.anchorMin = frame.anchorMax = new Vector2(0.5f, 1f);
        frame.pivot = new Vector2(0.5f, 1f);
        frame.sizeDelta = new Vector2(LogicalFrame.Width, LogicalFrame.Height);
        frame.anchoredPosition = Vector2.zero;
    }

    // A meta manager whose data table is not wired yet (its asset not made: a feature still being built) gets an empty
    // one, so a run still starts and the snapshot shows the fight.
    private static void EmptyTables(GameObject meta)
    {
        foreach (var c in meta.GetComponents<MonoBehaviour>())
        {
            var f = c.GetType().GetField("_table", Any);
            if (f == null || !typeof(ScriptableObject).IsAssignableFrom(f.FieldType) || f.GetValue(c) as UnityEngine.Object != null) continue;
            f.SetValue(c, ScriptableObject.CreateInstance(f.FieldType));
            Debug.LogWarning("[FightSnapshot] " + c.GetType().Name + " has no " + f.FieldType.Name + ": an empty one for the snapshot");
        }
    }

    private static T Spawn<T>(string prefabPath, Scene scene) where T : Component
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
        return go.GetComponent<T>();
    }

    private static void Set(object target, string field, object value)
    {
        var f = target.GetType().GetField(field, Any);
        if (f == null) throw new MissingFieldException(target.GetType().Name, field);
        f.SetValue(target, value);
    }

    private static void Call(object target, string method, params object[] args)
    {
        var m = target.GetType().GetMethod(method, Any);
        if (m == null) throw new MissingMethodException(target.GetType().Name, method);
        m.Invoke(target, args);
    }
}
