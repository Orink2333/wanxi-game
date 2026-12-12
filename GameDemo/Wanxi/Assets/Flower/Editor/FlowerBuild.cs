using System;
using System.IO;
using Ink.UnityIntegration;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace Wanxi.Flowers.Editor {
    public sealed class FlowerImport : AssetPostprocessor {
        void OnPreprocessTexture() {
            if(!assetPath.StartsWith("Assets/Resources/")) return;
            var t=(TextureImporter)assetImporter;
            t.textureType=TextureImporterType.Default;t.mipmapEnabled=false;t.alphaIsTransparency=true;
            t.textureCompression=TextureImporterCompression.Uncompressed;t.maxTextureSize=2048;
            t.npotScale=TextureImporterNPOTScale.None;t.isReadable=assetPath.StartsWith("Assets/Resources/Flowers/")||assetPath.EndsWith("/ui-button.png")||assetPath.EndsWith("/slider-quiet.png")||assetPath.EndsWith("/knob-quiet.png");
            t.wrapMode=assetPath.EndsWith("paper_tile.png")?TextureWrapMode.Repeat:TextureWrapMode.Clamp;
        }
    }
    public static class FlowerBuild {
        [MenuItem("Wanxi/Flower shop/Build Windows")]
        public static void Windows() {
            Prepare();ValidateInk();
            var output=Path.GetFullPath(Path.Combine(Application.dataPath,"../Builds/Windows/WanxiFlower.exe"));Directory.CreateDirectory(Path.GetDirectoryName(output));
            var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{"Assets/Scenes/FlowerShop.unity"},locationPathName=output,target=BuildTarget.StandaloneWindows64,options=BuildOptions.None});
            if(report.summary.result!=BuildResult.Succeeded) throw new Exception("Flower build failed: "+report.summary.result+" errors="+report.summary.totalErrors);
            Debug.Log("FLOWER_BUILD_PASS "+output+" bytes="+report.summary.totalSize);
        }
        [MenuItem("Wanxi/Flower shop/Prepare Scene")]
        public static void Prepare() {
            PlayerSettings.companyName="Group3";PlayerSettings.productName="Wanxi - Flower Shop";PlayerSettings.bundleVersion="0.2.0";
            PlayerSettings.defaultScreenWidth=1600;PlayerSettings.defaultScreenHeight=900;PlayerSettings.fullScreenMode=FullScreenMode.Windowed;
            PlayerSettings.resizableWindow=true;PlayerSettings.runInBackground=false;PlayerSettings.colorSpace=ColorSpace.Gamma;
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.Standalone,ScriptingImplementation.Mono2x);
            PlayerSettings.SetApiCompatibilityLevel(BuildTargetGroup.Standalone,ApiCompatibilityLevel.NET_Standard);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneWindows64,new[]{GraphicsDeviceType.Direct3D11});
            PlayerSettings.stripEngineCode=false;
            Directory.CreateDirectory("Assets/Scenes");
            var scene=EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects,NewSceneMode.Single);
            UnityEngine.Object.DestroyImmediate(UnityEngine.Object.FindObjectOfType<Light>()?.gameObject);
            var camera=UnityEngine.Object.FindObjectOfType<Camera>();camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=Color.white;
            new GameObject("Wanxi Flower Shop").AddComponent<FlowerShop>();
            EditorSceneManager.SaveScene(scene,"Assets/Scenes/FlowerShop.unity");
            EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene("Assets/Scenes/FlowerShop.unity",true)};
            AssetDatabase.SaveAssets();
        }
        static void ValidateInk() {
            const string path="Assets/Resources/Story/FlowerShop.ink";
            AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
            var setting=new SerializedObject(AssetImporter.GetAtPath(path));setting.FindProperty("compileAsMasterFileOverride").boolValue=true;setting.ApplyModifiedPropertiesWithoutUndo();
            ((AssetImporter)setting.targetObject).SaveAndReimport();
            var ink=AssetDatabase.LoadAssetAtPath<InkFile>(path);
            if(ink==null||!ink.isCompiled||ink.hasErrors)throw new Exception("FlowerShop.ink did not compile.");
            var story=new Ink.Runtime.Story(ink.storyJson);int count=0;bool joke=false;
            while(story.canContinue){string text=story.Continue();count++;joke|=text.Contains("We're a couple.");}
            if(!joke||count!=9)throw new Exception("Unexpected Ink sequence: "+count+" joke="+joke);
            var catalog=JsonUtility.FromJson<FlowerCatalog>(Resources.Load<TextAsset>("Flowers/catalog").text);
            foreach(var f in catalog.flowers)if(Resources.Load<Texture2D>("Flowers/"+f.id)==null)throw new Exception("Missing flower: "+f.id);
            Debug.Log("FLOWER_INK_PASS "+count+" story beats, 6 generated sprites");
        }
    }
}
