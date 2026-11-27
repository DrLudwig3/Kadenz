using UnityEditor;
using UnityEditor.SceneManagement;

namespace Kadenz.Editor
{
    /// <summary>Pressing Play always starts from the boot scene, whichever scene is open.</summary>
    [InitializeOnLoad]
    public static class PlayModeStartScene
    {
        static PlayModeStartScene()
        {
            EditorApplication.delayCall += Apply;
        }

        private static void Apply()
        {
            EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(ContentBuilder.BootScenePath);
        }
    }
}
