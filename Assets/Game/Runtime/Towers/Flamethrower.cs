using UnityEngine;

namespace MonkeyHammer
{
    /// <summary>
    /// Sweeps a flame across the side the monkey came from, then has to rest. It turns to him only while winding up,
    /// so he decides which trees are in the way.
    /// </summary>
    public sealed class Flamethrower : Tower
    {
        const float HitInterval = 0.1f;

        [Tooltip("Flat fans, 1 m long, that show the whole sweep and the flame itself.")]
        [SerializeField] Transform sweepArea, flame;
        [SerializeField] ParticleSystem jet;

        Quaternion center;
        float time, nextTick;
        int side = 1;

        public bool Flaming { get; private set; }
        protected override bool TurnsWhileAttacking => false;

        public override void Begin(Level level)
        {
            base.Begin(level);
            sweepArea.localScale = flame.localScale = new Vector3(Def.range, 1f, Def.range);
            Stop();
        }

        protected override void WindupStarted() => sweepArea.gameObject.SetActive(true);

        protected override void Aiming(float progress)
        {
            sweepArea.rotation = head.rotation;
            Level.Forest.ThreatenFire(transform.position, head.forward, Def.range, Attack.sweepAngle * 0.5f);
        }

        protected override void AttackStarted()
        {
            center = head.rotation;
            time = nextTick = 0f;
            side = -side;
            flame.gameObject.SetActive(true);
            Flaming = true;
            jet.Play();
            GameEvents.Raise(Cue.FlameStarted, transform.position);
        }

        protected override bool AttackTick(float dt)
        {
            time += dt;
            float half = (Attack.sweepAngle - Attack.flameAngle) * 0.5f;
            float t = Mathf.Clamp01(time / Attack.sweepTime);
            head.rotation = center * Quaternion.Euler(0, Mathf.Lerp(-half, half, t) * side, 0);
            flame.rotation = head.rotation;
            float flicker = 1f + 0.05f * Mathf.Sin(Time.time * 40f);
            flame.localScale = new Vector3(Def.range * flicker, 1f, Def.range * flicker);

            if (time >= nextTick)
            {
                nextTick += HitInterval;
                Level.Forest.Ignite(transform.position, head.forward, Def.range, Attack.flameAngle * 0.5f);
                var toPlayer = Flat.Of(Target - transform.position);
                if (toPlayer.magnitude <= Def.range && Vector3.Angle(head.forward, toPlayer) <= Attack.flameAngle * 0.5f)
                    Level.Player.TakeHit(new Hit(this, Attack.playerDamage, HitType.Fire, toPlayer, Attack.causeText));
            }
            return t >= 1f;
        }

        protected override void Stop()
        {
            sweepArea.gameObject.SetActive(false);
            flame.gameObject.SetActive(false);
            if (!Flaming) return;
            Flaming = false;
            jet.Stop();
        }
    }
}
