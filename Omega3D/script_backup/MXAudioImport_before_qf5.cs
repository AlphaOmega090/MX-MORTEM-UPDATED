// SESSION QF2 - import settings for the recorded audio. Editor-only: it runs once after the files are
// copied and again whenever the folder is re-imported, so the shipped settings cannot drift.
//   * music, ambience and Omega's LMS are STREAMING (they are minutes long; WebGL cannot hold them)
//   * everything else is Decompress On Load at Vorbis ~0.5 (short, needs to fire instantly)
#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

namespace MXMortem.EditorTools
{
    public static class MXAudioImport
    {
        [MenuItem("Tools/MX Audio Import Settings")]
        public static void Apply()
        {
            string root = Path.Combine(Application.dataPath, "MXMortem/Resources/Sounds");
            if (!Directory.Exists(root)) { Debug.Log("MXAUDIOIMPORT no Sounds folder"); return; }
            int n = 0, stream = 0;
            foreach (var f in Directory.GetFiles(root, "*.*", SearchOption.AllDirectories))
            {
                string ext = Path.GetExtension(f).ToLowerInvariant();
                if (ext != ".wav" && ext != ".ogg" && ext != ".mp3" && ext != ".aiff" && ext != ".flac") continue;
                string ap = "Assets" + f.Substring(Application.dataPath.Length).Replace('\\', '/');
                var ai = AssetImporter.GetAtPath(ap) as AudioImporter;
                if (ai == null) continue;
                bool longBed = ap.Contains("/chase/") || ap.Contains("/amb/") || ap.Contains("/lms/") || ap.Contains("/birthday/");
                var s = ai.defaultSampleSettings;
                s.loadType = longBed ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
                s.compressionFormat = AudioCompressionFormat.Vorbis;
                s.quality = longBed ? 0.7f : 0.5f;
                ai.defaultSampleSettings = s;
                ai.forceToMono = !longBed;
                ai.loadInBackground = longBed;
                var ser = new SerializedObject(ai);
                var mono = ser.FindProperty("m_ForceToMono");
                if (mono != null) mono.boolValue = !longBed;
                ser.ApplyModifiedProperties();
                ai.SaveAndReimport();
                n++; if (longBed) stream++;
            }
            Debug.Log("MXAUDIOIMPORT set " + n + " clips (" + stream + " streaming)");
        }

        // once, after the first import of the folder
        [InitializeOnLoadMethod]
        static void Once()
        {
            if (EditorPrefs.GetBool("mx_audio_imported_qf2", false)) return;
            EditorPrefs.SetBool("mx_audio_imported_qf2", true);
            EditorApplication.delayCall += () => { try { Apply(); } catch { } };
        }
    }
}
#endif
