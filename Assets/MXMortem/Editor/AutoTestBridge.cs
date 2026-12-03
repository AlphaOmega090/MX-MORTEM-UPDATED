// Editor-only development helper: lets an external script trigger the built-in MX Tour / playtest
// or a WebGL build without closing the open editor. Never compiled into a player build.
#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace MXMortem.EditorTools
{
    [InitializeOnLoad]
    public static class AutoTestBridge
    {
        static double nextTick;
        static string lastCommand = "";
        static bool wasPlaying;

        static string Root { get { return Path.Combine(Directory.GetCurrentDirectory(), "Omega3D"); } }
        static string FileIn(string name) { return Path.Combine(Root, name); }

        static AutoTestBridge()
        {
            EditorApplication.update += Tick;
            try { System.IO.File.WriteAllText(FileIn("bridge_ready.txt"), DateTime.Now.ToString("O")); } catch { }
        }

        static void Tick()
        {
            double now = EditorApplication.timeSinceStartup;
            if (now < nextTick) return;
            nextTick = now + 0.25;

            string stopFile = FileIn("stop_play.txt");
            if (System.IO.File.Exists(stopFile))
            {
                try { System.IO.File.Delete(stopFile); } catch { }
                if (EditorApplication.isPlaying) { EditorApplication.isPlaying = false; return; }
            }
            if (EditorApplication.isPlayingOrWillChangePlaymode) wasPlaying = true;
            else if (wasPlaying && !EditorApplication.isPlaying)
            {
                wasPlaying = false;
                try { System.IO.File.WriteAllText(FileIn("test_done.txt"), DateTime.Now.ToString("O")); } catch { }
            }

            string cmdFile = FileIn("test_command.txt");
            if (!System.IO.File.Exists(cmdFile)) return;
            string cmd;
            try { cmd = System.IO.File.ReadAllText(cmdFile).Trim(); } catch { return; }
            if (cmd.Length == 0 || cmd == lastCommand) return;
            lastCommand = cmd;
            try { System.IO.File.Delete(cmdFile); } catch { }

            if (cmd == "stop") { EditorApplication.isPlaying = false; return; }
            if (cmd == "buildwebgl")
            {
                if (EditorApplication.isPlaying) return;
                try
                {
                    string outDir = Path.Combine(Directory.GetCurrentDirectory(), "Builds", "WebGL");
                    Directory.CreateDirectory(outDir);
                    var opts = new BuildPlayerOptions
                    {
                        scenes = new[] { "Assets/Scenes/SampleScene.unity" },
                        locationPathName = outDir,
                        target = BuildTarget.WebGL,
                        options = BuildOptions.None
                    };
                    BuildReport rep = BuildPipeline.BuildPlayer(opts);
                    string res = "result=" + rep.summary.result
                               + " errors=" + rep.summary.totalErrors
                               + " warnings=" + rep.summary.totalWarnings
                               + " size=" + rep.summary.totalSize
                               + " time=" + rep.summary.totalTime
                               + " @ " + DateTime.Now.ToString("O");
                    System.IO.File.WriteAllText(FileIn("webgl_build_result.txt"), res);
                }
                catch (Exception e)
                {
                    System.IO.File.WriteAllText(FileIn("webgl_build_result.txt"), "EXCEPTION " + e);
                }
                return;
            }
            if (cmd == "m2ctrl")
            {
                if (EditorApplication.isPlaying) return;
                MXMBuild.BuildControllers();
                return;
            }
            if (cmd == "m2import")
            {
                if (EditorApplication.isPlaying) return;
                MXMMixamo.SetupAll();
                return;
            }
            if (cmd == "vskin")
            {
                // SESSION QF5: Vellum's new body (boots modelled separately) comes in exactly like the
                // Exceller/Snickee Skin files: Humanoid, an avatar built from this model, clips kept.
                if (EditorApplication.isPlaying) return;
                string bp = "Assets/MXMortem/Resources/MixamoMX/Vellum/Vellum@Vellum_Skin.fbx";
                var mi = AssetImporter.GetAtPath(bp) as ModelImporter;
                if (mi == null) AssetDatabase.ImportAsset(bp, ImportAssetOptions.ForceUpdate);
                mi = AssetImporter.GetAtPath(bp) as ModelImporter;
                if (mi != null)
                {
                    mi.animationType = ModelImporterAnimationType.Human;
                    mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                    mi.importAnimation = true;
                    mi.importBlendShapes = true;
                    mi.animationCompression = ModelImporterAnimationCompression.Optimal;
                    mi.SaveAndReimport();
                }
                var av = AssetDatabase.LoadAllAssetsAtPath(bp);
                int avs = 0; foreach (var a in av) if (a is Avatar) avs++;
                System.IO.File.WriteAllText(FileIn("vskin_result.txt"), "Vellum_Skin imported, avatars=" + avs + " @ " + System.DateTime.Now.ToString("O"));
                AssetDatabase.Refresh();
                return;
            }
            if (cmd == "cutimport")
            {
                if (EditorApplication.isPlaying) return;
                MXMortem.EditorTools.MXCutImport.Run();
                return;
            }
            if (cmd == "qf11clips")
            {
                // SESSION QF11: the owner's 22 downloaded Mixamo performances, Humanoid + loop flags.
                if (EditorApplication.isPlaying) return;
                MXMortem.EditorTools.QF11ClipImport.Run();
                return;
            }
            if (cmd == "vimport")
            {
                // SESSION QF4: the owner's voice lines are final as recorded - Vorbis ~0.6 quality, decompressed
                // on load for the short lines and streamed for intro_vo and the five tape recordings.
                if (EditorApplication.isPlaying) return;
                string dir = Path.Combine(Application.dataPath, "MXMortem/Resources/Voice");
                int n = 0, streamed = 0;
                try
                {
                    foreach (var f in Directory.GetFiles(dir, "*.wav"))
                    {
                        string ap = "Assets" + f.Substring(Application.dataPath.Length).Replace('\\', '/');
                        var ai = AssetImporter.GetAtPath(ap) as AudioImporter;
                        if (ai == null) continue;
                        string nm = Path.GetFileNameWithoutExtension(f).ToLowerInvariant();
                        bool longLine = nm == "intro_vo" || nm.StartsWith("tape_");
                        var st = ai.defaultSampleSettings;
                        st.compressionFormat = AudioCompressionFormat.Vorbis;
                        st.quality = 0.6f;
                        st.loadType = longLine ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
                        ai.defaultSampleSettings = st;
                        ai.forceToMono = true;
                        ai.loadInBackground = longLine;
                        ai.SaveAndReimport();
                        n++;
                        if (longLine) streamed++;
                    }
                    System.IO.File.WriteAllText(FileIn("voice_import_result.txt"), n + " lines, " + streamed + " streamed, " + (n - streamed) + " decompressed @ " + DateTime.Now.ToString("O"));
                }
                catch (Exception e)
                {
                    System.IO.File.WriteAllText(FileIn("voice_import_result.txt"), "EXCEPTION " + e.Message);
                }
                AssetDatabase.Refresh();
                return;
            }
            if (cmd == "reimportposters")
            {
                // pull the poster jpgs through the importer again so their metas pick up the 1024 cap
                string dir = Path.Combine(Application.dataPath, "MXMortem/Resources/Posters");
                int n = 0;
                foreach (var f in Directory.GetFiles(dir, "*.jpg", SearchOption.AllDirectories))
                {
                    string ap = "Assets" + f.Substring(Application.dataPath.Length).Replace('\\', '/');
                    AssetDatabase.ImportAsset(ap, ImportAssetOptions.ForceUpdate);
                    n++;
                }
                AssetDatabase.Refresh();
                try { System.IO.File.WriteAllText(FileIn("reimport_result.txt"), n + " @ " + DateTime.Now.ToString("O")); } catch { }
                return;
            }
            string only = cmd == "tour" ? "" : cmd;
            try
            {
                System.IO.File.WriteAllText(FileIn("tour_only.txt"), only);
                System.IO.File.WriteAllText(FileIn("test_ack.txt"), cmd + " @ " + DateTime.Now.ToString("O"));
            }
            catch { }
            PlayerPrefs.SetInt("mx_tour", 1);
            PlayerPrefs.SetString("mx_tour_only", only);
            PlayerPrefs.Save();
            if (!EditorApplication.isPlaying) EditorApplication.isPlaying = true;
        }
    }
}
#endif
