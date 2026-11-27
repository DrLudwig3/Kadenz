using UnityEditor;
using UnityEditor.SceneManagement;

namespace Kadenz.Editor
{
    /// <summary>
    /// Pressing Play in one of the game's scenes starts from the boot scene instead (that is where the
    /// network manager and the host/join panel live). Other scenes, such as the test runner's, are left alone.
    /// </summary>
    [InitializeOnLoad]
    public static class PlayModeStartScene
    {
        private const string GameSceneFolder = "Assets/Kadenz/Scenes/";

        static PlayModeStartScene()
        {
            EditorSceneManager.playModeStartScene = null;
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
        }

        private static void OnPlayModeStateChanged(PlayModeStateChange change)
        {
            if (change == PlayModeStateChange.ExitingEditMode)
            {
                var activePath = EditorSceneManager.GetActiveScene().path;
                EditorSceneManager.playModeStartScene = activePath.StartsWith(GameSceneFolder)
                    ? AssetDatabase.LoadAssetAtPath<SceneAsset>(ContentBuilder.BootScenePath)
                    : null;
            }
            else if (change == PlayModeStateChange.EnteredEditMode)
            {
                EditorSceneManager.playModeStartScene = null;
            }
        }
    }
}
