using UnityEngine;

namespace MonkeyHammer
{
    public interface ISaveStore
    {
        /// <summary>The best forest % for a won level, or null if it hasn't been won.</summary>
        float? BestForest(string levelId);
        void SaveBestForest(string levelId, float percent);
        bool SoundOn { get; set; }
    }

    public sealed class PlayerPrefsSaveStore : ISaveStore
    {
        static string Key(string levelId) => "best-forest." + levelId;

        public float? BestForest(string levelId) => PlayerPrefs.HasKey(Key(levelId)) ? PlayerPrefs.GetFloat(Key(levelId)) : (float?)null;

        public bool SoundOn
        {
            get => PlayerPrefs.GetInt("sound", 1) == 1;
            set { PlayerPrefs.SetInt("sound", value ? 1 : 0); PlayerPrefs.Save(); }
        }

        public void SaveBestForest(string levelId, float percent)
        {
            PlayerPrefs.SetFloat(Key(levelId), percent);
            PlayerPrefs.Save();
        }
    }
}
