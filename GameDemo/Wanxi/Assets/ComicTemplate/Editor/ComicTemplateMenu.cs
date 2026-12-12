using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Wanxi.ComicTemplate.Editor {
    public static class ComicTemplateMenu {
        const string Folder = "Assets/Resources/ComicCutscenes";
        const string ScenePath = "Assets/Scenes/" + ComicTemplateDemo.SceneName + ".unity";

        // Writes the built-in sample as a real asset, so the team can open it and copy its structure.
        [MenuItem("Wanxi/漫画过场/生成示例过场 Demo.asset")]
        public static void CreateDemoAsset() {
            Directory.CreateDirectory(Folder);
            string path = Folder + "/" + ComicTemplateDemo.DemoName + ".asset";
            if (AssetDatabase.LoadAssetAtPath<ComicCutscene>(path) != null &&
                !EditorUtility.DisplayDialog("漫画过场", "Demo.asset 已存在，要覆盖吗？", "覆盖", "取消")) return;
            var demo = ComicTemplateDemo.BuildDemo(Load);
            demo.name = ComicTemplateDemo.DemoName;
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(demo, path);
            AssetDatabase.SaveAssets();
            Selection.activeObject = demo;
            EditorGUIUtility.PingObject(demo);
        }

        // New empty cutscene in the right folder, ready to fill.
        [MenuItem("Wanxi/漫画过场/新建空白过场")]
        public static void CreateBlank() {
            Directory.CreateDirectory(Folder);
            var asset = ScriptableObject.CreateInstance<ComicCutscene>();
            asset.pages.Add(new ComicPage());
            asset.pages[0].panels.Add(new ComicPanel());
            string path = AssetDatabase.GenerateUniqueAssetPath(Folder + "/NewComicCutscene.asset");
            AssetDatabase.CreateAsset(asset, path);
            AssetDatabase.SaveAssets();
            Selection.activeObject = asset;
            EditorGUIUtility.PingObject(asset);
        }

        [MenuItem("Wanxi/漫画过场/打开示例场景")]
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
            new GameObject("Wanxi " + ComicTemplateDemo.SceneName).AddComponent<ComicTemplateDemo>();
            EditorSceneManager.SaveScene(scene, ScenePath);
        }

        static Texture2D Load(string id) {
            foreach (var ext in new[] { ".png", ".jpg" }) {
                var t = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/ComicPreview/" + id + ext);
                if (t != null) return t;
            }
            return null;
        }
    }
}
