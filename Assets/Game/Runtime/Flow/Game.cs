using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace MonkeyHammer
{
    /// <summary>Lives in the bootstrap scene. Loads the level, restarts it, and keeps the best result.</summary>
    public sealed class Game : MonoBehaviour
    {
        [SerializeField] string levelScene;
        [SerializeField] Hud hud;

        InputAction restart;
        bool loading;

        public ISaveStore Saves { get; set; } = new PlayerPrefsSaveStore();

        void Awake()
        {
            restart = new InputAction("Restart", InputActionType.Button, "<Keyboard>/r");
            restart.AddBinding("<Gamepad>/start");
            restart.Enable();
        }

        void OnEnable() { GameEvents.LevelStarted += OnStarted; GameEvents.LevelEnded += OnEnded; }
        void OnDisable() { GameEvents.LevelStarted -= OnStarted; GameEvents.LevelEnded -= OnEnded; }
        void OnDestroy() => restart.Dispose();

        void Start() => Restart();

        void Update()
        {
            if (restart.WasPressedThisFrame()) Restart();
        }

        public void Restart()
        {
            if (!loading) StartCoroutine(Load());
        }

        IEnumerator Load()
        {
            loading = true;
            var old = SceneManager.GetSceneByName(levelScene);
            if (old.isLoaded) yield return SceneManager.UnloadSceneAsync(old);
            yield return SceneManager.LoadSceneAsync(levelScene, LoadSceneMode.Additive);
            loading = false;
        }

        void OnStarted(Level level) => hud.ShowBest(Saves.BestForest(level.Def.id));

        void OnEnded(LevelResult result)
        {
            string id = Level.Current.Def.id;
            float? best = Saves.BestForest(id);
            bool isBest = result.Won && (best == null || result.ForestPercent > best);
            if (isBest) Saves.SaveBestForest(id, result.ForestPercent);
            hud.ShowResult(result, best, isBest);
        }
    }
}
