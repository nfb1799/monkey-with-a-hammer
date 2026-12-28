using UnityEngine;

namespace MonkeyHammer
{
    /// <summary>Walks from tree to tree and fells them from the start of the level. Turns on the monkey when he comes close.</summary>
    public sealed class LoggingMech : Structure
    {
        const float ReachTree = 1.5f;

        [SerializeField] Transform head, saw;
        [Tooltip("Discs, 1 m wide, that show the reach of its attack and the countdown.")]
        [SerializeField] Transform reach, countdown;

        int tree = -1;
        float work, windup, rest;

        public override void Begin(Level level)
        {
            base.Begin(level);
            work = Def.workTime;
            float d = Attack.blastRadius * 2f;
            reach.localScale = new Vector3(d, 1f, d);
            Stop();
        }

        protected override void Tick(float dt)
        {
            rest -= dt;
            saw.Rotate(0, 720f * dt, 0, Space.Self);
            float distance = Flat.Distance(transform.position, Target);

            if (windup > 0f)
            {
                windup -= dt;
                float t = 1f - Mathf.Clamp01(windup / Attack.windup);
                countdown.localScale = new Vector3(t, 1f, t);
                if (windup > 0f) return;
                if (distance <= Attack.blastRadius)
                    Level.Player.TakeHit(new Hit(this, Attack.playerDamage, HitType.Saw, Target - transform.position, Attack.causeText));
                rest = Attack.cooldown;
                Stop();
                return;
            }
            if (distance <= Def.range && rest <= 0f)
            {
                Face(Target, 1f);
                windup = Attack.windup;
                countdown.localScale = new Vector3(0f, 1f, 0f);
                reach.gameObject.SetActive(true);
                return;
            }
            Log(dt);
        }

        void Log(float dt)
        {
            work -= dt;
            if (tree < 0 || !Level.Forest.IsStanding(tree)) tree = Level.Forest.Nearest(transform.position);
            if (tree < 0) return;
            var at = Level.Forest.Position(tree);
            Face(at, 6f * dt);
            if (Flat.Distance(transform.position, at) > ReachTree)
            {
                transform.position = Vector3.MoveTowards(transform.position, new Vector3(at.x, transform.position.y, at.z), Def.moveSpeed * dt);
                return;
            }
            var fall = Flat.Direction(transform.position, at, Vector3.forward);
            Level.Forest.Threaten(tree, fall);
            if (work > 0f) return;
            work = Def.workTime;
            Level.Forest.Damage(tree, new Hit(this, int.MaxValue, HitType.Saw, fall));
        }

        void Face(Vector3 point, float amount) =>
            head.rotation = Quaternion.Slerp(head.rotation, Quaternion.LookRotation(Flat.Direction(transform.position, point, head.forward)), amount);

        protected override void Stop()
        {
            windup = 0f;
            reach.gameObject.SetActive(false);
        }
    }
}
