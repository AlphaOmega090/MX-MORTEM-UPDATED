// MX Mortem - platform build menu (new editor file; no gameplay code).
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class PlatformBuild
{
    const string Scene = "Assets/MXMortem/MXMortem.unity";

    [MenuItem("MX Mortem/Platform/Build WebGL")]
    public static void BuildWebGL()
    {
        Build(BuildTarget.WebGL, "Builds/WebGL", "WebGL");
    }

    [MenuItem("MX Mortem/Platform/Build Android")]
    public static void BuildAndroid()
    {
        Build(BuildTarget.Android, "Builds/Android/MXMortem.apk", "Android");
    }

    [MenuItem("MX Mortem/Platform/Export iOS Xcode")]
    public static void BuildIOS()
    {
        Build(BuildTarget.iOS, "Builds/iOS", "iOS");
    }

    [MenuItem("MX Mortem/Platform/Build Windows")]
    public static void BuildWindows()
    {
        Build(BuildTarget.StandaloneWindows64, "Builds/Windows/MXMortem.exe", "Windows");
    }

    public static void BuildWebGLBatch()
    {
        BuildWebGL();
    }

    static void Build(BuildTarget target, string output, string label)
    {
        var group = BuildPipeline.GetBuildTargetGroup(target);
        if (EditorUserBuildSettings.activeBuildTarget != target)
        {
            if (!EditorUserBuildSettings.SwitchActiveBuildTarget(group, target))
            {
                Debug.LogError("PLATFORMBUILD " + label + " could not switch active target");
                return;
            }
        }
        string dir = Path.GetDirectoryName(output);
        if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
        var options = new BuildPlayerOptions
        {
            scenes = new[] { Scene },
            locationPathName = output,
            target = target,
            options = BuildOptions.None
        };
        BuildReport report = BuildPipeline.BuildPlayer(options);
        Debug.Log("PLATFORMBUILD " + label + " result=" + report.summary.result +
                  " size=" + report.summary.totalSize + " errors=" + report.summary.totalErrors);
    }
}
