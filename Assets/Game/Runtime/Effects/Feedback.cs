using System.Collections.Generic;
using UnityEngine;

namespace MonkeyHammer
{
    /// <summary>Plays the sound, particles, shake and freeze that FeedbackDef lists for each cue. Lives in the bootstrap scene.</summary>
    public sealed class Feedback : MonoBehaviour
    {
        const int Voices = 16;

        [SerializeField] FeedbackDef def;
        [SerializeField] CameraRig view;

        readonly Dictionary<Cue, FeedbackDef.Entry> entries = new Dictionary<Cue, FeedbackDef.Entry>();
        readonly Dictionary<Cue, float> quietUntil = new Dictionary<Cue, float>();
        readonly Dictionary<ParticleSystem, ParticleSystem> effects = new Dictionary<ParticleSystem, ParticleSystem>();
        AudioSource[] voices;
        AudioSource music, flame, fire;
        int nextVoice;

        void Awake()
        {
            foreach (var entry in def.entries)
            {
                entries[entry.cue] = entry;
                foreach (var burst in entry.bursts)
                    if (!effects.ContainsKey(burst.effect)) effects[burst.effect] = Instantiate(burst.effect, transform);
            }
            voices = new AudioSource[Voices];
            for (int i = 0; i < Voices; i++) voices[i] = Source(null, false);
            music = Source(def.music, true);
            flame = Source(def.flame, true);
            fire = Source(def.fire, true);
        }

        AudioSource Source(AudioClip clip, bool loop)
        {
            var s = gameObject.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.clip = clip;
            s.loop = loop;
            s.volume = loop ? 0f : 1f;
            return s;
        }

        void OnEnable() { GameEvents.Cued += OnCue; GameEvents.LevelStarted += OnStarted; }
        void OnDisable() { GameEvents.Cued -= OnCue; GameEvents.LevelStarted -= OnStarted; }

        void OnStarted(Level level)
        {
            foreach (var e in effects.Values) e.Clear();
        }

        void OnCue(Cue cue, Vector3 position)
        {
            if (!entries.TryGetValue(cue, out var entry)) return;
            float near = cue == Cue.Click ? 1f : Nearness(position);
            if (entry.shake > 0f) view.Shake(entry.shake * near);
            if (entry.freeze > 0f) GameClock.Freeze(entry.freeze);
            foreach (var burst in entry.bursts)
                effects[burst.effect].Emit(new ParticleSystem.EmitParams { position = position + Vector3.up * burst.height, applyShapeToPosition = true }, burst.count);
            Play(entry, position, near);
        }

        void Play(FeedbackDef.Entry entry, Vector3 position, float near)
        {
            if (entry.clips.Length == 0 || near <= 0f) return;
            if (quietUntil.TryGetValue(entry.cue, out float until) && Time.unscaledTime < until) return;
            quietUntil[entry.cue] = Time.unscaledTime + entry.soundGap;
            var voice = voices[nextVoice++ % Voices];
            voice.clip = entry.clips[Random.Range(0, entry.clips.Length)];
            voice.volume = entry.volume * near;
            voice.pitch = 1f + Random.Range(-entry.pitchSpread, entry.pitchSpread);
            voice.panStereo = entry.cue == Cue.Click ? 0f : Mathf.Clamp(Vector3.Dot(position - Listener, view.transform.right) / 20f, -0.6f, 0.6f);
            voice.Play();
        }

        static Vector3 Listener => Level.Current ? Level.Current.Player.transform.position : Vector3.zero;

        float Nearness(Vector3 position) =>
            1f - Mathf.Clamp01((Flat.Distance(position, Listener) - def.fullVolumeWithin) / (def.silentBeyond - def.fullVolumeWithin));

        void Update()
        {
            var level = Level.Current;
            float flameNow = 0f, fireNow = 0f;
            if (level && level.Running && !GameClock.Paused)
            {
                foreach (var s in level.Structures)
                    if (s is Flamethrower f && f.Flaming) flameNow = Mathf.Max(flameNow, def.flameVolume * Nearness(f.transform.position));
                if (level.Forest.Burning > 0)
                    fireNow = def.fireVolume * Mathf.Clamp01(0.4f + level.Forest.Burning * 0.12f) * Mathf.Max(0f, 1f - level.Forest.NearestFire(Listener) / def.silentBeyond);
            }
            // The title waits for a click, because browsers keep pages silent until then.
            float musicNow = view.Closeup ? 0f : GameClock.Paused || level && level.Ended ? def.musicVolume * 0.3f : def.musicVolume;
            Loop(music, musicNow);
            Loop(flame, flameNow);
            Loop(fire, fireNow);
        }

        static void Loop(AudioSource source, float volume)
        {
            source.volume = Mathf.MoveTowards(source.volume, volume, Time.unscaledDeltaTime * 2.5f);
            if (source.volume > 0f && !source.isPlaying) source.Play();
            else if (source.volume <= 0f && source.isPlaying) source.Pause();
        }
    }
}
