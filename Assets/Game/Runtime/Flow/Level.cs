using System.Collections.Generic;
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

        public static Level Current { get; private set; }

        public LevelDef Def => def;
        public Player Player => player;
        public ForestSystem Forest => forest;
        public Projectiles Projectiles => projectiles;
        /// <summary>Everything that can be smashed. A structure's index is its id for the forest.</summary>
        public Structure[] Structures { get; private set; }
        public Generator[] Generators { get; private set; }
        public Hq Hq { get; private set; }
        public bool Running { get; private set; }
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

        void Start()
        {
            Running = true;
            GameEvents.RaiseLevelStarted(this);
        }

        void OnDestroy() { if (Current == this) Current = null; }

        public void StructureSmashed(Structure structure)
        {
            forest.RegrowAround(System.Array.IndexOf(Structures, structure), structure.transform.position, structure.Def.regrowRadius);
            if (structure is Generator generator) Hq.GeneratorSmashed(System.Array.IndexOf(Generators, generator));
            GameEvents.RaiseTowerDestroyed(structure);
            if (structure == Hq) End(true, null);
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
            if (Running && forest.Percent < def.loseBelowPercent) End(false, "The forest is gone");
        }

        public void End(bool won, string reason)
        {
            if (!Running) return;
            Running = false;
            forest.Finished = true;
            GameEvents.RaiseLevelEnded(new LevelResult(won, forest.Percent, reason));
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
