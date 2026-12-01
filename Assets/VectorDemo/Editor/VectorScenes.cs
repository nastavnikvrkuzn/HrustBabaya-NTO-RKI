using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HrustVectorDemo
{
    public static class VectorScenes
    {
        public const string Folder = "Assets/VectorDemo/";
        [MenuItem("Vector/1 - Подключить сцены и открыть меню")]
        public static void Configure()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;
            string menu = Folder + "VectorMenu.unity", game = Folder + "VectorWorkshop.unity";
            if (!AssetDatabase.LoadAssetAtPath<SceneAsset>(menu) || !AssetDatabase.LoadAssetAtPath<SceneAsset>(game))
            {
                Debug.LogError("Перенеси папку VectorDemo целиком в Assets.");
                return;
            }

            EditorBuildSettings.scenes = new[]{new EditorBuildSettingsScene(menu, true), new EditorBuildSettingsScene(game, true)};
            EditorSceneManager.OpenScene(menu);
            Debug.Log("В общий список сборки добавлены VectorMenu и VectorWorkshop.");
        }
    }
}
