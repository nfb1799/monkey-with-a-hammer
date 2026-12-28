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

        [Header("Dominoes")]
        [Tooltip("A falling tree takes down trees up to this far away...")]
        public float treeFallLength = 3f;
        [Tooltip("...and this far to either side of the line it falls along.")]
        public float treeFallWidth = 0.8f;
    }
}
