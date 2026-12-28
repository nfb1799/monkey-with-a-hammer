using UnityEngine;

namespace MonkeyHammer
{
    public abstract class Projectile : MonoBehaviour
    {
        protected Projectiles Pool { get; private set; }
        protected AttackDef Attack { get; private set; }
        protected Structure Shooter { get; private set; }
        protected Level Level => Pool.Level;
        public bool Batted { get; protected set; }

        protected void Prepare(Projectiles pool, Structure shooter, AttackDef attack)
        {
            Pool = pool; Shooter = shooter; Attack = attack; Batted = false;
        }

        public abstract bool CanBat { get; }
        public abstract void Bat(Vector3 direction);
        public abstract void Tick(float dt);

        static readonly Collider[] overlaps = new Collider[8];

        /// <summary>First thing hit on the way, counting anything the projectile already touches.</summary>
        protected static bool Sweep(Vector3 from, Vector3 direction, float distance, float radius, int mask, out Collider hit, out float at)
        {
            at = 0f;
            hit = null;
            if (Physics.OverlapSphereNonAlloc(from, radius, overlaps, mask) > 0) { hit = overlaps[0]; return true; }
            if (!Physics.SphereCast(from, radius, direction, out var info, distance, mask)) return false;
            hit = info.collider;
            at = info.distance;
            return true;
        }
    }
}
