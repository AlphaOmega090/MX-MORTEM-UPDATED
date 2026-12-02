using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

// SESSION M2 step 1: bring the Mixamo rigs in as Humanoid, one avatar per MX taken from its
// skinned file, and the six slot clips copied onto that avatar.
public static class MXMMixamo
{
    static readonly string[] MX = { "Aagar","Allas","Echo","Exceller","Hush","Kabob","Omega030","Omega090","Snickee","Sudden","Tick","Vellum","X" };
    static readonly string[] Slots = { "Idle","Walk","Run","Look","Attack","Scream" };
    const string Root = "Assets/MXMortem/Resources/MixamoMX";

    public static string PathFor(string mx, string slot) { return Root + "/" + mx + "/" + mx + "@" + mx + "_" + slot + ".fbx"; }
    public static string BodySlot(string mx) { return (mx == "Exceller" || mx == "Snickee" || mx == "Vellum") ? "Skin" : "Idle"; }

    public static void SetupAll()
    {
        var sb = new StringBuilder();
        sb.AppendLine("M2 IMPORT " + DateTime.Now.ToString("O"));
        AssetDatabase.Refresh();

        // pass 1: the skinned file owns the avatar (CreateFromThisModel). Its own clip loops too.
        foreach (var mx in MX)
        {
            string bp = PathFor(mx, BodySlot(mx));
            if (!File.Exists(bp)) { sb.AppendLine(mx + "  MISSING BODY " + bp); continue; }
            var mi = AssetImporter.GetAtPath(bp) as ModelImporter;
            if (mi == null) { AssetDatabase.ImportAsset(bp, ImportAssetOptions.ForceUpdate); mi = AssetImporter.GetAtPath(bp) as ModelImporter; }
            mi.animationType = ModelImporterAnimationType.Human;
            mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            mi.importAnimation = true;
            mi.importBlendShapes = true;
            mi.animationCompression = ModelImporterAnimationCompression.Optimal;
            mi.SaveAndReimport();
        }

        // pass 2: the slot clips copy that avatar. The body file is not touched again here, or the
        // avatar it just built would be replaced by a copy of itself.
        foreach (var mx in MX)
        {
            string bp = PathFor(mx, BodySlot(mx));
            Avatar body = AssetDatabase.LoadAllAssetsAtPath(bp).OfType<Avatar>().FirstOrDefault();
            foreach (var slot in Slots)
            {
                string p = PathFor(mx, slot);
                if (!File.Exists(p)) { sb.AppendLine(mx + "/" + slot + "  MISSING"); continue; }
                if (p == bp) continue;
                var mi = AssetImporter.GetAtPath(p) as ModelImporter;
                if (mi == null) { AssetDatabase.ImportAsset(p, ImportAssetOptions.ForceUpdate); mi = AssetImporter.GetAtPath(p) as ModelImporter; }
                mi.animationType = ModelImporterAnimationType.Human;
                // each clip file keeps its own Humanoid avatar: the clips end up in muscle space, which
                // any humanoid body can play, so the Exceller/Snickee Skin mesh still drives them
                mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                mi.importAnimation = true;
                mi.animationCompression = ModelImporterAnimationCompression.Optimal;
                mi.SaveAndReimport();
            }
        }

        // pass 3: loop the four looping slots, now that the clips actually exist
        foreach (var mx in MX)
            foreach (var slot in new[] { "Idle", "Walk", "Run", "Look" })
            {
                string p = PathFor(mx, slot);
                var mi = AssetImporter.GetAtPath(p) as ModelImporter;
                if (mi == null) continue;
                var clips = mi.defaultClipAnimations;
                if (clips == null || clips.Length == 0) { sb.AppendLine("no clips to loop: " + mx + "/" + slot); continue; }
                foreach (var c in clips) c.loopTime = true;
                mi.clipAnimations = clips;
                mi.SaveAndReimport();
            }

        // report what actually landed
        foreach (var mx in MX)
        {
            string bp = PathFor(mx, BodySlot(mx));
            Avatar av = AssetDatabase.LoadAllAssetsAtPath(bp).OfType<Avatar>().FirstOrDefault();
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(bp);
            var smr = prefab != null ? prefab.GetComponentsInChildren<SkinnedMeshRenderer>(true) : new SkinnedMeshRenderer[0];
            float h = 0f;
            if (smr.Length > 0 && smr[0].sharedMesh != null) h = smr[0].sharedMesh.bounds.size.y;
            int bones = prefab != null ? prefab.GetComponentsInChildren<Transform>(true).Count(t => t.name.StartsWith("mixamorig")) : 0;
            sb.AppendLine(mx + "  avatar=" + (av == null ? "NULL" : (av.isHuman ? (av.isValid ? "VALID" : "INVALID") : "NOT-HUMAN"))
                          + "  skins=" + smr.Length + "  meshH=" + h.ToString("F2") + "  mixamorig=" + bones
                          + "  clips=" + string.Join(",", Slots.Select(s =>
                          {
                              var cl = AssetDatabase.LoadAllAssetsAtPath(PathFor(mx, s)).OfType<AnimationClip>().Where(c => !c.name.StartsWith("__preview")).ToArray();
                              return s + ":" + cl.Length + "/" + (cl.Length > 0 ? cl[0].length.ToString("F1") : "-");
                          })));
        }
        sb.AppendLine("DONE " + DateTime.Now.ToString("O"));
        try { System.IO.File.WriteAllText(Path.Combine(Directory.GetCurrentDirectory(), "Omega3D/m2_import.txt"), sb.ToString()); } catch { }
        Debug.Log("M2 IMPORT finished\n" + sb);
    }
}
