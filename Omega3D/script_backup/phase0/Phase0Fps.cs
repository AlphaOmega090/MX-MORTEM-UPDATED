#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

namespace MXMortem.EditorTools
{
    // Phase 0 baseline only: temporary editor-side FPS sampler. Reads Omega3D/fps_sample.txt
    // (a room name), samples unique rendered game frames for 3 real seconds, logs PHASE0FPS,
    // then stops. No gameplay code or runtime object is touched; removed from Assets after use.
    [InitializeOnLoad]
    public static class Phase0Fps
    {
        static readonly string Cmd = Path.Combine(Directory.GetCurrentDirectory(), "Omega3D", "fps_sample.txt");
        static bool sampling;
        static string room = "";
        static int frames, lastFrame;
        static float min, max, start;

        static Phase0Fps() { EditorApplication.update -= Tick; EditorApplication.update += Tick; }

        static void Tick()
        {
            if (!EditorApplication.isPlaying || MXMortem.Game.I == null) return;
            if (!sampling && File.Exists(Cmd))
            {
                try { room = File.ReadAllText(Cmd).Trim(); File.Delete(Cmd); } catch { return; }
                sampling = true; frames = 0; lastFrame = -1; min = 999f; max = 0f;
                start = Time.realtimeSinceStartup;
                Debug.Log("PHASE0FPS start room=" + room);
            }
            if (!sampling) return;

            int fc = Time.frameCount;
            if (fc == lastFrame) return; // count each rendered game frame exactly once
            lastFrame = fc;

            float dt = Time.unscaledDeltaTime;
            if (dt <= 0f) return;
            frames++;
            if (dt < min) min = dt;
            if (dt > max) max = dt;

            float elapsed = Time.realtimeSinceStartup - start;
            if (elapsed >= 3f)
            {
                float avg = frames / Mathf.Max(elapsed, 0.0001f);
                Debug.Log("PHASE0FPS room=" + room + " frames=" + frames +
                          " avg=" + avg.ToString("0.0") +
                          " low=" + (1f / Mathf.Max(max, 0.0001f)).ToString("0.0") +
                          " high=" + (1f / Mathf.Max(min, 0.0001f)).ToString("0.0") +
                          " elapsed=" + elapsed.ToString("0.00"));
                sampling = false;
            }
        }
    }
}
#endif
