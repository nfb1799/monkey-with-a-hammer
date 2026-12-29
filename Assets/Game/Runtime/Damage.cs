using UnityEngine;

namespace MonkeyHammer
{
    public enum HitType { Nail, Blast, Swing, Slam, FallingTree, Fire, Saw }

    public readonly struct Hit
    {
        public readonly Object Source;
        public readonly int Amount;
        public readonly HitType Type;
        public readonly Vector3 Direction;
        public readonly string Cause;

        public Hit(Object source, int amount, HitType type, Vector3 direction, string cause = null)
        {
            Source = source; Amount = amount; Type = type; Direction = direction; Cause = cause;
        }
    }

    public interface IDamageable
    {
        void TakeHit(in Hit hit);
    }

    public static class Layers
    {
        public const int Player = 6, Tower = 7, Tree = 8, Debris = 9;
        public const int TowerMask = 1 << Tower, TreeMask = 1 << Tree;
    }

    public static class Flat
    {
        /// <summary>The vector without its height.</summary>
        public static Vector3 Of(Vector3 v) => new Vector3(v.x, 0, v.z);
        public static float Distance(Vector3 a, Vector3 b) => Of(a - b).magnitude;
        public static Vector3 Direction(Vector3 from, Vector3 to, Vector3 fallback)
        {
            var d = Of(to - from);
            return d.sqrMagnitude > 0.0001f ? d.normalized : fallback;
        }
    }
}
