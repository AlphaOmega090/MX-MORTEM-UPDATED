// MX Mortem - editor menu: one click makes a clean game scene and adds it to the build
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MXMortem.EditorTools
{
    public static class MXMortemMenu
    {
        const string ScenePath = "Assets/MXMortem/MXMortem.unity";

        [MenuItem("MX Mortem/Create Game Scene", priority = 0)]
        public static void CreateScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            new GameObject("MX Mortem").AddComponent<Game>();
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            Debug.Log("MX Mortem: scene created at " + ScenePath + ". Press Play!");
        }

        [MenuItem("MX Mortem/Open Game Scene and Play", priority = 1)]
        public static void OpenAndPlay()
        {
            if (!System.IO.File.Exists(ScenePath)) CreateScene();
            else if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(ScenePath);
            EditorApplication.isPlaying = true;
        }
    }
}
#endif
