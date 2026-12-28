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
        readonly float fallLength, fallWidth;
        readonly List<int> under = new List<int>();
        readonly HashSet<int> usedTowers = new HashSet<int>();

        public int Count => trees.Length;
        public int Standing { get; private set; }

        /// <summary>Standing trees as a share of the starting trees, 0 to 100.</summary>
        public float Percent => Count == 0 ? 100f : 100f * Standing / Count;

        public ForestSim(IReadOnlyList<(float x, float z)> positions, int treeHealth, float fallLength, float fallWidth)
        {
            if (treeHealth < 1) throw new ArgumentOutOfRangeException(nameof(treeHealth));
            maxHealth = treeHealth;
            this.fallLength = fallLength;
            this.fallWidth = fallWidth;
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
        /// Adds the standing trees that tree <paramref name="i"/> lands on when it falls this way. The direction has length 1.
        /// </summary>
        public void Under(int i, float dirX, float dirZ, List<int> hit)
        {
            for (int j = 0; j < trees.Length; j++)
            {
                if (j == i || !IsStanding(j)) continue;
                float dx = trees[j].X - trees[i].X, dz = trees[j].Z - trees[i].Z;
                float along = dx * dirX + dz * dirZ, across = Math.Abs(dx * dirZ - dz * dirX);
                if (along > 0f && along <= fallLength && across <= fallWidth) hit.Add(j);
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
                tree.Health = maxHealth;
                Standing++;
                regrown.Add(i);
            }
        }
    }
}
