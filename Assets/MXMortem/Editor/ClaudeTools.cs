// Editor-only helper for remote checks: mirrors the Unity console into Omega3D/claude_log.txt and
// runs small commands from Omega3D/claude_cmd.txt. Never compiled into a player build.
#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace MXMortem.EditorTools
{
    [InitializeOnLoad]
    public static class ClaudeTools
    {
        static string Root { get { return Path.Combine(Directory.GetCurrentDirectory(), "Omega3D"); } }
        static string LogPath { get { return Path.Combine(Root, "claude_log.txt"); } }
        static string CmdPath { get { return Path.Combine(Root, "claude_cmd.txt"); } }
        static double nextTick;

        // a pending "newgame" run: shots at these seconds after the New Game starts
        static bool wantNewGame;
        static double ngStart = -1; static float ngGame0;
        static List<float> shotTimes = new List<float>();
        static string shotPrefix = "ng";
        static float stopAfter = 0f; static bool skipToPlay; static float wantPitch = -999f; static List<string> scareQueue = new List<string>(); static float scareAt = -1f; static string scareKind; static int lastShotFrame = -1;

        static ClaudeTools()
        {
            Application.logMessageReceivedThreaded -= OnLog;
            Application.logMessageReceivedThreaded += OnLog;
            EditorApplication.update -= Tick;
            EditorApplication.update += Tick;
            Write("CLAUDETOOLS ready " + DateTime.Now.ToString("O"));
        }

        static readonly object lk = new object();
        static void Write(string line)
        {
            try { lock (lk) File.AppendAllText(LogPath, line + "\n"); } catch { }
        }

        static void OnLog(string msg, string stack, LogType type)
        {
            string head = type == LogType.Log ? "" : "[" + type + "] ";
            string s = head + msg;
            if ((type == LogType.Exception || type == LogType.Error) && !string.IsNullOrEmpty(stack))
            {
                var lines = stack.Split('\n');
                s += "\n    " + string.Join("\n    ", lines, 0, Math.Min(4, lines.Length));
            }
            Write(s);
        }

        static void Tick()
        {
            double now = EditorApplication.timeSinceStartup;
            if (now < nextTick) return;
            nextTick = now + 0.1;

            if (File.Exists(CmdPath))
            {
                string cmd = "";
                try { cmd = File.ReadAllText(CmdPath).Trim(); File.Delete(CmdPath); } catch { }
                if (cmd.Length > 0) Run(cmd);
            }

            if (wantNewGame && EditorApplication.isPlaying)
            {
                var g = MXMortem.Game.I;
                if (ngStart < 0 && g != null && g.state == "title" && Time.realtimeSinceStartup > 2f)
                {
                    g.BeginNewGame();
                    ngStart = now; ngGame0 = Time.realtimeSinceStartup;
                    Write("CLAUDE newgame started, state=" + g.state);
                }
                if (ngStart >= 0 && skipToPlay && g != null)
                {
                    if (g.state == "intro") g.introT = MXMortem.Game.INTRO_END + 1f;
                    if (g.state == "cinema") g.SkipCinemaDebug();
                    if (g.state == "card") g.state = "play";
                    if (g.state == "play" && wantPitch > -900f && g.player != null) g.player.SetPitchDebug(wantPitch);
                }
                if (ngStart >= 0 && g != null && g.state == "play" && scareQueue.Count > 0 && scareAt < 0f)
                {
                    scareKind = scareQueue[0]; scareQueue.RemoveAt(0);
                    scareAt = Time.realtimeSinceStartup;
                    g.Die(scareKind, "test");
                    Write("CLAUDE scare " + scareKind + " fnaf=" + (g.fnaf != null) + " js=" + (g.js != null));
                    shotTimes.Clear(); foreach (var st in new[] { 0.05f, 0.2f, 0.6f, 1.0f, 1.4f }) shotTimes.Add((Time.realtimeSinceStartup - ngGame0) + st);
                    shotPrefix = "scare_" + scareKind;
                }
                if (scareAt > 0f && g != null && Time.realtimeSinceStartup - scareAt > 4.5f)
                {
                    // back to play for the next one
                    if (g.fnaf != null) { g.fnaf.Stop(); UnityEngine.Object.Destroy(g.fnaf.gameObject); g.fnaf = null; }
                    g.RestartDebug();
                    scareAt = -1f;
                    if (scareQueue.Count == 0 && stopAfter <= 0f) { }
                }
                if (ngStart >= 0)
                {
                    float el = Time.realtimeSinceStartup - ngGame0;   // game time, so a throttled background editor can't skew it
                    if (shotTimes.Count > 0 && el >= shotTimes[0] && Time.frameCount != lastShotFrame)
                    {
                        lastShotFrame = Time.frameCount;
                        string dir = Path.Combine(Root, "tour/claude");
                        Directory.CreateDirectory(dir);
                        string f = Path.Combine(dir, shotPrefix + "_" + (shotPrefix.StartsWith("scare_") ? (shotTimes[0] - (scareAt - ngGame0)).ToString("0.00") : shotTimes[0].ToString("0.0")) + "s.png");
                        ScreenCapture.CaptureScreenshot(f);
                        Write("CLAUDE shot " + f + " state=" + (g != null ? g.state : "?"));
                        if (MXMortem.PlayerBody.I != null && g != null && g.player != null && g.player.cam != null)
                        {
                            var cam = g.player.cam.transform;
                            Write("BODY player=" + g.player.transform.position.ToString("F2") + " cam=" + cam.position.ToString("F2") + " camFwd=" + cam.forward.ToString("F2"));
                            foreach (var t in MXMortem.PlayerBody.I.GetComponentsInChildren<Transform>(true))
                                if (t.name == "Head" || t.name == "Hips" || t.name == "Chest" || t.name == "Foot_L" || t.name == "Foot_R" || t.name == "Body")
                                    Write("BODY   " + t.name + " rel=" + cam.InverseTransformPoint(t.position).ToString("F2") + " up=" + t.up.ToString("F2") + " fwd=" + t.forward.ToString("F2"));
                            foreach (var r in MXMortem.PlayerBody.I.GetComponentsInChildren<Renderer>(true))
                                Write("BODY   renderer " + r.name + " enabled=" + r.enabled + " active=" + r.gameObject.activeInHierarchy + " layer=" + r.gameObject.layer);
                        }
                        shotTimes.RemoveAt(0);
                    }
                    if (stopAfter > 0 && el >= stopAfter) { wantNewGame = false; EditorApplication.isPlaying = false; Write("CLAUDE stopped"); }
                }
            }
        }

        static void Run(string cmd)
        {
            Write("CLAUDE cmd " + cmd);
            var parts = cmd.Split(' ');
            if (parts[0] == "refresh") { AssetDatabase.Refresh(); return; }
            if (parts[0] == "teximport")
            {
                // teximport <asset path> <normal|color> <maxSize>
                AssetDatabase.Refresh();
                var ti = AssetImporter.GetAtPath(parts[1]) as TextureImporter;
                if (ti == null) { Write("TEXIMPORT missing " + parts[1]); return; }
                ti.textureType = parts[2] == "normal" ? TextureImporterType.NormalMap : TextureImporterType.Default;
                ti.maxTextureSize = int.Parse(parts[3]);
                ti.SaveAndReimport();
                Write("TEXIMPORT ok " + parts[1] + " " + ti.textureType + " " + ti.maxTextureSize);
                return;
            }
            if (parts[0] == "probe")
            {
                // probe <Resources path>: instantiate it, log its bounds and named bones
                var pf = Resources.Load<GameObject>(parts[1]);
                if (pf == null) { Write("PROBE missing " + parts[1]); return; }
                var go = UnityEngine.Object.Instantiate(pf);
                var b = new Bounds(go.transform.position, Vector3.zero); bool first = true;
                foreach (var r in go.GetComponentsInChildren<Renderer>(true)) { if (first) { b = r.bounds; first = false; } else b.Encapsulate(r.bounds); }
                Write("PROBE " + parts[1] + " rootRot=" + go.transform.rotation.eulerAngles + " bounds c=" + b.center.ToString("F3") + " size=" + b.size.ToString("F3"));
                foreach (var t in go.GetComponentsInChildren<Transform>(true))
                    if (t.parent == go.transform || t.name.Contains("Hips") || t.name.Contains("Head") || t.name.Contains("Foot") || t.name.Contains("Thigh") || t.name.Contains("Neck"))
                        Write("PROBE   " + t.name + " pos=" + t.position.ToString("F3") + " rot=" + t.rotation.eulerAngles.ToString("F0") + " lrot=" + t.localRotation.eulerAngles.ToString("F0"));
                UnityEngine.Object.DestroyImmediate(go);
                return;
            }
            if (parts[0] == "nothrottle")
            {
                Application.runInBackground = true;
                PlayerSettings.runInBackground = true;
                EditorPrefs.SetInt("InteractionMode", 1);
                Write("CLAUDE nothrottle InteractionMode=" + EditorPrefs.GetInt("InteractionMode", -1));
                return;
            }
            if (parts[0] == "stop") { wantNewGame = false; EditorApplication.isPlaying = false; return; }
            if (parts[0] == "scares")
            {
                // scares <stopAfter> <kind> <kind> ...
                scareQueue.Clear(); for (int i = 2; i < parts.Length; i++) scareQueue.Add(parts[i]);
                skipToPlay = true; wantPitch = 0f; scareAt = -1f;
                RunNewGame(new[] { "newgame", "scare", parts[1] }); return;
            }
            if (parts[0] == "playshots")
            {
                // playshots <prefix> <pitch> <stopAfter> <t1> ...  : skip intro + cutscenes, look at <pitch>
                skipToPlay = true; wantPitch = float.Parse(parts[2]);
                var rest = new List<string> { "newgame", parts[1] }; for (int i = 3; i < parts.Length; i++) rest.Add(parts[i]);
                RunNewGame(rest.ToArray()); return;
            }
            if (parts[0] == "newgame")
            {
                skipToPlay = false; wantPitch = -999f;
                RunNewGame(parts); return;
            }
        }

        static void RunNewGame(string[] parts)
        {
            {
                // newgame <prefix> <stopAfterSeconds> <t1> <t2> ...
                shotPrefix = parts.Length > 1 ? parts[1] : "ng";
                stopAfter = parts.Length > 2 ? float.Parse(parts[2]) : 60f;
                shotTimes.Clear();
                for (int i = 3; i < parts.Length; i++) shotTimes.Add(float.Parse(parts[i]));
                shotTimes.Sort();
                PlayerPrefs.SetInt("mx_tour", 0); PlayerPrefs.Save();
                wantNewGame = true; ngStart = -1;
                Application.runInBackground = true;
                if (!EditorApplication.isPlaying) EditorApplication.isPlaying = true;
                return;
            }
        }
    }
}
#endif
