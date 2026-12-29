using System;
using UnityEngine;

namespace MonkeyHammer
{
    /// <summary>What each moment in the game looks, feels and sounds like.</summary>
    [CreateAssetMenu(menuName = "Game/Feedback")]
    public sealed class FeedbackDef : ScriptableObject
    {
        [Serializable]
        public struct Burst
        {
            public ParticleSystem effect;
            public int count;
            public float height;
        }

        [Serializable]
        public sealed class Entry
        {
            public Cue cue;
            public AudioClip[] clips;
            [Range(0, 1)] public float volume = 1f;
            [Tooltip("Random change of pitch, up and down.")]
            public float pitchSpread = 0.06f;
            [Tooltip("Seconds before the same moment can sound again.")]
            public float soundGap = 0.05f;
            [Range(0, 1)] public float shake;
            [Tooltip("How long the game holds still, in seconds.")]
            public float freeze;
            public Burst[] bursts;
        }

        public Entry[] entries;

        [Header("Loops")]
        public AudioClip music;
        [Range(0, 1)] public float musicVolume = 0.4f;
        public AudioClip flame, fire;
        [Range(0, 1)] public float flameVolume = 0.5f, fireVolume = 0.35f;

        [Header("Hearing, meters from the monkey")]
        public float fullVolumeWithin = 9f;
        public float silentBeyond = 28f;
    }
}
