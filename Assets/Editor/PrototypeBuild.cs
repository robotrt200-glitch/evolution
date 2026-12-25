using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;

namespace Evolution.Editor
{
    public static class PrototypeBuild
    {
        public static void Build() => BuildApk(Environment.GetEnvironmentVariable("BUILD_PATH"));

        public static void BuildApk(string output)
        {
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
                throw new BuildFailedException("Select Android as the active build target.");

            EditorUserBuildSettings.buildAppBundle = false;
            EditorUserBuildSettings.exportAsGoogleAndroidProject = false;
            PlayerSettings.productName = "Evolution Experimental";
            PlayerSettings.bundleVersion = "1.0.0";
            PlayerSettings.Android.bundleVersionCode = 100;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.evolution.experimental");
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevel35;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64 | AndroidArchitecture.ARMv7;

            const string path = "Assets/Scenes/Prototype.unity";
            if (!File.Exists(path))
            {
                if (!AssetDatabase.IsValidFolder("Assets/Scenes"))
                    AssetDatabase.CreateFolder("Assets", "Scenes");
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                // Keep runtime primitives, colliders and their default material in stripped players.
                foreach (var type in new[] { UnityEngine.PrimitiveType.Plane, UnityEngine.PrimitiveType.Capsule, UnityEngine.PrimitiveType.Cube })
                {
                    var template = UnityEngine.GameObject.CreatePrimitive(type);
                    template.SetActive(false);
                }
                if (!EditorSceneManager.SaveScene(scene, path))
                    throw new BuildFailedException("Could not save " + path);
            }

            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(path, true) };
            if (string.IsNullOrWhiteSpace(output)) output = "build/Android";
            Directory.CreateDirectory(output);
            string apk = Path.Combine(output, "Evolution.apk");
            var report = BuildPipeline.BuildPlayer(new[] { path }, apk, BuildTarget.Android, BuildOptions.None);
            if (report.summary.result != BuildResult.Succeeded || !File.Exists(apk) || new FileInfo(apk).Length == 0)
                throw new BuildFailedException("APK build failed: " + report.summary.result + " at " + apk);
        }
    }
}
