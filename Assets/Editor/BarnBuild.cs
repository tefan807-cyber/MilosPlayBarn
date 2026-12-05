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

        [InitializeOnLoadMethod]
        private static void Initialize() => EditorApplication.delayCall += Prepare;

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
        public static void Windows()
        {
            Prepare();
            const string output = "Builds/Windows/MilosPlayBarn.exe";
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = output,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.StrictMode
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
