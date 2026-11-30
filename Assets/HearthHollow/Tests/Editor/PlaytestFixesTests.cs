// Hearth & Hollow — edit-mode tests for the 30 Nov 2026 playtest fixes (.scratch/playtest-2026-11-30).
using System.Collections.Generic;
using HearthHollow.Core;
using NUnit.Framework;

namespace HearthHollow.Tests
{
    public class PlaytestFixesTests
    {
        GameContent _c;
        [SetUp] public void SetUp() { _c = DefaultContent.Create(); }

        GameSession Session(int seed)
        {
            var s = new GameSession(_c, null, seed);
            s.Profile.selectedClass = ClassId.Cook; s.Profile.arcStage = 1;
            return s;
        }

        [Test]
        public void Ticket06_TheTrayIsSpent_WhenYouSetOut()
        {
            var s = Session(601);
            var bread = _c.recipes.Find(r => r.always);
            for (int i = 0; i < 3; i++) Assert.IsTrue(s.PackAlwaysMeal(bread.id));
            Assert.IsTrue(s.StartRun(Ids.Area.Meadow));
            Assert.AreEqual(0, s.Profile.packed.Count, "a quit mid-run must not give the meals back");
            Assert.AreEqual(3, s.Run.eaten.Count, "the run still has its meals");
        }

        [Test]
        public void Ticket04_OneCounterMeal_HalvesTheCold()
        {
            float Lost(bool ginger)
            {
                var s = Session(602);
                Routes.SetFlag(s.Profile, Ids.Flag.WrenFrost);
                Assert.IsTrue(s.StartRun(Ids.Area.FrostHollow));
                s.Run.eaten.Add(new EatenMeal { recipeId = Ids.Recipe.HerbStew, potency = 1f, accelId = ginger ? Ids.Ingredient.Ginger : null });   // same meal both times (max HP matters)
                s.Run.hp = 1000;
                int lost = 0;
                for (int i = 0; i < 100; i++) lost += s.DungeonHazardTick();
                return lost;
            }
            float plain = Lost(false), guarded = Lost(true);
            Assert.Greater(plain, 0f);
            Assert.AreEqual(plain * 0.5f, guarded, plain * 0.1f + 1f, "one counter meal halves the drain, even on low max HP");
        }

        [Test]
        public void Ticket16_ASmallStack_KeepsSomething_WhenYouFall()
        {
            var p = Economy.NewProfile(_c);
            var run = new RunState { routeId = Ids.Area.Meadow, outcome = RunOutcome.Died, floorsTotal = 3 };
            Bag.Init(run, 6);
            Bag.Add(run, Ids.Ingredient.Berries, 2, _c.tuning.stackSize);
            var sum = Economy.SettleRun(_c, p, run, new PlayerStats());
            Assert.AreEqual(1, sum.goods.Find(g => g.ingredientId == Ids.Ingredient.Berries).count);
        }

        [Test]
        public void Ticket15_NoRouteTwists_BeforeYourFirstBoss()
        {
            var p = Economy.NewProfile(_c);
            for (int seed = 0; seed < 200; seed++)
            {
                var h = Economy.RollCamp(_c, p, new Rng(seed));
                foreach (var o in h.routeOffers) Assert.AreEqual(RouteMod.None, o.mod, "seed " + seed + " " + o.routeId);
            }
        }

        [Test]
        public void Ticket08_10_TheSliceHasItsMaterialsAndSalt()
        {
            if (Features.AllIngredients) Assert.Ignore("slice off");
            foreach (var t in _c.stationTiers) foreach (var m in t.materials) Assert.IsTrue(SliceDrops(m.ingredientId), "station " + t.level + " needs " + m.ingredientId);
            foreach (var t in _c.pantryTiers) foreach (var m in t.materials) Assert.IsTrue(SliceDrops(m.ingredientId), "pantry " + t.level + " needs " + m.ingredientId);
            Assert.IsTrue(Routes.Obtainable(_c, "salt"));
        }

        bool SliceDrops(string mat)
        {
            foreach (var id in Slice.RouteIds) if (_c.Route(id).materialIds.Contains(mat)) return true;
            return false;
        }

        [Test]
        public void Ticket29_WrenHasAClosingWord_Once()
        {
            if (!Features.WrenGuides) Assert.Ignore("slice off");
            var s = Session(629);
            s.Profile.wrenStep = (int)WrenStep.Done;
            Assert.IsTrue(s.Story.TalkDue);
            Assert.AreEqual(3, s.Story.Talk().Count);
            Assert.IsFalse(s.Story.TalkDue, "only once");
        }
            [Test]
        public void Ryans48_EveryCookMove_CanBeUnlocked_AndTheSowHasASecondPhase()
        {
            foreach (var m in _c.moves)
                if (m.owner == ClassId.Cook && !m.anyClass) Assert.IsTrue(_c.moveUnlocks.Exists(u => u.moveId == m.id), m.id + " has no unlock");
            var sow = _c.Monster(Ids.Monster.BrambleSow);
            Assert.AreEqual(Ids.Monster.Boar, sow.enrageAdd);
            Assert.AreEqual(2, sow.enrageAddCount);
        }

        [Test]
        public void Ryans48_AFineTray_NeedsTwoHits_OnMeadowFloorOne()
        {
            var p = Economy.NewProfile(_c);
            var fine = new List<CookedMeal> { new CookedMeal { recipeId = Ids.Recipe.HerbStew, grade = 1 }, new CookedMeal { recipeId = Ids.Recipe.MushroomSkewer, grade = 1 }, new CookedMeal { recipeId = Ids.Recipe.HerbButty, grade = 1 } };
            var st = StatCalc.ComputeWith(_c, p, ClassId.Cook, Cooking.ToEaten(_c, fine));
            var e = DungeonRules.Enemy(_c, new RunState { routeId = Ids.Area.Meadow, floor = 1, dungeon = true }, Ids.Monster.Slime, false, false);
            Assert.Greater(e.maxHp, st.damage, "one ordinary hit doesn't kill it");
        }
    }
}
