using UnityEngine;

namespace MonkeyHammer
{
    [CreateAssetMenu(menuName = "Game/Player")]
    public sealed class PlayerDef : ScriptableObject
    {
        public int health = 5;
        public float invulnerableAfterHit = 0.8f;
        public float moveSpeed = 6f;
        public float inputBuffer = 0.15f;

        [Header("Roll")]
        public float rollDistance = 4f;
        public float rollTime = 0.25f;
        public float rollCooldown = 0.8f;

        [Header("Swing")]
        public int swingDamage = 1;
        public float swingRadius = 2f;
        [Tooltip("Full width of the arc in degrees.")]
        public float swingArc = 160f;
        public float swingTime = 0.35f;
        [Tooltip("The part of the swing that hits, in seconds from its start.")]
        public Vector2 swingHits = new Vector2(0.04f, 0.22f);
        public float swingMoveScale = 0.6f;
        [Tooltip("Projectiles can be batted from a little further out than towers can be hit.")]
        public float batRadius = 2.4f;

        [Header("Slam")]
        public int slamDamage = 3;
        public float slamRadius = 3f;
        public float slamCharge = 0.7f;
        public float slamDrop = 0.12f;
        public float slamRecovery = 0.45f;
        public float chargeMoveScale = 0.55f;
    }
}
