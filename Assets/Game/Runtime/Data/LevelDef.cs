using UnityEngine;

namespace MonkeyHammer
{
    [CreateAssetMenu(menuName = "Game/Level")]
    public sealed class LevelDef : ScriptableObject
    {
        [Tooltip("Used for saves. Don't change it once the level is out.")]
        public string id = "level";
        public int treeHealth = 2;
        [Tooltip("The run is lost when the forest drops below this.")]
        public float loseBelowPercent = 50f;
        public float twoStarsPercent = 60f;
        public float threeStarsPercent = 85f;

        [Header("Fire")]
        public float burnTime = 5f;
        [Tooltip("Chance per second for a burning tree to ignite each tree nearby.")]
        [Range(0, 1)] public float fireSpreadChance = 0.15f;
        public float fireSpreadRadius = 2.5f;
        public int fireSeed = 1;

        [Header("Dominoes")]
        [Tooltip("A falling tree takes down trees up to this far away...")]
        public float treeFallLength = 3f;
        [Tooltip("...and this far to either side of the line it falls along.")]
        public float treeFallWidth = 0.8f;
    }
}
