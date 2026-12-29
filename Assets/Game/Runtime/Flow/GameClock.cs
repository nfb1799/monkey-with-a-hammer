using UnityEngine;

namespace MonkeyHammer
{
    /// <summary>The only place that sets Time.timeScale: pausing, and the short freeze on a big hit.</summary>
    public static class GameClock
    {
        const float FrozenScale = 0.05f;

        static float freeze;
        static bool paused;

        public static bool Paused { get => paused; set { paused = value; Apply(); } }

        public static void Freeze(float seconds) { freeze = Mathf.Max(freeze, seconds); Apply(); }

        public static void Tick(float realTime)
        {
            if (paused || freeze <= 0f) return;
            freeze -= realTime;
            Apply();
        }

        static void Apply() => Time.timeScale = paused ? 0f : freeze > 0f ? FrozenScale : 1f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() { paused = false; freeze = 0f; Apply(); }
    }
}
