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
            if (tpAt > 0 && now > tpAt)
            {
                tpAt = -1; var dd = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Omega3D", "tour", "claude");
                Directory.CreateDirectory(dd); ScreenCapture.CaptureScreenshot(Path.Combine(dd, tpName + ".png")); Write("TPSHOT saved " + tpName);
            }
            nextTick = now + 0.1;

            if (File.Exists(CmdPath))
            {
                string cmd = "";
                try { cmd = File.ReadAllText(CmdPath).Trim(); File.Delete(CmdPath); } catch { }
                if (cmd.Length > 0) Run(cmd);
            }

            if (EditorApplication.isPlaying && MXMortem.Game.I != null && now > nextEnemyDump)
            {
                nextEnemyDump = now + 5.0;
                var gg = MXMortem.Game.I; var sbE = new System.Text.StringBuilder();
                sbE.Append("ENEMYDUMP state=" + gg.state + " ch=" + gg.chapter + " dormant=" + gg.MXsDormant + " chase=" + gg.chaseMode + " n=" + gg.enemies.Count);
                int k = 0; foreach (var e in gg.enemies) { if (e == null || k++ > 9) continue; sbE.Append(" | " + e.kind + ":" + e.state + (e.frozen ? ":FROZEN" : "") + (e.sleeping ? ":SLEEP" : "") + ":d=" + (gg.player != null ? Vector3.Distance(e.transform.position, gg.player.transform.position).ToString("0") : "?")); }
                Write(sbE.ToString());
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
            if (parts[0] == "tpshot")
            {
                // tpshot <name> <tileX> <tileY> <yawDeg> <pitchDeg> [heightM]: teleport the player and photograph the view
                var g2 = MXMortem.Game.I; if (g2 == null || g2.player == null || !EditorApplication.isPlaying) { Write("TPSHOT not playing"); return; }
                var pl = g2.player; var cc2 = pl.GetComponent<CharacterController>();
                if (cc2 != null) cc2.enabled = false;
                float hh = parts.Length > 6 ? float.Parse(parts[6]) : pl.transform.position.y;
                pl.transform.position = new Vector3(float.Parse(parts[2]) * 2f + 1f, hh, -float.Parse(parts[3]) * 2f - 1f);
                pl.transform.rotation = Quaternion.Euler(0, float.Parse(parts[4]), 0);
                if (cc2 != null) cc2.enabled = true;
                pl.SetYawDebug(float.Parse(parts[4])); pl.SetPitchDebug(float.Parse(parts[5]));
                tpName = parts[1]; tpAt = EditorApplication.timeSinceStartup + 1.0; return;
            }
            if (parts[0] == "headroom")
            {
                var gh = MXMortem.Game.I; if (gh == null || !EditorApplication.isPlaying) { Write("HEADROOM not playing"); return; }
                var lvh = MXMortem.Level.I; float minHr = 99f; int low = 0; string worst = "";
                for (int x = 0; x < MXMortem.MXData.W; x++) for (int y = 0; y < MXMortem.MXData.H; y++)
                {
                    var t = new Vector2Int(x, y); if (lvh.IsWall(t) || !lvh.OnDeck(t)) continue;
                    float hr = lvh.Ceil(t) - lvh.FloorY(t, 1); if (hr < minHr) { minHr = hr; worst = t.ToString(); }
                    if (hr < 6.5f) low++;
                }
                int open = 0, tot = 0; string openAt = "";
                for (int x = 0; x < MXMortem.MXData.W; x += 2) for (int y = 0; y < MXMortem.MXData.H; y += 2)
                {
                    var t = new Vector2Int(x, y); if (lvh.IsWall(t) || lvh.IsVent(t)) continue; tot++;
                    float fy = lvh.OnDeck(t) ? lvh.FloorY(t, 1) : 0f;
                    if (!Physics.Raycast(MXMortem.MX.W(t, fy + 1f), Vector3.up, 60f, ~(1 << 2), QueryTriggerInteraction.Ignore)) { open++; if (openAt.Length < 80) openAt += t.ToString(); }
                }
                Write("CEILRAY open=" + open + " of " + tot + " " + openAt); Write("HEADROOM min=" + minHr.ToString("0.00") + " at " + worst + " tilesUnder6.5=" + low);
                foreach (var en in UnityEngine.Object.FindObjectsByType<MXMortem.Enemy>(FindObjectsSortMode.None))
                {
                    var rr = en.GetComponentsInChildren<Renderer>(); if (rr.Length == 0) continue; var bb = rr[0].bounds; foreach (var r in rr) bb.Encapsulate(r.bounds);
                    Write("ENEMYH " + en.kind + " h=" + bb.size.y.ToString("0.0") + " tile=" + MXMortem.MX.Tile(en.transform.position));
                }
                Write("HEADROOM done"); return;
            }
            if (parts[0] == "reach")
            {
                var gr = MXMortem.Game.I; if (gr == null || !EditorApplication.isPlaying) { Write("REACH not playing"); return; }
                var lv = MXMortem.Level.I; int W = lv.W, H = lv.H; var BF = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
                var seen = new bool[W, H, 2]; var q = new System.Collections.Generic.Queue<Vector3Int>();
                Vector2Int st = MXMortem.MX.Tile(gr.player.transform.position); int sf = lv.FloorAt(gr.player.transform.position);
                System.Func<int, int, int, bool> can = (x, y, fl) => { var t = new Vector2Int(x, y); if (!lv.InB(t) || lv.IsWall(t)) return false; if (fl == 0) return MXMortem.MXData.Grid[x, y] != 1; return lv.OnDeck(t) && !(lv.staticBlock != null && lv.staticBlock[x, y]); };
                System.Action<int, int, int> push = (x, y, fl) => { if (x < 0 || y < 0 || x >= W || y >= H || seen[x, y, fl]) return; seen[x, y, fl] = true; q.Enqueue(new Vector3Int(x, y, fl)); };
                push(st.x, st.y, sf);
                var hooks = new System.Collections.Generic.List<int[]>();
                if (MXMortem.J.Has(MXMortem.MXData.Map, "hooks")) foreach (var o in MXMortem.J.L(MXMortem.MXData.Map["hooks"])) { var l = MXMortem.J.L(o); hooks.Add(new[] { MXMortem.J.I(l[0]), MXMortem.J.I(l[1]), MXMortem.J.I(l[3]), MXMortem.J.I(l[4]) }); }
                while (q.Count > 0)
                {
                    var c = q.Dequeue();
                    foreach (var d in new[] { new Vector2Int(1, 0), new Vector2Int(-1, 0), new Vector2Int(0, 1), new Vector2Int(0, -1) })
                    { int nx = c.x + d.x, ny = c.y + d.y; if (nx >= 0 && ny >= 0 && nx < W && ny < H && can(nx, ny, c.z)) push(nx, ny, c.z); }
                    foreach (var sr in lv.stairs) { if (c.z == 0 && Mathf.Abs(c.x - sr.bottom.x) + Mathf.Abs(c.y - sr.bottom.y) <= 1) push(sr.top.x, sr.top.y, 1); if (c.z == 1 && Mathf.Abs(c.x - sr.top.x) + Mathf.Abs(c.y - sr.top.y) <= 1) push(sr.bottom.x, sr.bottom.y, 0); }
                    foreach (var hk in hooks) if (Mathf.Abs(c.x - hk[0]) + Mathf.Abs(c.y - hk[1]) <= 6) push(hk[2], hk[3], lv.OnDeck(new Vector2Int(hk[2], hk[3])) ? 1 : 0);
                }
                System.Func<Vector2Int, int, bool> near = (t, fl) => { for (int dx = -2; dx <= 2; dx++) for (int dy = -2; dy <= 2; dy++) { int x = t.x + dx, y = t.y + dy; if (x >= 0 && y >= 0 && x < W && y < H && seen[x, y, fl]) return true; } return false; };
                int bad = 0, tot = 0;
                var itl2 = (System.Collections.Generic.List<MXMortem.Item>)typeof(MXMortem.Game).GetField("items", BF).GetValue(gr);
                foreach (var it in itl2) { if (it.type == "laser" || it.type == "grapple") continue; tot++; var t = MXMortem.MX.Tile(it.pos); int fl = (lv.OnDeck(t) && it.pos.y > 3f) ? 1 : 0; if (!near(t, fl)) { bad++; Write("UNREACHABLE item " + it.type + " id=" + it.id + " tile=" + t + " y=" + it.pos.y.ToString("0.0")); } }
                var pzl = (System.Collections.IEnumerable)typeof(MXMortem.Game).GetField("puzzles", BF).GetValue(gr);
                foreach (MXMortem.Puzzle p in pzl) { tot++; var t = p.tile; int fl = (lv.OnDeck(t) && p.go != null && p.go.transform.position.y > 3f) ? 1 : 0; if (!near(t, fl) && !near(t, 1 - fl)) { bad++; Write("UNREACHABLE puzzle " + p.type + " " + p.id + " tile=" + t); } }
                Write("REACH start=" + st + " floor=" + sf + " targets=" + tot + " unreachable=" + bad); return;
            }
            if (parts[0] == "vtest")
            {
                var gv = MXMortem.Game.I; if (gv == null || !EditorApplication.isPlaying) { Write("VTEST not playing"); return; }
                var BF = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public;
                var T = typeof(MXMortem.Game);
                MXMortem.Enemy vel = null; foreach (var en in UnityEngine.Object.FindObjectsByType<MXMortem.Enemy>(FindObjectsSortMode.None)) if (en.kind == "vellum") vel = en;
                if (vel == null) { Write("VTEST no vellum in this chapter"); return; }
                System.Func<string, object> get = n => T.GetField(n, BF).GetValue(gv);
                System.Func<string, string> ui = n => (string)T.GetField("ui", BF).GetValue(gv);
                bool r1 = (bool)T.GetMethod("VellumCatch", BF).Invoke(gv, new object[] { vel });
                Write("VTEST catch handled=" + r1 + " ui=" + ui("") + " vwE=" + (get("vwE") != null) + " vwT=" + get("vwT") + " stun=" + vel.stun);
                var pt = MXMortem.MX.Tile(gv.player.transform.position);
                T.GetMethod("VellumRepel", BF).Invoke(gv, null);
                float dist = Vector2Int.Distance(MXMortem.MX.Tile(vel.transform.position), pt);
                Write("VTEST repel ui='" + ui("") + "' vwE=" + (get("vwE") != null) + " cooldown=" + get("vwCool") + " distToPlayer=" + dist.ToString("0") + " stun=" + vel.stun + " state=" + vel.state);
                bool r2 = (bool)T.GetMethod("VellumCatch", BF).Invoke(gv, new object[] { vel });
                Write("VTEST catch during cooldown handled=" + r2 + " ui='" + ui("") + "' (should be no minigame)");
                T.GetField("vwCool", BF).SetValue(gv, 0f);
                T.GetMethod("VellumCatch", BF).Invoke(gv, new object[] { vel });
                T.GetField("vwT", BF).SetValue(gv, 0.01f);
                T.GetMethod("VellumWiresTick", BF).Invoke(gv, new object[] { 0.05f });
                Write("VTEST timeout -> state=" + gv.state + " ui='" + ui("") + "' vwE=" + (get("vwE") != null));
                return;
            }
            if (parts[0] == "vcatch")
            {
                var gv2 = MXMortem.Game.I; if (gv2 == null || !EditorApplication.isPlaying) { Write("VCATCH not playing"); return; }
                MXMortem.Enemy v2 = null; foreach (var en in UnityEngine.Object.FindObjectsByType<MXMortem.Enemy>(FindObjectsSortMode.None)) if (en.kind == "vellum") v2 = en;
                if (v2 == null) { Write("VCATCH no vellum"); return; }
                typeof(MXMortem.Game).GetField("vwT", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).SetValue(gv2, 15f); float vt = parts.Length > 1 ? float.Parse(parts[1]) : 15f;
                Write("VCATCH " + typeof(MXMortem.Game).GetMethod("VellumCatch", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(gv2, new object[] { v2 })); typeof(MXMortem.Game).GetField("vwT", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).SetValue(gv2, vt); return;
            }
            if (parts[0] == "itemlist")
            {
                var gl = MXMortem.Game.I; if (gl == null || !EditorApplication.isPlaying) { Write("ITEMLIST not playing"); return; }
                var il = (System.Collections.Generic.List<MXMortem.Item>)typeof(MXMortem.Game).GetField("items", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(gl);
                foreach (var q in il)
                {
                    if (q.go == null) continue;
                    var rs = q.go.GetComponentsInChildren<Renderer>(true); Bounds bb = new Bounds(q.go.transform.position, Vector3.zero); bool first = true;
                    foreach (var r in rs) { if (first) { bb = r.bounds; first = false; } else bb.Encapsulate(r.bounds); }
                    Write("ITEM " + q.type + " id=" + q.id + " tile=" + MXMortem.MX.Tile(q.pos) + " rend=" + rs.Length + " size=" + bb.size.ToString("0.00") + " taken=" + q.taken);
                }
                Write("ITEMLIST done " + il.Count); return;
            }
            if (parts[0] == "itemrow")
            {
                // itemrow <tileX> <tileY>: spawn one of every collectible in two rows starting at that tile
                var gi = MXMortem.Game.I; if (gi == null || !EditorApplication.isPlaying) { Write("ITEMROW not playing"); return; }
                string[] types = { "card_red", "card_green", "card_yellow", "card_blue", "exitkey", "cassette", "cassette", "cassette", "tape", "battery", "cell", "fuse",
                    "toy", "doc", "note", "part_gear", "part_spring", "part_core", "part_battery", "part_head", "part_body", "mask", "bone", "hands" };
                var mi = typeof(MXMortem.Game).GetMethod("AddItem", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                int x0 = int.Parse(parts[1]), y0 = int.Parse(parts[2]); int cid = 0;
                for (int i = 0; i < types.Length; i++)
                {
                    var tile = new Vector2Int(x0 + (i % 12), y0 + (i / 12) * 2);
                    try { mi.Invoke(gi, new object[] { types[i], tile, true, ++cid, null }); } catch (System.Exception ex) { Write("ITEMROW fail " + types[i] + " " + ex.InnerException); }
                }
                // lay them out in a wall in front of the camera: 12 across, 2 rows, 0.8 m apart
                var cam0 = gi.player.cam.transform; var itl = (System.Collections.Generic.List<MXMortem.Item>)typeof(MXMortem.Game).GetField("items", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(gi);
                int n0 = itl.Count - types.Length;
                for (int i = 0; i < types.Length; i++)
                {
                    var it = itl[n0 + i]; int col = i % 8, row = i / 8;
                    var wp = cam0.position + cam0.forward * 2.3f + cam0.right * ((col - 3.5f) * 0.33f) + Vector3.up * (0.3f - row * 0.32f);
                    it.pos = wp; it.go.transform.position = wp; if (it.ring != null) it.ring.SetActive(false);
                }
                Write("ITEMROW spawned " + types.Length); return;
            }
            if (parts[0] == "wallscan")
            {
                var gw = MXMortem.Game.I; if (gw == null || !EditorApplication.isPlaying) { Write("WALLSCAN not playing"); return; }
                var lvw = MXMortem.Level.I; int n = 0;
                foreach (var r in UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
                {
                    if (r.GetComponent<TextMesh>() != null || r.GetComponent<Collider>() != null) continue;
                    var b = r.bounds; if (b.size.y < 1.0f || Mathf.Max(b.size.x, b.size.z) < 1.2f || Mathf.Min(b.size.x, b.size.z) > 1.0f) continue;
                    var tt = MXMortem.MX.Tile(b.center); if (!lvw.OnDeck(tt)) continue;
                    float dh = lvw.FloorY(tt, 1);
                    if (b.min.y > dh + 0.8f || b.max.y < dh + 0.8f) continue;
                    var t = r.transform; string path = t.name; for (int d = 0; d < 4 && t.parent != null; d++) { t = t.parent; path = t.name + "/" + path; }
                    Write("WALLCAND " + tt + " " + path + " b=" + b.center.ToString("0.0") + " s=" + b.size.ToString("0.0")); n++;
                }
                Write("WALLSCAN done " + n); return;
            }
            if (parts[0] == "decktest")
            {
                var gd = MXMortem.Game.I; if (gd == null || !EditorApplication.isPlaying) { Write("DECKTEST not playing"); return; }
                var mpd = MXMortem.J.D(MXMortem.MiniJson.Parse(System.IO.File.ReadAllText("Assets/MXMortem/Resources/mx_map.json")));
                var grd = MXMortem.J.L(mpd["grid"]); var dks = MXMortem.J.L(mpd["decks"]);
                var ok = new System.Collections.Generic.HashSet<Vector2Int>(); var all = new System.Collections.Generic.HashSet<Vector2Int>();
                int nodeck = 0, head = 0; var nd = new System.Text.StringBuilder(); var bad = new System.Text.StringBuilder();
                foreach (var dd in dks)
                {
                    var l = MXMortem.J.L(dd); int x0 = System.Convert.ToInt32(l[0]), y0 = System.Convert.ToInt32(l[1]), x1 = System.Convert.ToInt32(l[2]), y1 = System.Convert.ToInt32(l[3]); float h = System.Convert.ToSingle(l[4]);
                    for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++)
                    {
                        if (System.Convert.ToInt32(MXMortem.J.L(grd[y])[x]) == 1) continue;
                        var t = new Vector2Int(x, y); var w = MXMortem.MX.W(t, 0f);
                        all.Add(t);
                        RaycastHit hit;
                        if (!Physics.Raycast(new Vector3(w.x, h + 0.9f, w.z), Vector3.down, out hit, 1.4f, ~(1 << 2), QueryTriggerInteraction.Ignore) || Mathf.Abs(hit.point.y - h) > 0.25f)
                        { nodeck++; nd.Append("(" + x + "," + y + ") "); continue; }   // stair well hole or vent: not walkable deck
                        if (Physics.CheckCapsule(new Vector3(w.x, h + 0.5f, w.z), new Vector3(w.x, h + 1.6f, w.z), 0.28f, ~(1 << 2), QueryTriggerInteraction.Ignore))
                        { head++; if (head < 20) bad.Append("(" + x + "," + y + ") "); continue; }
                        ok.Add(t);
                    }
                }
                // connected components of walkable deck tiles
                var seen = new System.Collections.Generic.HashSet<Vector2Int>(); int comps = 0; var sizes = new System.Collections.Generic.List<int>();
                foreach (var t0 in ok)
                {
                    if (seen.Contains(t0)) continue; comps++; int sz = 0; int bx0 = 999, by0 = 999, bx1 = -1, by1 = -1;
                    var q = new System.Collections.Generic.Queue<Vector2Int>(); q.Enqueue(t0); seen.Add(t0);
                    while (q.Count > 0) { var c = q.Dequeue(); sz++; bx0 = Mathf.Min(bx0, c.x); by0 = Mathf.Min(by0, c.y); bx1 = Mathf.Max(bx1, c.x); by1 = Mathf.Max(by1, c.y); foreach (var d in new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right }) { var n = c + d; if (ok.Contains(n) && seen.Add(n)) q.Enqueue(n); } }
                    sizes.Add(sz); bad.Append(" C" + sz + "[" + bx0 + "," + by0 + "-" + bx1 + "," + by1 + "]");
                }
                Write("DECKNO " + nd); Write("DECKTEST tiles " + all.Count + " walkable " + ok.Count + " noDeckHit " + nodeck + " headBlocked " + head + " [" + bad + "] components " + comps + " sizes " + string.Join(",", sizes));
                return;
            }
            if (parts[0] == "savetest")
            {
                var gs = MXMortem.Game.I; if (gs == null || !EditorApplication.isPlaying) { Write("SAVETEST not playing"); return; }
                typeof(MXMortem.Game).GetMethod("SaveProgress", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(gs, null);
                Write("SAVETEST has=" + MXMortem.Game.HasSave() + " data=" + PlayerPrefs.GetString("mx_save"));
                return;
            }
            if (parts[0] == "loadtest")
            {
                var gl = MXMortem.Game.I; if (gl == null || !EditorApplication.isPlaying) { Write("LOADTEST not playing"); return; }
                gl.ContinueGame();
                Write("LOADTEST state=" + gl.state + " chapter=" + gl.chapter + " cards=" + string.Join(",", gl.cards) + " parts=" + string.Join(",", gl.parts) + " toys=" + gl.toys + " tools=" + gl.player.hasLaserTool + gl.player.hasGrapple + gl.player.hasMagnet);
                return;
            }
            if (parts[0] == "keytest")
            {
                string a = MXMortem.Inp.KeyLabel(MXMortem.Inp.Bound(MXMortem.K.W));
                MXMortem.Inp.Rebind(MXMortem.K.W, MXMortem.K.Up);
                string b = MXMortem.Inp.KeyLabel(MXMortem.Inp.Bound(MXMortem.K.W)) + " / Up->" + MXMortem.Inp.KeyLabel(MXMortem.Inp.Bound(MXMortem.K.Up));
                MXMortem.Inp.ResetKeys();
                string c2 = MXMortem.Inp.KeyLabel(MXMortem.Inp.Bound(MXMortem.K.W));
                Write("KEYTEST before=" + a + " after=" + b + " reset=" + c2);
                return;
            }
            if (parts[0] == "uitest")
            {
                // uitest <inv|keys|pause|off>: open a pause-menu page so its drawing code runs for a while
                var gu = MXMortem.Game.I; if (gu == null || !EditorApplication.isPlaying) { Write("UITEST not playing"); return; }
                var T = typeof(MXMortem.Game); var bf = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance;
                string w2 = parts.Length > 1 ? parts[1] : "off";
                gu.paused = w2 != "off"; T.GetField("invOpen", bf).SetValue(gu, w2 == "inv"); T.GetField("keysOpen", bf).SetValue(gu, w2 == "keys");
                Write("UITEST " + w2 + " paused=" + gu.paused); return;
            }
            if (parts[0] == "enemycheck")
            {
                var ge = MXMortem.Game.I; if (ge == null || !EditorApplication.isPlaying) { Write("ENEMYCHECK not playing"); return; }
                foreach (var e in ge.enemies)
                {
                    if (e == null) continue;
                    var rs = e.GetComponentsInChildren<Renderer>(); if (rs.Length == 0) continue;
                    var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
                    Write("ENEMYCHECK " + e.kind + " feetY " + e.transform.position.y.ToString("0.00") + " topY " + b.max.y.ToString("0.00") + " height " + (b.max.y - b.min.y).ToString("0.00"));
                }
                Write("ENEMYCHECK done wallH " + MXMortem.MX.WALL_H); return;
            }
            if (parts[0] == "gtest")
            {
                var gg = MXMortem.Game.I; if (gg == null || gg.player == null || !EditorApplication.isPlaying) { Write("GTEST not playing"); return; }
                var pl = gg.player; var cg = pl.GetComponent<CharacterController>();
                if (parts.Length > 1 && parts[1].StartsWith("report")) { Write("GTEST pos " + pl.transform.position.ToString("0.00") + " grappling=" + pl.grappling); return; }
                if (cg != null) cg.enabled = false;
                pl.transform.position = MXMortem.MX.W(new Vector2Int(72, 46), 1.25f); if (cg != null) cg.enabled = true;
                var land = MXMortem.MX.W(new Vector2Int(72, 36), 5.6f); var anc = MXMortem.MX.W(new Vector2Int(72, 43), 8.0f);
                bool ok = pl.StartGrapple(anc, land); Write("GTEST started=" + ok); return;
            }
            if (parts[0] == "scan")
            {
                // scan: flood-fill the ground floor with a body-sized box; report blocked doorways and unreachable regions
                var g3 = MXMortem.Game.I; if (g3 == null || g3.player == null || !EditorApplication.isPlaying) { Write("SCAN not playing"); return; }
                var mp = MXMortem.J.D(MXMortem.MiniJson.Parse(System.IO.File.ReadAllText("Assets/MXMortem/Resources/mx_map.json")));
                var grid = MXMortem.J.L(mp["grid"]); int H = grid.Count, W = MXMortem.J.L(grid[0]).Count;
                var floor = new bool[W, H];
                for (int y = 0; y < H; y++) { var row = MXMortem.J.L(grid[y]); for (int x = 0; x < W; x++) floor[x, y] = System.Convert.ToInt32(row[x]) != 1; }
                System.Func<int, int, bool> wallAt = (x, y) => x < 0 || y < 0 || x >= W || y >= H || !floor[x, y];
                var free = new bool[W, H];
                var tmp = new Collider[16];
                for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
                {
                    if (!floor[x, y]) continue;
                    var c = MXMortem.MX.W(new Vector2Int(x, y), 1.1f);
                    int n = Physics.OverlapBoxNonAlloc(c, new Vector3(0.35f, 0.6f, 0.35f), tmp, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore);
                    free[x, y] = true;
                    for (int i = 0; i < n; i++) { if (tmp[i].GetComponentInParent<MXMortem.Player>() != null) continue;
                        string pn = tmp[i].transform.parent != null ? tmp[i].transform.parent.name : ""; string nm = tmp[i].name + pn;
                        if (nm.Contains("Door") || nm.Contains("Gate") || nm.Contains("hutter") || nm.Contains("Lift") || nm.Contains("Curtain")) continue;
                        free[x, y] = false;
                        bool choke = (wallAt(x - 1, y) && wallAt(x + 1, y)) || (wallAt(x, y - 1) && wallAt(x, y + 1));
                        if (choke) Write("SCAN BLOCKED-DOOR tile " + x + "," + y + " by " + tmp[i].name + " / parent " + pn + " / gp " + (tmp[i].transform.parent != null && tmp[i].transform.parent.parent != null ? tmp[i].transform.parent.parent.name : "-")); break; }
                }
                var st = MXMortem.MX.Tile(g3.player.transform.position);
                var seen = new bool[W, H]; var q = new System.Collections.Generic.Queue<Vector2Int>();
                if (free[st.x, st.y]) { seen[st.x, st.y] = true; q.Enqueue(st); }
                int reach = 0;
                while (q.Count > 0) { var p = q.Dequeue(); reach++;
                    foreach (var d in new[] { new Vector2Int(1, 0), new Vector2Int(-1, 0), new Vector2Int(0, 1), new Vector2Int(0, -1) }) { int nx = p.x + d.x, ny = p.y + d.y; if (nx < 0 || ny < 0 || nx >= W || ny >= H || seen[nx, ny] || !free[nx, ny]) continue; seen[nx, ny] = true; q.Enqueue(new Vector2Int(nx, ny)); } }
                Write("SCAN start " + st + " reachable " + reach);
                var seen2 = new bool[W, H];
                for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
                {
                    if (!free[x, y] || seen[x, y] || seen2[x, y]) continue;
                    int cnt = 0, x0 = x, x1 = x, y0 = y, y1 = y; var q2 = new System.Collections.Generic.Queue<Vector2Int>(); q2.Enqueue(new Vector2Int(x, y)); seen2[x, y] = true;
                    while (q2.Count > 0) { var p = q2.Dequeue(); cnt++; x0 = Mathf.Min(x0, p.x); x1 = Mathf.Max(x1, p.x); y0 = Mathf.Min(y0, p.y); y1 = Mathf.Max(y1, p.y);
                        foreach (var d in new[] { new Vector2Int(1, 0), new Vector2Int(-1, 0), new Vector2Int(0, 1), new Vector2Int(0, -1) }) { int nx = p.x + d.x, ny = p.y + d.y; if (nx < 0 || ny < 0 || nx >= W || ny >= H || seen2[nx, ny] || seen[nx, ny] || !free[nx, ny]) continue; seen2[nx, ny] = true; q2.Enqueue(new Vector2Int(nx, ny)); } }
                    if (cnt >= 12) Write("SCAN UNREACHABLE region " + cnt + " tiles x" + x0 + ".." + x1 + " y" + y0 + ".." + y1);
                }
                Write("SCAN done"); return;
            }
            if (parts[0] == "fullbright")
            {
                var g4 = MXMortem.Game.I; if (g4 == null || g4.player == null || !EditorApplication.isPlaying) { Write("FULLBRIGHT not playing"); return; }
                RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat; RenderSettings.ambientLight = new Color(0.75f, 0.75f, 0.8f); RenderSettings.fog = false;
                var cam4 = g4.player.cam != null ? g4.player.cam : Camera.main;
                var old = cam4.transform.Find("ClaudeLamp"); if (old != null) UnityEngine.Object.Destroy(old.gameObject);
                var lg = new GameObject("ClaudeLamp"); lg.transform.SetParent(cam4.transform, false); var l = lg.AddComponent<Light>(); l.type = LightType.Point; l.range = 45f; l.intensity = 4f; l.shadows = LightShadows.None;
                Write("FULLBRIGHT on"); return;
            }
            if (parts[0] == "freezebot")
            {
                var g5 = MXMortem.Game.I; if (g5 == null || !EditorApplication.isPlaying) { Write("FREEZE not playing"); return; }
                g5.StopAllCoroutines(); foreach (var mb in UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None)) { if (mb != null && mb.GetType().Name == "Tour") mb.StopAllCoroutines(); }
                Write("FREEZE bot stopped state=" + g5.state); return;
            }
            if (parts[0] == "chapter")
            {
                var g6 = MXMortem.Game.I; if (g6 == null || !EditorApplication.isPlaying) { Write("CHAPTER not playing"); return; }
                g6.StartChapter(int.Parse(parts[1]), false); g6.state = "play"; Write("CHAPTER " + parts[1] + " state=" + g6.state); return;
            }
            if (parts[0] == "colliders")
            {
                // colliders <tx> <ty>: everything solid inside that tile (height 0.3..2.5)
                var cs = Physics.OverlapBox(MXMortem.MX.W(new Vector2Int(int.Parse(parts[1]), int.Parse(parts[2])), 1.4f), new Vector3(0.95f, 1.1f, 0.95f), Quaternion.identity, ~0, QueryTriggerInteraction.Ignore);
                foreach (var c in cs) { var t = c.transform; string path = t.name; for (int d = 0; d < 4 && t.parent != null; d++) { t = t.parent; path = t.name + "/" + path; } Write("COLLIDER " + parts[1] + "," + parts[2] + " " + path + " b=" + c.bounds.center.ToString("0.0") + " s=" + c.bounds.size.ToString("0.0")); }
                Write("COLLIDER done " + cs.Length); return;
            }
            if (parts[0] == "signcheck")
            {
                int tot = 0, bad = 0;
                foreach (var tmx in UnityEngine.Object.FindObjectsByType<TextMesh>(FindObjectsSortMode.None))
                {
                    var sgT = tmx.transform.parent; if (sgT == null || sgT.name != "Sign") continue; tot++;
                    Vector3 nrm = -sgT.forward; Vector3 tp = tmx.transform.position;
                    string why = "";
                    var hits = Physics.OverlapSphere(tp + nrm * 0.12f, 0.06f, ~0, QueryTriggerInteraction.Ignore);
                    foreach (var h in hits) { if (h.transform.IsChildOf(sgT)) continue; why += h.name + "/" + (h.transform.parent != null ? h.transform.parent.name : "") + " "; }
                    var inWall = Physics.OverlapSphere(tp, 0.04f, ~0, QueryTriggerInteraction.Ignore);
                    foreach (var h in inWall) { if (h.transform.IsChildOf(sgT)) continue; why += "[behind]" + h.name + " b=" + h.bounds.center.ToString("0.0") + " s=" + h.bounds.size.ToString("0.0") + " tp=" + tp.ToString("0.0") + " "; }
                    Vector2Int tl = MXMortem.MX.Tile(tp);
                    if (why != "") { bad++; Write("SIGN BAD '" + tmx.text + "' tile " + tl + " n=" + nrm.ToString("0.0") + " covered by " + why); }
                    else Write("SIGN ok '" + tmx.text + "' tile " + tl);
                }
                Write("SIGN total " + tot + " bad " + bad); return;
            }
            if (parts[0] == "lockercheck")
            {
                var lv = MXMortem.Game.I.level; int n = 0;
                Write("LOCKERS count " + lv.lockers.Count);
                foreach (var lk in lv.lockers) { if (lk == null) { Write("LOCKER null"); continue; } var rs = lk.GetComponentsInChildren<Renderer>(); int en = 0; foreach (var r in rs) if (r.enabled) en++; if (n++ < 12) Write("LOCKER " + lk.tile + " pos " + lk.transform.position.ToString("0.0") + " renderers " + rs.Length + " enabled " + en + " active " + lk.gameObject.activeInHierarchy); }
                return;
            }
            if (parts[0] == "itemcheck")
            {
                foreach (var tr in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
                {
                    if (!tr.name.StartsWith("Item_")) continue;
                    var rs = tr.GetComponentsInChildren<MeshRenderer>(); string nm = "";
                    foreach (var r in rs) { var mf = r.GetComponent<MeshFilter>(); nm += (mf != null && mf.sharedMesh != null ? mf.sharedMesh.name : "?") + ","; if (nm.Length > 70) break; }
                    Write("ITEM " + tr.name + " tile " + MXMortem.MX.Tile(tr.position) + " renderers " + rs.Length + " meshes " + nm);
                }
                Write("ITEM done"); return;
            }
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

        static double nextEnemyDump, tpAt = -1; static string tpName = "";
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
