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

    [MenuItem("MX Mortem/Platform/Build itch.io WebGL (Compact)")]
    public static void BuildItchWebGL()
    {
        ConfigureCompactWebGLTextures();
        var previousSubtarget = EditorUserBuildSettings.webGLBuildSubtarget;
        try
        {
            // ETC2 is supported by WebGL 2 / OpenGL ES 3 browsers on current desktop
            // and mobile devices. The WebGL loader falls back to in-build decompression
            // on static hosts such as itch.io, which do not set Content-Encoding.
            EditorUserBuildSettings.webGLBuildSubtarget = WebGLTextureSubtarget.ETC2;
            Build(BuildTarget.WebGL, "Builds/WebGL-Itch", "WebGL itch.io compact");
        }
        finally
        {
            EditorUserBuildSettings.webGLBuildSubtarget = previousSubtarget;
        }
    }

    static void ConfigureCompactWebGLTextures()
    {
        string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/MXMortem/Resources" });
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) continue;

            var settings = importer.GetPlatformTextureSettings("WebGL");
            if (settings.overridden && settings.maxTextureSize == 1024 &&
                settings.format == TextureImporterFormat.Automatic &&
                settings.textureCompression == TextureImporterCompression.Compressed &&
                settings.crunchedCompression && settings.compressionQuality == 50)
                continue;
            settings.name = "WebGL";
            settings.overridden = true;
            settings.maxTextureSize = 1024;
            settings.format = TextureImporterFormat.Automatic;
            settings.textureCompression = TextureImporterCompression.Compressed;
            settings.crunchedCompression = true;
            settings.compressionQuality = 50;
            importer.SetPlatformTextureSettings(settings);
            importer.SaveAndReimport();
        }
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

    public static void BuildItchWebGLBatch()
    {
        BuildItchWebGL();
    }

    [MenuItem("MX Mortem/Platform/Reimport Build Error Models and Clean WebGL")]
    public static void ReimportBuildErrorModelsAndCleanWebGL()
    {
        string[] paths =
        {
            "Assets/MXMortem/Resources/FinalMXModels/FINAL_090_MODEL.glb",
            "Assets/MXMortem/Resources/FinalMXModels/FINAL_Exceller_MODEL.glb",
            "Assets/MXMortem/Resources/FinalMXModels/FINAL_Omega_030_MODEL.glb",
            "Assets/MXMortem/Resources/FinalMXModels/FINAL_Snickee_MODEL.glb",
            "Assets/MXMortem/Resources/Omega/FinalModels/Pup_Gameplay_Static.glb",
            "Assets/MXMortem/Resources/Omega/FinalModels/Secbot_Gameplay_Static.glb"
        };
        foreach (string path in paths)
        {
            string absolutePath = Path.Combine(Application.dataPath, path.Substring("Assets/".Length));
            if (!File.Exists(absolutePath))
            {
                Debug.LogError("PLATFORMBUILD Model file not found for reimport: " + path);
                return;
            }
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
        }
        BuildItchWebGL();
    }

    static void Build(BuildTarget target, string output, string label, bool cleanBuildCache = false)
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
            options = cleanBuildCache ? BuildOptions.CleanBuildCache : BuildOptions.None
        };
        // Static hosts such as GitHub Pages and itch.io do not add Content-Encoding
        // for compressed .unityweb files. Keep Unity's in-build decompression fallback.
        bool oldFallback = PlayerSettings.WebGL.decompressionFallback;
        var oldFormat = PlayerSettings.WebGL.compressionFormat;
        bool oldStrip = PlayerSettings.stripEngineCode;
        if (target == BuildTarget.WebGL)
        {
            PlayerSettings.WebGL.decompressionFallback = true;
            // Brotli keeps the uploaded browser package smaller; the fallback loader
            // handles it when the static host does not provide Content-Encoding.
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Brotli;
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
