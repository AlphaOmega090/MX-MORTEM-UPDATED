// SESSION QF11 - import the owner's 22 Mixamo clips as Humanoid performances.
// Triggered from Omega3D/test_command.txt with "qf11clips" (AutoTestBridge), or from the menu.
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace MXMortem.EditorTools
{
    public static class QF11ClipImport
    {
        const string Root = "Assets/MXMortem/Resources/MixamoClips";

        static readonly string[] Loops =
        {
            "Sneak Walk", "Zombie Running", "Crying", "Crouch Idle 02 Looking Around"
        };

        [MenuItem("MX Mortem/QF11 Import Mixamo Clips")]
        public static void Run()
        {
            var sb = new StringBuilder();
            sb.AppendLine("QF11 CLIP IMPORT " + DateTime.Now.ToString("O"));
            AssetDatabase.Refresh();
            if (!Directory.Exists(Root))
            {
                sb.AppendLine("MISSING FOLDER " + Root);
                Write(sb);
                return;
            }

            var files = Directory.GetFiles(Root, "*.fbx");
            Array.Sort(files, StringComparer.OrdinalIgnoreCase);
            int ok = 0, failed = 0;
            foreach (var file in files)
            {
                string ap = file.Replace('\\', '/');
                int ai = ap.IndexOf("Assets/", StringComparison.Ordinal);
                if (ai > 0) ap = ap.Substring(ai);
                string name = Path.GetFileNameWithoutExtension(file);
                var mi = AssetImporter.GetAtPath(ap) as ModelImporter;
                if (mi == null)
                {
                    AssetDatabase.ImportAsset(ap, ImportAssetOptions.ForceUpdate);
                    mi = AssetImporter.GetAtPath(ap) as ModelImporter;
                }
                if (mi == null) { sb.AppendLine(name + "  NO MODELIMPORTER"); failed++; continue; }
                mi.animationType = ModelImporterAnimationType.Human;
                mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                mi.importAnimation = true;
                mi.importBlendShapes = true;
                mi.animationCompression = ModelImporterAnimationCompression.Optimal;
                mi.SaveAndReimport();
                ok++;
            }

            // second pass: loop state is per clip, and it only exists after the first import
            foreach (var file in files)
            {
                string ap = file.Replace('\\', '/');
                int ai = ap.IndexOf("Assets/", StringComparison.Ordinal);
                if (ai > 0) ap = ap.Substring(ai);
                string name = Path.GetFileNameWithoutExtension(file);
                var mi = AssetImporter.GetAtPath(ap) as ModelImporter;
                if (mi == null) continue;
                var clips = mi.defaultClipAnimations;
                if (clips == null || clips.Length == 0) continue;
                bool loop = Array.IndexOf(Loops, name) >= 0;
                foreach (var c in clips) c.loopTime = loop;
                mi.clipAnimations = clips;
                mi.SaveAndReimport();
            }

            // report what Unity actually built
            var avatarCheck = new Dictionary<string, string>();
            foreach (var file in files)
            {
                string ap = file.Replace('\\', '/');
                int ai = ap.IndexOf("Assets/", StringComparison.Ordinal);
                if (ai > 0) ap = ap.Substring(ai);
                string name = Path.GetFileNameWithoutExtension(file);
                Avatar av = null;
                AnimationClip clip = null;
                foreach (var o in AssetDatabase.LoadAllAssetsAtPath(ap))
                {
                    if (av == null && o is Avatar) av = (Avatar)o;
                    if (clip == null && o is AnimationClip && !((AnimationClip)o).name.StartsWith("__preview")) clip = (AnimationClip)o;
                }
                string state = av == null ? "NO-AVATAR" : av.isHuman ? (av.isValid ? "VALID" : "INVALID") : "NOT-HUMAN";
                avatarCheck[name] = state;
                sb.AppendLine(name.PadRight(36) + " avatar=" + state.PadRight(10) +
                              " clip=" + (clip == null ? "MISSING" : clip.length.ToString("0.00") + "s") +
                              " loop=" + (Array.IndexOf(Loops, name) >= 0 ? "YES" : "no") +
                              " bones=" + (clip == null ? 0 : clip.legacy ? 0 : 1));
            }
            sb.AppendLine("DONE ok=" + ok + " failed=" + failed + " loops=" + string.Join(",", Loops));
            Write(sb);
        }

        static void Write(StringBuilder sb)
        {
            try
            {
                File.WriteAllText(Path.Combine(Directory.GetCurrentDirectory(), "Omega3D/qf11_clip_import.txt"), sb.ToString());
            }
            catch { }
            Debug.Log(sb.ToString());
        }
    }
}
