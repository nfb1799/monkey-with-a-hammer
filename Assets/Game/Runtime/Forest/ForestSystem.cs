using System.Collections.Generic;
using MonkeyHammer.Core;
using UnityEngine;

namespace MonkeyHammer
{
    /// <summary>Connects the forest rules to the trees in the scene, and does all their per-frame work in one place.</summary>
    public sealed class ForestSystem : MonoBehaviour
    {
        const float FallTime = 0.45f, StrikeAt = 0.6f, PunchTime = 0.2f, FadeRadius = 1.7f, CanopyHeight = 2.2f;

        struct Motion { public int Tree; public float Time; public Vector3 Direction; public bool Falling, Struck; }

        TreeView[] views;
        Vector3[] positions;
        ForestSim sim;
        readonly List<Motion> motions = new List<Motion>();
        readonly List<(int tree, Vector3 direction)> strikes = new List<(int, Vector3)>();
        readonly List<int> regrown = new List<int>(), chain = new List<int>(), ignited = new List<int>(), burned = new List<int>(), under = new List<int>();
        bool[] threatened;

        public float Percent => sim.Percent;
        public int Standing => sim.Standing;
        public int Count => sim.Count;
        public int Burning { get; private set; }
        /// <summary>Is any tree yellow right now?</summary>
        public bool AnyThreatened { get; private set; }
        /// <summary>Set when the run is over, so trees still falling don't change the result.</summary>
        public bool Finished { get; set; }

        public void Begin(LevelDef def)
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
            sim = new ForestSim(points, new ForestRules
            {
                TreeHealth = def.treeHealth, FallLength = def.treeFallLength, FallWidth = def.treeFallWidth, BurnTime = def.burnTime,
                SpreadChance = def.fireSpreadChance, SpreadRadius = def.fireSpreadRadius, Seed = def.fireSeed
            });
            threatened = new bool[views.Length];
        }

        public bool IsStanding(int i) => sim.IsStanding(i);
        public Vector3 Position(int i) => positions[i];

        /// <summary>The nearest standing tree, or -1.</summary>
        public int Nearest(Vector3 from)
        {
            int best = -1;
            float bestDistance = float.MaxValue;
            for (int i = 0; i < positions.Length; i++)
            {
                float d = (positions[i] - from).sqrMagnitude;
                if (d < bestDistance && sim.IsStanding(i)) { best = i; bestDistance = d; }
            }
            return best;
        }

        // A tree counts as inside from half a meter out, about the edge of its trunk.
        bool InFan(int i, Vector3 from, Vector3 direction, float range, float halfAngle)
        {
            var offset = Flat.Of(positions[i] - from);
            return offset.magnitude <= range + 0.5f && Vector3.Angle(direction, offset) <= halfAngle;
        }

        public void Ignite(Vector3 from, Vector3 direction, float range, float halfAngle)
        {
            for (int i = 0; i < positions.Length; i++)
                if (InFan(i, from, direction, range, halfAngle) && sim.Ignite(i)) Lit(i);
        }

        void Lit(int i)
        {
            views[i].Show(sim.State(i), false);
            GameEvents.Raise(Cue.TreeIgnited, positions[i]);
        }

        /// <summary>Distance to the nearest burning tree, or a very large number.</summary>
        public float NearestFire(Vector3 from)
        {
            float best = float.MaxValue;
            for (int i = 0; Burning > 0 && i < positions.Length; i++)
                if (sim.State(i) == TreeState.Burning) best = Mathf.Min(best, Flat.Distance(positions[i], from));
            return best;
        }

        public void ThreatenFire(Vector3 from, Vector3 direction, float range, float halfAngle)
        {
            for (int i = 0; i < positions.Length; i++)
                if (sim.IsStanding(i) && InFan(i, from, direction, range, halfAngle)) threatened[i] = true;
        }

        public void Extinguish(Vector3 from, Vector3 direction, float range, float halfAngle)
        {
            for (int i = 0; i < positions.Length; i++)
            {
                if (!InFan(i, from, direction, range, halfAngle) || !sim.Extinguish(i)) continue;
                views[i].Show(sim.State(i), false);
                StartMotion(i, false, Vector3.forward);
                GameEvents.Raise(Cue.FireOut, positions[i]);
            }
        }

        void Burn(float dt)
        {
            ignited.Clear();
            burned.Clear();
            sim.Tick(dt, ignited, burned);
            foreach (int i in ignited) Lit(i);
            foreach (int i in burned)
            {
                views[i].Show(sim.State(i), false);
                views[i].Fall(Vector3.forward, 1f);
                GameEvents.RaiseTreeLost(positions[i]);
                GameEvents.Raise(Cue.TreeFell, positions[i]);
            }
            if (burned.Count > 0) GameEvents.RaiseForestChanged(sim.Percent);
            Burning = 0;
            for (int i = 0; i < views.Length; i++)
            {
                if (sim.State(i) != TreeState.Burning) continue;
                Burning++;
                views[i].Flicker(Time.time + i);
            }
        }

        public void Damage(int i, in Hit hit)
        {
            if (Finished || !sim.IsStanding(i)) return;
            bool fell = sim.Damage(i, hit.Amount);
            views[i].Show(sim.State(i), !fell);
            StartMotion(i, fell, Flat.Direction(Vector3.zero, hit.Direction, Vector3.forward));
            GameEvents.Raise(fell ? Cue.TreeFell : Cue.TreeHit, positions[i]);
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
                GameEvents.Raise(Cue.TreeRegrown, positions[i]);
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
            if (!Finished) Burn(Time.deltaTime);
            for (int i = motions.Count - 1; i >= 0; i--)
            {
                var m = motions[i];
                m.Time += Time.deltaTime;
                if (m.Falling && !m.Struck && m.Time >= FallTime * StrikeAt)
                {
                    m.Struck = true;
                    strikes.Add((m.Tree, m.Direction));
                }
                float t = m.Time / (m.Falling ? FallTime : PunchTime);
                if (m.Falling) views[m.Tree].Fall(m.Direction, t);
                else views[m.Tree].Punch(t >= 1f ? 0f : 0.25f * Mathf.Sin(t * Mathf.PI));
                if (t >= 1f) motions.RemoveAt(i); else motions[i] = m;
            }
            // After the loop, because each tree that comes down starts a motion of its own.
            foreach (var (tree, direction) in strikes)
            {
                under.Clear();
                sim.Under(tree, direction.x, direction.z, under);
                foreach (int j in under) Damage(j, new Hit(this, int.MaxValue, HitType.FallingTree, direction));
            }
            strikes.Clear();
        }

        public void Threaten(int i, Vector3 fallDirection)
        {
            var d = Flat.Direction(Vector3.zero, fallDirection, Vector3.forward);
            sim.Chain(i, d.x, d.z, chain);
            foreach (int j in chain) threatened[j] = true;
        }

        /// <summary>How many trees would come down if this one fell this way.</summary>
        public int CountChain(int i, Vector3 fallDirection)
        {
            var d = Flat.Direction(Vector3.zero, fallDirection, Vector3.forward);
            sim.Chain(i, d.x, d.z, chain);
            return chain.Count;
        }

        /// <summary>How many trees would come down if a blast went off here.</summary>
        public int CountBlast(Vector3 center, float radius)
        {
            int count = 0;
            for (int i = 0; i < positions.Length; i++)
                if (sim.IsStanding(i) && Flat.Distance(positions[i], center) <= radius) count += CountChain(i, positions[i] - center);
            return count;
        }

        // Towers and shells mark their threats in Update; this shows them and starts over.
        void LateUpdate()
        {
            AnyThreatened = false;
            for (int i = 0; i < views.Length; i++)
            {
                AnyThreatened |= threatened[i];
                views[i].ShowThreat(threatened[i]);
                threatened[i] = false;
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
