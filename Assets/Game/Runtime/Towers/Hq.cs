using MonkeyHammer.Core;
using UnityEngine;

namespace MonkeyHammer
{
    /// <summary>Smashing this wins the level. It is shielded while any generator stands, and fires one volley at half health.</summary>
    public sealed class Hq : Structure
    {
        [SerializeField] GameObject shield;
        [SerializeField] Transform muzzle;

        HqShield rules;
        float shieldPunch;
        bool volleyFired;

        public bool Shielded => rules.IsUp;
        public int GeneratorsLeft => rules.GeneratorsLeft;

        protected override Cue SmashCue => Cue.HqSmashed;

        public void Link(int generators)
        {
            rules = new HqShield(generators);
            shield.SetActive(rules.IsUp);
        }

        public void GeneratorSmashed(int index)
        {
            if (!rules.Smash(index)) return;
            shield.SetActive(false);
            GameEvents.Raise(Cue.ShieldDown, transform.position);
        }

        public override void TakeHit(in Hit hit)
        {
            if (Shielded)
            {
                shieldPunch = 1f;
                GameEvents.Raise(Cue.ShieldHit, transform.position);
                return;
            }
            base.TakeHit(hit);
        }

        protected override void Tick(float dt)
        {
            shieldPunch = Mathf.MoveTowards(shieldPunch, 0f, dt * 5f);
            shield.transform.localScale = Vector3.one * (1f + 0.08f * shieldPunch);
        }

        protected override void Hurt()
        {
            if (volleyFired || Health * 2 > Def.health) return;
            volleyFired = true;
            GameEvents.Raise(Cue.Volley, transform.position);
            var center = Flat.Of(Target);
            Level.Projectiles.FireShell(this, Attack, muzzle.position, center);
            for (int i = 0; i < Attack.volleyRing; i++)
                Level.Projectiles.FireShell(this, Attack, muzzle.position,
                    center + Quaternion.Euler(0, 360f * i / Attack.volleyRing, 0) * Vector3.forward * Attack.volleyRadius);
        }
    }
}
