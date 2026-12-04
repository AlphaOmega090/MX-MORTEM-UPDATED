// SESSION QF - imports the twenty Mixamo CS_* cutscene performances into the project as Humanoid clips,
// so MXCutAnim can retarget them onto any MX body at runtime. Run from the MX Mortem menu, or through the
// editor bridge with the command "cutimport".
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace MXMortem.EditorTools
{
    public static class MXCutImport
    {
        const string Dst = "Assets/MXMortem/Resources/MixamoMX/_Cutscene";

        [MenuItem("MX Mortem/Import Cutscene Clips")]
        public static void Run()
        {
            var sb = new StringBuilder("M2 CUTSCENE IMPORT " + DateTime.Now.ToString("O") + "\n");
            string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            string src = Path.Combine(home, "Downloads/MixamoCutscene");
            if (!Directory.Exists(src)) { sb.AppendLine("MISSING SOURCE " + src); Flush(sb); return; }
            Directory.CreateDirectory(Dst);
            int copied = 0;
            foreach (var f in Directory.GetFiles(src, "CS_*.fbx"))
            {
                string to = Path.Combine(Dst, Path.GetFileName(f));
                try { File.Copy(f, to, true); copied++; } catch (Exception e) { sb.AppendLine("COPY FAIL " + f + " " + e.Message); }
            }
            sb.AppendLine("copied=" + copied);
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            int ok = 0, bad = 0;
            foreach (var f in Directory.GetFiles(Path.GetFullPath(Dst), "*.fbx"))
            {
                string ap = "Assets" + f.Substring(Application.dataPath.Length).Replace('\\', '/');
                var mi = AssetImporter.GetAtPath(ap) as ModelImporter;
                if (mi == null) { sb.AppendLine("NO IMPORTER " + ap); bad++; continue; }
                mi.animationType = ModelImporterAnimationType.Human;
                mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                mi.animationCompression = ModelImporterAnimationCompression.Optimal;
                mi.importAnimation = true;
                mi.importBlendShapes = false;
                mi.materialImportMode = ModelImporterMaterialImportMode.None;
                mi.SaveAndReimport();
                var clips = AssetDatabase.LoadAllAssetsAtPath(ap);
                int n = 0;
                foreach (var o in clips) if (o is AnimationClip && !((AnimationClip)o).name.StartsWith("__preview")) n++;
                var avatar = mi.avatarSetup == ModelImporterAvatarSetup.CreateFromThisModel ? "own avatar" : "no avatar";
                if (n > 0) ok++; else bad++;
                sb.AppendLine(Path.GetFileName(ap) + "  clips=" + n + "  humanoid  " + avatar);
            }
            sb.AppendLine("READY " + ok + "  FAILED " + bad);
            Flush(sb);
            AssetDatabase.Refresh();
        }

        static void Flush(StringBuilder sb)
        {
            try { File.WriteAllText(Path.Combine(Directory.GetCurrentDirectory(), "Omega3D/m2_cutscene.txt"), sb.ToString()); } catch { }
            Debug.Log(sb.ToString());
        }
    }
}
