using System;
using UnityEngine;

namespace MonkeyHammer
{
    public readonly struct LevelResult
    {
        public readonly bool Won;
        public readonly float ForestPercent;
        public readonly string Reason, Tip;
        public readonly int Stars;
        public LevelResult(bool won, float forestPercent, int stars, string reason, string tip)
        {
            Won = won; ForestPercent = forestPercent; Stars = stars; Reason = reason; Tip = tip;
        }
    }

    /// <summary>A moment that deserves a sound or an effect. FeedbackDef says which.</summary>
    public enum Cue
    {
        Swing, Roll, Slam, Bat, PlayerHurt,
        TowerWindup, NailFired, FlameStarted, Volley, Blast,
        TowerHit, TowerSmashed, GeneratorSmashed, HqSmashed, ShieldHit, ShieldDown, PropSmashed,
        TreeHit, TreeFell, TreeIgnited, FireOut, TreeRegrown, WorkerPopped,
        Click, Won, Lost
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
        public static event Action<Cue, Vector3> Cued;
        /// <summary>Something came apart: where, into which parts, and how many workers were inside.</summary>
        public static event Action<Vector3, Mesh[], int> Broke;

        public static void RaiseLevelStarted(Level level) => LevelStarted?.Invoke(level);
        public static void RaiseLevelEnded(LevelResult result) => LevelEnded?.Invoke(result);
        public static void RaiseTowerDestroyed(Structure structure) => TowerDestroyed?.Invoke(structure);
        public static void RaiseTowerRestored(Structure structure) => TowerRestored?.Invoke(structure);
        public static void RaiseTreeLost(Vector3 position) => TreeLost?.Invoke(position);
        public static void RaiseForestChanged(float percent) => ForestChanged?.Invoke(percent);
        public static void RaisePlayerHit(int healthLeft) => PlayerHit?.Invoke(healthLeft);
        public static void Raise(Cue cue, Vector3 position) => Cued?.Invoke(cue, position);
        public static void RaiseBroke(Vector3 position, Mesh[] parts, int workers) => Broke?.Invoke(position, parts, workers);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset()
        {
            LevelStarted = null; LevelEnded = null; TowerDestroyed = null; TowerRestored = null;
            TreeLost = null; ForestChanged = null; PlayerHit = null; Cued = null; Broke = null;
        }
    }
}
