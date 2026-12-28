using System;
using System.Collections.Generic;

namespace MonkeyHammer.Core
{
    public enum TreeState { Healthy, Burning, Stump, Regrown }

    public struct ForestRules
    {
        public int TreeHealth;
        /// <summary>How far, and how far to the side, a falling tree reaches.</summary>
        public float FallLength, FallWidth;
        public float BurnTime;
        /// <summary>Chance per second for a burning tree to ignite each tree within SpreadRadius.</summary>
        public float SpreadChance, SpreadRadius;
        public int Seed;
    }

    /// <summary>All tree state for one level. Plain C#, so the rules can be tested without a scene.</summary>
    public sealed class ForestSim
    {
        struct Tree
        {
            public float X, Z;
            public int Health;
            public TreeState State;
            public bool HasRegrown;
            public float Burned;
        }

        readonly Tree[] trees;
        readonly ForestRules rules;
        readonly Random random;
        readonly List<int> under = new List<int>();
        readonly HashSet<int> usedTowers = new HashSet<int>();

        public int Count => trees.Length;
        public int Standing { get; private set; }

        /// <summary>Standing trees as a share of the starting trees, 0 to 100.</summary>
        public float Percent => Count == 0 ? 100f : 100f * Standing / Count;

        public ForestSim(IReadOnlyList<(float x, float z)> positions, ForestRules rules)
        {
            if (rules.TreeHealth < 1) throw new ArgumentOutOfRangeException(nameof(rules));
            this.rules = rules;
            random = new Random(rules.Seed);
            trees = new Tree[positions.Count];
            for (int i = 0; i < trees.Length; i++)
                trees[i] = new Tree { X = positions[i].x, Z = positions[i].z, Health = rules.TreeHealth, State = TreeState.Healthy };
            Standing = trees.Length;
        }

        public TreeState State(int i) => trees[i].State;
        public int Health(int i) => trees[i].Health;
        public bool IsStanding(int i) => trees[i].State != TreeState.Stump;

        /// <summary>Returns true if this hit felled the tree. Stumps ignore damage.</summary>
        public bool Damage(int i, int amount)
        {
            if (amount <= 0 || !IsStanding(i)) return false;
            ref var tree = ref trees[i];
            tree.Health = Math.Max(0, tree.Health - amount);
            if (tree.Health > 0) return false;
            Fell(ref tree);
            return true;
        }

        void Fell(ref Tree tree)
        {
            tree.State = TreeState.Stump;
            Standing--;
        }

        /// <summary>Returns true if the tree wasn't burning yet and now is.</summary>
        public bool Ignite(int i)
        {
            if (!IsStanding(i) || trees[i].State == TreeState.Burning) return false;
            trees[i].State = TreeState.Burning;
            trees[i].Burned = 0f;
            return true;
        }

        /// <summary>Returns true if the tree was burning. It keeps its health, and burns for the full time if lit again.</summary>
        public bool Extinguish(int i)
        {
            if (trees[i].State != TreeState.Burning) return false;
            trees[i].State = trees[i].HasRegrown ? TreeState.Regrown : TreeState.Healthy;
            return true;
        }

        /// <summary>Burns and spreads the fires, and reports which trees caught fire and which burned down.</summary>
        public void Tick(float dt, List<int> ignited, List<int> burnedDown)
        {
            int before = ignited.Count;
            for (int i = 0; i < trees.Length; i++)
            {
                ref var tree = ref trees[i];
                if (tree.State != TreeState.Burning) continue;
                int rolls = (int)(tree.Burned + dt) - (int)tree.Burned;
                tree.Burned += dt;
                for (; rolls > 0; rolls--) Spread(i, ignited);
                if (tree.Burned < rules.BurnTime) continue;
                Fell(ref tree);
                burnedDown.Add(i);
            }
            // Lit only after the loop, so a fire can't race through the whole forest in one tick.
            for (int n = before; n < ignited.Count; n++) Ignite(ignited[n]);
        }

        void Spread(int from, List<int> ignited)
        {
            for (int j = 0; j < trees.Length; j++)
            {
                if (trees[j].State == TreeState.Burning || !IsStanding(j) || ignited.Contains(j)) continue;
                float dx = trees[j].X - trees[from].X, dz = trees[j].Z - trees[from].Z;
                if (dx * dx + dz * dz > rules.SpreadRadius * rules.SpreadRadius) continue;
                if (random.NextDouble() < rules.SpreadChance) ignited.Add(j);
            }
        }

        /// <summary>
        /// Adds the standing trees that tree <paramref name="i"/> lands on when it falls this way. The direction has length 1.
        /// </summary>
        public void Under(int i, float dirX, float dirZ, List<int> hit)
        {
            for (int j = 0; j < trees.Length; j++)
            {
                if (j == i || !IsStanding(j)) continue;
                float dx = trees[j].X - trees[i].X, dz = trees[j].Z - trees[i].Z;
                float along = dx * dirX + dz * dirZ, across = Math.Abs(dx * dirZ - dz * dirX);
                if (along > 0f && along <= rules.FallLength && across <= rules.FallWidth) hit.Add(j);
            }
        }

        /// <summary>Everything that would come down if this tree fell this way, the tree itself included.</summary>
        public void Chain(int i, float dirX, float dirZ, List<int> chain)
        {
            chain.Clear();
            if (!IsStanding(i)) return;
            chain.Add(i);
            for (int next = 0; next < chain.Count; next++)
            {
                under.Clear();
                Under(chain[next], dirX, dirZ, under);
                foreach (int j in under) if (!chain.Contains(j)) chain.Add(j);
            }
        }

        /// <summary>
        /// Turns the stumps around a smashed tower back into trees and adds their indices to <paramref name="regrown"/>.
        /// Works once per tower, so a rebuilt tower can't be farmed.
        /// </summary>
        public void Regrow(int towerId, float x, float z, float radius, List<int> regrown)
        {
            if (!usedTowers.Add(towerId)) return;
            for (int i = 0; i < trees.Length; i++)
            {
                ref var tree = ref trees[i];
                if (tree.State != TreeState.Stump) continue;
                float dx = tree.X - x, dz = tree.Z - z;
                if (dx * dx + dz * dz > radius * radius) continue;
                tree.State = TreeState.Regrown;
                tree.HasRegrown = true;
                tree.Health = rules.TreeHealth;
                Standing++;
                regrown.Add(i);
            }
        }
    }
}
