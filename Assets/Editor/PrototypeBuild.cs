using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using System.IO;

namespace Evolution.Editor
{
    public sealed class PrototypeBuild : IPreprocessBuildWithReport
    {
        public int callbackOrder => 0;
        public void OnPreprocessBuild(BuildReport report)
        {
            PlayerSettings.productName = "Evolution";
            PlayerSettings.bundleVersion = "0.1.0";
            PlayerSettings.Android.bundleVersionCode = 10;
            PlayerSettings.defaultInterfaceOrientation = UnityEditor.UIOrientation.LandscapeLeft;
            PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android, "com.evolution.prototype");
        }

        public static void Build()
        {
            Directory.CreateDirectory("Assets/Scenes");
            const string path = "Assets/Scenes/Prototype.unity";
            if (!File.Exists(path))
            {
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                EditorSceneManager.SaveScene(scene, path);
            }
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(path, true) };
            var output = Environment.GetEnvironmentVariable("BUILD_PATH");
            if (string.IsNullOrEmpty(output)) output = "build/Android";
            Directory.CreateDirectory(output);
            var report = BuildPipeline.BuildPlayer(new[] { path }, Path.Combine(output, "Evolution.apk"), BuildTarget.Android, BuildOptions.None);
            if (report.summary.result != BuildResult.Succeeded)
                throw new BuildFailedException("Android build failed: " + report.summary.result);
        }
    }
}
