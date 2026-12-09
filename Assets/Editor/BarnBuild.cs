using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace PlayBarn
{
    public static class BarnBuild
    {
        private const string ScenePath = "Assets/Scenes/PlayBarn.unity";
        private const string PipelinePath = "Assets/Rendering/BarnURP.asset";
        private const string BakeFlag = "PlayBarn.BakeStaticLighting";

        [InitializeOnLoadMethod]
        private static void Initialize()
        {
            EditorApplication.delayCall += Prepare;
            EditorApplication.update += TryBakeLighting;
        }

        [MenuItem("Play Barn/Bake Static Lighting")]
        public static void BakeStaticLighting()
        {
            Prepare();
            SessionState.SetBool(BakeFlag, true);
            EditorApplication.EnterPlaymode();
        }

        private static void TryBakeLighting()
        {
            if (!EditorApplication.isPlaying || !SessionState.GetBool(BakeFlag, false))
                return;

            var game = UnityEngine.Object.FindAnyObjectByType<BarnGame>();
            if (game == null || game.World == null)
                return;

            SessionState.EraseBool(BakeFlag);
            bool success = false;
            try
            {
                WriteLightingAtlas(game, 1);
                game.StartBarnArcade();
                WriteLightingAtlas(game, 2);
                Debug.Log("PLAY_BARN_LIGHT_BAKE_OK");
                success = true;
            }
            catch (Exception error)
            {
                Debug.LogException(error);
            }
            finally
            {
                if (Application.isBatchMode)
                    EditorApplication.Exit(success ? 0 : 1);
                else
                    EditorApplication.ExitPlaymode();
            }
        }

        private static void WriteLightingAtlas(BarnGame game, int layout)
        {
            Texture2D atlas = game.World.Pools.BakeAtlas(layout, true);
            string assetPath = "Assets/Resources/" + BakedPools.ResourcePath(layout) + ".png";
            Directory.CreateDirectory(Path.GetDirectoryName(assetPath));
            File.WriteAllBytes(assetPath, atlas.EncodeToPNG());
            UnityEngine.Object.Destroy(atlas);

            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(assetPath);
            importer.sRGBTexture = false;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Bilinear;
            importer.SaveAndReimport();
        }

        private static void Prepare()
        {
            var scene = AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath);
            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelinePath);
            if (scene == null || pipeline == null)
                throw new InvalidOperationException("The Play Barn scene or URP asset is missing.");

            EditorSceneManager.playModeStartScene = scene;
            if (GraphicsSettings.defaultRenderPipeline != pipeline)
                GraphicsSettings.defaultRenderPipeline = pipeline;
        }

        [MenuItem("Play Barn/Build Windows x64")]
        public static void Windows() => BuildWindows("Windows", BuildOptions.StrictMode);

        [MenuItem("Play Barn/Build Windows x64 Development")]
        public static void WindowsDevelopment() =>
            BuildWindows("WindowsDevelopment", BuildOptions.StrictMode | BuildOptions.Development);

        private static void BuildWindows(string folder, BuildOptions options)
        {
            Prepare();
            const string mascots = "Assets/Resources/BarnArcade/Mascots/";
            foreach (string model in new[] { "Barnaby.glb", "Pip.glb", "Hollow.glb", "Milo.glb", "Switch/Switch.glb", "Claw/Claw.fbx" })
            {
                if (AssetDatabase.LoadAssetAtPath<GameObject>(mascots + model) == null)
                    throw new InvalidOperationException("Mascot asset did not import: " + model);
            }
            foreach (string print in new[] { "BarnabyPoster", "ChildDrawing", "ArchiveFrame01" })
                if (AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/Art/" + print + ".png") == null)
                    throw new InvalidOperationException("Printed artwork did not import as a 2D texture: " + print);
            string output = Path.Combine("Builds", folder, "MilosPlayBarn.exe");
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = output,
                target = BuildTarget.StandaloneWindows64,
                options = options
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new InvalidOperationException("Windows build returned " + report.summary.result);
            Debug.Log("Windows player output: " + Path.GetFullPath(output));
        }

        public static void HeadlessSmoke()
        {
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-barnSmokeTest") < 0)
                throw new InvalidOperationException("Pass -barnSmokeTest when invoking HeadlessSmoke.");
            Prepare();
            EditorSceneManager.OpenScene(ScenePath);
            EditorApplication.EnterPlaymode();
        }
    }
}
