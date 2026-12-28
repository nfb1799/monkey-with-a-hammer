using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

namespace MonkeyHammer.EditorTools
{
    /// <summary>Makes the Play button start from the bootstrap scene when one of the game's scenes is open.</summary>
    [InitializeOnLoad]
    static class PlayFromBootstrap
    {
        const string Scenes = "Assets/Game/Scenes/";

        static PlayFromBootstrap() => EditorApplication.playModeStateChanged += change =>
        {
            if (change != PlayModeStateChange.ExitingEditMode) return;
            // The test runner opens a scene of its own, which has to be left alone.
            bool ours = SceneManager.GetActiveScene().path.StartsWith(Scenes);
            EditorSceneManager.playModeStartScene = ours ? AssetDatabase.LoadAssetAtPath<SceneAsset>(Scenes + "Bootstrap.unity") : null;
        };
    }
}
