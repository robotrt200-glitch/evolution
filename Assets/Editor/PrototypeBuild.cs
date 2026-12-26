using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;

namespace Evolution.Editor
{
    public static class PrototypeBuild
    {
        const string Output = "build/WebGL";
        static string Payload(string suffix)
        {
            var files = Directory.GetFiles(Path.Combine(Output, "Build"), "*" + suffix);
            if (files.Length != 1 || new FileInfo(files[0]).Length == 0)
                throw new BuildFailedException("Expected one WebGL file ending in " + suffix);
            return "Build/" + Path.GetFileName(files[0]);
        }

        [MenuItem("Evolution/Собрать HTML5")]
        public static void Build()
        {
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.WebGL)
                throw new BuildFailedException("Switch to WebGL before building.");

            PlayerSettings.productName = "Evolution";
            PlayerSettings.bundleVersion = "1.2.0";
            PlayerSettings.runInBackground = false;
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
            PlayerSettings.WebGL.decompressionFallback = false;

            const string path = "Assets/Scenes/Prototype.unity";
            if (!File.Exists(path))
            {
                if (!AssetDatabase.IsValidFolder("Assets/Scenes"))
                    AssetDatabase.CreateFolder("Assets", "Scenes");
                // Unity starts CI with an untitled scene. Preserve open scenes in the editor.
                var mode = UnityEngine.Application.isBatchMode ? NewSceneMode.Single : NewSceneMode.Additive;
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, mode);
                if (!EditorSceneManager.SaveScene(scene, path))
                    throw new BuildFailedException("Cannot save " + path);
                if (mode == NewSceneMode.Additive)
                    EditorSceneManager.CloseScene(scene, true);
            }
            Directory.CreateDirectory(Output);
            var report = BuildPipeline.BuildPlayer(new[] { path }, Output, BuildTarget.WebGL, BuildOptions.None);
            if (report.summary.result != BuildResult.Succeeded)
                throw new BuildFailedException("WebGL build failed: " + report.summary.result);

            string html = File.ReadAllText("Web/index.html")
                .Replace("@LOADER@", Payload(".loader.js"))
                .Replace("@FRAMEWORK@", Payload(".framework.js"))
                .Replace("@DATA@", Payload(".data"))
                .Replace("@CODE@", Payload(".wasm"))
                .Replace("@VERSION@", PlayerSettings.bundleVersion);
            File.WriteAllText(Path.Combine(Output, "index.html"), html);
        }
    }
}
