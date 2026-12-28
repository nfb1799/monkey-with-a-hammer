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
        public Tower[] Towers { get; private set; }
        public int TowersLeft { get; private set; }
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
            Towers = GetComponentsInChildren<Tower>();
            TowersLeft = Towers.Length;
            foreach (var tower in Towers) tower.Begin(this);
        }

        void Start()
        {
            Running = true;
            GameEvents.RaiseLevelStarted(this);
        }

        void OnDestroy() { if (Current == this) Current = null; }

        public void TowerSmashed(Tower tower)
        {
            TowersLeft--;
            forest.RegrowAround(System.Array.IndexOf(Towers, tower), tower.transform.position, tower.Def.regrowRadius);
            GameEvents.RaiseTowerDestroyed(tower);
            if (TowersLeft == 0) End(true, null);
        }

        void Update()
        {
            bool inReach = false, seen = false;
            foreach (var tower in Towers)
            {
                if (tower.Smashed || !tower.NeedsSight || !tower.InRange) continue;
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
