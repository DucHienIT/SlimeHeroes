using NUnit.Framework;

namespace Mimic.Tests
{
    // Hexes on the belly (HexManager): one that runs out lands (StoneBurst on its cells); one whose caster dies first
    // breaks, and the view hears of it the same way (HexBroken on its cells) to flash it out.
    public class HexTests
    {
        private const int Seed = 33;

        private static RunManager Fighting()
        {
            var data = MimicTestData.Load();
            var run = MimicTestData.NewRun(data, Seed, out _);
            run.NewRun(0, false);
            run.StartWave();
            Assert.AreEqual(RunPhase.Fight, run.Phase);
            return run;
        }

        // A foe that casts on the belly (not a boss: a boss's hex outlives it), with a hex of its own on the belly.
        private static Hex Cast(RunManager run, out Enemy caster)
        {
            foreach (var d in run.Data.Enemies)
            {
                if (d.Boss) continue;
                foreach (var s in d.Skills)
                {
                    if (s.Kind != SkillKind.Cast) continue;
                    caster = run.Combat.Foes.Spawn(d.Id);
                    run.Combat.Hexes.CastOnBelly(caster, s);
                    Assert.AreEqual(1, run.Combat.HexesOnBelly.Count, d.Id + "'s cast put no hex on the belly");
                    var h = run.Combat.HexesOnBelly[0];
                    Assert.AreSame(caster, h.Caster);
                    run.Feedback.Clear();
                    return h;
                }
            }
            Assert.Fail("no foe in the data casts a hex");
            caster = null;
            return null;
        }

        // Cells of the first event of that kind, -1 if there is none.
        private static int Fed(Feedback fb, FxKind kind)
        {
            for (int i = 0; i < fb.Count; i++) if (fb[i].Kind == kind) return fb[i].CellCount;
            return -1;
        }

        [Test]
        public void AHexThatRunsOutLandsOnItsCells()
        {
            var run = Fighting();
            var h = Cast(run, out _);
            int cells = h.Cells.Count;
            run.Combat.Hexes.Tick(h.Dur);
            Assert.AreEqual(0, run.Combat.HexesOnBelly.Count, "the hex is still on the belly");
            Assert.AreEqual(cells, Fed(run.Feedback, FxKind.StoneBurst));
            Assert.AreEqual(-1, Fed(run.Feedback, FxKind.HexBroken));
        }

        // A stun puts its hex's coat on the items it lands on (TeleDef.Look): the demo's stone, or a chapter's ice, mud or
        // roots or blood. Looks only: the stun is the same.
        [TestCase(HexLook.Stone)]
        [TestCase(HexLook.Ice)]
        [TestCase(HexLook.Mud)]
        [TestCase(HexLook.Vine)]
        [TestCase(HexLook.Blood)]
        public void AStunWearsItsHexsCoat(HexLook look)
        {
            var it = LandOnAnItem(look, TeleEffect.Stun);
            Assert.Greater(it.Stun, 0f, "the hex did not stun the item");
            Assert.AreEqual(look, it.StunLook);
        }

        // A Sick hex marks the items it lands on with its look too (plague, frost, mud, spores, blood): looks only, the slow is
        // the same.
        [TestCase(HexLook.Stone)]
        [TestCase(HexLook.Ice)]
        [TestCase(HexLook.Mud)]
        [TestCase(HexLook.Vine)]
        [TestCase(HexLook.Blood)]
        public void ASickHexMarksItsLook(HexLook look)
        {
            var it = LandOnAnItem(look, TeleEffect.Sick);
            Assert.Greater(it.Sick, 0f, "the hex did not make the item sick");
            Assert.AreEqual(0f, it.Stun, "a Sick hex stunned the item");
            Assert.AreEqual(look, it.SickLook);
        }

        // A hex of that look and effect landed on a fang in the belly.
        private static ItemInstance LandOnAnItem(HexLook look, TeleEffect eff)
        {
            var run = Fighting();
            var h = Cast(run, out _);
            var it = run.MakeItem("snowball", 1);
            bool placed = false;
            for (int y = 0; y < 4 && !placed; y++)
                for (int x = 0; x < 6 && !placed; x++)
                    if (run.Bag.CanPlace(it, x, y)) { run.Bag.Place(it, x, y); placed = true; }
            Assert.IsTrue(placed, "no open belly cell for a fang");
            h.Cells.Clear();
            foreach (var c in it.Cells) h.Cells.Add(new Cell(it.Gx + c.X, it.Gy + c.Y));
            var tele = h.Tele;
            var was = tele.Look;
            var wasEff = tele.Eff;
            tele.Look = look;
            tele.Eff = eff;
            try { run.Combat.Hexes.Tick(h.Dur); }
            finally
            {
                tele.Look = was;
                tele.Eff = wasEff;
            }
            return it;
        }

        [Test]
        public void ACastersDeathBreaksItsHex()
        {
            var run = Fighting();
            var h = Cast(run, out var caster);
            int cells = h.Cells.Count;
            run.Combat.Hexes.Tick(h.Dur * 0.5f);
            Assert.AreEqual(1, run.Combat.HexesOnBelly.Count, "the hex landed halfway");
            caster.Dead = true;
            run.Combat.Hexes.Tick(0f);
            Assert.AreEqual(0, run.Combat.HexesOnBelly.Count, "the hex outlived its caster");
            Assert.AreEqual(cells, Fed(run.Feedback, FxKind.HexBroken));
            Assert.AreEqual(-1, Fed(run.Feedback, FxKind.StoneBurst), "a broken hex landed");
        }

        // A thief at the mouth takes a belly item, and the view hears of it (Stolen: the item, where it lay and the
        // cells it left) to flash them and fly it up to the thief.
        [Test]
        public void AThiefsTheftTellsTheBellyWhatLeftAndFromWhere()
        {
            var run = Fighting();
            // Chapter 1's start kit waits on the shelf (sold at FIGHT); a sword (three cells) goes in, so there is
            // something to take.
            Assert.IsTrue(run.AutoPlace(run.MakeItem("sword", 1)), "no room in the belly for a sword");
            var gx = new int[run.Bag.Items.Count];
            var gy = new int[run.Bag.Items.Count];
            var was = new ItemInstance[run.Bag.Items.Count];
            for (int i = 0; i < was.Length; i++)
            {
                was[i] = run.Bag.Items[i];
                gx[i] = was[i].Gx;
                gy[i] = was[i].Gy;
            }
            var thief = run.Combat.Foes.Spawn("thief");
            thief.Y = thief.StopY;
            thief.State = EnemyState.Act;
            run.Feedback.Clear();
            run.Combat.Foes.Tick(1f / 60f);

            int ev = -1;
            for (int i = 0; i < run.Feedback.Count; i++) if (run.Feedback[i].Kind == FxKind.Stolen) ev = i;
            Assert.GreaterOrEqual(ev, 0, "the theft was not told");
            var e = run.Feedback[ev];
            int k = System.Array.IndexOf(was, e.Item);
            Assert.GreaterOrEqual(k, 0, "the stolen item was not in the belly");
            Assert.IsFalse(e.Item.InBag, "the stolen item is still in the belly");
            Assert.AreEqual(gx[k], (int)e.X);
            Assert.AreEqual(gy[k], (int)e.Y);
            Assert.AreEqual(e.Item.Cells.Count, e.CellCount);
            for (int c = 0; c < e.CellCount; c++)
            {
                var cell = run.Feedback.Cells[e.CellStart + c];
                Assert.AreEqual(gx[k] + e.Item.Cells[c].X, cell.X);
                Assert.AreEqual(gy[k] + e.Item.Cells[c].Y, cell.Y);
            }
        }
    }
}
