// Keep the legacy entry point and output folder with the same Android settings as CI.
public static class AndroidBuild
{
    public static void Build() => Evolution.Editor.PrototypeBuild.BuildApk("Builds/Android");
}
