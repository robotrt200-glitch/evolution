using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEditor.Build.Reporting;
public static class AndroidBuild
{
    public static void Build()
    {
        System.IO.Directory.CreateDirectory("Assets/Scenes");
        const string scenePath = "Assets/Scenes/Prototype.unity";
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        EditorSceneManager.SaveScene(scene, scenePath);
        PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.robotrt.evolution");
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
        PlayerSettings.bundleVersion = "0.0.1";
        EditorUserBuildSettings.buildAppBundle = false;
        System.IO.Directory.CreateDirectory("Builds/Android");
        var report = BuildPipeline.BuildPlayer(new[] {scenePath}, "Builds/Android/Evolution.apk", BuildTarget.Android, BuildOptions.None);
        if (report.summary.result != BuildResult.Succeeded) throw new System.Exception("Android build failed: " + report.summary.result);
    }
}
