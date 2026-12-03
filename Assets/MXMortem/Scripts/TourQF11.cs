// SESSION QF11 - evidence routes. Writes to Omega3D/tour/qf11/.
// Sub-runs: before / signs / posters / tv / lean / slide / cuts / kills / fight / puzzles / ui / deaths / sweep.
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace MXMortem
{
    public partial class Game
    {
        Camera Q11Eye(Vector3 pos, Vector3 look, float fov = 60f, bool lit = true)
        {
            var go = new GameObject("qf11_cam");
            var cam = go.AddComponent<Camera>();
            cam.fieldOfView = fov; cam.nearClipPlane = 0.02f; cam.farClipPlane = 300f;
            cam.cullingMask &= ~(1 << ViewModel.LAYER);
            cam.transform.position = pos; cam.transform.LookAt(look);
            EnablePost(cam);
            if (lit)
            {
                var l = new GameObject("qf11_light").AddComponent<Light>();
                l.type = LightType.Point; l.range = 20f; l.intensity = 2.2f; l.color = new Color(1f, 0.95f, 0.9f);
                l.transform.SetParent(cam.transform, false); l.transform.localPosition = new Vector3(0f, 1.4f, 1.6f);
            }
            return cam;
        }

        void Q11Grab(Camera cam, int size, string dir, string nm)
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

        void Q11Shot(Vector3 pos, Vector3 look, string dir, string nm, float fov = 60f, int size = 960, bool lit = true)
        {
            Q11Grab(Q11Eye(pos, look, fov, lit), size, dir, nm);
        }

        void Q11Lights()
        {
            state = "play"; animTest = true; dormantFlag = null;
            level.blackout = false; level.RelightNow();
            RenderSettings.ambientLight = new Color(0.55f, 0.53f, 0.58f);
            RenderSettings.fog = false;
            if (player != null) { player.cam.enabled = true; player.flashOn = true; }
            foreach (var e in enemies) if (e != null) e.stun = 0f;
        }

        static string Q11Slug(string s)
        {
            var o = new System.Text.StringBuilder();
            foreach (char c in s.ToLowerInvariant())
                o.Append(char.IsLetterOrDigit(c) ? c : '_');
            return o.ToString().Trim('_');
        }

        IEnumerator Q11Ch(int part)
        {
            if (state == "cinema") EndCinema();
            if (chapter != part) StartChapter(part, false);
            for (int i = 0; i < 8; i++) yield return null;
            Q11Lights();
            yield return null;
        }

        IEnumerator QF11(string dir, string what)
        {
            Application.runInBackground = true;
            if (what.StartsWith("before")) yield return Q11Before(dir);
            else if (what.StartsWith("afterall")) { yield return Q11Signs(dir, "after"); yield return Q11Posters(dir, "after"); yield return Q11TV(dir, "after"); yield return Q11Slide(dir); yield return Q11Lean(dir, "after"); }
            else if (what.StartsWith("signs")) yield return Q11Signs(dir, "after");
            else if (what.StartsWith("posters")) yield return Q11Posters(dir, "after");
            else if (what.StartsWith("tv")) yield return Q11TV(dir, "after");
            else if (what.StartsWith("lean")) yield return Q11Lean(dir, "after");
            else if (what.StartsWith("slide")) yield return Q11Slide(dir);
            else if (what.StartsWith("cutch4")) yield return Q11CutsPart(dir, 2, "shutter");
            else if (what.StartsWith("cutsomega")) yield return Q11CutsPart(dir, 2, "omega_wakes");
            else if (what.StartsWith("cutsopen")) yield return Q11CutsPart(dir, 0, "opening");
            else if (what.StartsWith("cutlift")) yield return Q11CutsPart(dir, 1, "lift_down");
            else if (what.StartsWith("cuts")) yield return Q11Cuts(dir);
            else if (what.StartsWith("kills")) yield return Q11Kills(dir);
            else if (what.StartsWith("fight")) yield return Q11Fight(dir);
            else if (what.StartsWith("puzzles")) yield return Q11Puzzles(dir);
            else if (what.StartsWith("ui")) yield return Q11UI(dir);
            else if (what.StartsWith("deaths")) yield return Q11Deaths(dir);
            else if (what.StartsWith("menus")) yield return Q11Menus(dir);
            else if (what.StartsWith("sweep")) yield return Q11Sweep(dir);
            else if (what.StartsWith("pauseproof")) yield return Q11PauseProof(dir);
            else Debug.Log("QF11 unknown sub-run " + what);
        }

        IEnumerator Q11Before(string dir)
        {
            yield return Q11Ch(0);
            yield return Q11Signs(dir, "before");
            yield return Q11Posters(dir, "before");
            yield return Q11TV(dir, "before");
            yield return Q11Lean(dir, "before");
            yield return Q11Slide(dir);
        }

        // ---------------------------------------------------------------- 5a: every sign in mx_map.json
        IEnumerator Q11Signs(string dir, string phase)
        {
            var signs = J.L(MXData.Map["signs"]);
            var root = GameObject.Find("Signs");
            if (root == null) { Debug.Log("QF11 SIGN no Signs root"); yield break; }
            int n = Mathf.Min(signs.Count, root.transform.childCount);
            Debug.Log("QF11 SIGN phase=" + phase + " map=" + signs.Count + " built=" + root.transform.childCount);
            for (int i = 0; i < n; i++)
            {
                var l = J.L(signs[i]);
                string txt = J.S(l[2]);
                var sg = root.transform.GetChild(i);
                Vector3 p = sg.position;
                var tile = MX.Tile(p);
                // the sign now hangs on a wall: its local -Z (readable side) points into the room
                Vector3 chosen = -sg.forward; chosen.y = 0f;
                if (chosen.sqrMagnitude < 0.01f) chosen = Vector3.forward;
                chosen.Normalize();
                // nearest wall from the sign, and how far the board sits off it
                float best = 99f; string wall = "-";
                var dirs = new[] { Vector3.forward, Vector3.back, Vector3.left, Vector3.right };
                foreach (var d in dirs)
                {
                    RaycastHit h;
                    if (Physics.Raycast(p, d, out h, 8f, ~(1 << 2), QueryTriggerInteraction.Ignore) && h.distance < best)
                    { best = h.distance; wall = h.collider != null ? h.collider.name : "?"; }
                }
                Vector3 camP = p + chosen * 2.6f + Vector3.up * 0.15f;
                Q11Shot(camP, p, dir, "sign_" + i.ToString("00") + "_" + Q11Slug(txt) + "_" + phase, 55f, 960);
                Debug.Log("QF11 SIGN phase=" + phase + " i=" + i + " text='" + txt + "' tile=" + tile +
                          " pos=" + p.ToString("0.00") + " nearestWall=" + best.ToString("0.00") + "m " + wall +
                          " cam=" + camP.ToString("0.00"));
                yield return PTWait(2);
            }
            yield return PTWait(2);
        }

        // ---------------------------------------------------------------- 5b: old vs new posters
        IEnumerator Q11Posters(string dir, string phase)
        {
            var roots = new List<Transform>();
            foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
                if (t != null && t.name.StartsWith("posters_")) roots.Add(t);
            roots.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
            Debug.Log("QF11 POSTER phase=" + phase + " roots=" + roots.Count);
            foreach (var r in roots)
            {
                string area = r.name.Substring(8);
                Transform first = null;
                foreach (var c in r.GetComponentsInChildren<Transform>(true))
                    if (c != null && c.name.StartsWith("poster_") && c.GetComponentInChildren<Renderer>() != null) { first = c; break; }
                if (first != null)
                {
                    Vector3 p = first.position;
                    Vector3 f = first.forward;
                    if (f.sqrMagnitude < 0.01f) f = Vector3.forward;
                    f.Normalize();
                    Q11Shot(p + f * 4.2f + Vector3.up * 0.2f, p, dir, "poster_" + Q11Slug(area) + "_" + phase, 52f, 960);
                }
                // a wide of the room, too: the old painted sheets were not children of the new poster roots
                var rect = MX.Area(area);
                if (rect.width > 0)
                {
                    Vector3 c = MX.W(new Vector2(rect.x + rect.width * 0.5f, rect.y + rect.height * 0.5f), 3.2f);
                    Vector3 look = first != null ? first.position : c + Vector3.forward * 5f;
                    Q11Shot(c, look, dir, "posterwide_" + Q11Slug(area) + "_" + phase, 70f, 960);
                }
                Debug.Log("QF11 POSTER phase=" + phase + " area=" + area + " poster=" + (first != null ? first.name : "NONE"));
                yield return PTWait(2);
            }
        }

        // ---------------------------------------------------------------- 5c: VHS caption glass fit
        IEnumerator Q11TV(string dir, string phase)
        {
            yield return Q11Ch(0);
            if (tapeTVs.Count == 0) { Debug.Log("QF11 TV no tape stations"); yield break; }
            // the first cart on the map can be a prop with no glass; use the first station that has one
            TapeTV tv = null;
            foreach (var c in tapeTVs) if (c != null && c.screen != null && c.body != null) { tv = c; break; }
            if (tv == null) { Debug.Log("QF11 TV no station with a screen"); yield break; }
            Debug.Log("QF11 TV using station tape=" + tv.tapeId + " root=" + tv.root.position.ToString("0.00"));
            PlayTapeAt(tv);
            tv.t = 6f;
            tv.playing = true; tv.done = false;
            // the longest line in the game's tape text, so this is the worst case, not a friendly one
            ShowTapeLine(tv, "GOODMAN: The MXM programme was never about toys. It was about putting something that never sleeps behind every smile in this building, and you are standing in the middle of it.");
            yield return null;
            Vector3 sp = tv.screen.transform.position;
            Vector3 f = -tv.root.forward; f.y = 0; if (f.sqrMagnitude < 0.01f) f = Vector3.back; f.Normalize();
            Vector3 camP = sp + f * 0.9f + Vector3.up * 0.01f;
            Q11Shot(camP, sp, dir, "tv_caption_" + phase, 34f, 960, false);
            Q11Shot(sp + f * 2.4f + Vector3.up * 0.25f, sp, dir, "tv_wide_" + phase, 50f, 960, false);
            var b = tv.body != null ? tv.body.GetComponent<Renderer>().bounds : new Bounds(sp, Vector3.zero);
            var s = tv.screen.bounds;
            Debug.Log("QF11 TV phase=" + phase + " line='" + tv.body.text.Replace("\n", " / ") + "' bodySize=" + b.size.ToString("0.000") +
                      " screenSize=" + s.size.ToString("0.000") + " inside=" + (b.min.x >= s.min.x - 0.002f && b.max.x <= s.max.x + 0.002f && b.min.y >= s.min.y - 0.002f && b.max.y <= s.max.y + 0.002f));
            tv.playing = false; tv.done = true; tv.playing = false;
        }

        // ---------------------------------------------------------------- 5d: Omega's run lean
        IEnumerator Q11Lean(string dir, string phase)
        {
            yield return Q11Ch(2);
            Vector2Int bt; int cl;
            if (!P2Clearest(new RectInt(0, 0, 0, 0), out bt, out cl)) { Debug.Log("QF11 LEAN no floor"); yield break; }
            Vector3 stage = MX.W(bt, level.FloorY(bt, 1) + 0.02f);
            var e = Enemy.Spawn("omega", bt, chRoot, null, false);
            if (e == null) { Debug.Log("QF11 LEAN no omega"); yield break; }
            e.enabled = false; e.stun = 999f; e.frozen = false;
            e.transform.position = stage; e.transform.rotation = Quaternion.LookRotation(Vector3.right);
            yield return PTWait(10);
            var bod = e.GetComponentInChildren<MXM2Body>();
            if (bod == null || bod.anim == null) { Debug.Log("QF11 LEAN no Mixamo body"); yield break; }
            MXM2Body.forceState = "Run"; MXM2Body.forceSpeed = 4.3f;
            yield return PTWait(45);
            float sum = 0f, max = 0f, last = 0f; int n = 0;
            for (int i = 0; i < 60; i++)
            {
                yield return new WaitForEndOfFrame();
                var hips = bod.anim.GetBoneTransform(HumanBodyBones.Hips);
                if (hips == null || bod.head == null) continue;
                last = Vector3.Angle(bod.head.position - hips.position, Vector3.up);
                sum += last; if (last > max) max = last; n++;
            }
            Vector3 right = e.transform.right; right.y = 0; right.Normalize();
            Vector3 bp = e.transform.position;
            Q11Shot(bp + right * 6f + Vector3.up * 2.0f, bp + Vector3.up * 2.0f, dir, "omega_run_side_" + phase, 44f, 1280);
            Q11Shot(bp + e.transform.forward * 6f + Vector3.up * 2.0f, bp + Vector3.up * 2.0f, dir, "omega_run_front_" + phase, 44f, 1280);
            Debug.Log("QF11 LEAN phase=" + phase + " omega samples=" + n + " avg=" + (n > 0 ? (sum / n).ToString("0.0") : "-") +
                      " max=" + max.ToString("0.0") + " final=" + last.ToString("0.0") + " threshold=15");
            MXM2Body.forceState = ""; MXM2Body.forceSpeed = 0f;
            enemies.Remove(e); Destroy(e.gameObject);
            yield return PTWait(4);
        }

        // ---------------------------------------------------------------- 5e: stride / foot slide for all 13
        IEnumerator Q11Slide(string dir)
        {
            yield return Q11Ch(2);
            string[] kinds = { "aagar", "kabob", "snicker", "vellum", "teacher", "hush", "echo", "tick",
                               "exceller", "sudden", "allas", "omega", "pup" };
            Vector2Int bt; int cl;
            if (!P2Clearest(new RectInt(0, 0, 0, 0), out bt, out cl)) { Debug.Log("QF11 SLIDE no floor"); yield break; }
            Vector3 stage = MX.W(bt, level.FloorY(bt, 1) + 0.02f);
            var lines = new List<string>();
            foreach (var kind in kinds)
            {
                var e = Enemy.Spawn(kind, bt, chRoot, null, false);
                if (e == null) { lines.Add(kind + " SPAWN-FAIL"); continue; }
                e.enabled = false; e.stun = 0f; e.frozen = false;
                e.transform.position = stage;
                var bod = e.GetComponentInChildren<MXM2Body>();
                for (int i = 0; i < 8; i++) yield return null;
                if (bod == null) { lines.Add(kind + " NO-BODY"); enemies.Remove(e); Destroy(e.gameObject); continue; }
                float walk = 0f, run = 0f;
                float win = (kind == "vellum" || kind == "omega") ? 19f : 3.2f;
                yield return MeasureStride(bod, e, "Walk", x => walk = x, win);
                yield return MeasureStride(bod, e, "Run", x => run = x, 3.2f);
                float tw = MXM2Body.Ref(bod.mx, "Walk", bod.height);
                float tr = MXM2Body.Ref(bod.mx, "Run", bod.height);
                string line = "QF11 SLIDE " + kind + " walk=" + walk.ToString("0.00") + " table=" + tw.ToString("0.00") +
                              " drift=" + (tw > 0.01f ? ((walk - tw) / tw * 100f).ToString("0") + "%" : "-") +
                              " run=" + run.ToString("0.00") + " table=" + tr.ToString("0.00") +
                              " drift=" + (tr > 0.01f ? ((run - tr) / tr * 100f).ToString("0") + "%" : "-");
                // The AI cannot be relied on to chase a teleported player in a test stage, so move the
                // body itself at a walking pace on open floor and measure the planted sole. This is the
                // same animator/state/speed-matcher path a patrol uses, without the nav layer.
                Vector3 mdir = Vector3.forward; float mbest = -1f;
                foreach (var d in new[] { Vector3.forward, Vector3.back, Vector3.left, Vector3.right })
                {
                    int nOk = 0;
                    for (int k = 1; k <= 6; k++)
                    {
                        var q = bt + new Vector2Int(Mathf.RoundToInt(d.x) * k, Mathf.RoundToInt(-d.z) * k);
                        if (!level.Walkable(q) || level.IsProp(q)) break;
                        nOk++;
                    }
                    if (nOk > mbest) { mbest = nOk; mdir = d; }
                }
                e.enabled = false; e.stun = 0f; e.frozen = false; bod.cutscene = false;
                e.transform.rotation = Quaternion.LookRotation(mdir);
                MXM2Body.forceState = "Walk"; MXM2Body.forceSpeed = 2.0f;
                for (int i = 0; i < 20; i++) yield return null;   // settle the Walk crossfade
                bod.ResetSlide();
                Vector3 p0 = e.transform.position; float mtt = 0f; int mframes = 0;
                while (Vector3.Distance(p0, e.transform.position) < 2.0f && mframes < 240)
                {
                    float mdt = Mathf.Max(Time.deltaTime, 0.0001f);
                    e.transform.position += mdir * 2.0f * mdt;
                    mtt += mdt; mframes++;
                    yield return null;
                }
                MXM2Body.forceState = ""; MXM2Body.forceSpeed = 0f;
                line += " footSlide=" + bod.slideAvg.ToString("0.00") + "m/s max=" + bod.slideMax.ToString("0.00") +
                        " n=" + bod.slideSamples + " moved=" + Vector3.Distance(p0, e.transform.position).ToString("0.00") +
                        " in=" + mtt.ToString("0.00") + "s";
                Vector3 ep = e.transform.position; Vector3 fw = e.transform.forward; fw.y = 0; if (fw.sqrMagnitude < 0.01f) fw = Vector3.forward;
                Vector3 side = Vector3.Cross(Vector3.up, fw.normalized);
                Q11Shot(ep + side * 4.5f + fw * 1.2f + Vector3.up * 1.8f, ep + Vector3.up * 1.5f, dir, "slide_" + kind, 55f, 960);
                lines.Add(line);
                enemies.Remove(e); Destroy(e.gameObject);
                yield return PTWait(2);
            }
            foreach (var l in lines) Debug.Log(l);
        }

        // ---------------------------------------------------------------- 2: three stills of every cutscene
        IEnumerator Q11CutOne(string id, int part, string dir)
        {
            yield return Q11Ch(part);
            bool ok = false;
            try { ok = PlayCinema(id, "play"); }
            catch (System.Exception ex) { Debug.Log("QF11 CUT " + id + " EX " + ex.Message); }
            if (!ok) { Debug.Log("QF11 CUT " + id + " unavailable in part " + (part + 1)); yield break; }
            float total = 0f; foreach (var sh in cin) total += sh.d; total = Mathf.Max(0.2f, total);
            float[] at = id == "omega_wakes" ? new[] { 0.39f, 0.63f, 0.72f, 0.91f } : new[] { 0.06f, 0.45f, 0.82f };
            for (int s = 0; s < at.Length; s++)
            {
                float t0 = Time.realtimeSinceStartup;
                while (state == "cinema" && cinTotalT < total * at[s] && Time.realtimeSinceStartup - t0 < 20f) yield return null;
                yield return new WaitForEndOfFrame();
                if (id == "omega_wakes" && s != 1 && s != 3)
                {
                    Enemy ca = null;
                    foreach (var e in cinActors) if (e != null && e.kind == "omega") { ca = e; break; }
                    Vector3 hp = Vector3.zero;
                    Vector3 hc = Vector3.zero;
                    if (ca != null && C11Head(ca.transform, out hp))
                        hc = s == 2 ? Vector3.zero : C11PickHeadCam(ca.transform, 3.6f, 5.0f);
                    if (ca != null && s == 2)
                    {
                        Q10PlayerShot(dir, "cut_" + id + "_" + (s + 1));
                    }
                    else if (ca != null && hc != Vector3.zero)
                        Q11Shot(hc, hp, dir, "cut_" + id + "_" + (s + 1), 48f, 960);
                    else Q10PlayerShot(dir, "cut_" + id + "_" + (s + 1));
                }
                else Q10PlayerShot(dir, "cut_" + id + "_" + (s + 1));
                int inf = 0; string names = "";
                foreach (var e in cinActors)
                {
                    if (e == null) continue;
                    var rend = e.GetComponentInChildren<Renderer>();
                    Vector3 c = rend != null ? rend.bounds.center : e.transform.position + Vector3.up * 1.4f;
                    var vp = player.cam.WorldToViewportPoint(c);
                    bool vis = vp.z > 0f && vp.x > 0f && vp.x < 1f && vp.y > 0f && vp.y < 1f;
                    if (vis) { inf++; names += e.kind + "@" + vp.x.ToString("0.00") + "," + vp.y.ToString("0.00") + " "; }
                }
                foreach (var f in new[] { eOmega, eKabob })
                {
                    if (f == null) continue;
                    var rend = f.GetComponentInChildren<Renderer>();
                    Vector3 c = rend != null ? rend.bounds.center : f.position + Vector3.up * 1.4f;
                    var vp = player.cam.WorldToViewportPoint(c);
                    bool vis = vp.z > 0f && vp.x > 0f && vp.x < 1f && vp.y > 0f && vp.y < 1f;
                    if (vis) { inf++; names += "fighter@" + vp.x.ToString("0.00") + "," + vp.y.ToString("0.00") + " "; }
                }
                if (cinExceller != null)
                {
                    var rend = cinExceller.GetComponentInChildren<Renderer>();
                    Vector3 c = rend != null ? rend.bounds.center : cinExceller.transform.position + Vector3.up * 1.4f;
                    var vp = player.cam.WorldToViewportPoint(c);
                    bool vis = vp.z > 0f && vp.x > 0f && vp.x < 1f && vp.y > 0f && vp.y < 1f;
                    if (vis) inf++;
                    names += "exceller@" + vp.x.ToString("0.00") + "," + vp.y.ToString("0.00") + " ";
                }
                Debug.Log("QF11 CUT " + id + " shot" + (s + 1) + " centerInFrame=" + inf + " " + names +
                          " cinT=" + cinTotalT.ToString("0.0") + "/" + total.ToString("0.0"));
            }
            if (state == "cinema") EndCinema();
            yield return PTWait(4);
        }

        // One cutscene only: used while fixing a single camera without replaying the whole route.
        IEnumerator Q11CutsPart(string dir, int part, string id)
        {
            yield return Q11CutOne(id, part, dir);
        }

        IEnumerator Q11Cuts(string dir)
        {
            yield return Q11CutOne("return", 0, dir);
            yield return Q11CutOne("lights_out", 0, dir);
            yield return Q11CutOne("lift_down", 1, dir);
            // exceller_down needs the Exceller body in Part 2
            yield return Q11Ch(1);
            var ex = enemies.Find(e => e != null && e.kind == "exceller");
            if (ex == null)
            {
                ex = Enemy.Spawn("exceller", MX.Tile(player.transform.position + player.transform.forward * 3f), chRoot, null, true);
                if (ex != null) enemies.Add(ex);
            }
            if (ex != null)
            {
                cinExceller = ex;
                cinBone = ex.transform.position + ex.transform.forward * 3.2f;
                yield return Q11CutOne("exceller_down", 1, dir);
            }
            else Debug.Log("QF11 CUT exceller_down has no Exceller body");
            yield return Q11Ch(2);
            SetFlag("liftkey_built");
            yield return Q11CutOne("omega_wakes", 2, dir);
            var cfg = J.D(J.Get(ch, "chase_cfg"));
            cinGates = new List<Vector2Int>();
            if (cfg != null && J.Has(cfg, "final")) foreach (var g in J.L(J.Get(J.D(cfg["final"]), "gates"))) cinGates.Add(J.T(g));
            yield return Q11CutOne("shutter", 2, dir);
        }

        IEnumerator Q11Kills(string dir)
        {
            yield return Q11Ch(0);
            yield return QF10Kills(dir);
        }

        // ---------------------------------------------------------------- 1: the new fight
        // provisional beat sampler; the final choreography replaces the shot list and this samples each beat
        IEnumerator C11Cut(string dir)
        {
            if (state == "cinema") EndCinema();
            state = "play";
            bool ok = PlayCinema("kabob_fight", "play");
            if (!ok) { Debug.Log("QF11 FIGHT cutscene unavailable"); yield break; }
            float total = 0f; foreach (var sh in cin) total += sh.d; total = Mathf.Max(0.2f, total);
            float[] ats = { 0.06f, 0.21f, 0.36f, 0.51f, 0.75f, 0.91f };
            for (int s = 0; s < 6; s++)
            {
                float at = ats[s];
                float t0 = Time.realtimeSinceStartup;
                while (state == "cinema" && cinTotalT < total * at && Time.realtimeSinceStartup - t0 < 20f) yield return null;
                yield return new WaitForEndOfFrame();
                Q10PlayerShot(dir, "fight_beat" + (s + 1));
                Debug.Log("QF11 FIGHT beat" + (s + 1) + " shot=" + cinI + " t=" + cinTotalT.ToString("0.0") + "/" + total.ToString("0.0") +
                          " kabob=" + Q11ViewBox(eKabob) + " omega=" + Q11ViewBox(eOmega));
            }
            if (state == "cinema") EndCinema();
        }

        IEnumerator Q11Fight(string dir)
        {
            animTest = false;
            StartEnding(0);
            endAuto = true;
            float t0 = Time.realtimeSinceStartup;
            while (ePhase != "brawl" && Time.realtimeSinceStartup - t0 < 150f) yield return null;
            Debug.Log("QF11 FIGHT phase=" + ePhase + " at " + (Time.realtimeSinceStartup - t0).ToString("0.0") + "s omega=" + (eOmega != null) + " kabob=" + (eKabob != null));
            yield return C11Cut(dir);
            endAuto = false;
        }

        // the viewport box of an actor's skinned mesh: x/y within 0..1 means fully inside the picture
        string Q11ViewBox(Transform t)
        {
            if (t == null || player == null || player.cam == null) return "none";
            // the first renderer on Omega can be the thin cable, whose bounds run past his head and
            // feet; measure the biggest mesh (the body) so the check reflects what is on screen
            Renderer rend = null; float rv = 0f;
            foreach (var r in t.GetComponentsInChildren<Renderer>())
            {
                var s = r.bounds.size; float v = s.x * s.y * s.z;
                if (v > rv) { rv = v; rend = r; }
            }
            if (rend == null) return "none";
            var b = rend.bounds;
            float x0 = 9f, x1 = -9f, y0 = 9f, y1 = -9f; bool front = false;
            for (int ci = 0; ci < 8; ci++)
            {
                var p = new Vector3((ci & 1) == 0 ? b.min.x : b.max.x,
                                    (ci & 2) == 0 ? b.min.y : b.max.y,
                                    (ci & 4) == 0 ? b.min.z : b.max.z);
                var vp = player.cam.WorldToViewportPoint(p);
                if (vp.z <= 0.05f) continue;
                front = true;
                if (vp.x < x0) x0 = vp.x; if (vp.x > x1) x1 = vp.x;
                if (vp.y < y0) y0 = vp.y; if (vp.y > y1) y1 = vp.y;
            }
            if (!front) return "behind";
            bool inside = x0 >= 0f && x1 <= 1f && y0 >= 0.115f && y1 <= 0.885f;
            return (inside ? "IN " : "OUT ") + x0.ToString("0.00") + ".." + x1.ToString("0.00") + "," +
                   y0.ToString("0.00") + ".." + y1.ToString("0.00") + " h=" + b.size.y.ToString("0.0") + " fov=" + player.cam.fieldOfView.ToString("0.0");
        }

        IEnumerator Q11Puzzles(string dir)
        {
            // ---------------- chapter 2: the Pups feed (2 fuses)
            yield return Q11Ch(1);
            var box = puzzles.Find(x => x.id == "pup_fusebox");
            var door2 = pdoors.Find(x => x.id == "pupfuse");
            if (box == null || door2 == null) Debug.Log("QF11 PUZZLE ch2 MISSING puzzle=" + (box != null) + " door=" + (door2 != null));
            else
            {
                Vector3 bp = box.go.transform.position, bf = -box.go.transform.forward;
                Q11Shot(bp + bf * 2.6f + Vector3.up * 1.55f, bp + Vector3.up * 1.25f, dir, "puzzle_ch2_box_before", 56f);
                var note2 = puzzles.Find(x => x.id == "pup_feed_note");
                if (note2 != null)
                {
                    Vector3 np = note2.go.transform.position, nf = -note2.go.transform.forward;
                    Q11Shot(np + nf * 2.2f + Vector3.up * 1.55f, np + Vector3.up * 1.35f, dir, "puzzle_ch2_clue", 48f);
                }

                fuses = 0; UsePuzzle(box); yield return PTWait(3);
                Debug.Log("QF11 PUZZLE ch2 empty-attempt fuses=0 solved=" + Flag("pupfuse_power") + " doorOpen=" + DoorShouldOpen(door2));
                fuses = 2; UsePuzzle(box); yield return PTWait(6);
                Debug.Log("QF11 PUZZLE ch2 solved=" + Flag("pupfuse_power") + " doorOpen=" + DoorShouldOpen(door2) + " fuses=" + fuses);
                Q11Shot(bp + bf * 2.6f + Vector3.up * 1.55f, bp + Vector3.up * 1.25f, dir, "puzzle_ch2_box_solved", 56f);
                Q11Shot(MX.W(new Vector2(79.5f, 29f), 1.8f), MX.W(new Vector2(83f, 29f), 1.8f), dir, "puzzle_ch2_door_open", 60f);
                // save/restart with the chapter: the flag and the open door must come back
                checkpoint = SaveCheckpoint(); RestartDebug(); yield return PTWait(12);
                var d2 = pdoors.Find(x => x.id == "pupfuse");
                Debug.Log("QF11 PUZZLE ch2 after-restart flag=" + Flag("pupfuse_power") + " door=" + (d2 != null) + " open=" + (d2 != null && DoorShouldOpen(d2)));
                Q11Shot(MX.W(new Vector2(79.5f, 29f), 1.8f), MX.W(new Vector2(83f, 29f), 1.8f), dir, "puzzle_ch2_after_restart", 60f);
            }

            // ---------------- chapter 3: the poster-code keypad
            yield return Q11Ch(2);
            var pad3 = puzzles.Find(x => x.id == "genhall_pad");
            var door3 = pdoors.Find(x => x.id == "genhall_code");
            if (pad3 == null || door3 == null) Debug.Log("QF11 PUZZLE ch3 MISSING puzzle=" + (pad3 != null) + " door=" + (door3 != null));
            else
            {
                Vector3 kp = pad3.go.transform.position, kf = -pad3.go.transform.forward;
                Q11Shot(kp + kf * 2.4f + Vector3.up * 1.55f, kp + Vector3.up * 1.35f, dir, "puzzle_ch3_keypad_before", 56f);
                // face the poster wall, not the corridor: the four digits must be readable together
                var c6 = puzzles.Find(x => x.id == "genhall_poster_6");
                var c9 = puzzles.Find(x => x.id == "genhall_poster_9");
                if (c6 != null && c9 != null)
                {
                    Vector3 cc = (c6.go.transform.position + c9.go.transform.position) * 0.5f;
                    Vector3 cf = -c6.go.transform.forward;
                    Q11Shot(cc + cf * 4.6f + Vector3.up * 1.55f, cc + Vector3.up * 1.25f, dir, "puzzle_ch3_posters", 86f);
                }
                else Q11Shot(MX.W(new Vector2(81.5f, 62f), 2.4f), MX.W(new Vector2(85f, 62f), 1.8f), dir, "puzzle_ch3_posters", 65f);
                // the hall pillars hide the outer posters from the wide angle; capture each digit face-on
                foreach (var cd in new[] { "genhall_poster_6", "genhall_poster_4", "genhall_poster_1", "genhall_poster_9" })
                {
                    var cp = puzzles.Find(x => x.id == cd);
                    if (cp == null) continue;
                    Vector3 cpos = cp.go.transform.position, cdir = -cp.go.transform.forward;
                    Q11Shot(cpos + cdir * 2.2f + Vector3.up * 1.55f, cpos + Vector3.up * 1.55f, dir, "puzzle_ch3_" + cd.Substring(cd.Length - 1), 45f);
                }

                uiPuzzle = pad3; keyEntry = "";
                KeypadPress("0"); KeypadPress("0"); KeypadPress("0"); KeypadPress("0"); KeypadPress("OK");
                yield return PTWait(3);
                Debug.Log("QF11 PUZZLE ch3 wrong-code solved=" + Flag("genhall_code") + " entry='" + keyEntry + "'");
                uiPuzzle = pad3; keyEntry = "";
                KeypadPress("6"); KeypadPress("4"); KeypadPress("1"); KeypadPress("9"); KeypadPress("OK");
                yield return PTWait(6);
                Debug.Log("QF11 PUZZLE ch3 solved=" + Flag("genhall_code") + " doorOpen=" + DoorShouldOpen(door3));
                Q11Shot(kp + kf * 2.4f + Vector3.up * 1.55f, kp + Vector3.up * 1.35f, dir, "puzzle_ch3_keypad_solved", 56f);
                Q11Shot(MX.W(new Vector2(84.5f, 63.5f), 1.8f), MX.W(new Vector2(84.5f, 67f), 1.8f), dir, "puzzle_ch3_door_open", 60f);
                checkpoint = SaveCheckpoint(); RestartDebug(); yield return PTWait(12);
                var d3b = pdoors.Find(x => x.id == "genhall_code");
                Debug.Log("QF11 PUZZLE ch3 after-restart flag=" + Flag("genhall_code") + " door=" + (d3b != null) + " open=" + (d3b != null && DoorShouldOpen(d3b)));
                Q11Shot(MX.W(new Vector2(84.5f, 63.5f), 1.8f), MX.W(new Vector2(84.5f, 67f), 1.8f), dir, "puzzle_ch3_after_restart", 60f);
            }

            // ---------------- chapter 4: the stage-light cue
            yield return Q11Ch(3);
            var lights = puzzles.Find(x => x.id == "yard_lights");
            var door4 = pdoors.Find(x => x.id == "yard_lights");
            if (lights == null || door4 == null) Debug.Log("QF11 PUZZLE ch4 MISSING puzzle=" + (lights != null) + " door=" + (door4 != null));
            else
            {
                Vector3 lp = lights.go.transform.position, lf = -lights.go.transform.forward;
                Q11Shot(lp + lf * 2.5f + Vector3.up * 1.45f, lp + Vector3.up * 1.35f, dir, "puzzle_ch4_board_before", 58f);
                var cue4 = puzzles.Find(x => x.id == "yard_cue");
                if (cue4 != null)
                {
                    Vector3 cp4 = cue4.go.transform.position, cf4 = -cue4.go.transform.forward;
                    Q11Shot(cp4 + cf4 * 2.2f + Vector3.up * 1.55f, cp4 + Vector3.up * 1.35f, dir, "puzzle_ch4_clue", 48f);
                }
                else Q11Shot(MX.W(new Vector2(105f, 37f), 1.9f) + Vector3.forward * 1.2f, MX.W(new Vector2(105f, 37f), 1.7f), dir, "puzzle_ch4_clue", 55f);

                var lpads = pads.FindAll(x => x.p == lights);
                lpads.Sort((a, b) => a.idx.CompareTo(b.idx));
                if (lpads.Count == 4)
                {
                    PressPad(lpads[0]);   // RED, but the cue opens on AMBER
                    yield return PTWait(3);
                    Debug.Log("QF11 PUZZLE ch4 wrong-lamp pos=" + lightsPos + " solved=" + Flag("yard_lights_done"));
                    foreach (int ix in new[] { 1, 0, 3, 2 }) PressPad(lpads.Find(x => x.idx == ix));
                    yield return PTWait(6);
                    Debug.Log("QF11 PUZZLE ch4 solved=" + Flag("yard_lights_done") + " pos=" + lightsPos + " doorOpen=" + DoorShouldOpen(door4));
                    Q11Shot(lp + lf * 2.5f + Vector3.up * 1.45f, lp + Vector3.up * 1.35f, dir, "puzzle_ch4_board_solved", 58f);
                    Q11Shot(MX.W(new Vector2(104.5f, 34.5f), 1.8f), MX.W(new Vector2(108f, 34.5f), 1.8f), dir, "puzzle_ch4_door_open", 60f);
                    checkpoint = SaveCheckpoint(); RestartDebug(); yield return PTWait(12);
                    var d4b = pdoors.Find(x => x.id == "yard_lights");
                    Debug.Log("QF11 PUZZLE ch4 after-restart flag=" + Flag("yard_lights_done") + " door=" + (d4b != null) + " open=" + (d4b != null && DoorShouldOpen(d4b)));
                    Q11Shot(MX.W(new Vector2(104.5f, 34.5f), 1.8f), MX.W(new Vector2(108f, 34.5f), 1.8f), dir, "puzzle_ch4_after_restart", 60f);
                }
                else Debug.Log("QF11 PUZZLE ch4 pads=" + lpads.Count);
            }
        }

        IEnumerator Q11UI(string dir)
        {
            yield return Q11Ch(0);
            objForce = true; objT = 0f; hudPlayT = 0f; objLast = "";
            while (hudPlayT < 0.45f) yield return null;
            yield return PTShot(dir, "ui_01_fadein");
            while (hudPlayT < 1.6f) yield return null;
            yield return PTShot(dir, "ui_02_visible");
            while (hudPlayT < 15.2f) yield return null;
            yield return PTShot(dir, "ui_03_15s_clear");
            bool ctrl15 = hintsOn && chapter == 0 && hudPlayT < 8.5f;
            Debug.Log("QF11 UI after15 hudPlayT=" + hudPlayT.ToString("0.0") + " objT=" + objT.ToString("0.0") + " controlsHintOn=" + ctrl15 + " text=" + Objective());
            // an objective change fades the bar back in, then it fades away again
            flags["shutter_on"] = true;
            while (objT > 4.4f) yield return null;
            yield return PTShot(dir, "ui_04_changed_fadein");
            Debug.Log("QF11 UI changed objT=" + objT.ToString("0.0") + " text=" + Objective());
            yield return PTWait(3);
            paused = true; gfxOpen = false;
            yield return PTWait(6);
            yield return PTShot(dir, "ui_05_pause_objectives");
            paused = false;
        }

        IEnumerator Q11Deaths(string dir)
        {
            animTest = false;
            string[] kinds = { "aagar", "kabob", "snicker", "vellum", "teacher", "hush", "echo", "tick",
                               "exceller", "sudden", "allas", "omega", "pup" };
            yield return Q11Ch(0);
            Vector2Int bt; int cl;
            if (!P2Clearest(new RectInt(0, 0, 0, 0), out bt, out cl)) { Debug.Log("QF11 DEATH no floor"); yield break; }
            Vector3 stage = MX.W(bt, level.FloorY(bt, 1) + 0.02f);
            foreach (var kind in kinds)
            {
                state = "play"; Time.timeScale = 1f; sDark = 0f; sIntro = false;
                player.Teleport(stage + Vector3.forward * 4f);
                player.SnapLook(stage + Vector3.up * 1.5f);
                checkpoint = SaveCheckpoint();
                Die(kind, "Caught by " + MXData.Name(kind) + ".");
                yield return PTWait(3);
                deathKind = kind;
                deadT = SCARE_LEN + 0.5f;   // skip the scare itself: the checkpoint retry is the test
                yield return PTWait(4);
                if (fnaf != null) { fnaf.Stop(); Destroy(fnaf.gameObject); fnaf = null; }
                if (js != null) { js.Stop(); Destroy(js.gameObject); js = null; }
                if (scare != null) { StruggleEnd(); Destroy(scare); scare = null; }
                RestartFromCheckpoint();
                yield return PTWait(10);
                Vector3 p = player.transform.position;
                int fl = level.FloorAt(p);
                float fy = level.FloorY(MX.Tile(p), fl);
                float sunk = fy - p.y;
                bool ok = state == "play" && sunk < 0.12f;
                Debug.Log("QF11 DEATH kind=" + kind + " retryState=" + state + " chapter=" + (chapter + 1) +
                          " pos=" + p.ToString("0.00") + " floorY=" + fy.ToString("0.00") +
                          " sunk=" + sunk.ToString("0.00") + " OK=" + ok);
                Q10PlayerShot(dir, "death_" + kind + "_retry");
                yield return PTWait(3);
            }
            animTest = true;
        }

        // ---------------------------------------------------------------- 6: boot / menus / credits
        IEnumerator Q11PauseProof(string dir)
        {
            // No preview: set every real prerequisite step, let Objective() choose the current step,
            // then capture the pause menu. This proves the actual chapter data path.
            ptShot = 0;
            string[] target = { "pupfuse_power", "genhall_code", "yard_lights_done" };
            string[] names = { "puzzle_ch2_pause_objectives", "puzzle_ch3_pause_objectives", "puzzle_ch4_pause_objectives" };
            for (int part = 1; part <= 3; part++)
            {
                yield return Q11Ch(part);
                bool reached = false;
                foreach (var item in J.L(J.Get(ch, "steps")))
                {
                    var st = J.D(item);
                    string f = J.GS(st, "flag");
                    if (f == target[part - 1]) { reached = true; break; }
                    if (!string.IsNullOrEmpty(f)) SetFlag(f);
                }
                yield return PTWait(10);
                string real = Objective();
                Debug.Log("QF11 PAUSEPROOF part=" + (part + 1) + " flag=" + target[part - 1] + " reached=" + reached + " objective='" + real + "'");
                paused = true; gfxOpen = false;
                yield return PTWait(6);
                yield return PTShot(dir, names[part - 1]);
                paused = false;
                StartChapter(part, false);
                for (int i = 0; i < 8; i++) yield return null;
                Q11Lights();
                yield return null;
            }
            Debug.Log("QF11 PAUSEPROOF DONE");
        }

        IEnumerator Q11Sweep(string dir)
        {
            for (int part = 0; part < 4; part++)
            {
                yield return Q11Ch(part);
                int nullEnemies = 0, nullItems = 0, nullPuzzles = 0, nullDoors = 0, noRend = 0;
                var seen = new HashSet<string>();
                int dupes = 0;
                foreach (var e in enemies)
                {
                    if (e == null) { nullEnemies++; continue; }
                    if (e.GetComponentInChildren<Renderer>() == null) noRend++;
                }
                foreach (var it in items)
                {
                    if (it == null) nullItems++;
                }
                foreach (var pz in puzzles)
                {
                    if (pz == null) { nullPuzzles++; continue; }
                    if (!seen.Add(pz.id)) dupes++;
                }
                foreach (var pd in pdoors) if (pd == null) nullDoors++;
                Vector2Int pt2 = MX.Tile(player.transform.position);
                float fy = level.FloorY(pt2, 1);
                float py = player.transform.position.y;
                Debug.Log("QF11 SWEEP part=" + (part + 1) + " enemies=" + enemies.Count + " items=" + items.Count +
                          " puzzles=" + puzzles.Count + " pdoors=" + pdoors.Count + " nulls=" +
                          (nullEnemies + nullItems + nullPuzzles + nullDoors) + " dupIds=" + dupes +
                          " enemyNoRenderer=" + noRend + " playerY=" + py.ToString("0.00") + " floorY=" + fy.ToString("0.00"));
                yield return PTWait(4);
            }
            yield return Q11Ch(0);
            Debug.Log("QF11 SWEEP DONE");
        }

        IEnumerator Q11Menus(string dir)
        {
            if (Boot3D.I != null) { Boot3D.I.Stop(); Boot3D.I.Restart(); }
            state = "boot"; bootT = 0f;
            if (Boot3D.I != null) { Boot3D.I.t = 0.95f; Boot3D.I.hold = true; Boot3D.I.Tick(0f); }
            yield return PTWait(6);
            yield return PTShot(dir, "menu_boot_tape");
            if (Boot3D.I != null) Boot3D.I.hold = false;
            yield return PTWait(150);
            if (Boot3D.I != null) Boot3D.I.Stop();
            BeginTape();
            yield return PTWait(80);
            yield return PTShot(dir, "menu_boot_screen");
            introT = INTRO_TITLE + 0.05f;
            yield return PTWait(45);
            yield return PTShot(dir, "menu_title");
            Debug.Log("QF11 MENU after boot state=" + state);
            // Press PLAY the same way the title does (Enter sets menuAction), then prove the run starts.
            menuAction = "play";
            yield return PTWait(12);
            Debug.Log("QF11 MENU after PLAY state=" + state + " chapter=" + chapter);
            yield return PTShot(dir, "menu_play_opening");
            if (state == "cinema") EndCinema();
            GoTitle();
            yield return PTWait(8);
            paused = true; gfxOpen = false;
            yield return PTWait(25);
            yield return PTShot(dir, "menu_options");
            paused = false; gfxOpen = false;
            yield return PTWait(5);
            Debug.Log("QF11 MENU after OPTIONS back state=" + state + " paused=" + paused);
            EnterCredits(); creditsT = 4.5f;
            yield return PTWait(40);
            yield return PTShot(dir, "menu_credits");
            glitchT = 0f; state = "glitch";
            yield return PTWait(35);
            yield return PTShot(dir, "menu_glitch");
            EnterCredits(); creditsT = 999f;
            yield return PTWait(60);
            Debug.Log("QF11 MENU after credits state=" + state);
            yield return PTShot(dir, "menu_title_after_credits");
        }
    }
}
