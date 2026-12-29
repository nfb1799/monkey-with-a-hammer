using System.Collections.Generic;
using MonkeyHammer.Core;
using UnityEngine;

namespace MonkeyHammer
{
    /// <summary>One run of one level: starts everything in the scene, and decides when it's won or lost.</summary>
    public sealed class Level : MonoBehaviour
    {
        [SerializeField] LevelDef def;
        [SerializeField] Player player;
        [SerializeField] ForestSystem forest;
        [SerializeField] Projectiles projectiles;
        [Tooltip("The monkey stays inside these areas (x and z).")]
        [SerializeField] Rect[] bounds;
        [Tooltip("The camera follows this before the first run, from the HQ back to the monkey.")]
        [SerializeField] Vector3[] scoutPath;

        public static Level Current { get; private set; }

        public LevelDef Def => def;
        public Player Player => player;
        public ForestSystem Forest => forest;
        public Projectiles Projectiles => projectiles;
        /// <summary>Everything that can be smashed. A structure's index is its id for the forest.</summary>
        public Structure[] Structures { get; private set; }
        public Generator[] Generators { get; private set; }
        public Hq Hq { get; private set; }
        public Vector3[] ScoutPath => scoutPath;
        public bool Running { get; private set; }
        public bool Ended { get; private set; }
        public bool Won { get; private set; }
        /// <summary>True while trees hide the monkey from every turret that could otherwise shoot him.</summary>
        public bool PlayerHidden { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() => Current = null;

        void Awake()
        {
            Current = this;
            forest.Begin(def);
            projectiles.Begin(this);
            player.Begin(this);
            Structures = GetComponentsInChildren<Structure>();
            Generators = GetComponentsInChildren<Generator>();
            Hq = GetComponentInChildren<Hq>();
            Hq.Link(Generators.Length);
            foreach (var structure in Structures) structure.Begin(this);
        }

        void Start() => GameEvents.RaiseLevelStarted(this);

        /// <summary>Everything stands still until this is called.</summary>
        public void Go() { if (!Ended) Running = true; }

        void OnDestroy() { if (Current == this) Current = null; }

        public void StructureSmashed(Structure structure)
        {
            forest.RegrowAround(System.Array.IndexOf(Structures, structure), structure.transform.position, structure.Def.regrowRadius);
            if (structure is Generator generator) Hq.GeneratorSmashed(System.Array.IndexOf(Generators, generator));
            GameEvents.RaiseTowerDestroyed(structure);
            if (structure == Hq) End(true, null, null);
        }

        public void StructureRestored(Structure structure) => GameEvents.RaiseTowerRestored(structure);

        /// <summary>The nearest smashed tower that no other drone is on, or null.</summary>
        public Structure ClaimRepair(RepairDrone drone)
        {
            Structure best = null;
            float bestDistance = float.MaxValue;
            foreach (var s in Structures)
            {
                if (!s.Smashed || !s.Repairable) continue;
                bool taken = false;
                foreach (var other in Structures) taken |= other is RepairDrone d && d != drone && d.Job == s;
                float distance = Flat.Distance(s.transform.position, drone.transform.position);
                if (taken || distance >= bestDistance) continue;
                best = s;
                bestDistance = distance;
            }
            return best;
        }

        void Update()
        {
            bool inReach = false, seen = false;
            foreach (var structure in Structures)
            {
                if (!(structure is Tower tower) || tower.Smashed || !tower.NeedsSight || !tower.InRange) continue;
                inReach = true;
                if (tower.Sees) { seen = true; break; }
            }
            PlayerHidden = Running && inReach && !seen;
        }

        void LateUpdate()
        {
            if (Running && forest.Percent < def.loseBelowPercent) End(false, "The forest is gone", "Lead shots away from the trees, and swing at burning ones to put them out.");
        }

        public void End(bool won, string reason, string tip)
        {
            if (!Running) return;
            Running = false;
            Ended = true;
            Won = won;
            forest.Finished = true;
            GameEvents.RaiseLevelEnded(new LevelResult(won, forest.Percent,
                Stars.For(won, forest.Percent, def.twoStarsPercent, def.threeStarsPercent), reason, tip));
        }

        public bool IsOnBoard(Vector3 p)
        {
            foreach (var r in bounds)
                if (p.x > r.xMin - 1f && p.x < r.xMax + 1f && p.z > r.yMin - 1f && p.z < r.yMax + 1f) return true;
            return false;
        }

        bool StraightWay(Vector3 from, Vector3 to)
        {
            int steps = Mathf.CeilToInt(Flat.Distance(from, to));
            for (int i = 1; i < steps; i++) if (!IsOnBoard(Vector3.Lerp(from, to, (float)i / steps))) return false;
            return true;
        }

        /// <summary>Where to head for a target: straight at it, or along the lane if there is a gap in the board between.</summary>
        public Vector3 WayTo(Vector3 from, Vector3 target)
        {
            if (StraightWay(from, target)) return target;
            var lane = new List<Vector3>();
            for (int i = 1; i < scoutPath.Length; i++)
            {
                int steps = Mathf.CeilToInt(Vector3.Distance(scoutPath[i - 1], scoutPath[i]));
                for (int k = 0; k < steps; k++) lane.Add(Vector3.Lerp(scoutPath[i - 1], scoutPath[i], (float)k / steps));
            }
            int start = NearestOnLane(lane, from), end = NearestOnLane(lane, target);
            for (int i = end; i != start; i += start > end ? 1 : -1)
                if (StraightWay(from, lane[i])) return lane[i];
            return lane[start];
        }

        int NearestOnLane(List<Vector3> lane, Vector3 p)
        {
            int best = 0;
            for (int i = 1; i < lane.Count; i++)
                if ((lane[i] - p).sqrMagnitude < (lane[best] - p).sqrMagnitude && StraightWay(p, lane[i])) best = i;
            return best;
        }

        public Vector3 ClampToBounds(Vector3 p)
        {
            var best = p;
            float bestDistance = float.MaxValue;
            foreach (var r in bounds)
            {
                var q = new Vector3(Mathf.Clamp(p.x, r.xMin, r.xMax), p.y, Mathf.Clamp(p.z, r.yMin, r.yMax));
                float d = (q - p).sqrMagnitude;
                if (d < bestDistance) { bestDistance = d; best = q; }
            }
            return best;
        }
    }
}
