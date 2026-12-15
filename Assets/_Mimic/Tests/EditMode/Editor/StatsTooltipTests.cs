using System;
using System.Reflection;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Mimic.Tests
{
    // The stats bar's tooltips (MimicStatsView.Press): a tap on a number opens its bubble over the bar, its tail on the
    // number's icon and the box on the screen; the same tap again closes it; a tap off the bar is not the bar's. The
    // prefab is drawn in a preview scene through BellyView's private Draw, as BellyViewAllocationTests does.
    public class StatsTooltipTests
    {
        private const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        private Scene _scene;
        private BellyView _view;
        private MimicStatsView _stats;
        private Action<RunManager, float> _draw;
        private RunManager _run;

        [SetUp]
        public void Build()
        {
            var data = MimicTestData.Load();
            _run = MimicTestData.NewRun(data, 9, out _);
            _scene = EditorSceneManager.NewPreviewScene();
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Mimic/Prefabs/Belly/BellyView.prefab");
            _view = ((GameObject)PrefabUtility.InstantiatePrefab(prefab, _scene)).GetComponent<BellyView>();
            var eyeGo = new GameObject("Eye");
            SceneManager.MoveGameObjectToScene(eyeGo, _scene);
            typeof(BellyView).GetField("_eye", Any).SetValue(_view, eyeGo.AddComponent<FpvEye>());
            typeof(BellyView).GetField("_gestures", Any).SetValue(_view, new BellyGestures(_run, new BellyFrame(data.Rules)));
            _draw = (Action<RunManager, float>)Delegate.CreateDelegate(typeof(Action<RunManager, float>), _view, typeof(BellyView).GetMethod("Draw", Any));
            var items = (ItemView[])typeof(BellyView).GetField("_bagItems", Any).GetValue(_view);
            typeof(ItemView).GetMethod("Awake", Any).Invoke(items[0], null);
            typeof(BellyFxView).GetMethod("Awake", Any).Invoke(typeof(BellyView).GetField("_fx", Any).GetValue(_view), null);
            _stats = (MimicStatsView)typeof(BellyView).GetField("_stats", Any).GetValue(_view);
        }

        [TearDown]
        public void Close() => EditorSceneManager.ClosePreviewScene(_scene);

        private T Field<T>(string name) => (T)typeof(MimicStatsView).GetField(name, Any).GetValue(_stats);

        private int Open => Field<int>("_tipStat");

        // A prep run, the Equipment's +Attack at bonus (0: its board hidden), one frame drawn so the bar is laid out.
        private void Prep(float bonus)
        {
            _run.NewRun(0, false);
            _run.Talents.Atk = bonus;
            _draw(_run, 1f / 60f);
        }

        // The tooltip up for number i: its title, its tail's tip on the icon's x, its box inside the screen.
        private void AssertShows(int i, string iconField)
        {
            var icon = Field<SpriteRenderer>(iconField);
            Assert.AreEqual(i, Open);
            var tip = Field<RectTransform>("_tip");
            Assert.IsTrue(tip.gameObject.activeSelf, "the tooltip did not show");
            var tips = (Array)typeof(MimicStatsView).GetField("_tips", Any).GetValue(_stats);
            var title = (string)tips.GetValue(i).GetType().GetField("Title").GetValue(tips.GetValue(i));
            Assert.IsFalse(string.IsNullOrEmpty(title));
            Assert.AreEqual(title, Field<TMP_Text>("_tipTitle").text);
            Assert.AreEqual(icon.transform.position.x, tip.position.x, 1e-3f, "the tail is not on the icon");
            var corners = new Vector3[4];
            Field<RectTransform>("_tipBox").GetWorldCorners(corners);
            float half = LogicalFrame.Units(LogicalFrame.Width / 2f);
            Assert.GreaterOrEqual(corners[0].x, -half, "the box runs off the left of the screen");
            Assert.LessOrEqual(corners[2].x, half, "the box runs off the right of the screen");
            Assert.Greater(corners[0].y, icon.transform.position.y, "the box is not over the bar");
        }

        [Test]
        public void TapOnANumberShowsItsTooltipAndTheSameTapClosesIt()
        {
            Prep(0f);
            string[] icons = { "_attackIcon", "_armorIcon", "_hpIcon" };
            for (int i = 0; i < icons.Length; i++)
            {
                Assert.IsTrue(_stats.Press(Field<SpriteRenderer>(icons[i]).bounds.center), icons[i]);
                AssertShows(i, icons[i]);
            }
            // The heal number open: a tap on it again closes it.
            Assert.IsTrue(_stats.Press(Field<SpriteRenderer>("_hpIcon").bounds.center));
            Assert.AreEqual(-1, Open);
        }

        [Test]
        public void TheNumberRightOfAnIconCountsForIt()
        {
            Prep(0f);
            // Just left of the DEF icon is still the attack number's (its digits run up to there).
            var armor = Field<SpriteRenderer>("_armorIcon").bounds;
            Assert.IsTrue(_stats.Press(new Vector3(armor.min.x - LogicalFrame.Units(4f), armor.center.y, 0f)));
            Assert.AreEqual(1, Open);
            Assert.IsTrue(_stats.Press(new Vector3(armor.min.x - LogicalFrame.Units(14f), armor.center.y, 0f)));
            Assert.AreEqual(0, Open);
        }

        // The first frame places the boards at once (later ones slide, which edit mode never plays).
        [Test]
        public void EquipmentAttackHasItsTooltip()
        {
            Prep(3f);
            Assert.IsTrue(_stats.Press(Field<SpriteRenderer>("_bonusAttackIcon").bounds.center));
            AssertShows(3, "_bonusAttackIcon");
        }

        [Test]
        public void NoEquipmentAttackNoTooltipWhereItsBoardWouldBe()
        {
            Prep(0f);
            Assert.IsFalse(_stats.Press(new Vector3(LogicalFrame.Units(240f), _stats.transform.position.y, 0f)));
            Assert.AreEqual(-1, Open);
        }

        [Test]
        public void TapOffTheBarIsNotTheBars()
        {
            Prep(0f);
            var y = _stats.transform.position.y;
            var x = Field<SpriteRenderer>("_attackIcon").bounds.center.x;
            // Over the jaws, and down on the HP bar and the belly.
            Assert.IsFalse(_stats.Press(new Vector3(x, y + LogicalFrame.Units(40f), 0f)));
            Assert.IsFalse(_stats.Press(new Vector3(x, y - LogicalFrame.Units(60f), 0f)));
            Assert.AreEqual(-1, Open);
        }

        [Test]
        public void CloseTipShutsTheOpenTooltip()
        {
            Prep(0f);
            Assert.IsTrue(_stats.Press(Field<SpriteRenderer>("_attackIcon").bounds.center));
            _stats.CloseTip();
            Assert.AreEqual(-1, Open);
            // Closed, a tap on another number opens that one.
            Assert.IsTrue(_stats.Press(Field<SpriteRenderer>("_armorIcon").bounds.center));
            Assert.AreEqual(1, Open);
        }
    }
}
