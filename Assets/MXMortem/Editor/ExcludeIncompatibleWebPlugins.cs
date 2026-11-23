// Unity 6.6's Emscripten toolchain cannot link the prebuilt App UI TextMate library:
// wasm-ld reports undefined _embind_register_class / _emval_* symbols in bindings.cpp.o.
// com.unity.ai.inference pulls in com.unity.dt.app-ui, so the plugin is present even though
// MX Mortem never uses App UI code-block highlighting. Exclude just that library from Web builds.
#if UNITY_EDITOR
using UnityEditor;

namespace MXMortem.EditorTools
{
    [InitializeOnLoad]
    public static class ExcludeIncompatibleWebPlugins
    {
        const string Library = "libAppUITextMateLib.a";

        static ExcludeIncompatibleWebPlugins()
        {
            EditorApplication.delayCall += Apply;
        }

        static void Apply()
        {
            // Unity 6.6 generates embind bindings for App UI but does not pass --bind to emcc,
            // leaving _embind_register_class / _emval_* undefined at link time. Link the runtime.
            string args = PlayerSettings.WebGL.emscriptenArgs ?? "";
            if (!args.Contains("--bind"))
            {
                PlayerSettings.WebGL.emscriptenArgs = string.IsNullOrEmpty(args) ? "--bind" : args + " --bind";
                AssetDatabase.SaveAssets();
                UnityEngine.Debug.Log("[MX WebGL] Added --bind to Emscripten args");
            }

            foreach (PluginImporter plugin in PluginImporter.GetAllImporters())
            {
                if (plugin == null || !plugin.assetPath.EndsWith(Library)) continue;
                // Only affects Web builds; the library stays available in the editor and other targets.
                plugin.SetIncludeInBuildDelegate(path =>
                    EditorUserBuildSettings.activeBuildTarget != BuildTarget.WebGL);
            }
        }
    }
}
#endif
