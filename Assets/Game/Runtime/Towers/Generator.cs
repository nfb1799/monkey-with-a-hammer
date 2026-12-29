using UnityEngine;

namespace MonkeyHammer
{
    /// <summary>Does nothing but power the HQ's shield.</summary>
    public sealed class Generator : Structure
    {
        [SerializeField] Transform spinner;
        [SerializeField] LineRenderer cable;
        [SerializeField] Material cableDead;

        protected override Cue SmashCue => Cue.GeneratorSmashed;

        public override void Begin(Level level)
        {
            base.Begin(level);
            if (!level.Hq) return;
            // It runs in two straight stretches, like something an electrician laid.
            Vector3 from = transform.position + Vector3.up * 0.09f, to = level.Hq.transform.position + Vector3.up * 0.09f;
            cable.positionCount = 3;
            cable.SetPosition(0, from);
            cable.SetPosition(1, new Vector3(to.x, from.y, from.z));
            cable.SetPosition(2, to);
        }

        protected override void Tick(float dt) => spinner.Rotate(0, 180f * dt, 0, Space.Self);

        // The cable stays on the ground, but goes dark.
        protected override void Stop() { if (Smashed) cable.sharedMaterial = cableDead; }
    }
}
