using System.Collections.Generic;
using MonkeyHammer.Core;
using UnityEngine;

namespace MonkeyHammer
{
    /// <summary>Connects the forest rules to the trees in the scene, and does all their per-frame work in one place.</summary>
    public sealed class ForestSystem : MonoBehaviour
    {
        const float FallTime = 0.4f, PunchTime = 0.2f, FadeRadius = 1.7f, CanopyHeight = 2.2f;

        struct Motion { public int Tree; public float Time; public Vector3 Direction; public bool Falling; }

        TreeView[] views;
        Vector3[] positions;
        ForestSim sim;
        readonly List<Motion> motions = new List<Motion>();
        readonly List<int> regrown = new List<int>();

        public float Percent => sim.Percent;
        public int Standing => sim.Standing;
        public int Count => sim.Count;

        public void Begin(int treeHealth)
        {
            views = GetComponentsInChildren<TreeView>();
            positions = new Vector3[views.Length];
            var points = new List<(float, float)>(views.Length);
            for (int i = 0; i < views.Length; i++)
            {
                positions[i] = views[i].transform.position;
                points.Add((positions[i].x, positions[i].z));
                views[i].Bind(this, i);
            }
            sim = new ForestSim(points, treeHealth);
        }

        public void Damage(int i, in Hit hit)
        {
            if (!sim.IsStanding(i)) return;
            bool fell = sim.Damage(i, hit.Amount);
            views[i].Show(sim.State(i), !fell);
            StartMotion(i, fell, Flat.Direction(Vector3.zero, hit.Direction, Vector3.forward));
            if (!fell) return;
            GameEvents.RaiseTreeLost(positions[i]);
            GameEvents.RaiseForestChanged(sim.Percent);
        }

        public void RegrowAround(int towerId, Vector3 center, float radius)
        {
            regrown.Clear();
            sim.Regrow(towerId, center.x, center.z, radius, regrown);
            foreach (int i in regrown)
            {
                views[i].Show(sim.State(i), false);
                StartMotion(i, false, Vector3.forward);
            }
            if (regrown.Count > 0) GameEvents.RaiseForestChanged(sim.Percent);
        }

        void StartMotion(int tree, bool falling, Vector3 direction)
        {
            motions.RemoveAll(m => m.Tree == tree);
            views[tree].Punch(0);
            motions.Add(new Motion { Tree = tree, Falling = falling, Direction = direction });
        }

        void Update()
        {
            for (int i = motions.Count - 1; i >= 0; i--)
            {
                var m = motions[i];
                m.Time += Time.deltaTime;
                float t = m.Time / (m.Falling ? FallTime : PunchTime);
                if (m.Falling) views[m.Tree].Fall(m.Direction, t);
                else views[m.Tree].Punch(t >= 1f ? 0f : 0.25f * Mathf.Sin(t * Mathf.PI));
                if (t >= 1f) motions.RemoveAt(i); else motions[i] = m;
            }
        }

        /// <summary>Fades every canopy that hides the given point from the camera.</summary>
        public void FadeInFrontOf(Vector3 point, Vector3 cameraForward)
        {
            for (int i = 0; i < positions.Length; i++)
            {
                var toCanopy = positions[i] + Vector3.up * CanopyHeight - point;
                float toward = Vector3.Dot(toCanopy, -cameraForward);
                bool hides = toward > 0f && (toCanopy + cameraForward * toward).sqrMagnitude < FadeRadius * FadeRadius;
                views[i].Fade(hides);
            }
        }
    }
}
