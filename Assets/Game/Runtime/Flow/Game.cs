using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace MonkeyHammer
{
    /// <summary>Lives in the bootstrap scene. Title, scout, play, pause, result: loads the level and moves between these.</summary>
    public sealed class Game : MonoBehaviour
    {
        enum State { Title, Scout, Play, Paused, Over }

        [SerializeField] string levelScene;
        [SerializeField] Hud hud;
        [SerializeField] CameraRig view;

        InputAction restart, pause, skip;
        State state;
        bool loading, goWhenLoaded;

        public ISaveStore Saves { get; set; } = new PlayerPrefsSaveStore();
        /// <summary>Off in tests, where the window never has focus.</summary>
        public bool PauseWithoutFocus { get; set; } = true;

        void Awake()
        {
            restart = new InputAction("Restart", InputActionType.Button, "<Keyboard>/r");
            restart.AddBinding("<Gamepad>/select");
            pause = new InputAction("Pause", InputActionType.Button, "<Keyboard>/escape");
            pause.AddBinding("<Keyboard>/p");
            pause.AddBinding("<Gamepad>/start");
            skip = new InputAction("Skip", InputActionType.Button, "<Mouse>/leftButton");
            skip.AddBinding("<Keyboard>/space");
            skip.AddBinding("<Keyboard>/enter");
            skip.AddBinding("<Gamepad>/buttonSouth");
            restart.Enable(); pause.Enable(); skip.Enable();
        }

        void OnEnable()
        {
            GameEvents.LevelStarted += OnStarted;
            GameEvents.LevelEnded += OnEnded;
            hud.ResumeClicked += TogglePause;
            hud.RestartClicked += Restart;
            hud.SoundClicked += ToggleSound;
        }

        void OnDisable()
        {
            GameEvents.LevelStarted -= OnStarted;
            GameEvents.LevelEnded -= OnEnded;
            hud.ResumeClicked -= TogglePause;
            hud.RestartClicked -= Restart;
            hud.SoundClicked -= ToggleSound;
        }

        void OnDestroy() { restart.Dispose(); pause.Dispose(); skip.Dispose(); }

        void Start()
        {
            ApplySound();
            view.Closeup = true;
            hud.Show(Hud.Screen.Title);
            StartCoroutine(Load());
        }

        void Update()
        {
            GameClock.Tick(Time.unscaledDeltaTime);
            if (loading) return;
            switch (state)
            {
                case State.Title:
                    if (skip.WasPressedThisFrame()) Play(true);
                    break;
                case State.Scout:
                    if (skip.WasPressedThisFrame() || !view.Scouting) Go();
                    break;
                default:
                    if (restart.WasPressedThisFrame()) Restart();
                    else if (pause.WasPressedThisFrame()) TogglePause();
                    break;
            }
        }

        void OnApplicationFocus(bool focused)
        {
            if (!focused && PauseWithoutFocus && state == State.Play) TogglePause();
        }

        /// <summary>Leaves the title screen.</summary>
        public void Play(bool scout)
        {
            view.Closeup = false;
            if (!scout) { Go(); return; }
            GameEvents.Raise(Cue.Click, view.transform.position);
            state = State.Scout;
            view.StartScout();
            hud.Show(Hud.Screen.Scout);
        }

        void Go()
        {
            view.EndScout();
            state = State.Play;
            hud.Show(Hud.Screen.Play);
            Level.Current.Go();
        }

        void TogglePause()
        {
            if (state != State.Play && state != State.Paused) return;
            state = state == State.Play ? State.Paused : State.Play;
            GameClock.Paused = state == State.Paused;
            hud.Show(state == State.Paused ? Hud.Screen.Pause : Hud.Screen.Play);
        }

        void ToggleSound()
        {
            Saves.SoundOn = !Saves.SoundOn;
            ApplySound();
        }

        void ApplySound()
        {
            AudioListener.volume = Saves.SoundOn ? 1f : 0f;
            hud.ShowSound(Saves.SoundOn);
        }

        public void Restart()
        {
            if (loading) return;
            GameClock.Paused = false;
            goWhenLoaded = true;
            StartCoroutine(Load());
        }

        IEnumerator Load()
        {
            loading = true;
            var old = SceneManager.GetSceneByName(levelScene);
            if (old.isLoaded) yield return SceneManager.UnloadSceneAsync(old);
            yield return SceneManager.LoadSceneAsync(levelScene, LoadSceneMode.Additive);
            while (!Level.Current) yield return null;
            loading = false;
            if (goWhenLoaded) Go();
        }

        void OnStarted(Level level) => hud.ShowBest(Saves.BestForest(level.Def.id));

        void OnEnded(LevelResult result)
        {
            state = State.Over;
            string id = Level.Current.Def.id;
            float? best = Saves.BestForest(id);
            bool isBest = result.Won && (best == null || result.ForestPercent > best);
            if (isBest) Saves.SaveBestForest(id, result.ForestPercent);
            GameEvents.Raise(result.Won ? Cue.Won : Cue.Lost, Level.Current.Player.transform.position);
            hud.ShowResult(result, Level.Current.Def, best, isBest);
        }
    }
}
