using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.IO;

namespace Watermelon
{
    public static class SceneLoadingActionsMenu
    {
        [MenuItem("Actions/Game Scene", priority = 100)]
        private static void GameScene()
        {
            EditorSceneManager.OpenScene(Path.Combine(CoreEditor.FOLDER_SCENES, "Game.unity"));
        }

        [MenuItem("Actions/Game Scene", true)]
        private static bool GameSceneValidation()
        {
            return !Application.isPlaying;
        }

        [MenuItem("Actions/Level Editor", priority = 101)]
        private static void LevelEditorScene()
        {
            EditorSceneManager.OpenScene(Path.Combine(CoreEditor.FOLDER_SCENES, "Level Editor.unity"));
        }

        [MenuItem("Actions/Level Editor", true)]
        private static bool LevelEditorSceneValidation()
        {
            return !Application.isPlaying;
        }
    }
}