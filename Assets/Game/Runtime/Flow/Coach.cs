using System;
using System.Collections.Generic;
using UnityEngine;

namespace MonkeyHammer
{
    /// <summary>Shows each hint once, at the moment it becomes useful, until the player has done it.</summary>
    public sealed class Coach : MonoBehaviour
    {
        sealed class Lesson
        {
            public string Text, PadText;
            public Func<Level, bool> When;
            /// <summary>Doing this ends the lesson. Without it, only time does.</summary>
            public Cue[] Done = Array.Empty<Cue>();
            /// <summary>Ends as soon as When stops being true.</summary>
            public bool WhileTrue;
            public float MinTime = 1.5f, MaxTime = 7f;
        }

        [SerializeField] Hud hud;
        [Tooltip("Points from the monkey to the next thing to smash.")]
        [SerializeField] Transform pointer;

        readonly HashSet<Cue> seen = new HashSet<Cue>();
        readonly Collider[] near = new Collider[8];
        List<Lesson> lessons;
        Lesson current;
        float time;
        bool done, moved;
        Vector3 start;

        void Awake() => lessons = new List<Lesson>
        {
            // The most urgent first.
            new Lesson { Text = "The shield is down. Smash the HQ!", When = _ => seen.Contains(Cue.ShieldDown), MaxTime = 5f },
            new Lesson { Text = "Swing at burning trees to put them out", When = l => l.Forest.NearestFire(Me(l)) < 9f, Done = new[] { Cue.FireOut }, MaxTime = 9f },
            new Lesson { Text = "Space: roll through the flames, then hit it while it rests", PadText = "A: roll through the flames, then hit it while it rests",
                When = l => Nearest<Flamethrower>(l) < 8f, Done = new[] { Cue.Roll }, MinTime = 3f, MaxTime = 8f },
            new Lesson { Text = "The HQ is shielded. Follow the arrow to a generator", When = l => l.Hq.Shielded && Flat.Distance(l.Hq.transform.position, Me(l)) < 7f },
            new Lesson { Text = "Aim with the mouse, click to swing", PadText = "Aim with the right stick, X to swing",
                When = l => Physics.OverlapSphereNonAlloc(Me(l), 4.5f, near, Layers.TowerMask) > 0, Done = new[] { Cue.TowerHit, Cue.TowerSmashed, Cue.PropSmashed }, MaxTime = 12f },
            new Lesson { Text = "Yellow trees are in the line of fire. Move, so the shot misses them", When = l => l.Forest.AnyThreatened && moved, MinTime = 5f, MaxTime = 5f },
            new Lesson { Text = "Move with WASD or the arrow keys", PadText = "Move with the left stick", When = l => !moved, WhileTrue = true, MaxTime = 30f },
            new Lesson { Text = "Hold click and let go for a slam. It hits hard, but flattens trees too", PadText = "Hold X and let go for a slam. It hits hard, but flattens trees too",
                When = _ => seen.Contains(Cue.TowerSmashed), Done = new[] { Cue.Slam } },
        };

        void OnEnable() { GameEvents.LevelStarted += OnStarted; GameEvents.Cued += OnCue; }
        void OnDisable() { GameEvents.LevelStarted -= OnStarted; GameEvents.Cued -= OnCue; }

        void OnStarted(Level level)
        {
            seen.Clear();
            current = null;
            start = Me(level);
            moved = false;
        }

        void OnCue(Cue cue, Vector3 position)
        {
            seen.Add(cue);
            if (current != null && Array.IndexOf(current.Done, cue) >= 0) done = true;
        }

        static Vector3 Me(Level level) => level.Player.transform.position;

        static float Nearest<T>(Level level) where T : Structure
        {
            float best = float.MaxValue;
            foreach (var s in level.Structures) if (s is T && !s.Smashed) best = Mathf.Min(best, Flat.Distance(s.transform.position, Me(level)));
            return best;
        }

        void Update()
        {
            var level = Level.Current;
            bool running = level && level.Running;
            Point(running ? level : null);
            if (!running || GameClock.Paused) return;
            moved = Flat.Distance(Me(level), start) > 3f || moved;

            if (current != null)
            {
                time += Time.deltaTime;
                bool over = current.WhileTrue ? !current.When(level) : done && time >= current.MinTime;
                if (!over && time < current.MaxTime) return;
                lessons.Remove(current);
                current = null;
                hud.SetHint(null);
            }
            foreach (var lesson in lessons)
            {
                if (!lesson.When(level)) continue;
                current = lesson;
                time = 0f;
                done = false;
                hud.SetHint(DeviceControls.UsingPad && lesson.PadText != null ? lesson.PadText : lesson.Text);
                return;
            }
        }

        void Point(Level level)
        {
            Structure target = null;
            if (level)
            {
                float best = float.MaxValue;
                foreach (var g in level.Generators)
                {
                    float d = Flat.Distance(g.transform.position, Me(level));
                    if (g.Smashed || d >= best) continue;
                    best = d;
                    target = g;
                }
                if (!target) target = level.Hq;
                if (Flat.Distance(target.transform.position, Me(level)) < 6f) target = null;
            }
            pointer.gameObject.SetActive(target);
            if (!target) return;
            var direction = Flat.Direction(Me(level), level.WayTo(Me(level), target.transform.position), Vector3.forward);
            pointer.SetPositionAndRotation(Me(level) + Vector3.up * 0.12f + direction * (1.9f + 0.15f * Mathf.Sin(Time.time * 6f)), Quaternion.LookRotation(direction));
        }
    }
}
