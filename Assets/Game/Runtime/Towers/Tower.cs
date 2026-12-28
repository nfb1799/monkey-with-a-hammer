using UnityEngine;

namespace MonkeyHammer
{
    /// <summary>Waits for the monkey to come into range, winds up, attacks, rests, repeats.</summary>
    public abstract class Tower : MonoBehaviour, IDamageable
    {
        enum Phase { Idle, Windup, Attack, Rest }

        [SerializeField] TowerDef def;
        [SerializeField] protected Transform head;
        [SerializeField] protected Transform muzzle;
        [SerializeField] GameObject intact, rubble;
        [SerializeField] Collider body;

        Phase phase;
        float timer, punch;
        int shotsLeft;

        public TowerDef Def => def;
        protected AttackDef Attack => def.attack;
        public int Health { get; private set; }
        public bool Smashed => Health <= 0;
        protected Level Level { get; private set; }
        protected Vector3 Target => Level.Player.transform.position;

        public void Begin(Level level)
        {
            Level = level;
            Health = def.health;
        }

        public void TakeHit(in Hit hit)
        {
            if (Smashed || hit.Amount <= 0) return;
            Health = Mathf.Max(0, Health - hit.Amount);
            punch = 1f;
            if (!Smashed) return;
            StopAttack();
            body.enabled = false;
            intact.SetActive(false);
            rubble.SetActive(true);
            Level.TowerSmashed(this);
        }

        /// <summary>Is the monkey in range with nothing hiding him?</summary>
        public bool Sees => InRange && CanSee;
        /// <summary>Can trees hide the monkey from this tower?</summary>
        public virtual bool NeedsSight => false;
        protected virtual bool CanSee => true;
        protected virtual Vector3 AimPoint => Target;

        public bool InRange
        {
            get
            {
                float d = Flat.Distance(transform.position, Target);
                return d <= def.range && d >= def.minRange;
            }
        }

        void Update()
        {
            punch = Mathf.MoveTowards(punch, 0f, Time.deltaTime * 5f);
            intact.transform.localScale = new Vector3(1f + 0.2f * punch, 1f - 0.25f * punch, 1f + 0.2f * punch);
            if (Smashed) return;
            if (!Level.Running) { if (phase != Phase.Idle) { phase = Phase.Idle; StopAttack(); } return; }

            bool sees = Sees;
            if (sees || phase == Phase.Windup || phase == Phase.Attack)
                head.rotation = Quaternion.LookRotation(Flat.Direction(transform.position, AimPoint, head.forward));

            timer -= Time.deltaTime;
            switch (phase)
            {
                case Phase.Idle:
                    if (!sees) break;
                    phase = Phase.Windup;
                    timer = Attack.windup;
                    WindupStarted();
                    break;
                case Phase.Windup:
                    Aiming(1f - Mathf.Clamp01(timer / Mathf.Max(0.01f, Attack.windup)));
                    if (timer > 0f) break;
                    phase = Phase.Attack;
                    shotsLeft = Attack.shots;
                    timer = 0f;
                    break;
                case Phase.Attack:
                    Aiming(1f);
                    if (timer > 0f) break;
                    Fire();
                    timer = Attack.shotInterval;
                    if (--shotsLeft > 0) break;
                    phase = Phase.Rest;
                    timer = Attack.cooldown;
                    StopAttack();
                    break;
                case Phase.Rest:
                    if (timer <= 0f) phase = Phase.Idle;
                    break;
            }
        }

        protected virtual void WindupStarted() { }
        protected virtual void Aiming(float progress) { }
        protected abstract void Fire();
        /// <summary>Clears any warning that is still showing.</summary>
        protected virtual void StopAttack() { }
    }
}
