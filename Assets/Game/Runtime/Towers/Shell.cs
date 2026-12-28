using UnityEngine;

namespace MonkeyHammer
{
    /// <summary>A mortar shell. It lands on its marker after its flight time, unless the monkey bats it away first.</summary>
    public sealed class Shell : Projectile
    {
        const float Radius = 0.35f, BatHeight = 3.5f, FlatHeight = 1f;

        [SerializeField] Transform marker, countdown;

        Vector3 from, target, direction;
        float time, travelled;

        public override bool CanBat => !Batted && time > Attack.flightTime * 0.5f && transform.position.y < BatHeight;

        public void Launch(Projectiles pool, Structure shooter, AttackDef attack, Vector3 start, Vector3 at)
        {
            Prepare(pool, shooter, attack);
            from = start; target = at;
            time = travelled = 0f;
            transform.position = from;
            float d = attack.blastRadius * 2f;
            marker.gameObject.SetActive(true);
            marker.SetPositionAndRotation(target + Vector3.up * 0.04f, Quaternion.identity);
            marker.localScale = new Vector3(d, 1f, d);
            countdown.localScale = new Vector3(0f, 1f, 0f);
        }

        public override void Bat(Vector3 dir)
        {
            Batted = true;
            direction = dir;
            marker.gameObject.SetActive(false);
            var p = transform.position;
            p.y = FlatHeight;
            transform.position = p;
        }

        public override void Tick(float dt)
        {
            if (Batted) { FlyBack(dt); return; }
            time += dt;
            float t = Mathf.Clamp01(time / Attack.flightTime);
            transform.position = Vector3.Lerp(from, target, t) + Vector3.up * (4f * Attack.arcHeight * t * (1f - t));
            // The marker is a child, so hold it on the ground while the shell moves.
            marker.SetPositionAndRotation(target + Vector3.up * 0.04f, Quaternion.identity);
            countdown.localScale = new Vector3(t, 1f, t);
            Pool.ThreatenBlast(target, Attack.blastRadius);
            if (t >= 1f) Explode(target);
        }

        void FlyBack(float dt)
        {
            float step = Attack.battedSpeed * dt;
            bool struck = Sweep(transform.position, direction, step, Radius, Layers.TreeMask | Layers.TowerMask, out _, out float at);
            transform.position += direction * (struck ? at : step);
            travelled += step;
            if (struck || travelled >= Attack.maxDistance) Explode(Flat.Of(transform.position));
        }

        void Explode(Vector3 center)
        {
            Level.Projectiles.Blast(Shooter, Attack, center, Batted);
            Pool.Release(this);
        }
    }
}
