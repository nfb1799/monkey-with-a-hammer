using System;
using System.Collections.Generic;

namespace MonkeyHammer.Core
{
    public enum TreeState { Healthy, Stump, Regrown }

    /// <summary>All tree state for one level. Plain C#, so the rules can be tested without a scene.</summary>
    public sealed class ForestSim
    {
        struct Tree
        {
            public float X, Z;
            public int Health;
            public TreeState State;
        }

        readonly Tree[] trees;
        readonly int maxHealth;
        readonly HashSet<int> usedTowers = new HashSet<int>();

        public int Count => trees.Length;
        public int Standing { get; private set; }

        /// <summary>Standing trees as a share of the starting trees, 0 to 100.</summary>
        public float Percent => Count == 0 ? 100f : 100f * Standing / Count;

        public ForestSim(IReadOnlyList<(float x, float z)> positions, int treeHealth)
        {
            if (treeHealth < 1) throw new ArgumentOutOfRangeException(nameof(treeHealth));
            maxHealth = treeHealth;
            trees = new Tree[positions.Count];
            for (int i = 0; i < trees.Length; i++)
                trees[i] = new Tree { X = positions[i].x, Z = positions[i].z, Health = treeHealth, State = TreeState.Healthy };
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
            tree.State = TreeState.Stump;
            Standing--;
            return true;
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
                tree.Health = maxHealth;
                Standing++;
                regrown.Add(i);
            }
        }
    }
}
