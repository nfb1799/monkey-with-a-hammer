using UnityEngine;

namespace MonkeyHammer
{
    /// <summary>Anything of civilization's that can be smashed.</summary>
    public abstract class Structure : MonoBehaviour, IDamageable
    {
        [SerializeField] TowerDef def;
        [SerializeField] GameObject intact, rubble;
        [SerializeField] Collider body;
        [Tooltip("Pieces that fly off when it is smashed.")]
        [SerializeField] Mesh[] parts;
        [SerializeField] int workers = 1;

        float punch;

        public TowerDef Def => def;
        protected AttackDef Attack => def.attack;
        public int Health { get; private set; }
        public bool Smashed => Health <= 0;
        /// <summary>Can a repair drone bring this back?</summary>
        public virtual bool Repairable => false;
        protected Level Level { get; private set; }
        protected Vector3 Target => Level.Player.transform.position;

        public virtual void Begin(Level level)
        {
            Level = level;
            Health = def.health;
        }

        public virtual void TakeHit(in Hit hit)
        {
            if (Smashed || hit.Amount <= 0) return;
            Health = Mathf.Max(0, Health - hit.Amount);
            Punch();
            if (!Smashed) { GameEvents.Raise(Cue.TowerHit, transform.position); Hurt(); return; }
            Stop();
            Show();
            GameEvents.Raise(SmashCue, transform.position);
            GameEvents.RaiseBroke(transform.position, parts, workers);
            Level.StructureSmashed(this);
        }

        protected virtual Cue SmashCue => Cue.TowerSmashed;
        protected void Punch() => punch = 1f;

        public void Restore()
        {
            if (!Smashed) return;
            Health = def.health;
            Show();
            Punch();
            Restored();
            Level.StructureRestored(this);
        }

        void Show()
        {
            body.enabled = !Smashed;
            intact.SetActive(!Smashed);
            rubble.SetActive(Smashed);
        }

        void Update()
        {
            punch = Mathf.MoveTowards(punch, 0f, Time.deltaTime * 5f);
            intact.transform.localScale = new Vector3(1f + 0.2f * punch, 1f - 0.25f * punch, 1f + 0.2f * punch);
            if (Smashed) return;
            if (Level.Running) Tick(Time.deltaTime); else Stop();
        }

        protected virtual void Tick(float dt) { }
        /// <summary>Called when a hit didn't smash it.</summary>
        protected virtual void Hurt() { }
        protected virtual void Restored() { }
        /// <summary>Clears any warning that is still showing. Called when it is smashed and when the run ends.</summary>
        protected virtual void Stop() { }
    }
}
