using UnityEngine;

namespace MonkeyHammer
{
    [CreateAssetMenu(menuName = "Game/Tower")]
    public sealed class TowerDef : ScriptableObject
    {
        public int health = 2;
        public float range = 10f;
        public float minRange;
        [Tooltip("Trees don't hide the monkey from closer than this. Only for towers that need to see him.")]
        public float alwaysSeesWithin = 3.5f;
        [Tooltip("Stumps this close grow back when the tower is smashed.")]
        public float regrowRadius = 6f;
        public AttackDef attack;
    }
}
