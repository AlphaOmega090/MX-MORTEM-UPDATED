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

    [MenuItem("MX Mortem/Platform/Build Windows x64")]
    public static void BuildWindows()
    {
        Build(BuildTarget.StandaloneWindows64, "Builds/Windows/MX Mortem.exe", "Windows x64");
    }

    [MenuItem("MX Mortem/Platform/Build Linux x64")]
    public static void BuildLinux()
    {
        Build(BuildTarget.StandaloneLinux64, "Builds/Linux/MX Mortem.x86_64", "Linux x64");
    }

    [MenuItem("MX Mortem/Platform/Build macOS")]
    public static void BuildMacOS()
    {
        Build(BuildTarget.StandaloneOSX, "Builds/macOS/MX Mortem.app", "macOS");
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
        // Static hosts such as GitHub Pages and itch.io do not add Content-Encoding
        // for the compressed .unityweb files. Unity's loader then needs its in-build
        // decompression fallback (the current build uses gzip for a much faster build).
        bool oldFallback = PlayerSettings.WebGL.decompressionFallback;
        var oldFormat = PlayerSettings.WebGL.compressionFormat;
        bool oldStrip = PlayerSettings.stripEngineCode;
        if (target == BuildTarget.WebGL)
        {
            PlayerSettings.WebGL.decompressionFallback = true;
            // Gzip builds much faster than Brotli; the fallback loader reads either marker.
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            // WebGL IL2CPP strips engine classes that are only reached through serialized
            // scenes or runtime primitive creation. That removed SphereCollider and
            // CapsuleCollider from the player, so level geometry and characters could not
            // be built. Keep the engine modules in the browser build.
            PlayerSettings.stripEngineCode = false;
        }
        try
        {
            BuildReport report = BuildPipeline.BuildPlayer(options);
            Debug.Log("PLATFORMBUILD " + label + " result=" + report.summary.result +
                      " size=" + report.summary.totalSize + " errors=" + report.summary.totalErrors);
        }
        finally
        {
            PlayerSettings.stripEngineCode = oldStrip;
            if (target == BuildTarget.WebGL)
            {
                PlayerSettings.WebGL.decompressionFallback = oldFallback;
                PlayerSettings.WebGL.compressionFormat = oldFormat;
            }
        }
    }
}
