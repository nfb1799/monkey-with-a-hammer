using UnityEngine;

namespace MonkeyHammer
{
    public interface ISaveStore
    {
        /// <summary>The best forest % for a won level, or null if it hasn't been won.</summary>
        float? BestForest(string levelId);
        void SaveBestForest(string levelId, float percent);
    }

    public sealed class PlayerPrefsSaveStore : ISaveStore
    {
        static string Key(string levelId) => "best-forest." + levelId;

        public float? BestForest(string levelId) => PlayerPrefs.HasKey(Key(levelId)) ? PlayerPrefs.GetFloat(Key(levelId)) : (float?)null;

        public void SaveBestForest(string levelId, float percent)
        {
            PlayerPrefs.SetFloat(Key(levelId), percent);
            PlayerPrefs.Save();
        }
    }
}
