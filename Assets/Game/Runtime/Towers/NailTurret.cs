using UnityEngine;

namespace MonkeyHammer
{
    /// <summary>
    /// Fires straight at where the monkey is right now, or at where it last saw him if trees hide him. The aim line runs past him to whatever a miss would hit,
    /// so the player can choose what stands behind him.
    /// </summary>
    public sealed class NailTurret : Tower
    {
        [SerializeField] LineRenderer aimLine;

        // Wider than a nail, so slipping behind a trunk is forgiving.
        const float SightRadius = 0.6f;

        Vector3 lastSeen;

        public override bool NeedsSight => true;
        protected override Vector3 AimPoint => lastSeen;

        protected override bool CanSee
        {
            get
            {
                var from = transform.position + Vector3.up;
                var to = Flat.Of(Target - from);
                float distance = to.magnitude;
                return distance <= Def.alwaysSeesWithin || !Physics.SphereCast(from, SightRadius, to / distance, out _, distance, Layers.TreeMask);
            }
        }

        protected override void WindupStarted()
        {
            lastSeen = Target;
            aimLine.enabled = true;
        }

        protected override void Stop() => aimLine.enabled = false;

        Vector3 AimDirection => Flat.Direction(transform.position, lastSeen, head.forward);

        protected override void Aiming(float progress)
        {
            if (Sees) lastSeen = Target;
            var from = muzzle.position;
            var direction = AimDirection;
            float length = Attack.maxDistance;
            if (Physics.SphereCast(from, Nail.Radius, direction, out var hit, length, Layers.TreeMask))
            {
                length = hit.distance;
                hit.collider.GetComponent<TreeView>().Threaten(direction);
            }
            aimLine.SetPosition(0, from);
            aimLine.SetPosition(1, from + direction * length);
            aimLine.widthMultiplier = Mathf.Lerp(0.04f, 0.14f, progress);
        }

        protected override void Fire()
        {
            GameEvents.Raise(Cue.NailFired, muzzle.position);
            Level.Projectiles.FireNail(this, Attack, muzzle.position, AimDirection);
        }
    }
}
