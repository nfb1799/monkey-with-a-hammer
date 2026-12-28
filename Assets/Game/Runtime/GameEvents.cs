using System;
using UnityEngine;

namespace MonkeyHammer
{
    public readonly struct LevelResult
    {
        public readonly bool Won;
        public readonly float ForestPercent;
        public readonly string Reason;
        public LevelResult(bool won, float forestPercent, string reason) { Won = won; ForestPercent = forestPercent; Reason = reason; }
    }

    /// <summary>What happened in the game. HUD, audio and effects listen here and never change game state.</summary>
    public static class GameEvents
    {
        public static event Action<Level> LevelStarted;
        public static event Action<LevelResult> LevelEnded;
        public static event Action<Structure> TowerDestroyed;
        public static event Action<Structure> TowerRestored;
        public static event Action<Vector3> TreeLost;
        public static event Action<float> ForestChanged;
        public static event Action<int> PlayerHit;

        public static void RaiseLevelStarted(Level level) => LevelStarted?.Invoke(level);
        public static void RaiseLevelEnded(LevelResult result) => LevelEnded?.Invoke(result);
        public static void RaiseTowerDestroyed(Structure structure) => TowerDestroyed?.Invoke(structure);
        public static void RaiseTowerRestored(Structure structure) => TowerRestored?.Invoke(structure);
        public static void RaiseTreeLost(Vector3 position) => TreeLost?.Invoke(position);
        public static void RaiseForestChanged(float percent) => ForestChanged?.Invoke(percent);
        public static void RaisePlayerHit(int healthLeft) => PlayerHit?.Invoke(healthLeft);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset()
        {
            LevelStarted = null; LevelEnded = null; TowerDestroyed = null; TowerRestored = null;
            TreeLost = null; ForestChanged = null; PlayerHit = null;
        }
    }
}
