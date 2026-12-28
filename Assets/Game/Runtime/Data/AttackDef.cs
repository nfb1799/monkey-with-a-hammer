using UnityEngine;

namespace MonkeyHammer
{
    [CreateAssetMenu(menuName = "Game/Attack")]
    public sealed class AttackDef : ScriptableObject
    {
        [Tooltip("Shown when this attack ends the run, as in \"Flattened by a mortar\".")]
        public string causeText = "Hit by something";
        public int playerDamage = 1;
        public int treeDamage = 1;
        [Tooltip("Damage to towers when the monkey bats it back.")]
        public int battedTowerDamage = 1;

        [Header("Timing, seconds")]
        public float windup = 0.7f;
        public int shots = 1;
        public float shotInterval = 0.15f;
        public float cooldown = 1.5f;

        [Header("Flight")]
        public float speed = 13f;
        public float maxDistance = 22f;
        public float battedSpeed = 20f;

        [Header("Blast (mortar)")]
        public float blastRadius;
        [Tooltip("How long the marker shows before the shell lands.")]
        public float flightTime = 1.2f;
        public float arcHeight;
    }
}
