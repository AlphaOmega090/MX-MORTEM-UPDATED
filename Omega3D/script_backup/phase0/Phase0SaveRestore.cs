#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

namespace MXMortem.EditorTools
{
    // Phase 0 only: restore the pre-run save through Unity's live PlayerPrefs cache,
    // flush it to disk, and log the in-process equality check. Removed after use.
    [InitializeOnLoad]
    public static class Phase0SaveRestore
    {
        static readonly string Cmd = Path.Combine(Directory.GetCurrentDirectory(), "Omega3D", "restore_save.txt");

        static Phase0SaveRestore() { EditorApplication.update -= Tick; EditorApplication.update += Tick; }

        static void Tick()
        {
            if (!File.Exists(Cmd)) return;
            string json;
            try { json = File.ReadAllText(Cmd); File.Delete(Cmd); }
            catch { return; }

            PlayerPrefs.SetString("mx_save", json);
            PlayerPrefs.Save();
            string back = PlayerPrefs.GetString("mx_save", "");
            Debug.Log("PHASE0SAVE set len=" + json.Length + " backLen=" + back.Length +
                      " equal=" + (back == json));
        }
    }
}
#endif
