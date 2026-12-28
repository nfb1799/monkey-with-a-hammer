using UnityEngine;

namespace MonkeyHammer
{
    /// <summary>Flies to the nearest smashed tower and rebuilds it, unless it is knocked down first.</summary>
    public sealed class RepairDrone : Structure
    {
        const float Hover = 1.6f;

        [SerializeField] Transform frame, rotor;
        [Tooltip("Disc, 1 m wide, that grows under the tower while it is rebuilt.")]
        [SerializeField] Transform progress;

        Vector3 home;
        Structure job;
        float work;

        public override void Begin(Level level)
        {
            base.Begin(level);
            home = transform.position;
            Stop();
        }

        protected override void Tick(float dt)
        {
            rotor.Rotate(0, 1400f * dt, 0, Space.Self);
            if (!job || !job.Smashed)
            {
                Stop();
                job = Level.ClaimRepair(this);
            }
            var goal = job ? job.transform.position : home;
            transform.position = Vector3.MoveTowards(transform.position, Flat.Of(goal), Def.moveSpeed * dt);
            bool there = Flat.Distance(transform.position, goal) < 0.05f;
            bool working = job && there;
            frame.localPosition = Vector3.up * (Hover + (working ? 0.12f * Mathf.Sin(Time.time * 18f) : 0.15f * Mathf.Sin(Time.time * 3f)));
            if (!there) frame.rotation = Quaternion.LookRotation(Flat.Direction(transform.position, goal, frame.forward));
            if (!working) return;

            work += dt;
            float t = Mathf.Clamp01(work / Def.workTime);
            progress.gameObject.SetActive(true);
            progress.localScale = new Vector3(3f * t, 1f, 3f * t);
            if (t < 1f) return;
            var done = job;
            Stop();
            done.Restore();
        }

        /// <summary>What it is rebuilding or on its way to, so two drones don't share a job.</summary>
        public Structure Job => Smashed ? null : job;

        protected override void Stop()
        {
            job = null;
            work = 0f;
            progress.gameObject.SetActive(false);
        }
    }
}
