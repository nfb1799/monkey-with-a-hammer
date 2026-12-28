using UnityEngine;

namespace MonkeyHammer
{
    /// <summary>
    /// Fires straight at where the monkey is right now. The aim line runs past him to whatever a miss would hit,
    /// so the player can choose what stands behind him.
    /// </summary>
    public sealed class NailTurret : Tower
    {
        [SerializeField] LineRenderer aimLine;

        protected override void WindupStarted() => aimLine.enabled = true;
        protected override void StopAttack() => aimLine.enabled = false;

        Vector3 AimDirection => Flat.Direction(muzzle.position, Target, head.forward);

        protected override void Aiming(float progress)
        {
            var from = muzzle.position;
            var direction = AimDirection;
            float length = Attack.maxDistance;
            if (Physics.SphereCast(from, Nail.Radius, direction, out var hit, length, Layers.TreeMask)) length = hit.distance;
            aimLine.SetPosition(0, from);
            aimLine.SetPosition(1, from + direction * length);
            aimLine.widthMultiplier = Mathf.Lerp(0.04f, 0.14f, progress);
        }

        protected override void Fire() => Level.Projectiles.FireNail(this, Attack, muzzle.position, AimDirection);
    }
}
