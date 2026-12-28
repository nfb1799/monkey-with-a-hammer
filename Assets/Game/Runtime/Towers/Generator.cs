using UnityEngine;

namespace MonkeyHammer
{
    /// <summary>Does nothing but power the HQ's shield.</summary>
    public sealed class Generator : Structure
    {
        [SerializeField] Transform spinner;
        [SerializeField] LineRenderer cable;
        [SerializeField] Material cableDead;

        public override void Begin(Level level)
        {
            base.Begin(level);
            if (!level.Hq) return;
            cable.positionCount = 2;
            cable.SetPosition(0, transform.position + Vector3.up * 0.06f);
            cable.SetPosition(1, level.Hq.transform.position + Vector3.up * 0.06f);
        }

        protected override void Tick(float dt) => spinner.Rotate(0, 180f * dt, 0, Space.Self);

        // The cable stays on the ground, but goes dark.
        protected override void Stop() { if (Smashed) cable.sharedMaterial = cableDead; }
    }
}
