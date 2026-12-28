using System.Collections.Generic;
using MonkeyHammer.Core;
using NUnit.Framework;

namespace MonkeyHammer.Tests
{
    public class FireTests
    {
        static ForestSim Row(int count, float spacing, float chance, int seed = 1)
        {
            var positions = new List<(float, float)>();
            for (int i = 0; i < count; i++) positions.Add((i * spacing, 0f));
            return new ForestSim(positions, new ForestRules { TreeHealth = 2, BurnTime = 5f, SpreadChance = chance, SpreadRadius = 2.5f, Seed = seed });
        }

        static (List<int> ignited, List<int> burned) Run(ForestSim sim, float seconds, float step = 0.1f)
        {
            var ignited = new List<int>();
            var burned = new List<int>();
            for (int n = 0; n < seconds / step - 0.001f; n++) sim.Tick(step, ignited, burned);
            return (ignited, burned);
        }

        [Test]
        public void BurningTreesStandUntilTheyBurnDown()
        {
            var sim = Row(2, 10f, 1f);
            Assert.IsTrue(sim.Ignite(0));
            Assert.IsFalse(sim.Ignite(0));
            Run(sim, 4.8f);
            Assert.AreEqual(100f, sim.Percent, "burning trees count as standing");
            CollectionAssert.AreEqual(new[] { 0 }, Run(sim, 0.4f).burned);
            Assert.AreEqual(50f, sim.Percent);
        }

        [Test]
        public void FireReachesOnlyTreesWithinTheRadius()
        {
            var near = Row(2, 2.4f, 1f);
            near.Ignite(0);
            CollectionAssert.AreEqual(new[] { 1 }, Run(near, 1.1f).ignited);
            var far = Row(2, 2.6f, 1f);
            far.Ignite(0);
            Assert.IsEmpty(Run(far, 6f).ignited);
        }

        [Test]
        public void SameSeedGivesTheSameFire()
        {
            List<int> Burn(int seed) { var sim = Row(40, 1.2f, 0.15f, seed); sim.Ignite(20); return Run(sim, 20f).ignited; }
            var first = Burn(5);
            Assert.IsNotEmpty(first);
            CollectionAssert.AreEqual(first, Burn(5));
            CollectionAssert.AreNotEqual(first, Burn(6));
        }

        [Test]
        public void SpreadChanceIsPerSecondWhateverTheFrameRate()
        {
            int Lit(float step)
            {
                int lit = 0;
                for (int seed = 0; seed < 2000; seed++)
                {
                    var sim = Row(2, 2f, 0.15f, seed);
                    sim.Ignite(0);
                    if (Run(sim, 4.5f, step).ignited.Count > 0) lit++;
                }
                return lit;
            }
            // Four rolls at 15% each: 1 - 0.85^4 = 48%.
            Assert.AreEqual(956, Lit(0.05f), 90);
            Assert.AreEqual(956, Lit(0.25f), 90);
        }

        [Test]
        public void ExtinguishedTreesStopBurning()
        {
            var sim = Row(1, 1f, 1f);
            sim.Ignite(0);
            Run(sim, 4f);
            Assert.IsTrue(sim.Extinguish(0));
            Assert.IsFalse(sim.Extinguish(0));
            Assert.IsEmpty(Run(sim, 10f).burned);
            Assert.AreEqual(TreeState.Healthy, sim.State(0));
        }
    }

    public class HqShieldTests
    {
        [Test]
        public void ShieldFallsWithTheLastGenerator()
        {
            var shield = new HqShield(2);
            Assert.IsTrue(shield.IsUp);
            Assert.IsFalse(shield.Smash(0));
            Assert.IsFalse(shield.Smash(0), "the same generator doesn't count twice");
            Assert.IsTrue(shield.IsUp);
            Assert.IsTrue(shield.Smash(1));
            Assert.IsFalse(shield.IsUp);
        }

        [Test]
        public void NoGeneratorsMeansNoShield() => Assert.IsFalse(new HqShield(0).IsUp);
    }
}
