using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Wanxi.Credits.Editor {
    public static class CreditsMenu {
        const string JsonPath = "Assets/Resources/Credits/credits.json";
        const string ScenePath = "Assets/Scenes/" + CreditsDemo.SceneName + ".unity";

        // Writes the built-in list as an editable file. Change names, roles and avatar paths there.
        [MenuItem("Wanxi/制作人员名单/生成可编辑 credits.json")]
        public static void WriteJson() {
            if (File.Exists(JsonPath) &&
                !EditorUtility.DisplayDialog("制作人员名单", "credits.json 已存在，要用内置名单覆盖吗？", "覆盖", "取消")) return;
            Directory.CreateDirectory(Path.GetDirectoryName(JsonPath));
            File.WriteAllText(JsonPath, JsonUtility.ToJson(CreditsData.BuiltIn(), true), new System.Text.UTF8Encoding(false));
            AssetDatabase.ImportAsset(JsonPath);
            var asset = AssetDatabase.LoadAssetAtPath<TextAsset>(JsonPath);
            Selection.activeObject = asset;
            EditorGUIUtility.PingObject(asset);
        }

        [MenuItem("Wanxi/制作人员名单/打开示例场景")]
        public static void OpenDemoScene() {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (!File.Exists(ScenePath)) MakeScene();
            EditorSceneManager.OpenScene(ScenePath);
        }

        // Also called by GameBuild.Prepare so every build carries the demo scene.
        public static void MakeScene() {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            var light = Object.FindObjectOfType<Light>();
            if (light != null) Object.DestroyImmediate(light.gameObject);
            var camera = Object.FindObjectOfType<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color32(0x1E, 0x19, 0x18, 0xFF);
            new GameObject("Wanxi " + CreditsDemo.SceneName).AddComponent<CreditsDemo>();
            EditorSceneManager.SaveScene(scene, ScenePath);
        }
    }
}
