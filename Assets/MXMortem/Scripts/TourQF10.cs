// MX Mortem - SESSION QF10 evidence (development tool). Called from Tour.cs with only == "qf10".
// Sub-runs in extra: room / walk / ui / puzzles / cuts / walls. Writes to Omega3D/tour/qf10/.
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace MXMortem
{
    public partial class Game
    {
        Camera Q10Eye(Vector3 pos, Vector3 look, float fov = 66f, int size = 900)
        {
            var go = new GameObject("qf10_cam");
            var cam = go.AddComponent<Camera>();
            cam.fieldOfView = fov; cam.nearClipPlane = 0.02f; cam.farClipPlane = 300f;
            cam.cullingMask &= ~(1 << ViewModel.LAYER);
            cam.transform.position = pos; cam.transform.LookAt(look);
            EnablePost(cam);
            var l = new GameObject("qf10_light").AddComponent<Light>();
            l.type = LightType.Point; l.range = 20f; l.intensity = 2.4f; l.color = new Color(1f, 0.95f, 0.9f);
            l.transform.SetParent(cam.transform, false); l.transform.localPosition = new Vector3(0f, 1.4f, 1.6f);
            return cam;
        }

        void Q10Grab(Camera cam, int size, string dir, string nm)
        {
            var rt = new RenderTexture(size, size * 9 / 16, 24);
            var px = new Texture2D(size, size * 9 / 16, TextureFormat.RGB24, false);
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            px.ReadPixels(new Rect(0, 0, size, size * 9 / 16), 0, 0); px.Apply();
            RenderTexture.active = null;
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(dir, nm + ".png"), px.EncodeToPNG());
            cam.targetTexture = null;
            Object.Destroy(rt); Object.Destroy(px); Object.Destroy(cam.gameObject);
        }

        void Q10Shot(Vector3 pos, Vector3 look, string dir, string nm, float fov = 66f)
        {
            Q10Grab(Q10Eye(pos, look, fov), 1280, dir, nm);
        }

        IEnumerator QF10(string dir, string what)
        {
            // the editor loses focus during these long automated runs, and Unity pauses the player loop
            // when Run In Background is off - that is what stranded earlier tours mid-cutscene
            Application.runInBackground = true;
            // the bridge ignores an identical command twice in a row, so a re-run can arrive as
            // "puzzles2" or "room#2": match the sub-run by its prefix
            if (what.StartsWith("room")) yield return QF10Room(dir);
            else if (what.StartsWith("walk")) yield return QF10Walk(dir);
            else if (what.StartsWith("ui")) yield return QF10UI(dir);
            else if (what.StartsWith("kill")) yield return QF10Kills(dir);
            else if (what.StartsWith("pose")) yield return QF10Poses(dir);
            else if (what.StartsWith("fight")) yield return QF10Fight(dir);
            else if (what.StartsWith("evidence")) { StartChapter(0, false); for (int i = 0; i < 8; i++) yield return null; state = "play"; yield return QF10Kills(dir); yield return QF10Poses(dir); yield return QF10Fight(dir); }
            else if (what.StartsWith("walls")) yield return QF10Walls(dir);
            else if (what.StartsWith("cutso")) yield return QF10CutOmega(dir);
            else if (what.StartsWith("cuts")) yield return QF10Cuts(dir);
            else if (what.StartsWith("puzzlesB")) yield return QF10Puzzles(dir, 1);
            else if (what.StartsWith("puzzles")) yield return QF10Puzzles(dir);
            else Debug.Log("QF10 unknown sub-run " + what);
        }

        Puzzle Q10Find(string id)
        {
            foreach (var p in puzzles) if (p != null && p.id == id) return p;
            return null;
        }

        void Q10PlayerShot(string dir, string nm)
        {
            var src = player.cam.transform;
            var cam = Q10Eye(src.position, src.position + src.forward * 10f, player.cam.fieldOfView);
            cam.transform.rotation = src.rotation;
            Q10Grab(cam, 1280, dir, nm);
        }

        Vector3 Q10Front(Puzzle p, float dist)
        {
            Vector3 pos = p.go.transform.position - p.go.transform.forward * dist;
            Vector2Int t = MX.Tile(pos);
            pos.y = level.FloorY(t, level.FloorAt(pos)) + 0.05f;
            return pos;
        }

        IEnumerator Q10SolveSimon(Puzzle p)
        {
            float t0 = Time.time;
            StartSimon(p);
            while (!Flag(J.GS(p.d, "flag")) && Time.time - t0 < 40f)
            {
                if (simonP != p) StartSimon(p);
                if (simonPhase == "input")
                    for (int i = 0; i < simonSeq.Count && simonPhase == "input"; i++) { SimonPress(simonSeq[i]); yield return null; }
                yield return null;
            }
            bool done = Flag(J.GS(p.d, "flag"));
            Debug.Log("QF10 PUZZLE " + p.id + " simonDone=" + done + " phase=" + simonPhase + " steps=" + simonSeq.Count);
            uiPuzzle = null; simonP = null; simonPhase = "";
        }

        IEnumerator QF10Puzzles(string dir, int from = 0)
        {
            string[] cid = { "qf10_lights", "qf10_musicbox", "qf10_fusewires", "qf10_cachelock" };
            string[] clueId = { "qf10_lights_clue", "qf10_musicbox_clue", "qf10_fusewires_clue", "qf10_cachelock_clue" };
            for (int ci = from; ci < cid.Length; ci++)
            {
                StartChapter(ci, false);
                for (int i = 0; i < 8; i++) yield return null;
                if (state == "cinema") EndCinema();
                state = "play"; animTest = true;
                level.blackout = false; level.RelightNow();
                RenderSettings.ambientLight = new Color(0.62f, 0.6f, 0.64f); RenderSettings.fog = false;
                player.flashOn = true;
                var p = Q10Find(cid[ci]);
                if (p == null) { Debug.Log("QF10 PUZZLE " + cid[ci] + " MISSING in part " + (ci + 1)); continue; }
                player.Teleport(Q10Front(p, 3.0f));
                player.SnapLook(p.go.transform.position + Vector3.up * 1.5f);
                yield return PTWait(8);
                Q10PlayerShot(dir, "p" + (ci + 1) + "_board");
                Debug.Log("QF10 PUZZLE " + p.id + " part=" + (ci + 1) + " tile=" + p.tile + " pos=" + p.go.transform.position.ToString("0.0") + " front=" + player.transform.position.ToString("0.0"));
                // read the world clue in the real note UI
                var cl = Q10Find(clueId[ci]);
                if (cl != null)
                {
                    player.Teleport(Q10Front(cl, 2.6f));
                    player.SnapLook(cl.go.transform.position + Vector3.up * 1.2f);
                    yield return PTWait(4);
                    UsePuzzle(cl);
                    yield return PTWait(3);
                    yield return PTShot(dir, "p" + (ci + 1) + "_clue");
                    CloseUI();
                }
                // solve it through the same calls the player's clicks use
                player.Teleport(Q10Front(p, 2.6f));
                player.SnapLook(p.go.transform.position + Vector3.up * 1.2f);
                yield return PTWait(5);
                int toys0 = toys, fuses0 = fuses, tapes0 = tapes; float bat0 = player.battery;
                if (p.type == "simon") yield return Q10SolveSimon(p);
                else if (p.type == "keypad")
                {
                    uiPuzzle = p; keyEntry = J.GS(p.d, "code"); KeypadPress("OK");
                }
                else if (p.type == "wires")
                {
                    OpenUI("wires"); uiPuzzle = p; WiresNew(J.GI(p.d, "n", 4));
                    foreach (var kv in wireSolve)
                    {
                        int idx = kv.Key.y * wn + kv.Key.x;
                        int guard = 0;
                        while (wtiles[idx, 1] != kv.Value && guard++ < 8) { WiresRotate(kv.Key.x, kv.Key.y); yield return null; }
                    }
                    float tw = Time.time;
                    while (!Flag(J.GS(p.d, "flag")) && Time.time - tw < 6f) yield return null;
                    CloseUI();
                }
                yield return PTWait(4);
                bool solved = Flag(J.GS(p.d, "flag"));
                Debug.Log("QF10 PUZZLE " + p.id + " solved=" + solved + " toys=" + toys0 + "->" + toys + " fuses=" + fuses0 + "->" + fuses + " tapes=" + tapes0 + "->" + tapes + " battery=" + bat0.ToString("0") + "->" + player.battery.ToString("0"));
                if (p.id == "qf10_lights")
                {
                    // the default eye line sits behind the generator's gold pillar; step to the side
                    Vector3 bp2 = p.go.transform.position;
                    Vector3 bf2 = -p.go.transform.forward;
                    Vector3 bs2 = Vector3.Cross(Vector3.up, bf2);
                    player.Teleport(bp2 + bf2 * 3.6f + bs2 * 1.4f + Vector3.up * 1.55f);
                    player.SnapLook(bp2 + Vector3.up * 1.15f);
                    yield return PTWait(4);
                    yield return PTShot(dir, "p1_solved_clear");
                }
                yield return PTShot(dir, "p" + (ci + 1) + "_solved");
                // restart the chapter: the cache is unsolved again and rebuilt, no stale state
                StartChapter(ci, false);
                for (int i = 0; i < 6; i++) yield return null;
                var p2 = Q10Find(cid[ci]);
                Debug.Log("QF10 PUZZLE " + cid[ci] + " restart flag=" + Flag(cid[ci]) + " rebuilt=" + (p2 != null));
            }
        }

        // ---------------------------------------------------------------- item 5: cutscene framing
        // QF9 played every cutscene in Part 1, so the ones that read chapter data (the assembler,
        // the chase gates, the exit) built in the wrong room. Each scene is now set up in its own
        // chapter, and every shot logs how many MX actors project inside the camera viewport.
        IEnumerator C10Cut(string id, string dir, int n)
        {
            if (state == "cinema") EndCinema();
            state = "play";
            bool ok = false;
            try { ok = PlayCinema(id, "play"); }
            catch (System.Exception ex) { Debug.Log("QF10 CUT " + id + " EX " + ex.Message); }
            if (!ok) { Debug.Log("QF10 CUT " + id + " unavailable in part " + (chapter + 1)); state = "play"; yield break; }
            // cinTotalT only accumulates while the scene plays; the real length is the sum of the shots
            float total = 0f;
            foreach (var sh in cin) total += sh.d;
            total = Mathf.Max(0.2f, total);
            // omega_wakes: 6.3 s hanging out of the ceiling, 10.1 s landing, 11.8 s the roar.
            // The generic fractions caught the assembler monitor and the final pull-back, where he is
            // behind the camera. Every other scene uses the same opening/middle/end samples.
            float[] at = id == "omega_wakes" ? new[] { 0.39f, 0.63f, 0.74f } : new[] { 0.06f, 0.45f, 0.82f };
            for (int s = 0; s < 3; s++)
            {
                float t0 = Time.realtimeSinceStartup;
                while (state == "cinema" && cinTotalT < total * at[s] && Time.realtimeSinceStartup - t0 < 20f) yield return null;
                yield return new WaitForEndOfFrame();
                Q10PlayerShot(dir, "cut_" + id + "_" + n + "_" + (s + 1));
                int inf = 0; string names = "";
                foreach (var e in cinActors)
                {
                    if (e == null) continue;
                    // a hanging body's pivot is at its feet: project the renderer bounds, not pivot+1.4
                    var rend = e.GetComponentInChildren<Renderer>();
                    Vector3 centre = rend != null ? rend.bounds.center : e.transform.position + Vector3.up * 1.4f;
                    var vp = player.cam.WorldToViewportPoint(centre);
                    bool vis = vp.z > 0f && vp.x > 0f && vp.x < 1f && vp.y > 0f && vp.y < 1f;
                    if (vis) { inf++; names += e.kind + "@" + vp.x.ToString("0.00") + "," + vp.y.ToString("0.00") + " "; }
                }
                foreach (var fighter in new[] { eOmega, eKabob })
                {
                    if (fighter == null) continue;
                    var rend = fighter.GetComponentInChildren<Renderer>();
                    Vector3 centre = rend != null ? rend.bounds.center : fighter.position + Vector3.up * 1.4f;
                    var vp = player.cam.WorldToViewportPoint(centre);
                    bool vis = vp.z > 0f && vp.x > 0f && vp.x < 1f && vp.y > 0f && vp.y < 1f;
                    if (vis) { inf++; names += "fighter@" + vp.x.ToString("0.00") + "," + vp.y.ToString("0.00") + " "; }
                }
                // cinActors only holds the enemies PlayCinema spawned. The return/lights_out scenes use
                // MXs already in the level (statues, sleepers), so also count every MX body whose renderer
                // bounds centre lands in the viewport. This is a screen-space centre count, not an
                // occlusion/visibility test: the images are the proof of what is on screen. Dedupe by
                // root so an MX with both a Mixamo body and an old rig is not counted twice.
                int worldInf = 0; string worldNames = "";
                var seenMx = new HashSet<Transform>();
                foreach (var bod in Object.FindObjectsByType<MXM2Body>())
                {
                    if (bod == null || bod.body == null) continue;
                    if (!seenMx.Add(bod.transform)) continue;
                    var wr = bod.body.GetComponentInChildren<Renderer>();
                    if (wr == null) continue;
                    var wvp = player.cam.WorldToViewportPoint(wr.bounds.center);
                    if (wvp.z > 0f && wvp.x > 0f && wvp.x < 1f && wvp.y > 0f && wvp.y < 1f) { worldInf++; worldNames += bod.kind + "@" + wvp.x.ToString("0.00") + "," + wvp.y.ToString("0.00") + " "; }
                }
                foreach (var rig in Object.FindObjectsByType<OmegaRig>())
                {
                    if (rig == null) continue;
                    if (!seenMx.Add(rig.transform)) continue;
                    bool anyR = false; var wb = new Bounds();
                    foreach (var wr in rig.GetComponentsInChildren<Renderer>(true))
                    {
                        if (wr == null || !wr.enabled) continue;
                        if (!anyR) { wb = wr.bounds; anyR = true; } else wb.Encapsulate(wr.bounds);
                    }
                    if (!anyR) continue;
                    var wvp = player.cam.WorldToViewportPoint(wb.center);
                    if (wvp.z > 0f && wvp.x > 0f && wvp.x < 1f && wvp.y > 0f && wvp.y < 1f) { worldInf++; worldNames += rig.gameObject.name + "@" + wvp.x.ToString("0.00") + "," + wvp.y.ToString("0.00") + " "; }
                }
                Debug.Log("QF10 CUT " + id + " shot" + (s + 1) + " actors=" + cinActors.Count + " centerInFrame=" + inf +
                          " " + names + " worldCenterInViewport=" + worldInf + " " + worldNames + " cinT=" + cinTotalT.ToString("0.0") + "/" + total.ToString("0.0"));
            }
            if (state == "cinema") EndCinema();
            state = "play";
            yield return PTWait(4);
        }

        IEnumerator QF10Cuts(string dir)
        {
            StartChapter(0, false);
            for (int i = 0; i < 8; i++) yield return null;
            state = "play"; animTest = true; level.blackout = false; level.RelightNow();
            RenderSettings.ambientLight = new Color(0.62f, 0.6f, 0.64f); RenderSettings.fog = false;
            yield return C10Cut("return", dir, 0);
            yield return C10Cut("lights_out", dir, 0);

            StartChapter(1, false);
            for (int i = 0; i < 8; i++) yield return null;
            state = "play"; level.blackout = false; level.RelightNow();
            RenderSettings.ambientLight = new Color(0.62f, 0.6f, 0.64f); RenderSettings.fog = false;
            yield return C10Cut("lift_down", dir, 1);
            var ex = enemies.Find(e => e != null && e.kind == "exceller");
            if (ex == null)
            {
                Vector3 sp = player.transform.position + player.transform.forward * 3f;
                ex = Enemy.Spawn("exceller", MX.Tile(sp), chRoot, null, true);
                enemies.Add(ex);
            }
            if (ex != null)
            {
                cinExceller = ex;
                cinBone = ex.transform.position + ex.transform.forward * 3.2f;
                yield return C10Cut("exceller_down", dir, 1);
            }
            else Debug.Log("QF10 CUT exceller_down has no Exceller body to aim at");

            StartChapter(2, false);
            for (int i = 0; i < 8; i++) yield return null;
            state = "play"; level.blackout = false; level.RelightNow();
            RenderSettings.ambientLight = new Color(0.62f, 0.6f, 0.64f); RenderSettings.fog = false;
            SetFlag("liftkey_built");
            yield return C10Cut("omega_wakes", dir, 2);
            var cfg = J.D(J.Get(ch, "chase_cfg"));
            cinGates = new List<Vector2Int>();
            if (cfg != null && J.Has(cfg, "final")) foreach (var g in J.L(J.Get(J.D(cfg["final"]), "gates"))) cinGates.Add(J.T(g));
            yield return C10Cut("shutter", dir, 2);
        }

        IEnumerator QF10CutOmega(string dir)
        {
            StartChapter(2, false);
            for (int i = 0; i < 8; i++) yield return null;
            state = "play"; animTest = true; level.blackout = false; level.RelightNow();
            RenderSettings.ambientLight = new Color(0.62f, 0.6f, 0.64f); RenderSettings.fog = false;
            SetFlag("liftkey_built");
            yield return C10Cut("omega_wakes", dir, 2);
        }

        // ---------------------------------------------------------------- item 5b: kill scenes
        // Every MX's death cutscene, three frames each, with the body's renderer bounds projected
        // into the camera so a body that leaves the frame is visible in the log, not just the picture.
        IEnumerator QF10Kills(string dir)
        {
            animTest = false;   // deaths must actually play, not be logged and skipped
            string[] kinds = { "aagar", "kabob", "snicker", "vellum", "teacher", "hush", "echo", "tick",
                               "exceller", "sudden", "allas", "omega", "pup" };
            Vector2Int bt; int cl;
            if (!P2Clearest(new RectInt(0, 0, 0, 0), out bt, out cl)) { Debug.Log("QF10 KILL no floor"); yield break; }
            Vector3 stage = MX.W(bt, level.FloorY(bt, 1) + 0.02f);
            player.Teleport(stage + Vector3.forward * 4f);
            foreach (var kind in kinds)
            {
                // clear whatever the previous death left behind, then put the attacker on a clean stage
                if (killActive) KillCleanup();
                if (scare != null) { StruggleEnd(); Destroy(scare); scare = null; }
                if (fnaf != null) { fnaf.Stop(); Destroy(fnaf.gameObject); fnaf = null; }
                if (js != null) { js.Stop(); Destroy(js.gameObject); js = null; }
                state = "play"; Time.timeScale = 1f; sDark = 0f; sIntro = false;
                player.Teleport(stage + Vector3.forward * 4f);
                player.SnapLook(stage + Vector3.up * 1.5f);
                var e = Enemy.Spawn(kind, bt, chRoot, null, false);
                if (e == null) continue;
                e.enabled = false; e.stun = 0f; e.frozen = false; e.transform.position = stage;
                yield return PTWait(8);
                // Die() takes the FNAF overlay first and returns before the kill-cutscene copy exists.
                // That is why the first kill matrix was 12 wall-only frames. Build the same scare copy
                // Die() builds, then hand it straight to KillBegin() / the scare director.
                state = "dead"; deadT = 0f;
                deathKind = kind; deathWhy = "Caught by " + MXData.Name(kind) + ".";
                ui = ""; msg = ""; sub = "";
                scare = new GameObject("Jumpscare");
                scare.transform.SetParent(player.cam.transform, false);
                float sheetH = OmegaRig.SheetName(kind) != null ? OmegaRig.SheetHeight(kind, 3.4f) : 0f;
                scare.transform.localPosition = sheetH > 0f ? new Vector3(0, -sheetH * 0.88f, sheetH * 0.42f) :
                    new Vector3(0, kind == "pup" ? -0.75f : (kind == "exceller" ? -2.75f : (kind == "omega" ? -3.65f : (kind == "aagar" ? -2.95f : (kind == "kabob" ? -2.3f : (kind == "teacher" || kind == "snicker" ? -3.3f : -2.05f))))), kind == "pup" ? 0.75f : (kind == "omega" ? 1.65f : (kind == "aagar" ? 1.4f : (kind == "kabob" ? 1.2f : (kind == "teacher" || kind == "snicker" ? 1.5f : 1.05f)))));
                scare.transform.localRotation = Quaternion.Euler(0, 180, 0);
                MXModel.Build(kind, scare.transform, 1f, null);
                var scareRigQf = scare.GetComponentInChildren<OmegaRig>();
                var scareBodyQf = MXM2View.Scare(kind, scare.transform, scareRigQf, 1f);
                if (scareBodyQf != null)
                {
                    var sAnimQf = scareBodyQf.GetComponentInChildren<Animator>();
                    if (sAnimQf != null) sAnimQf.CrossFade("Scream", 0.1f, 0, 0f);
                }
                var sl = scare.AddComponent<Light>();
                sl.type = LightType.Point; sl.range = 4f; sl.intensity = 3f; sl.color = MXModel.EyeColor(kind);
                MX.SetLayer(scare, 2);
                // Spawn() does not put the attacker in the enemies list, so KillBegin() cannot hide
                // this staged copy; left alive it doubled the MX in the wide non-kill scares.
                if (e != null) { Destroy(e.gameObject); e = null; }
                bool killCut = KillBegin(kind);
                if (!killCut) { BeginScare(kind); if (!sIntro) StruggleStart(kind); }
                // The kill cutscenes run 5.4-9.6 s, so three frames bunched into the first two
                // seconds only ever showed the opening beat. Spread them across the real length:
                // deadT is the scene clock and SCARE_LEN is exactly that length for a kill cutscene.
                float total = killCut ? SCARE_LEN : 3.0f;
                Debug.Log("QF10 KILL " + kind + " begin killCut=" + killCut + " scare=" + (scare != null) + " state=" + state + " length=" + total.ToString("0.0"));
                float[] at = { 0.30f, 0.60f, 0.88f };
                for (int s = 0; s < 3; s++)
                {
                    float tw = Time.realtimeSinceStartup;
                    while (state == "dead" && deadT < total * at[s] && Time.realtimeSinceStartup - tw < 15f) yield return null;
                    Q10PlayerShot(dir, "kill_" + kind + "_" + (s + 1));
                    Transform bodyT = scare != null ? scare.transform : player.transform;
                    var rend = bodyT.GetComponentInChildren<Renderer>();
                    Vector3 c = rend != null ? rend.bounds.center : bodyT.position + Vector3.up * 1.4f;
                    var vp = player.cam.WorldToViewportPoint(c);
                    bool vis = vp.z > 0f && vp.x > 0f && vp.x < 1f && vp.y > 0f && vp.y < 1f;
                    Debug.Log("QF10 KILL " + kind + " shot" + (s + 1) + " state=" + state + " killActive=" + killActive + " scare=" + (scare != null) + " centerInFrame=" + vis +
                              " vp=" + vp.ToString("0.00") + " bodyY=" + c.y.ToString("0.00") + " deadT=" + deadT.ToString("0.00"));
                    yield return PTWait(4);
                }
                if (killActive) KillCleanup();
                if (scare != null) { StruggleEnd(); Destroy(scare); scare = null; }
                sDark = 0f; sIntro = false; Time.timeScale = 1f; state = "play";
                if (e != null) { enemies.Remove(e); Destroy(e.gameObject); }
                yield return PTWait(14);
            }
        }

        // the cutscene animation library itself: three MXCutAnim clips on a real body in frame
        IEnumerator QF10Poses(string dir)
        {
            Vector2Int bt; int cl;
            if (!P2Clearest(new RectInt(0, 0, 0, 0), out bt, out cl)) yield break;
            Vector3 stage = MX.W(bt, level.FloorY(bt, 1) + 0.02f);
            var e = Enemy.Spawn("kabob", bt, chRoot, null, false);
            if (e == null) yield break;
            // frozen=true makes MXM2Body force Idle and stop the animator before the cutscene branch,
            // so the clips below would never be seen. Keep the AI off instead, not the body frozen.
            e.enabled = false; e.stun = 999f; e.frozen = false; e.transform.position = stage; e.transform.rotation = Quaternion.identity;
            player.Teleport(stage + Vector3.forward * 4.5f);
            player.SnapLook(stage + Vector3.up * 1.8f);
            yield return PTWait(12);
            var bod = e.GetComponentInChildren<MXM2Body>();
            string[] clips = { "CS_Grab", "CS_Roar", "CS_Crawl" };
            string[] tags = { "Grab", "Roar", "Crawl" };
            for (int i = 0; i < clips.Length; i++)
            {
                bool ok = MXCutAnim.Play(bod, clips[i]);
                yield return PTWait(24);
                Q10PlayerShot(dir, "pose_" + tags[i]);
                var rend = e.GetComponentInChildren<Renderer>();
                Vector3 c = rend != null ? rend.bounds.center : e.transform.position + Vector3.up * 1.4f;
                var vp = player.cam.WorldToViewportPoint(c);
                bool vis = vp.z > 0f && vp.x > 0f && vp.x < 1f && vp.y > 0f && vp.y < 1f;
                Debug.Log("QF10 POSE " + clips[i] + " played=" + ok + " centerInFrame=" + vis + " vp=" + vp.ToString("0.00"));
            }
            enemies.Remove(e); Destroy(e.gameObject);
        }

        // debug + evidence route for the fight: build the ending, wait for the brawl, film the cutscene
        IEnumerator QF10Fight(string dir)
        {
            animTest = false;
            StartEnding(0);
            endAuto = true;
            float t0 = Time.realtimeSinceStartup;
            while (ePhase != "brawl" && Time.realtimeSinceStartup - t0 < 150f) yield return null;
            Debug.Log("QF10 FIGHT phase=" + ePhase + " at " + (Time.realtimeSinceStartup - t0).ToString("0.0") + "s omega=" + (eOmega != null) + " kabob=" + (eKabob != null));
            yield return C10Cut("kabob_fight", dir, 3);
            endAuto = false;
        }

        // ---------------------------------------------------------------- item 6: chase-end walls
        // QF9 only sprinted into the ending corridor. The other chase is Part 3's run to the shutter:
        // probe the shutter line and the exit throat the player is funnelled into, at sprint speed.
        IEnumerator QF10Walls(string dir)
        {
            StartChapter(2, false);
            for (int i = 0; i < 8; i++) yield return null;
            state = "play"; animTest = true;
            level.blackout = false; level.RelightNow();
            BeginChase();
            for (int i = 0; i < 4; i++) yield return null;
            foreach (var e in enemies) if (e != null) { e.frozen = true; e.stun = 999f; }
            // close the final shutter the way the last lever does, then sprint into the closed line
            Lever fin = null; foreach (var lv in levers) if (lv.final) fin = lv;
            if (fin != null)
            {
                foreach (var g in fin.gateGos) if (g != null) g.SetActive(true);
                foreach (var gt in fin.gates) level.dynBlock[gt.x, gt.y] = true;
                fin.done = true; trapDone = true;
                var gl = new System.Text.StringBuilder();
                foreach (var gt in fin.gates) gl.Append(gt + " ");
                Debug.Log("QF10 WALL closed final shutter at " + fin.gates.Count + " gates: " + gl + " lever=" + fin.tile);
            }
            // the whole line from five tiles back: the gate cubes are 3.4 m tall, the player is 1 m from
            // one in the spot close-ups, where the flashlight only shows texture.
            Q10Shot(MX.W(new Vector2Int(39, 56), 1.7f), MX.W(new Vector2Int(39, 51), 1.7f), dir, "wall_shutter_wide", 62f);
            var spots = new[] { new Vector2Int(39, 52), new Vector2Int(39, 53), new Vector2Int(44, 52), new Vector2Int(35, 52), new Vector2Int(39, 57) };
            var dirs = new[] { new Vector3(0, 0, 1), new Vector3(1, 0, 0), new Vector3(0, 0, -1), new Vector3(-1, 0, 0) };
            var dn = new[] { "N", "E", "S", "W" };
            foreach (var t in spots)
            {
                // a picture of the closed line itself, looking north at the shutter, before the probes
                Vector3 shotP = MX.W(t, 0.2f);
                player.Teleport(shotP);
                player.SnapLook(shotP + Vector3.forward * 8f);
                yield return PTWait(3);
                Q10PlayerShot(dir, "wall_" + t.x + "_" + t.y + "_closed");
                for (int di = 0; di < dirs.Length; di++)
                {
                    Vector3 p0 = MX.W(t, 0.2f);
                    player.Teleport(p0);
                    player.SnapLook(p0 + dirs[di]);
                    yield return PTWait(3);
                    float t0 = Time.realtimeSinceStartup;
                    while (Time.realtimeSinceStartup - t0 < 1.0f)
                    {
                        player.cc.Move(dirs[di] * 6f * Time.deltaTime);
                        yield return null;
                    }
                    Vector3 p1 = player.transform.position;
                    float trav = Vector3.Distance(new Vector3(p0.x, 0, p0.z), new Vector3(p1.x, 0, p1.z));
                    Vector2Int e1 = MX.Tile(p1);
                    bool outside = e1.x < 0 || e1.y < 0 || e1.x >= level.W || e1.y >= level.H;
                    bool inWall = !outside && level.staticBlock[e1.x, e1.y];
                    Debug.Log("QF10 WALL ch3 spot=" + t + " dir=" + dn[di] + " to=" + p1.ToString("0.00") +
                              " travelled=" + trav.ToString("0.00") + " tile=" + e1 + " outside=" + outside + " inWall=" + inWall +
                              (trav > 5.0f ? " OPEN" : ""));
                }
            }
            Debug.Log("QF10 WALL done: Part 4's chase ends in the ending corridor already probed by QF9 (corridor_end 8.85 m)");
        }

        // ---------------------------------------------------------------- item 2/3: the objective UI
        IEnumerator QF10UI(string dir)
        {
            state = "play"; animTest = true; dormantFlag = null;
            player.cc.enabled = true;
            player.Teleport(new Vector3(112f, 1.05f, -86f));
            player.SnapLook(new Vector3(150f, 2.4f, -86f));
            // chapter start: the objective notification and the controls line both come up
            objForce = true; objT = 0f; hudPlayT = 0f; objLast = "";
            // the editor renders this heavy scene at only a few fps in the background, so the UI run is
            // driven by the HUD's own play clock, not by frame counts
            while (hudPlayT < 0.45f) yield return null;
            yield return PTShot(dir, "ui_01_fadein");
            Debug.Log("QF10 UI fadein hudPlayT=" + hudPlayT.ToString("0.00") + " objT=" + objT.ToString("0.00"));
            while (hudPlayT < 1.6f) yield return null;
            yield return PTShot(dir, "ui_02_visible");
            Debug.Log("QF10 UI visible hudPlayT=" + hudPlayT.ToString("0.00") + " objT=" + objT.ToString("0.00"));
            while (hudPlayT < 5.4f) yield return null;
            yield return PTShot(dir, "ui_03_after5");
            Debug.Log("QF10 UI after5 hudPlayT=" + hudPlayT.ToString("0.00") + " objT=" + objT.ToString("0.00"));
            while (hudPlayT < 8.9f) yield return null;
            yield return PTShot(dir, "ui_04_after8_8");
            Debug.Log("QF10 UI after8_8 hudPlayT=" + hudPlayT.ToString("0.00") + " objT=" + objT.ToString("0.00"));
            // an objective change brings it back for another five seconds
            flags["shutter_on"] = true;
            while (objT > 4.4f) yield return null;
            yield return PTShot(dir, "ui_05_changed");
            Debug.Log("QF10 UI changed objT=" + objT.ToString("0.00") + " text=" + Objective());
            while (objT > 0.05f) yield return null;
            yield return PTShot(dir, "ui_06_changed_after5");
            Debug.Log("QF10 UI changed+5 objT=" + objT.ToString("0.00"));
            // the pause menu's OBJECTIVES section with a few steps done
            flags["shutter_on"] = true; flags["door_kitchen"] = true; flags["pantry_open"] = true; flags["card_red"] = true; flags["theater_gen"] = true;
            paused = true; gfxOpen = false;
            yield return PTWait(4);
            yield return PTShot(dir, "ui_07_pause_objectives");
            paused = false;
            yield return PTWait(4);
        }

        // ---------------------------------------------------------------- item 1: the center room
        IEnumerator QF10Room(string dir)
        {
            // the theater is x 106..156, z -72..-100; the stage front is x=144
            Vector3 entrance = new Vector3(109f, 2.3f, -86f);
            Vector3 centre = new Vector3(126f, 2.3f, -86f);
            Vector3 stage = new Vector3(148f, 3.2f, -86f);
            Q10Shot(entrance, new Vector3(150f, 3.4f, -86f), dir, "room_1_entrance");
            Q10Shot(centre, new Vector3(150f, 3.4f, -86f), dir, "room_2_centre");
            Q10Shot(new Vector3(126f, 2.3f, -74.5f), new Vector3(148f, 3.2f, -88f), dir, "room_3_left");
            Q10Shot(new Vector3(126f, 2.3f, -97.5f), new Vector3(148f, 3.2f, -84f), dir, "room_4_right");
            Q10Shot(new Vector3(116f, 8.5f, -86f), new Vector3(150f, 2f, -86f), dir, "room_5_high", 70f);
            Q10Shot(new Vector3(150f, 3.2f, -86f), new Vector3(110f, 2.2f, -86f), dir, "room_6_fromstage");
            // brighter wide shot for diagnosis: the hall as the player sees it with the house lights up
            var oldAmb = RenderSettings.ambientLight; var oldFog = RenderSettings.fog;
            RenderSettings.ambientLight = new Color(0.95f, 0.92f, 0.95f); RenderSettings.fog = false;
            Q10Shot(new Vector3(108.5f, 11f, -86f), new Vector3(148f, 1f, -86f), dir, "room_7_bright", 78f);
            Q10Shot(new Vector3(126f, 9f, -72f), new Vector3(130f, 0f, -92f), dir, "room_8_top", 80f);
            RenderSettings.ambientLight = oldAmb; RenderSettings.fog = oldFog;

            // what actually stands in the walking band: a capsule the size of the player, on a 0.5 m grid
            var hits = new Dictionary<string, int>();
            int free = 0, solid = 0;
            for (float x = 109f; x <= 143f; x += 0.5f)
                for (float z = -98f; z <= -74f; z += 0.5f)
                {
                    Vector3 p = new Vector3(x, 0.5f, z);
                    var cols = Physics.OverlapCapsule(p, p + Vector3.up * 1.4f, 0.34f, ~0, QueryTriggerInteraction.Ignore);
                    string nm = null;
                    foreach (var c in cols)
                    {
                        if (c == null) continue;
                        if (c.transform == player.transform || c.GetComponentInParent<Player>() != null) continue;
                        // ignore the floor/deck itself: anything whose top is below the knee is walkable
                        if (c.bounds.max.y < 0.55f) continue;
                        nm = c.name; break;
                    }
                    if (nm == null) { free++; continue; }
                    solid++;
                    string key = nm.Replace("(Clone)", "").Trim();
                    if (!hits.ContainsKey(key))
                    {
                        string path = key;
                        var tr = cols.Length > 0 && cols[0] != null ? cols[0].transform : null;
                        for (int k = 0; k < 3 && tr != null; k++) { tr = tr.parent; if (tr != null) path = tr.name + "/" + path; }
                        Debug.Log("QF10 BLOCK " + key + " at " + new Vector3(x, 0f, z).ToString("0.0") + " path=" + path);
                    }
                    hits[key] = (hits.ContainsKey(key) ? hits[key] : 0) + 1;
                }
            var scTr = GameObject.Find("stage_curtain");
            Debug.Log("QF10 CURTAIN has_model=" + Grand.Has("curtain") + " stage_curtain=" + (scTr != null ? scTr.transform.position.ToString("0.0") + " scale=" + scTr.transform.localScale.ToString("0.00") : "none"));
            foreach (var tr in Object.FindObjectsByType<Transform>())
                if (tr != null && tr.name.ToLowerInvariant().Contains("curtain"))
                {
                    var rs = tr.GetComponentsInChildren<Renderer>(true);
                    if (rs.Length == 0) continue;
                    var bb = rs[0].bounds; foreach (var r1 in rs) bb.Encapsulate(r1.bounds);
                    Debug.Log("QF10 CURTAIN obj=" + tr.name + " pos=" + tr.position.ToString("0.0") + " size=" + bb.size.ToString("0.0") + " renderers=" + rs.Length);
                }
            var sb = new System.Text.StringBuilder();
            foreach (var kv in hits) sb.Append(kv.Key + "=" + kv.Value + " ");
            Debug.Log("QF10 ROOM grid free=" + free + " blocked=" + solid + " by: " + sb);
            int inRoom = 0, big = 0;
            var parents = new Dictionary<string, int>();
            foreach (var r0 in Object.FindObjectsByType<Renderer>())
            {
                if (r0 == null || r0.GetComponentInParent<Camera>() != null) continue;
                var b = r0.bounds; var c = b.center;
                if (c.x > 108f && c.x < 143f && c.z > -99f && c.z < -73f && b.size.y > 0.2f)
                {
                    inRoom++;
                    if (b.size.x > 6f || b.size.z > 6f)
                    {
                        big++;
                        var p = r0.transform; string path = p.name;
                        for (int k = 0; k < 3 && p.parent != null; k++) { p = p.parent; path = p.name + "/" + path; }
                        parents[path] = (parents.ContainsKey(path) ? parents[path] : 0) + 1;
                    }
                }
            }
            var pb = new System.Text.StringBuilder();
            foreach (var kv in parents) pb.Append(kv.Key + "=" + kv.Value + " ");
            Debug.Log("QF10 ROOM renderers_in_auditorium=" + inRoom + " oversized=" + big + " " + pb);
            yield return PTWait(4);
        }

        // a capsule the size of the player swept from the west door to the stage front
        bool Q10Clear(Vector3 a, Vector3 b, out string hit)
        {
            hit = "";
            Vector3 d = b - a; float dist = d.magnitude; if (dist < 0.01f) return true;
            var cap = player.cc;
            float r = cap != null ? cap.radius : 0.35f;
            float h = cap != null ? Mathf.Max(0.2f, cap.height - r * 2f) : 1.4f;
            Vector3 p0 = a + Vector3.up * (r + 0.05f), p1 = p0 + Vector3.up * h;
            RaycastHit hh;
            if (Physics.CapsuleCast(p0, p1, r, d.normalized, out hh, dist, ~0, QueryTriggerInteraction.Ignore))
            {
                hit = hh.collider != null ? hh.collider.name + "@" + hh.distance.ToString("0.00") + " y=" + hh.point.y.ToString("0.00") : "?";
                return false;
            }
            return true;
        }

        IEnumerator QF10Walk(string dir)
        {
            state = "play"; animTest = true; dormantFlag = null;
            player.cc.enabled = true;
            // stand at the west door of the theater, look at the stage
            Vector3 start = new Vector3(108.5f, 1.05f, -86f);
            player.Teleport(start);
            player.SnapLook(new Vector3(150f, 2.2f, -86f));
            yield return PTWait(10);
            var lines = new[] { -86f, -80f, -92f, -76f, -96f };
            int blocked = 0;
            foreach (float z in lines)
            {
                string hit;
                bool ok = Q10Clear(new Vector3(108.5f, 1.0f, z), new Vector3(143.4f, 1.0f, z), out hit);
                if (!ok) blocked++;
                Debug.Log("QF10 WALK lane_z=" + z.ToString("0.0") + " " + (ok ? "CLEAR" : "BLOCKED by " + hit));
            }
            // actually walk it: drive the controller east down the middle, steering round anything
            Vector3 goal = new Vector3(143f, 0f, -86f);
            float travelled = 0f, t0 = Time.time;
            Vector3 prev = player.transform.position;
            int stuckFrames = 0;
            for (int f = 0; f < 420 && Time.time - t0 < 9f; f++)
            {
                Vector3 p = player.transform.position;
                Vector3 to = goal - p; to.y = 0;
                if (to.magnitude < 1.5f) break;
                Vector3 dirv = to.normalized;
                // nudge sideways if the way ahead is blocked at knee height
                string hit;
                if (!Q10Clear(p + Vector3.up * 0f, p + dirv * 1.2f, out hit))
                {
                    dirv = Vector3.Cross(Vector3.up, dirv).normalized;
                }
                player.cc.Move((dirv * 3.2f * Time.deltaTime) + Vector3.down * 9.8f * Time.deltaTime * Time.deltaTime);
                Vector3 np = player.transform.position;
                float moved = MX.Flat(np, prev); travelled += moved; prev = np;
                if (moved < 0.001f) stuckFrames++;
                yield return null;
            }
            Debug.Log("QF10 WALK end tile=" + MX.Tile(player.transform.position) + " travelled=" + travelled.ToString("0.0") + "m stuckFrames=" + stuckFrames + " lanesBlocked=" + blocked);
            Q10Shot(player.transform.position + Vector3.up * 1.5f, player.transform.position + Vector3.up * 1.5f + player.transform.forward * 5f, dir, "walk_end");
            // and look back the way we came
            Q10Shot(player.transform.position + Vector3.up * 1.5f, new Vector3(110f, 2f, -86f), dir, "walk_back");
            yield return PTWait(4);
        }
    }
}
