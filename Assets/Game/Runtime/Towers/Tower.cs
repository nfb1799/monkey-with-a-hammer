using UnityEngine;

namespace MonkeyHammer
{
    /// <summary>Waits for the monkey to come into range, winds up, attacks, rests, repeats.</summary>
    public abstract class Tower : Structure
    {
        enum Phase { Idle, Windup, Attack, Rest }

        [SerializeField] protected Transform head;
        [SerializeField] protected Transform muzzle;

        Phase phase;
        float timer;
        int shotsLeft;

        public override bool Repairable => true;
        /// <summary>Is the monkey in range with nothing hiding him?</summary>
        public bool Sees => InRange && CanSee;
        /// <summary>Can trees hide the monkey from this tower?</summary>
        public virtual bool NeedsSight => false;
        protected virtual bool CanSee => true;
        protected virtual Vector3 AimPoint => Target;
        protected virtual bool TurnsWhileAttacking => true;

        public bool InRange
        {
            get
            {
                float d = Flat.Distance(transform.position, Target);
                return d <= Def.range && d >= Def.minRange;
            }
        }

        protected override void Restored()
        {
            phase = Phase.Rest;
            timer = Attack.cooldown;
        }

        protected override void Tick(float dt)
        {
            bool sees = Sees;
            bool attacking = phase == Phase.Attack;
            if (attacking ? TurnsWhileAttacking : sees || phase == Phase.Windup)
                head.rotation = Quaternion.LookRotation(Flat.Direction(transform.position, AimPoint, head.forward));

            timer -= dt;
            switch (phase)
            {
                case Phase.Idle:
                    if (!sees) break;
                    phase = Phase.Windup;
                    timer = Attack.windup;
                    GameEvents.Raise(Cue.TowerWindup, transform.position);
                    WindupStarted();
                    break;
                case Phase.Windup:
                    Aiming(1f - Mathf.Clamp01(timer / Mathf.Max(0.01f, Attack.windup)));
                    if (timer > 0f) break;
                    phase = Phase.Attack;
                    shotsLeft = Attack.shots;
                    timer = 0f;
                    AttackStarted();
                    break;
                case Phase.Attack:
                    if (!AttackTick(dt)) break;
                    phase = Phase.Rest;
                    timer = Attack.cooldown;
                    Stop();
                    break;
                case Phase.Rest:
                    if (timer <= 0f) phase = Phase.Idle;
                    break;
            }
        }

        /// <summary>Returns true when the attack is over. The normal attack fires a number of shots.</summary>
        protected virtual bool AttackTick(float dt)
        {
            Aiming(1f);
            if (timer > 0f) return false;
            Fire();
            timer = Attack.shotInterval;
            return --shotsLeft <= 0;
        }

        protected virtual void WindupStarted() { }
        protected virtual void Aiming(float progress) { }
        protected virtual void AttackStarted() { }
        protected virtual void Fire() { }
    }
}
