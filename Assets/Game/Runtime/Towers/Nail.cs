using UnityEngine;

namespace MonkeyHammer
{
    public sealed class Nail : Projectile
    {
        public const float Radius = 0.15f;

        Vector3 direction;
        float travelled;

        public override bool CanBat => !Batted;

        public void Launch(Projectiles pool, Structure shooter, AttackDef attack, Vector3 from, Vector3 dir)
        {
            Prepare(pool, shooter, attack);
            travelled = 0f;
            transform.position = from;
            Point(dir);
        }

        public override void Bat(Vector3 dir)
        {
            Batted = true;
            travelled = 0f;
            Point(dir);
        }

        void Point(Vector3 dir)
        {
            direction = dir;
            transform.rotation = Quaternion.LookRotation(dir);
        }

        public override void Tick(float dt)
        {
            float step = (Batted ? Attack.battedSpeed : Attack.speed) * dt;
            var from = transform.position;
            int mask = Batted ? Layers.TreeMask | Layers.TowerMask : Layers.TreeMask;
            bool struck = Sweep(from, direction, step, Radius, mask, out var other, out float at);

            // A rolling monkey is missed, so the nail carries on to whatever is behind him.
            if (!Batted && Level.Player.IsTouchedBy(from, direction, struck ? at : step, Radius) && !Level.Player.IsRolling)
            {
                Level.Player.TakeHit(new Hit(Shooter, Attack.playerDamage, HitType.Nail, direction, Attack.causeText));
                Pool.Release(this);
                return;
            }
            if (struck)
            {
                bool tree = other.gameObject.layer == Layers.Tree;
                other.GetComponentInParent<IDamageable>()?.TakeHit(
                    new Hit(Shooter, tree ? Attack.treeDamage : Attack.battedTowerDamage, HitType.Nail, direction, Attack.causeText));
                Pool.Release(this);
                return;
            }
            transform.position = from + direction * step;
            travelled += step;
            if (travelled >= Attack.maxDistance) Pool.Release(this);
        }
    }
}
