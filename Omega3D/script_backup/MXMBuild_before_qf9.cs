using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

// SESSION M2 step 2: one Animator Controller per MX with Idle/Walk/Run/Look/Attack/Scream.
public static class MXMBuild
{
    static readonly string[] MX = { "Aagar","Allas","Echo","Exceller","Hush","Kabob","Omega030","Omega090","Snickee","Sudden","Tick","Vellum","X" };
    static readonly string[] Slots = { "Idle","Walk","Run","Look","Attack","Scream" };

    static string ClipPath(string mx, string slot) { return "Assets/MXMortem/Resources/MixamoMX/" + mx + "/" + mx + "@" + mx + "_" + slot + ".fbx"; }
    static string CtrlPath(string mx) { return "Assets/MXMortem/Resources/MixamoMX/" + mx + "/" + mx + ".controller"; }
    static string BodyPath(string mx) { return "Assets/MXMortem/Resources/MixamoMX/" + mx + "/" + mx + "@" + mx + "_" + (mx == "Exceller" || mx == "Snickee" ? "Skin" : "Idle") + ".fbx"; }

    public static void BuildControllers()
    {
        var sb = new StringBuilder("M2 CONTROLLERS " + DateTime.Now.ToString("O") + "\n");
        foreach (var mx in MX)
        {
            var clips = new Dictionary<string, AnimationClip>();
            foreach (var s in Slots)
            {
                var cl = AssetDatabase.LoadAllAssetsAtPath(ClipPath(mx, s)).OfType<AnimationClip>()
                    .Where(c => !c.name.StartsWith("__preview")).OrderByDescending(c => c.length).FirstOrDefault();
                if (cl != null) clips[s] = cl;
            }
            if (clips.Count < 6) { sb.AppendLine(mx + "  MISSING CLIPS " + string.Join(",", Slots.Where(s => !clips.ContainsKey(s)))); continue; }

            AssetDatabase.DeleteAsset(CtrlPath(mx));
            var ctrl = AnimatorController.CreateAnimatorControllerAtPath(CtrlPath(mx));
            var sm = ctrl.layers[0].stateMachine;
            AnimatorState idle = null;
            foreach (var s in Slots)
            {
                var st = sm.AddState(s);
                st.motion = clips[s];
                st.writeDefaultValues = true;
                if (s == "Idle") idle = st;
            }
            sm.defaultState = idle;
            EditorUtility.SetDirty(ctrl);
            AssetDatabase.SaveAssets();
            sb.AppendLine(mx + "  controller ok  default=" + sm.defaultState.name + "  states=" + sm.states.Length);
        }
        sb.AppendLine("DONE " + DateTime.Now.ToString("O"));
        try { File.WriteAllText(Path.Combine(Directory.GetCurrentDirectory(), "Omega3D/m2_controllers.txt"), sb.ToString()); } catch { }
        Debug.Log("M2 CONTROLLERS\n" + sb);
    }
}
