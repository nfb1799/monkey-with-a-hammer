using System.Collections.Generic;
using MonkeyHammer.Core;
using NUnit.Framework;

namespace MonkeyHammer.Tests
{
    public class ForestSimTests
    {
        // Trees in a row, 2 m apart, starting at the origin.
        static ForestSim Row(int count, int health = 2)
        {
            var positions = new List<(float, float)>();
            for (int i = 0; i < count; i++) positions.Add((i * 2f, 0f));
            return new ForestSim(positions, health);
        }

        static List<int> Regrow(ForestSim sim, int tower, float x, float radius)
        {
            var list = new List<int>();
            sim.Regrow(tower, x, 0, radius, list);
            return list;
        }

        [Test]
        public void TreeFallsOnlyWhenItsHealthIsGone()
        {
            var sim = Row(1);
            Assert.IsFalse(sim.Damage(0, 1));
            Assert.AreEqual(100f, sim.Percent);
            Assert.IsTrue(sim.Damage(0, 1));
            Assert.AreEqual(TreeState.Stump, sim.State(0));
            Assert.AreEqual(0f, sim.Percent);
        }

        [Test]
        public void StumpCantFallTwice()
        {
            var sim = Row(4);
            Assert.IsTrue(sim.Damage(0, 99));
            Assert.IsFalse(sim.Damage(0, 99));
            Assert.AreEqual(75f, sim.Percent);
        }

        [Test]
        public void RegrownTreesCountAndHaveFullHealth()
        {
            var sim = Row(4);
            sim.Damage(0, 2);
            sim.Damage(1, 2);
            Assert.AreEqual(50f, sim.Percent);
            CollectionAssert.AreEqual(new[] { 0, 1 }, Regrow(sim, 7, 0, 6));
            Assert.AreEqual(100f, sim.Percent);
            Assert.AreEqual(TreeState.Regrown, sim.State(0));
            Assert.AreEqual(2, sim.Health(0));
        }

        [Test]
        public void RegrowthStopsAtTheRadius()
        {
            var sim = Row(6);
            for (int i = 0; i < 6; i++) sim.Damage(i, 2);
            CollectionAssert.AreEqual(new[] { 0, 1, 2, 3 }, Regrow(sim, 1, 0, 6));
            Assert.AreEqual(4, sim.Standing);
        }

        [Test]
        public void EachTowerRegrowsOnlyOnce()
        {
            var sim = Row(2);
            sim.Damage(0, 2);
            Assert.AreEqual(1, Regrow(sim, 1, 0, 6).Count);
            sim.Damage(0, 2);
            Assert.AreEqual(0, Regrow(sim, 1, 0, 6).Count, "a rebuilt tower must not regrow again");
            Assert.AreEqual(1, Regrow(sim, 2, 0, 6).Count, "another tower still can");
        }
    }
}
