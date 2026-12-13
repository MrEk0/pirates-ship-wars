using UnityEditor;
using UnityEditor.SceneManagement;

namespace PSW.Editor
{
    internal static class ProjectScenes
    {
        private const string SceneFolder = "Assets/PiratesShipWars/Scenes/";

        [MenuItem("Pirates Ship Wars/Open MainMenu")]
        private static void OpenMainMenu()
        {
            OpenScene("MainMenu");
        }

        [MenuItem("Pirates Ship Wars/Open Battle")]
        private static void OpenBattle()
        {
            OpenScene("Battle");
        }

        private static void OpenScene(string name)
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                EditorSceneManager.OpenScene(SceneFolder + name + ".unity");
            }
        }
    }
}
