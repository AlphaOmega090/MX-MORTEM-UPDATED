// MX Mortem - screenshot tour (development tool). Tools > MX Tour sets mx_tour=1 and presses Play; the game then flies
// a camera through every area, saves pictures to Omega3D/tour/, and stops Play mode by itself.
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace MXMortem
{
    public partial class Game
    {
        public static readonly List<string[]> TourShots = new List<string[]>();   // extra shots: name, x, y, h, lookx, looky, lookh

        // a view-model shot: level the look first, so a screenshot hitch can't tilt the camera
        // a third-person look at the player's own body, for checking the leg poses
        IEnumerator BodySide(string dir, string nm)
        {
            var go = new GameObject("BodyCam");
            var c = go.AddComponent<Camera>();
            c.fieldOfView = 42f;
            c.clearFlags = CameraClearFlags.SolidColor; c.backgroundColor = Color.black;
            EnablePost(c);
            Vector3 mid = player.transform.position + Vector3.up * 0.85f;
            go.transform.position = mid - player.transform.right * 3.4f + player.transform.forward * 0.4f;
            go.transform.LookAt(mid);
            player.cam.enabled = false;
            yield return null; yield return null;
            yield return PTShot(dir, nm);
            player.cam.enabled = true;
            Object.Destroy(go);
            yield return PTWait(3);
        }

        // ---------------------------------------------------------------- SESSION P2: live-MX checks
        // The clearest patch of floor inside an area (or the whole map when the area is unknown), so a
        // test MX gets room to patrol and run instead of being spawned against a wall.
        bool P2Clearest(RectInt area, out Vector2Int tile, out int clear)
        {
            tile = Vector2Int.zero; clear = -1;
            int x0 = 1, x1 = level.W - 1, y0 = 1, y1 = level.H - 1;
            if (area.width > 3 && area.height > 3)
            {
                x0 = Mathf.Max(1, area.x); x1 = Mathf.Min(level.W - 1, area.x + area.width);
                y0 = Mathf.Max(1, area.y); y1 = Mathf.Min(level.H - 1, area.y + area.height);
            }
            for (int x = x0; x < x1; x++)
                for (int y = y0; y < y1; y++)
                {
                    var t = new Vector2Int(x, y);
                    if (level.IsWall(t) || !level.Walkable(t) || level.IsProp(t)) continue;
                    int c = 0;
                    for (int dx = -3; dx <= 3; dx++)
                        for (int dy = -3; dy <= 3; dy++)
                        {
                            var u = t + new Vector2Int(dx, dy);
                            if (level.InB(u) && level.Walkable(u) && !level.IsWall(u) && !level.IsProp(u)) c++;
                        }
                    if (c > clear) { clear = c; tile = t; }
                }
            return clear > 0;
        }

        int ClearTilesP2(Vector2Int t, int rad)
        {
            int c = 0;
            for (int dx = -rad; dx <= rad; dx++)
                for (int dy = -rad; dy <= rad; dy++)
                {
                    var u = t + new Vector2Int(dx, dy);
                    if (level.InB(u) && level.Walkable(u) && !level.IsWall(u) && !level.IsProp(u)) c++;
                }
            return c;
        }

        // SESSION P2: what a clip really covers per second. With the MX held still and the clip playing at
        // 1x, the planted foot travels backwards at exactly the speed the clip was authored for; the
        // swing frames are the fast forward outliers, so the 80th percentile of the backward rates is
        // the stance value. This is the number the speed matcher needs, and it cannot be guessed.
        // ================================================================ QF9 evidence
        // A small camera that can be posed anywhere, so the close-ups do not carry the HUD.
        Camera Q9Cam(out RenderTexture rt, out Texture2D px)
        {
            var go = new GameObject("qf9_cam");
            var cam = go.AddComponent<Camera>();
            cam.nearClipPlane = 0.02f; cam.farClipPlane = 260f;
            cam.cullingMask &= ~(1 << ViewModel.LAYER);
            EnablePost(cam);
            rt = new RenderTexture(900, 900, 24);
            px = new Texture2D(900, 900, TextureFormat.RGB24, false);
            cam.targetTexture = rt;
            var l = new GameObject("qf9_light").AddComponent<Light>();
            l.type = LightType.Point; l.range = 18f; l.intensity = 2.2f; l.color = new Color(1f, 0.95f, 0.9f);
            l.transform.SetParent(cam.transform, false);
            l.transform.localPosition = new Vector3(0f, 1.2f, 1.2f);
            return cam;
        }

        void Q9Grab(Camera cam, RenderTexture rt, Texture2D px, string dir, string nm)
        {
            cam.Render();
            RenderTexture.active = rt;
            px.ReadPixels(new Rect(0, 0, 900, 900), 0, 0); px.Apply();
            RenderTexture.active = null;
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(dir, nm + ".png"), px.EncodeToPNG());
        }

        void Q9GrabFrom(Camera src, string dir, string nm)
        {
            if (src == null) return;
            RenderTexture rt; Texture2D px; var cam = Q9Cam(out rt, out px);
            cam.fieldOfView = src.fieldOfView;
            cam.transform.position = src.transform.position;
            cam.transform.rotation = src.transform.rotation;
            Q9Grab(cam, rt, px, dir, nm);
            cam.targetTexture = null; UnityEngine.Object.Destroy(rt); UnityEngine.Object.Destroy(px); UnityEngine.Object.Destroy(cam.gameObject);
        }

        // ---- 1. the start of the game: the return cutscene, every MX a statue
        IEnumerator QF9Intro(string dir)
        {
            string Snap()
            {
                string t = "";
                foreach (var e0 in enemies)
                    if (e0 != null && e0.gameObject.activeInHierarchy)
                        t += e0.kind + "=" + e0.transform.position.ToString("0.000") +
                             "/head " + (e0.head != null ? e0.head.position.ToString("0.000") : "-") + "  ";
                return t;
            }
            foreach (var e0 in enemies) if (e0 != null) e0.frozen = true;
            StartCutscene("return", "card");
            yield return PTWait(25);
            Debug.Log("QF9 STILL A " + Snap());
            yield return PTShot(dir, "intro_a");
            // a real look at one of the frozen MXs, twice, three seconds apart
            RenderTexture rti; Texture2D pxi; var cami = Q9Cam(out rti, out pxi);
            Enemy pick = null;
            foreach (var e0 in enemies) if (e0 != null && e0.kind == "kabob") { pick = e0; break; }
            if (pick == null) foreach (var e0 in enemies) if (e0 != null) { pick = e0; break; }
            if (pick != null)
            {
                Vector3 hp = pick.head != null ? pick.head.position : pick.transform.position + Vector3.up * 2f;
                cami.fieldOfView = 34f;
                cami.transform.position = hp + pick.transform.forward * 6f + Vector3.up * 0.4f;
                cami.transform.LookAt(hp - Vector3.up * 0.3f);
                Q9Grab(cami, rti, pxi, dir, "intro_mx_a");
                var a = pxi.GetPixels32();
                yield return PTWait(180);
                Q9Grab(cami, rti, pxi, dir, "intro_mx_b");
                var b = pxi.GetPixels32();
                int moved = 0;
                for (int i = 0; i < a.Length; i++)
                    if (Mathf.Abs(a[i].r - b[i].r) > 10 || Mathf.Abs(a[i].g - b[i].g) > 10 || Mathf.Abs(a[i].b - b[i].b) > 10) moved++;
                Debug.Log("QF9 STILL pixels_moved=" + moved + " of " + a.Length + " (" + (100f * moved / Mathf.Max(1, a.Length)).ToString("0.000") +
                          "%) with 10/255 tolerance - film grain and the scanline overlay move a few, a breathing body moves far more");
            }
            cami.targetTexture = null; UnityEngine.Object.Destroy(rti); UnityEngine.Object.Destroy(pxi); UnityEngine.Object.Destroy(cami.gameObject);
            yield return PTWait(40);
            Debug.Log("QF9 STILL B " + Snap());
            yield return PTShot(dir, "intro_b");
            // the first area, once the cutscene is over and the MXs are released
            StartChapter(0, false);
            for (int i = 0; i < 12; i++) yield return null;
            if (state == "cinema") EndCinema();
            state = "play";
            yield return PTWait(40);
            Q9GrabFrom(player.cam, dir, "intro_area");
        }

        // ---- 2. Omega 090's TV face, mapped onto the real glass
        IEnumerator QF9Face(string dir)
        {
            Vector2Int bt; int cl;
            if (!P2Clearest(new RectInt(0, 0, 0, 0), out bt, out cl)) { Debug.Log("QF9 face no floor"); yield break; }
            Vector3 stage = MX.W(bt, level.FloorY(bt, 1) + 0.02f);
            Vector3 fc = level.FaceVec(bt); if (fc.sqrMagnitude < 0.01f) fc = Vector3.forward;
            var e = Enemy.Spawn("omega", bt, chRoot, null, false);
            if (e == null) { Debug.Log("QF9 face no spawn"); yield break; }
            e.enabled = false; e.stun = 0f; e.frozen = true;
            e.transform.position = stage; e.transform.rotation = Quaternion.LookRotation(fc);
            var bod = e.GetComponentInChildren<MXM2Body>();
            for (int i = 0; i < 10; i++) yield return null;
            RenderTexture rt; Texture2D px; var cam = Q9Cam(out rt, out px);
            Transform head = e.head;
            foreach (var expr in new[] { "calm", "angry", "demon", "static" })
            {
                MXFace.Set("Omega090", expr);
                if (bod != null && bod.face != null) bod.face.Show(expr);
                yield return PTWait(14);
                Vector3 hp = head != null ? head.position : stage + Vector3.up * 3f;
                Vector3 fwd = head != null ? head.forward : fc;
                if (fwd.sqrMagnitude < 0.01f) fwd = fc;
                // the glass itself: only renderers that hang off the head carry the face
                Vector3 centre = hp; float size = 1.2f;
                if (head != null)
                {
                    foreach (var r in head.GetComponentsInChildren<Renderer>())
                    {
                        if (r == null) continue;
                        var b = r.bounds;
                        if (b.size.x < 0.05f && b.size.y < 0.05f) continue;
                        centre = b.center; size = Mathf.Max(0.35f, Mathf.Max(b.size.x, b.size.y));
                        if (r.name.IndexOf("Screen", System.StringComparison.OrdinalIgnoreCase) >= 0) break;
                    }
                }
                cam.fieldOfView = 30f;
                cam.transform.position = centre + fwd * (size * 2.3f) + Vector3.up * 0.05f;
                cam.transform.LookAt(centre);
                Q9Grab(cam, rt, px, dir, "omega_face_" + expr);
                Debug.Log("QF9 FACE " + expr + " cell=" + (bod != null && bod.face != null ? bod.face.screenCell : -99) +
                          " head=" + hp.ToString("0.00"));
            }
            cam.targetTexture = null;
            UnityEngine.Object.Destroy(rt); UnityEngine.Object.Destroy(px); UnityEngine.Object.Destroy(cam.gameObject);
            enemies.Remove(e); UnityEngine.Object.Destroy(e.gameObject);
        }

        // ---- 3. the chase walls, run into at sprint speed with the real CharacterController
        IEnumerator QF9Walls(string dir)
        {
            BuildEndingSet();
            for (int i = 0; i < 6; i++) yield return null;
            var probes = new[]
            {
                new object[] { "corridor_end",   new Vector3(24f,   0.2f, 231f), new Vector3(0, 0, 1) },
                new object[] { "corridor_right", new Vector3(21f,   0.2f, 236f), new Vector3(1, 0, 0) },
                new object[] { "corridor_left",  new Vector3(27f,   0.2f, 236f), new Vector3(-1, 0, 0) },
                new object[] { "fork_rubble",    new Vector3(26.5f, 0.2f, 241.2f), new Vector3(0, 0, 1) },
                new object[] { "fork_lane",      new Vector3(21.5f, 0.2f, 241.2f), new Vector3(0, 0, 1) },
            };
            foreach (var pr in probes)
            {
                string label = (string)pr[0];
                Vector3 p0 = EO + (Vector3)pr[1];
                Vector3 d = (Vector3)pr[2];
                player.Teleport(p0);
                for (int i = 0; i < 4; i++) yield return null;
                float t0 = Time.realtimeSinceStartup;
                while (Time.realtimeSinceStartup - t0 < 1.6f)
                {
                    player.cc.Move(d * 6f * Time.deltaTime);   // sprint, the same speed the player really runs
                    yield return null;
                }
                Vector3 p1 = player.transform.position;
                Debug.Log("QF9 WALL " + label + " from=" + p0.ToString("0.00") + " to=" + p1.ToString("0.00") +
                          " travelled=" + Vector3.Distance(new Vector3(p0.x, 0, p0.z), new Vector3(p1.x, 0, p1.z)).ToString("0.00"));
                // what is in front of the player now, and did the controller see it
                RaycastHit h;
                string hit = Physics.Raycast(p1 + Vector3.up * 1.2f, d, out h, 3f) ? h.collider.name + "@" + h.distance.ToString("0.00") : "none";
                Debug.Log("QF9 WALL " + label + " ahead=" + hit);
                yield return PTWait(6);
                yield return PTShot(dir, "wall_" + label);
            }
        }

        // ---- 4. every cutscene, start / middle / end
        IEnumerator QF9Cuts(string dir)
        {
            // the 3D cutscenes (Cinema.cs builds these shot lists). Start / middle / end each.
            string[] ids = { "return", "lights_out", "exceller_down", "lift_down", "omega_wakes", "shutter", "kabob_fight" };
            foreach (var id in ids)
            {
                foreach (var e0 in enemies) if (e0 != null) e0.frozen = false;
                if (state != "play") { if (state == "cinema") EndCinema(); state = "play"; }
                bool ok = PlayCinema(id, "play");
                if (!ok) { Debug.Log("QF9 CUT " + id + " unavailable here (its actors only exist in its own scene) - no frames"); state = "play"; yield return PTWait(4); continue; }
                yield return PTWait(8);
                Debug.Log("QF9 CUT " + id + " ok=" + ok + " total=" + cinTotalT.ToString("0.0") + " shots=" + (cin != null ? cin.Count : 0));
                // QF9: start / middle / end of the whole cutscene, not the first two seconds of shot A
                int step = Mathf.Max(8, Mathf.RoundToInt(cinTotalT * 0.4f * 60f));
                Q9GrabFrom(player.cam, dir, "cut_" + id + "_1");
                yield return PTWait(step);
                Q9GrabFrom(player.cam, dir, "cut_" + id + "_2");
                yield return PTWait(step);
                Q9GrabFrom(player.cam, dir, "cut_" + id + "_3");
                if (state == "cinema") EndCinema();
                state = "play";
                yield return PTWait(6);
            }
        }

        // ---- 4b. the Kabob vs Omega brawl, from the real ending (its actors only exist there)
        IEnumerator QF9Brawl(string dir)
        {
            StartEnding(0);
            endAuto = true;
            float t0 = Time.realtimeSinceStartup;
            while (ePhase != "brawl" && Time.realtimeSinceStartup - t0 < 140f) yield return null;
            Debug.Log("QF9 BRAWL phase=" + ePhase + " at " + (Time.realtimeSinceStartup - t0).ToString("0.0") + "s");
            yield return PTWait(20);
            yield return PTShot(dir, "brawl_1");
            yield return PTWait(70);
            yield return PTShot(dir, "brawl_2");
            yield return PTWait(70);
            yield return PTShot(dir, "brawl_3");
            endAuto = false; Inp.autoE = false; Inp.autoClick = false; Inp.autoCtrl = false;
        }

        // ---- 5. a death from every MX: does anybody sink before the scare?
        IEnumerator QF9Deaths(string dir)
        {
            string[] kinds = { "aagar", "kabob", "snicker", "vellum", "teacher", "hush", "echo", "tick",
                               "exceller", "sudden", "allas", "omega", "pup" };
            Vector2Int bt; int cl;
            if (!P2Clearest(new RectInt(0, 0, 0, 0), out bt, out cl)) { Debug.Log("QF9 death no floor"); yield break; }
            Vector3 stage = MX.W(bt, level.FloorY(bt, 1) + 0.02f);
            float floorY = level.FloorY(bt, 1);
            player.Teleport(stage + Vector3.forward * 4f);
            foreach (var kind in kinds)
            {
                var e = Enemy.Spawn(kind, bt, chRoot, null, false);
                if (e != null) { e.enabled = false; e.stun = 0f; e.frozen = false; e.transform.position = stage; }
                yield return PTWait(6);
                float my0 = e != null ? e.transform.position.y : 0f;
                Die(kind, "test");
                yield return PTWait(10);
                float py = player.transform.position.y, ey = e != null ? e.transform.position.y : 0f;
                Debug.Log("QF9 DEATH " + kind + " floor=" + floorY.ToString("0.00") + " playerY=" + py.ToString("0.00") +
                          " mxY=" + my0.ToString("0.00") + "->" + ey.ToString("0.00") + " sinkP=" + (floorY - py).ToString("0.00"));
                yield return PTShot(dir, "death_" + kind + "_1");
                yield return PTWait(30);
                yield return PTShot(dir, "death_" + kind + "_2");
                yield return PTWait(90);
                yield return PTShot(dir, "death_" + kind + "_3");
                if (e != null) { enemies.Remove(e); UnityEngine.Object.Destroy(e.gameObject); }
                yield return PTWait(20);
            }
        }

        // ---- 6. foot slide: the stride each clip really covers against the table
        IEnumerator QF9Slide(string dir)
        {
            string[] kinds = { "aagar", "kabob", "snicker", "vellum", "teacher", "hush", "echo", "tick",
                               "exceller", "sudden", "allas", "omega", "pup" };
            Vector2Int bt; int cl;
            if (!P2Clearest(new RectInt(0, 0, 0, 0), out bt, out cl)) { Debug.Log("QF9 slide no floor"); yield break; }
            Vector3 stage = MX.W(bt, level.FloorY(bt, 1) + 0.02f);
            foreach (var kind in kinds)
            {
                var e = Enemy.Spawn(kind, bt, chRoot, null, false);
                if (e == null) continue;
                e.enabled = false; e.stun = 0f; e.frozen = false;
                e.transform.position = stage;
                var bod = e.GetComponentInChildren<MXM2Body>();
                for (int i = 0; i < 8; i++) yield return null;
                if (bod != null)
                {
                    float v = 0f;
                    // QF9: a 15 s walk clip cannot show its stride in a 3.2 s window, so the slow ones get
                    // a window longer than one full cycle
                    float win = (kind == "vellum" || kind == "omega") ? 19f : 3.2f;
                    yield return MeasureStride(bod, e, "Walk", x => v = x, win);
                    float tbl = MXM2Body.Ref(bod.mx, "Walk", bod.height);
                    Debug.Log("QF9 SLIDE " + kind + " walk measured=" + v.ToString("0.00") + " table=" + tbl.ToString("0.00") +
                              " drift=" + (tbl > 0.01f ? ((v - tbl) / tbl * 100f).ToString("0") + "%" : "-"));
                }
                enemies.Remove(e); UnityEngine.Object.Destroy(e.gameObject);
                yield return PTWait(4);
            }
        }

        IEnumerator MeasureStride(MXM2Body bod, Enemy e, string clip, System.Action<float> done, float window = 3.2f)
        {
            if (bod == null || bod.anim == null || bod.footL == null || e == null) { done(0f); yield break; }
            MXM2Body.forceState = clip;
            MXM2Body.forceMeasure = true;
            for (int i = 0; i < 14; i++) yield return null;      // let the crossfade finish
            // SESSION QF: the old reading took the 80th percentile of the LEFT ankle's backward rate,
            // which is the peak of the swing, not the ground the clip really covers - that is how X
            // came out "walking" at 4.28 m/s and running at 3.51. Now the lower ankle each frame is
            // the planted one, and the distance it travels backwards, summed over several whole cycles
            // and divided by the time, is exactly how fast the body should be moving.
            // SESSION QF (second pass): sum one STEP per ankle plant - from the frame the foot becomes
            // the lower one until it stops being it. That displacement IS the step length, so the sum of
            // the steps over the window divided by the time is the ground the clip covers. The earlier
            // attempts read a percentile of one ankle's rate (the swing peak) or counted only frames that
            // passed a height filter (which dropped a variable slice of the stride), so the same clip
            // measured 1.7 and 3.3 on consecutive runs.
            // The ankles' forward excursion, relative to the body: peak to peak is one step, and the
            // extremes do not depend on where the frames land (a per-frame sum did: the same clip read
            // 1.7 on one run and 3.3 on the next). Two steps per cycle is what every Mixamo locomotion
            // clip is authored as, so the ground speed is 2 * range / clip length.
            float zMin = 999f, zMax = -999f, t0 = Time.time;
            while (Time.time - t0 < window)
            {
                yield return null;
                Vector3 fwd = e.transform.forward; fwd.y = 0f;
                if (fwd.sqrMagnitude < 1e-4f) fwd = Vector3.forward; else fwd.Normalize();
                float a = Vector3.Dot(bod.footL.position - e.transform.position, fwd);
                float b = Vector3.Dot(bod.footR.position - e.transform.position, fwd);
                if (Mathf.Min(a, b) < zMin) zMin = Mathf.Min(a, b);
                if (Mathf.Max(a, b) > zMax) zMax = Mathf.Max(a, b);
            }
            MXM2Body.forceMeasure = false;
            MXM2Body.forceState = "";
            float range = Mathf.Max(0f, zMax - zMin);
            float clipLen = bod.anim.GetCurrentAnimatorClipInfo(0).Length > 0 ? bod.anim.GetCurrentAnimatorClipInfo(0)[0].clip.length : 0f;
            float v = clipLen > 0.05f ? 2f * range / clipLen : 0f;
            Debug.Log("STRIDE3 " + bod.mx + " " + clip + " range=" + range.ToString("0.00") +
                      " clipLen=" + clipLen.ToString("0.00") + " speed=" + v.ToString("0.00") +
                      " elapsed=" + (Time.time - t0).ToString("0.00"));
            done(v);
        }

        // A floor a player can stand on, tiles away from the MX, with a clear line of sight to it.
        bool P2Stand(Vector3 from, int minT, int maxT, out Vector3 stand, out int tiles)
        {
            stand = from; tiles = 0;
            var t0 = MX.Tile(from);
            int f0 = level.FloorAt(from);
            var dirs = new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right,
                               new Vector2Int(1, 1), new Vector2Int(1, -1), new Vector2Int(-1, 1), new Vector2Int(-1, -1) };
            for (int d = maxT; d >= minT; d--)
                foreach (var dir in dirs)
                {
                    var t = t0 + dir * d;
                    if (!level.InB(t) || level.IsWall(t) || !level.Walkable(t) || level.IsProp(t)) continue;
                    var p = MX.W(t, level.FloorY(t, 1) + 0.08f);
                    if (level.FloorAt(p) != f0) continue;
                    Vector3 a = p + Vector3.up * 1.55f, b = from + Vector3.up * 1.5f;
                    Vector3 dd = b - a;
                    if (Physics.Raycast(a, dd.normalized, Mathf.Max(0f, dd.magnitude - 0.4f), ~(1 << 2), QueryTriggerInteraction.Ignore)) continue;
                    stand = p; tiles = d; return true;
                }
            return false;
        }

        // a free camera level with the memory board, out in the seats: what the audience sees of
        // the board and the curtain that is supposed to be hiding it
        IEnumerator BoardCam(string dir, string nm, Vector3 bp)
        {
            var go = new GameObject("BoardCam");
            var c = go.AddComponent<Camera>();
            c.fieldOfView = 40f;
            c.clearFlags = CameraClearFlags.SolidColor; c.backgroundColor = Color.black;
            EnablePost(c);
            // level with the board and just past the curtain: the curtain can only cover what is
            // behind the camera from here, so this frame shows the board itself, uncovered
            Vector3 cp = new Vector3(bp.x - 3.6f, bp.y - 1.1f, bp.z);
            go.transform.position = cp;
            go.transform.LookAt(bp);
            player.cam.enabled = false;
            yield return null; yield return null;
            yield return PTShot(dir, nm);
            player.cam.enabled = true;
            Object.Destroy(go);
            yield return PTWait(4);
        }

        IEnumerator VMShot(string dir, string nm)
        {
            player.SnapLook(player.transform.position + Vector3.up * 1.6f + player.transform.forward * 8f);
            yield return PTShot(dir, nm);
        }

        IEnumerator Tour()
        {
            // The tour is driven from outside the editor (Omega3D/test_command.txt), so it has to keep
            // rendering while Unity is not the focused app - otherwise play mode pauses and no shot is taken.
            Application.runInBackground = true;
            PlayerPrefs.SetInt("mx_tour", 0); PlayerPrefs.Save();
            string only = PlayerPrefs.GetString("mx_tour_only", "");
            int part = 0; string extra = "";
            if (only.Contains("|"))
            {
                var bits = only.Split('|');
                int.TryParse(bits[1], out part);
                if (bits.Length > 2) extra = bits[2];
                only = bits[0];
            }
            yield return null; yield return null;
            if (part > 0) { StartChapter(part, false); yield return null; yield return null; }
            if (only.StartsWith("cine:"))
            {
                string pdir = System.IO.Path.Combine(Application.dataPath, "../Omega3D/tour");
                yield return CineTest(pdir, only.Substring(5), part);
                Debug.Log("MXTOUR done 0");
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
#endif
                yield break;
            }
            if (only == "mxview")
            {
                // SESSION K1: every MX alone on one open patch of floor, filmed FROM THE FRONT, full body,
                // in four states: walk, chase, search, attack. One contact sheet per state.
                string vdir = System.IO.Path.Combine(Application.dataPath, "../Omega3D/tour");
                System.IO.Directory.CreateDirectory(vdir);
                StartChapter(part > 0 ? part : 2, false); for (int i = 0; i < 8; i++) yield return null;
                state = "play"; animTest = true;
                // all thirteen, spawning the ones this part does not field
                string[] allKinds = { "aagar", "echo", "exceller", "hush", "kabob", "omega", "snicker", "sudden", "teacher", "tick", "x", "vellum", "allas" };
                var list = new List<Enemy>(); var seenK = new HashSet<string>();
                foreach (var e in enemies) if (e != null && e.rig != null && seenK.Add(e.kind)) list.Add(e);
                foreach (var k in allKinds)
                {
                    if (seenK.Contains(k)) continue;
                    var ne = Enemy.Spawn(k, MX.Tile(player.transform.position), chRoot);
                    if (ne != null && ne.rig != null) { list.Add(ne); seenK.Add(k); Debug.Log("MXTOUR spawned " + k); }
                    else Debug.Log("MXTOUR could not spawn " + k);
                }
                foreach (var e in enemies) if (e != null) e.gameObject.SetActive(false);

                // the openest tile on the map: a 5x5 patch of walkable floor with no props
                Vector3 stage = player.transform.position; int bestClear = -1;
                for (int x = 1; x < level.W - 1; x++)
                    for (int y = 1; y < level.H - 1; y++)
                    {
                        var t0 = new Vector2Int(x, y);
                        if (level.IsWall(t0) || !level.Walkable(t0) || level.IsProp(t0)) continue;
                        int clear = 0;
                        for (int dx = -4; dx <= 4; dx++)
                            for (int dy = -4; dy <= 4; dy++)
                            {
                                var t1 = t0 + new Vector2Int(dx, dy);
                                if (level.InB(t1) && level.Walkable(t1) && !level.IsWall(t1) && !level.IsProp(t1)) clear++;
                            }
                        if (clear > bestClear) { bestClear = clear; stage = MX.W(t0, level.FloorY(t0, 1) + 0.02f); }
                    }
                var stile = MX.Tile(stage);
                Vector3 stageFace = level.FaceVec(stile); if (stageFace.sqrMagnitude < 0.01f) stageFace = Vector3.back;
                Debug.Log("MXTOUR stage tile=" + stile + " pos=" + stage.ToString("F1") + " clear=" + bestClear + " face=" + stageFace);

                Transform Bone(Transform root, string nm)
                {
                    foreach (var tr in root.GetComponentsInChildren<Transform>(true))
                        if (tr.name.Replace(" ", "").ToLowerInvariant().Contains(nm.ToLowerInvariant())) return tr;
                    return null;
                }
                var heights = new Dictionary<Enemy, float>();
                float Height(Enemy e)
                {
                    if (heights.ContainsKey(e)) return heights[e];
                    var bb0 = new Bounds(e.transform.position + Vector3.up * 1f, Vector3.one * 0.4f); bool any = false;
                    foreach (var sr0 in e.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                    { if (!sr0.gameObject.activeInHierarchy) continue; bb0.Encapsulate(sr0.bounds); any = true; }
                    float hh = any ? bb0.size.y : 2.4f;
                    if (hh < 0.6f)
                    {
                        Transform hd = Bone(e.transform, "Head");
                        Transform lf0 = Bone(e.transform, "LeftToes"); if (lf0 == null) lf0 = Bone(e.transform, "LeftFoot");
                        Transform rf0 = Bone(e.transform, "RightToes"); if (rf0 == null) rf0 = Bone(e.transform, "RightFoot");
                        hh = (hd != null && lf0 != null && rf0 != null) ? hd.position.y - Mathf.Min(lf0.position.y, rf0.position.y) : 2.4f;
                    }
                    heights[e] = Mathf.Clamp(hh, 1.4f, 6f);
                    return heights[e];
                }

                var vcGo = new GameObject("ViewCam"); var vc = vcGo.AddComponent<Camera>();
                vc.fieldOfView = 50f; vc.nearClipPlane = 0.03f; vc.aspect = 1f;
                vc.clearFlags = CameraClearFlags.SolidColor; vc.backgroundColor = new Color(0.03f, 0.03f, 0.045f);
                vc.cullingMask &= ~(1 << ViewModel.LAYER);
                var lgo = new GameObject("ViewLight"); var vl = lgo.AddComponent<Light>();
                vl.type = LightType.Point; vl.range = 40f; vl.intensity = 9f;
                var vrt = new RenderTexture(960, 960, 24); var vpx = new Texture2D(960, 960, TextureFormat.RGB24, false);
                var sheet = new Texture2D(1280, 1280, TextureFormat.RGB24, false);
                var blank = new Color[1280 * 1280]; for (int i = 0; i < blank.Length; i++) blank[i] = Color.black;
                string[] states = { "walk", "jog", "look", "attack" };
                foreach (var st in states)
                {
                    sheet.SetPixels(blank);
                    int cell = 0; var order = new List<string>();
                    foreach (var e in list)
                    {
                        e.gameObject.SetActive(true); if (e.sleeping) e.Wake(false); e.enabled = false;
                        foreach (var sr0 in e.GetComponentsInChildren<SkinnedMeshRenderer>(true)) sr0.updateWhenOffscreen = true;
                        var rig = e.rig; rig.asleep = false; rig.friendly = false;
                        e.transform.position = stage; e.transform.rotation = Quaternion.LookRotation(stageFace);
                        rig.Loop("MX_Idle", 1f);
                        for (int w = 0; w < 4; w++) yield return null;
                        float h = Height(e);
                        Vector3 c = new Vector3(stage.x, stage.y + h * 0.5f, stage.z);
                        float dist = h * 1.6f;
                        Vector3 camPos = c + stageFace * dist + Vector3.up * (h * 0.05f);
                        for (int g = 0; g < 16; g++)
                        {
                            var ct = MX.Tile(camPos);
                            bool bad = !level.InB(ct) || level.IsWall(ct) || level.IsProp(ct) || Physics.CheckSphere(camPos, 0.3f);
                            if (!bad) break;
                            if (dist <= h * 0.85f) { camPos += Vector3.up * 0.5f; continue; }   // nowhere back: lift a little
                            dist -= 0.4f; camPos = c + stageFace * dist + Vector3.up * (h * 0.05f);
                        }
                        vcGo.transform.position = camPos;
                        vcGo.transform.rotation = Quaternion.LookRotation(c - vcGo.transform.position);
                        lgo.transform.position = vcGo.transform.position + Vector3.up * 1.0f;
                        Transform lf = Bone(e.transform, "LeftToes"); if (lf == null) lf = Bone(e.transform, "LeftFoot");
                        Transform rf = Bone(e.transform, "RightToes"); if (rf == null) rf = Bone(e.transform, "RightFoot");
                        float dur = st == "walk" ? 1.9f : st == "jog" ? 1.6f : st == "look" ? 4.2f : 2.0f;
                        float[] marks = new float[6]; for (int m = 0; m < 6; m++) marks[m] = dur * (0.20f + m * 0.15f);
                        int mi = 0; float bestSpread = -1f; Color[] best = null; bool attacked = false; float t = 0f;
                        while (t < dur)
                        {
                            float dt = Time.deltaTime; t += dt;
                            e.transform.position = stage; e.transform.rotation = Quaternion.LookRotation(stageFace);
                            if (st == "walk") rig.Loop("MX_Walk", 1f);
                            else if (st == "jog") rig.Loop("MX_Jog", 1f);
                            else if (st == "look") { if (!attacked) { attacked = true; if (rig.Has("MX_Look")) rig.PlayKill("MX_Look", 1f, 9f); } }
                            else { if (!attacked) { attacked = true; if (rig.Has("MX_Attack")) rig.Loop("MX_Attack", 1f); else rig.PlayKill("Attack", 1f, 3f); } }
                            if (mi < 6 && t >= marks[mi])
                            {
                                mi++;
                                vc.targetTexture = vrt; vc.Render(); RenderTexture.active = vrt;
                                vpx.ReadPixels(new Rect(0, 0, 960, 960), 0, 0); vpx.Apply(); RenderTexture.active = null; vc.targetTexture = null;
                                float spread = (lf != null && rf != null) ? Vector3.Distance(lf.position, rf.position) : 0f;
                                if (spread > bestSpread) { bestSpread = spread; best = vpx.GetPixels(); }
                            }
                            yield return null;
                        }
                        if (best != null)
                        {
                            var one = new Texture2D(960, 960, TextureFormat.RGB24, false); one.SetPixels(best); one.Apply();
                            System.IO.File.WriteAllBytes(System.IO.Path.Combine(vdir, "mxk_" + e.kind + "_" + st + ".jpg"), one.EncodeToJPG(88));
                            var tile = new Color[320 * 320];
                            for (int y = 0; y < 320; y++)
                                for (int x = 0; x < 320; x++)
                                    tile[y * 320 + x] = best[(y * 3) * 960 + x * 3];
                            sheet.SetPixels((cell % 4) * 320, (3 - cell / 4) * 320, 320, 320, tile);
                            Object.Destroy(one);
                        }
                        Debug.Log("MXK " + st + " " + e.kind + " h=" + h.ToString("0.00") + " spread=" + bestSpread.ToString("0.00") + " cam=" + vcGo.transform.position.ToString("F1"));
                        order.Add(e.kind);
                        cell++;
                        e.gameObject.SetActive(false);
                        yield return null;
                    }
                    sheet.Apply();
                    System.IO.File.WriteAllBytes(System.IO.Path.Combine(vdir, "mxsheet_" + st + ".jpg"), sheet.EncodeToJPG(88));
                    Debug.Log("MXSHEET " + st + " " + string.Join(",", order.ToArray()));
                }
                Debug.Log("MXTOUR mxview done " + list.Count);
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
#endif
                yield break;
            }
            if (only == "mxone")
            {
                // SESSION K1b: one MX on the openest tile, every clip in turn, logging the numbers a
                // broken retarget hides - which avatar the Animator runs, where the humanoid bones sit,
                // the skin's UNCLAMPED bounds and the scale chain from the skin up to the rig root.
                // mxone|<chapter>|<who>
                string who = extra != "" ? extra : "teacher";
                string vdir = System.IO.Path.Combine(Application.dataPath, "../Omega3D/tour");
                System.IO.Directory.CreateDirectory(vdir);
                StartChapter(part > 0 ? part : 2, false); for (int i = 0; i < 8; i++) yield return null;
                state = "play"; animTest = true;
                foreach (var e0 in enemies) if (e0 != null) e0.gameObject.SetActive(false);
                Vector3 stage = player.transform.position; int bestClear = -1;
                for (int x = 1; x < level.W - 1; x++)
                    for (int y = 1; y < level.H - 1; y++)
                    {
                        var t0 = new Vector2Int(x, y);
                        if (level.IsWall(t0) || !level.Walkable(t0) || level.IsProp(t0)) continue;
                        int clear = 0;
                        for (int dx = -4; dx <= 4; dx++)
                            for (int dy = -4; dy <= 4; dy++)
                            {
                                var t1 = t0 + new Vector2Int(dx, dy);
                                if (level.InB(t1) && level.Walkable(t1) && !level.IsWall(t1) && !level.IsProp(t1)) clear++;
                            }
                        if (clear > bestClear) { bestClear = clear; stage = MX.W(t0, level.FloorY(t0, 1) + 0.02f); }
                    }
                var stile = MX.Tile(stage);
                Vector3 stageFace = level.FaceVec(stile); if (stageFace.sqrMagnitude < 0.01f) stageFace = Vector3.back;
                var ne = Enemy.Spawn(who, stile, chRoot);
                if (ne == null || ne.rig == null) { Debug.Log("MXONE cannot spawn " + who); yield break; }
                ne.gameObject.SetActive(true); if (ne.sleeping) ne.Wake(false); ne.enabled = false;
                foreach (var sr0 in ne.GetComponentsInChildren<SkinnedMeshRenderer>(true)) sr0.updateWhenOffscreen = true;
                ne.rig.asleep = false; ne.rig.friendly = false;
                ne.transform.position = stage; ne.transform.rotation = Quaternion.LookRotation(stageFace);
                for (int i = 0; i < 6; i++) yield return null;
                var an = ne.GetComponentInChildren<Animator>(true);
                Debug.Log("MXONE who=" + who + " stage=" + stage.ToString("F2") + " avatar=" + (an != null && an.avatar != null ? an.avatar.name : "none") +
                          " human=" + (an != null && an.isHuman) + " valid=" + (an != null && an.avatar != null && an.avatar.isValid) +
                          " hipsHeight=" + (an != null && an.isHuman && an.avatar != null ? an.humanScale.ToString("F3") : "-"));
                Transform B(string nm)
                {
                    foreach (var tr in ne.GetComponentsInChildren<Transform>(true)) if (tr.name == nm) return tr;
                    return null;
                }
                var vcGo = new GameObject("OneCam"); var vc = vcGo.AddComponent<Camera>();
                vc.fieldOfView = 45f; vc.nearClipPlane = 0.03f; vc.aspect = 1f;
                vc.clearFlags = CameraClearFlags.SolidColor; vc.backgroundColor = new Color(0.03f, 0.03f, 0.045f);
                vc.cullingMask &= ~(1 << ViewModel.LAYER);
                var lgo = new GameObject("OneLight"); var vl = lgo.AddComponent<Light>();
                vl.type = LightType.Point; vl.range = 60f; vl.intensity = 12f;
                var vrt = new RenderTexture(960, 960, 24); var vpx = new Texture2D(960, 960, TextureFormat.RGB24, false);
                string[] sts = { "MX_Idle", "MX_Walk", "MX_Jog", "MX_Look", "MX_Attack" };
                foreach (var cl in sts)
                {
                    ne.transform.position = stage; ne.transform.rotation = Quaternion.LookRotation(stageFace);
                    bool has = ne.rig.Has(cl);
                    ne.rig.Loop(has ? cl : "MX_Idle", 1f);
                    for (int i = 0; i < 24; i++) yield return null;
                    var bb = new Bounds(ne.transform.position + Vector3.up, Vector3.zero); bool any = false; Transform skin0 = null;
                    foreach (var sr in ne.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                    { if (!sr.gameObject.activeInHierarchy || sr.sharedMesh == null) continue; bb.Encapsulate(sr.bounds); any = true; if (skin0 == null) skin0 = sr.transform; }
                    string chain = "";
                    for (var tr = skin0; tr != null && tr != ne.transform.parent; tr = tr.parent)
                        chain += tr.name + "[" + tr.localScale.ToString("F3") + "]<";
                    var hb = B("Hips"); var hd = B("Head"); var lf = B("LeftFoot"); var rf = B("RightFoot"); var lh = B("LeftHand");
                    Debug.Log("MXONE " + cl + " has=" + has + " bbC=" + bb.center.ToString("F2") + " bbS=" + bb.size.ToString("F2") +
                              " hips=" + (hb != null ? hb.position.ToString("F2") : "-") + " head=" + (hd != null ? hd.position.ToString("F2") : "-") +
                              " lfoot=" + (lf != null ? lf.position.ToString("F2") : "-") + " lhand=" + (lh != null ? lh.position.ToString("F2") : "-") +
                              " chain=" + chain);
                    Vector3 c = any ? bb.center : stage + Vector3.up * 1.7f;
                    float r = any ? Mathf.Max(1.2f, bb.size.magnitude * 0.75f) : 4f;
                    vcGo.transform.position = c + stageFace * r + Vector3.up * (r * 0.15f);
                    vcGo.transform.rotation = Quaternion.LookRotation(c - vcGo.transform.position);
                    lgo.transform.position = vcGo.transform.position + Vector3.up * 1.0f;
                    vc.targetTexture = vrt; vc.Render(); RenderTexture.active = vrt;
                    vpx.ReadPixels(new Rect(0, 0, 960, 960), 0, 0); vpx.Apply(); RenderTexture.active = null; vc.targetTexture = null;
                    System.IO.File.WriteAllBytes(System.IO.Path.Combine(vdir, "mxone_" + who + "_" + cl + ".jpg"), vpx.EncodeToJPG(88));
                    yield return null;
                }
                Debug.Log("MXONE done " + who);
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
#endif
                yield break;
            }
            if (only == "board")
            {
                // SESSION K1c: the memory board from the theater floor, before and after the curtain
                // flies - it must be named on the stage front and fully clear once it is up
                string sdir = System.IO.Path.Combine(Application.dataPath, "../Omega3D/tour");
                System.IO.Directory.CreateDirectory(sdir);
                StartChapter(0, false);
                for (int i = 0; i < 10; i++) yield return null;
                if (state == "cinema") EndCinema();
                state = "play"; animTest = true;
                foreach (var e in enemies) if (e != null) e.gameObject.SetActive(false);
                SetFlag("theater_gen");
                for (int i = 0; i < 90; i++) yield return null;
                level.blackout = false; level.RelightNow();
                // the puzzle object has no name of its own: take the bulbs of the stage_board marquee
                Bounds bb = new Bounds(); bool found = false; int nren = 0;
                foreach (var kv in marquees)
                {
                    if (kv.Key == null || kv.Key.id != "stage_board") continue;
                    foreach (var r in kv.Value)
                    {
                        if (r == null) continue;
                        if (!found) { bb = r.bounds; found = true; } else bb.Encapsulate(r.bounds);
                        nren++;
                    }
                }
                Vector3 bp = found ? bb.center : MX.W(new Vector2Int(74, 42), 6.8f);
                Debug.Log("MXTOUR board found=" + found + " center=" + bp.ToString("F2") + " size=" + bb.size.ToString("F2") + " rend=" + nren +
                          " minY=" + bb.min.y.ToString("F2") + " maxY=" + bb.max.y.ToString("F2"));
                void LogCurtain(string when)
                {
                    var cur = GameObject.Find("stage_curtain");
                    if (cur == null) { Debug.Log("MXTOUR curtain " + when + " NOT FOUND"); return; }
                    var cb = new Bounds(); bool any = false;
                    foreach (var r in cur.GetComponentsInChildren<Renderer>()) { if (r == null) continue; if (!any) { cb = r.bounds; any = true; } else cb.Encapsulate(r.bounds); }
                    Debug.Log("MXTOUR curtain " + when + " bottom=" + cb.min.y.ToString("F2") + " top=" + cb.max.y.ToString("F2") +
                              " z=" + cb.center.z.ToString("F1") + " x=" + cb.center.x.ToString("F1") + " boardMinY=" + bb.min.y.ToString("F2"));
                }
                LogCurtain("before");
                // the board hangs high over the stage, so the seat-side look has to stand well back
                Vector3 stand = MX.W(new Vector2Int(74, 42), 0.05f) + new Vector3(-21f, 0f, 0f);
                player.Teleport(stand);
                player.Face(Vector3.right);
                yield return PTWait(14);
                player.SnapLook(bp - Vector3.up * 0.85f);
                yield return PTWait(10);
                // what actually stands between the seats and the board?
                {
                    Vector3 eye = player.cam.transform.position;
                    Vector3 sight = bp - eye;
                    if (Physics.Raycast(eye, sight.normalized, out RaycastHit hit, sight.magnitude + 0.2f, ~(1 << 2), QueryTriggerInteraction.Ignore))
                        Debug.Log("MXTOUR sightline blocked by '" + hit.collider.name + "' (" + (hit.collider.transform.parent != null ? hit.collider.transform.parent.name : "-") + ") at " + hit.point.ToString("F1"));
                    else Debug.Log("MXTOUR sightline clear to the board");
                }
                yield return PTWait(10);
                player.SnapLook(bp - Vector3.up * 0.85f);   // let the view settle before the proof shot
                yield return PTWait(8);
                msg = ""; sub = "";
                yield return PTShot(sdir, "k1c_curtain_before");
                yield return BoardCam(sdir, "k1c_stage_before", bp);
                player.SnapLook(bp + new Vector3(0f, -4.5f, 0f));
                yield return PTWait(8);
                yield return PTShot(sdir, "k1c_stage_front_before");
                SetFlag("curtain_up");
                for (int i = 0; i < 150; i++) yield return null;
                level.blackout = false; level.RelightNow();
                player.SnapLook(bp);
                yield return PTWait(10);
                msg = ""; sub = "";
                LogCurtain("after");
                yield return PTShot(sdir, "k1c_curtain_after");
                yield return BoardCam(sdir, "k1c_stage_after", bp);
                player.SnapLook(bp + new Vector3(0f, -4.5f, 0f));
                yield return PTWait(8);
                yield return PTShot(sdir, "k1c_stage_front_after");
                // a nearer look from the stage edge: is the board uncovered and its pads lit?
                player.Teleport(MX.W(new Vector2Int(74, 42), 0.05f) + new Vector3(-7f, 0f, 0f));
                yield return PTWait(10);
                player.SnapLook(bp);
                yield return PTWait(8);
                yield return PTShot(sdir, "k1c_board_near");
                animTest = false;
                Debug.Log("MXTOUR board done");
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
#endif
                yield break;
            }
            if (only == "floors2")
            {
                // each new upper floor: an MX starts at the foot of its stairs and has to climb to reach you
                string fdir2 = System.IO.Path.Combine(Application.dataPath, "../Omega3D/tour");
                StartChapter(part > 0 ? part : 3, false); for (int i = 0; i < 6; i++) yield return null;
                state = "play"; animTest = true;   // deaths are logged, not played, so every area still gets its turn
                Enemy mx = null;
                foreach (var e in enemies) if (e != null) { if (mx == null && (e.kind == "omega" || e.kind == "teacher" || e.kind == "kabob")) mx = e; else e.gameObject.SetActive(false); }
                enemies.Clear(); if (mx != null) { mx.gameObject.SetActive(true); enemies.Add(mx); if (mx.sleeping) mx.Wake(false); }
                var cgo2 = new GameObject("FloorCam2"); var fc2 = cgo2.AddComponent<Camera>(); fc2.fieldOfView = 62f; fc2.cullingMask &= ~(1 << ViewModel.LAYER);
                var frt2 = new RenderTexture(1280, 720, 24); var ftex2 = new Texture2D(1280, 720, TextureFormat.RGB24, false);
                string[] names2 = { "theater", "plaza", "daycare", "hookyard", "genhall" };
                for (int k = 0; k < names2.Length; k++)
                {
                    int di = k + 2;
                    state = "play"; deathKind = "";
                    Level.Stair st = default(Level.Stair); bool have = false;
                    foreach (var s in level.stairs) if (s.deck == di) { st = s; have = true; break; }
                    if (!have || mx == null) { Debug.Log("FLOORS2 " + names2[k] + " MISSING stair=" + have + " mx=" + (mx != null)); continue; }
                    float h = level.FloorY(st.top, 1);
                    // stand a few tiles inside the deck, not at the head of the flight, so it has to walk on up
                    Vector2Int away = st.top;
                    for (int rr = 3; rr <= 6 && away == st.top; rr++)
                        foreach (var dd in new[] { Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down })
                        { var c2 = st.top + dd * rr; if (level.OnDeck(c2) && !level.IsWall(c2)) { away = c2; break; } }
                    player.Teleport(MX.W(away, h + 0.05f));
                    mx.transform.position = MX.W(st.bottom);
                    mx.grace = 0f;
                    float t2 = 0f, nextLog2 = 0f; bool reached = false;
                    while (t2 < 14f && state == "play")
                    {
                        float dt = Time.deltaTime; t2 += dt;
                        mx.state = "chase"; mx.target = player.transform.position; mx.lost = Mathf.Max(mx.lost, 6f);
                        int mf = level.FloorAt(mx.transform.position);
                        if (mf >= 1) reached = true;
                        if (t2 >= nextLog2)
                        {
                            nextLog2 = t2 + 1f;
                            Debug.Log("FLOORS2 " + names2[k] + " t=" + t2.ToString("0.0") + " mx floor=" + mf + " tile=" + MX.Tile(mx.transform.position) + " y=" + mx.transform.position.y.ToString("0.0") + " dist=" + mx.Dist().ToString("0.0") + " state=" + mx.state + " path=" + mx.PathInfo + " player=" + MX.Tile(player.transform.position) + " pf=" + level.FloorAt(player.transform.position));
                        }
                        cgo2.transform.position = MX.W(st.bottom) + Vector3.up * (h + 3.2f);
                        cgo2.transform.rotation = Quaternion.LookRotation(MX.W(st.top, h * 0.5f) - cgo2.transform.position);
                        yield return null;
                    }
                    fc2.targetTexture = frt2; fc2.Render(); RenderTexture.active = frt2;
                    ftex2.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); ftex2.Apply(); RenderTexture.active = null; fc2.targetTexture = null;
                    System.IO.File.WriteAllBytes(System.IO.Path.Combine(fdir2, "floors2_" + names2[k] + ".jpg"), ftex2.EncodeToJPG(82));
                    Debug.Log("FLOORS2 " + names2[k] + " RESULT climbed=" + reached + " final floor=" + level.FloorAt(mx.transform.position) + " tile=" + MX.Tile(mx.transform.position) + " game=" + state + " deathBy=" + deathKind);
                }
                Debug.Log("MXTOUR done 0");
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
#endif
                yield break;
            }
            if (only == "face")
            {
                // Omega 090's TV face, state by state: film it close up and log which sheet frame is showing
                string fdir = System.IO.Path.Combine(Application.dataPath, "../Omega3D/tour");
                StartChapter(part > 0 ? part : 1, false); for (int i = 0; i < 6; i++) yield return null;
                state = "play"; animTest = true;
                Enemy om = null;
                foreach (var e in enemies) if (e != null) { if (e.kind == "omega" && om == null) om = e; else e.gameObject.SetActive(false); }
                if (om == null || om.rig == null) { Debug.Log("FACE no omega rig"); }
                else
                {
                    if (om.sleeping) om.Wake(false);
                    om.enabled = false;
                    enemies.Remove(om);   // the game must not keep driving him (it would see you and chase)
                    var rig = om.rig;
                    rig.asleep = false; rig.friendly = false;
                    om.transform.position = player.transform.position + player.transform.forward * 3f;
                    om.transform.rotation = Quaternion.LookRotation(-player.transform.forward);
                    var fcGo = new GameObject("FaceCam"); var fc = fcGo.AddComponent<Camera>(); fc.fieldOfView = 32f; fc.nearClipPlane = 0.05f; fc.cullingMask &= ~(1 << ViewModel.LAYER);
                    var frt = new RenderTexture(960, 720, 24); var ftex = new Texture2D(960, 720, TextureFormat.RGB24, false);
                    string[] ph = { "patrol", "search", "talk", "chase", "patrol2", "scare" };
                    float[] du = { 6f, 3f, 2.5f, 4f, 2.5f, 2f };
                    int shot = 0;
                    for (int p = 0; p < ph.Length; p++)
                    {
                        float t = 0f, next = 0f;
                        while (t < du[p])
                        {
                            float dt = Time.deltaTime; t += dt;
                            string stt = ph[p] == "talk" || ph[p] == "patrol2" ? "patrol" : ph[p];
                            if (ph[p] == "talk") rig.Talk(0.4f);
                            if (ph[p] == "scare" && t < 0.05f) rig.Scare();
                            rig.Drive(0f, stt == "scare" ? "chase" : stt, dt);
                            // frame the top of the model (the TV)
                            var bb = new Bounds(om.transform.position, Vector3.zero);
                            foreach (var r in om.GetComponentsInChildren<Renderer>()) if (r.gameObject.activeInHierarchy) bb.Encapsulate(r.bounds);
                            Vector3 tv = rig.ScreenRenderer != null ? rig.ScreenRenderer.bounds.center : new Vector3(bb.center.x, bb.max.y - bb.size.y * 0.12f, bb.center.z);
                            fcGo.transform.position = tv + om.transform.forward * 2.2f + Vector3.up * 0.15f;
                            fcGo.transform.rotation = Quaternion.LookRotation(tv - fcGo.transform.position);
                            if (t >= next)
                            {
                                next = t + 0.3f;
                                fc.targetTexture = frt; fc.Render(); RenderTexture.active = frt;
                                ftex.ReadPixels(new Rect(0, 0, 960, 720), 0, 0); ftex.Apply(); RenderTexture.active = null; fc.targetTexture = null;
                                System.IO.File.WriteAllBytes(System.IO.Path.Combine(fdir, "face_" + shot.ToString("00") + "_" + ph[p] + ".jpg"), ftex.EncodeToJPG(80));
                                Debug.Log("FACE " + shot + " " + ph[p] + " state=" + rig.FaceState + " cell=" + rig.FaceCell);
                                shot++;
                            }
                            yield return null;
                        }
                    }
                }
                Debug.Log("MXTOUR done 0");
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
#endif
                yield break;
            }
            if (only == "scare")
            {
                // 3 frames per MX on one sheet: anticipation | lunge | confrontation
                string sdir = System.IO.Path.Combine(Application.dataPath, "../Omega3D/tour");
                StartChapter(part > 0 ? part : 1, false); for (int i = 0; i < 10; i++) yield return null;
                foreach (var e in enemies) if (e != null) e.gameObject.SetActive(false);
                animTest = false;
                var jsrt = new RenderTexture(640, 360, 24);
                var jspx = new Texture2D(640, 360, TextureFormat.RGB24, false);
                var jssheet = new Texture2D(2560, 360, TextureFormat.RGB24, false);
                foreach (var k in new[] { "omega", "teacher", "kabob", "exceller", "snicker", "x", "echo", "hush", "tick", "sudden", "aagar", "pup", "vellum" })
                {
                    state = "play";
                    Die(k, null);
                    if (js == null) { PT("SCARE " + k + " NO JUMPSCARE"); state = "play"; continue; }
                    var sq = js.seq;
                    // the fourth panel is the impact beat itself, where the P11 stamped frame fires
                    float[] want = { sq.beats[0] + 0.04f, sq.beats[1] + 0.07f, sq.beats[2] + 0.02f, sq.beats[3] + 0.012f };
                    string[] tag = { "anticipation", "lunge", "confrontation", "impact" };
                    PT("SCARE " + k + " len=" + js.Length.ToString("0.00") + " rig=" + js.usedRig + " face=" + js.faceName + " bones=" + js.seq.bones.Length + " beats=" + sq.beats[0].ToString("0.00") + "/" + sq.beats[1].ToString("0.00") + "/" + sq.beats[2].ToString("0.00") + "/" + sq.beats[3].ToString("0.00"));
                    int shot = 0;
                    while (shot < 4 && deadT < SCARE_LEN + 0.05f && state == "dead")
                    {
                        yield return null;
                        if (deadT < want[shot]) continue;
                        player.cam.targetTexture = jsrt; player.cam.Render(); RenderTexture.active = jsrt;
                        jspx.ReadPixels(new Rect(0, 0, 640, 360), 0, 0); jspx.Apply(); RenderTexture.active = null; player.cam.targetTexture = null;
                        jssheet.SetPixels(shot * 640, 0, 640, 360, jspx.GetPixels());
                        PT("SCARE " + k + " shot" + shot + " " + tag[shot] + " t=" + deadT.ToString("0.00") + " fires=" + ImpactFrame.fires);
                        if (shot == 3) System.IO.File.WriteAllBytes(System.IO.Path.Combine(sdir, "p_impact_" + k + ".png"), jspx.EncodeToPNG());
                        shot++;
                    }
                    jssheet.Apply();
                    System.IO.File.WriteAllBytes(System.IO.Path.Combine(sdir, "jsheet_" + k + ".png"), jssheet.EncodeToPNG());
                    if (js != null) { js.Stop(); Destroy(js.gameObject); js = null; }
                    if (scare != null) { StruggleEnd(); Destroy(scare); scare = null; }
                    state = "play";
                    for (int i = 0; i < 4; i++) yield return null;
                }
                Debug.Log("MXTOUR scare done");
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
#endif
                yield break;
            }
            if (only == "scares")
            {
                // SESSION QF2: the real jumpscare for every MX, three frames each (lunge, scream peak,
                // impact) saved on their own as scare_<mx>_1..3.png. Every frame logs the body that is
                // actually drawn: which Mixamo mesh, which clip is on it, how big it is, whether the old
                // rig is still on show and whether the face is turned to the lens.
                string sdir = System.IO.Path.Combine(Application.dataPath, "../Omega3D/tour");
                System.IO.Directory.CreateDirectory(sdir);
                StartChapter(part > 0 ? part : 1, false);
                for (int i = 0; i < 10; i++) yield return null;
                if (state == "cinema") EndCinema();
                foreach (var e0 in enemies) if (e0 != null) { e0.stun = 9999f; e0.gameObject.SetActive(false); }
                level.blackout = false; level.RelightNow();
                state = "play"; animTest = false;
                var srt = new RenderTexture(800, 800, 24);
                var spx = new Texture2D(800, 800, TextureFormat.RGB24, false);
                var sMesh = new Mesh();
                string[] ks = { "aagar", "allas", "echo", "exceller", "hush", "kabob", "omega", "snicker", "sudden", "teacher", "tick", "x", "vellum" };
                foreach (var k in ks)
                {
                    if (!string.IsNullOrEmpty(extra) && k != extra) continue;
                    state = "play";
                    Die(k, null);
                    string mx = MXM2View.NameFor(k); if (string.IsNullOrEmpty(mx)) mx = k;
                    if (js == null) { PT("SCARE2 " + k + " NO JUMPSCARE"); state = "play"; continue; }
                    var sq = js.seq;
                    // the lunge is the Attack clip once the crossfade has landed; the scream is the
                    // Scream clip at its peak; the impact is AFTER the P11 stamp has faded (0.09 s), so
                    // the frame shows the MX on the hit rather than the graphic over it
                    float[] want = { sq.beats[1] + 0.10f, sq.beats[2] - 0.04f, sq.beats[3] + 0.13f };
                    string[] tag = { "lunge", "scream", "impact" };
                    int shot = 0;
                    while (shot < 3 && deadT < SCARE_LEN + 0.05f && state == "dead")
                    {
                        yield return null;
                        if (deadT < want[shot]) continue;
                        var body = js.scareBody;
                        var sa = body != null ? body.GetComponentInChildren<Animator>() : null;
                        string clipNow = "none"; float ntime = 0f;
                        if (sa != null)
                        {
                            var ci = sa.GetCurrentAnimatorClipInfo(0);
                            if (ci.Length > 0 && ci[0].clip != null) clipNow = ci[0].clip.name;
                            ntime = sa.GetCurrentAnimatorStateInfo(0).normalizedTime;
                        }
                        int oldVis = 0;
                        foreach (var rr in js.GetComponentsInChildren<Renderer>(true))
                        {
                            if (rr == null || !rr.enabled) continue;
                            if (body != null && rr.transform.IsChildOf(body.transform)) continue;
                            oldVis++;
                        }
                        var hd = body != null ? MXM2View.FindBone(body, "mixamorig:Head", "Head") : null;
                        string facing = "n/a";
                        if (hd != null) facing = Vector3.Dot(hd.forward, (player.cam.transform.position - hd.position).normalized).ToString("0.00");
                        string fit = "n/a";
                        if (body != null)
                        {
                            float lo, hi;
                            if (MXM2View.VertexBounds(body, sMesh, out lo, out hi)) fit = (hi - lo).ToString("0.00") + "m";
                        }
                        // where the head actually lands on the lens, and how big the body is drawn:
                        // a wrong scale or a failed face pin shows up here before it shows in the file
                        string view = "n/a"; string scl = "n/a";
                        if (hd != null)
                        {
                            var vp = player.cam.WorldToViewportPoint(hd.position);
                            view = vp.x.ToString("0.00") + "," + vp.y.ToString("0.00") + "," + vp.z.ToString("0.00");
                        }
                        if (body != null) scl = body.transform.lossyScale.y.ToString("0.00");
                        PT("SCARE2 " + k + " shot" + (shot + 1) + " " + tag[shot] + " mx=" + mx +
                           " body=" + (body != null ? body.name : "NONE") + " clip=" + clipNow +
                           " nt=" + ntime.ToString("0.00") + " size=" + fit + " oldVisible=" + oldVis +
                           " faceDot=" + facing + " view=" + view + " scale=" + scl +
                           " t=" + deadT.ToString("0.00") + " pitch=" + js.pitch.ToString("0.00"));
                        player.cam.targetTexture = srt; player.cam.Render(); RenderTexture.active = srt;
                        spx.ReadPixels(new Rect(0, 0, 800, 800), 0, 0); spx.Apply();
                        RenderTexture.active = null; player.cam.targetTexture = null;
                        System.IO.File.WriteAllBytes(System.IO.Path.Combine(sdir, "scare_" + mx + "_" + (shot + 1) + ".png"), spx.EncodeToPNG());
                        shot++;
                    }
                    while (shot < 3)
                    {
                        // the scare was over before that beat: repeat the last frame so the set is complete
                        shot++;
                        System.IO.File.WriteAllBytes(System.IO.Path.Combine(sdir, "scare_" + mx + "_" + shot + ".png"), spx.EncodeToPNG());
                    }
                    if (js != null) { js.Stop(); Destroy(js.gameObject); js = null; }
                    if (scare != null) { StruggleEnd(); Destroy(scare); scare = null; }
                    state = "play";
                    for (int i = 0; i < 4; i++) yield return null;
                }
                Object.Destroy(srt); Object.Destroy(spx); Object.Destroy(sMesh);
                Debug.Log("MXTOUR scares done");
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
#endif
                yield break;
            }
            if (only == "omega_vent")
            {
                // SESSION QF2: Omega's vent exit, played by the shipped sequence on a live Mixamo body:
                // CS_ClimbUp -> CS_StandUp -> CS_Roar through MXVentExit, then an upright run. Four
                // frames, and the log says which clip is on him, how far the mesh is off the floor and
                // whether a crawl ever played.
                string odir = System.IO.Path.Combine(Application.dataPath, "../Omega3D/tour/qf6");   // QF6 proof folder
                System.IO.Directory.CreateDirectory(odir);
                StartChapter(0, false);
                for (int i = 0; i < 10; i++) yield return null;
                if (state == "cinema") EndCinema();
                state = "play"; animTest = true; dormantFlag = null;
                foreach (var e0 in enemies) if (e0 != null) { e0.stun = 9999f; e0.gameObject.SetActive(false); }
                level.blackout = false; level.RelightNow();
                for (int i = 0; i < 18; i++) yield return null;

                Vector2Int bt; int cl;
                string an = MX.HOME_OF.ContainsKey("omega") ? MX.HOME_OF["omega"] : "";
                var area = string.IsNullOrEmpty(an) ? new RectInt(0, 0, 0, 0) : MX.Area(an);
                if (!P2Clearest(area, out bt, out cl) && !P2Clearest(new RectInt(0, 0, 0, 0), out bt, out cl))
                {
                    Debug.Log("VENT no floor");
#if UNITY_EDITOR
                    UnityEditor.EditorApplication.isPlaying = false;
#endif
                    yield break;
                }
                var e = Enemy.Spawn("omega", bt, chRoot, null, false);
                if (e == null)
                {
                    Debug.Log("VENT no omega");
#if UNITY_EDITOR
                    UnityEditor.EditorApplication.isPlaying = false;
#endif
                    yield break;
                }
                e.enabled = false; e.stun = 9999f;
                e.transform.position = MX.W(bt, level.FloorY(bt, 1) + 0.02f);
                Vector3 fc = level.FaceVec(bt); if (fc.sqrMagnitude < 0.01f) fc = Vector3.forward;
                e.transform.rotation = Quaternion.LookRotation(fc);
                var bod = e.GetComponentInChildren<MXM2Body>();
                Debug.Log("VENT omega body=" + (bod != null ? bod.mx + " h=" + bod.height.ToString("0.00") : "NONE"));

                // the vent mouth behind him, so the shot reads as an exit and not a man on a floor
                Vector3 ep = e.transform.position;
                var frameM = MX.Mat(new Color(0.16f, 0.17f, 0.19f), 0.7f);
                var darkM = MX.Mat(new Color(0.02f, 0.02f, 0.025f), 0.9f);
                var mouth = MX.Prim(PrimitiveType.Cube, chRoot, Vector3.zero, new Vector3(2.6f, 3f, 0.12f), darkM);
                mouth.transform.position = ep - fc * 1.1f + Vector3.up * 1.5f;
                mouth.transform.rotation = Quaternion.LookRotation(fc);
                Vector3 sideV = Vector3.Cross(Vector3.up, fc).normalized;
                foreach (float sg in new[] { -1f, 1f })
                {
                    var jamb = MX.Prim(PrimitiveType.Cube, chRoot, Vector3.zero, new Vector3(0.2f, 3.3f, 0.22f), frameM);
                    jamb.transform.position = ep - fc * 0.95f + Vector3.up * 1.55f + sideV * (1.42f * sg);
                    jamb.transform.rotation = Quaternion.LookRotation(fc);
                }
                var lintel = MX.Prim(PrimitiveType.Cube, chRoot, Vector3.zero, new Vector3(3.1f, 0.22f, 0.22f), frameM);
                lintel.transform.position = ep - fc * 0.95f + Vector3.up * 3.15f;
                lintel.transform.rotation = Quaternion.LookRotation(fc);

                var vgo = new GameObject("vent_cam");
                var vc = vgo.AddComponent<Camera>();
                vc.fieldOfView = 40f; vc.nearClipPlane = 0.05f; vc.farClipPlane = 260f;
                vc.cullingMask &= ~(1 << ViewModel.LAYER);
                EnablePost(vc);
                var vrt = new RenderTexture(900, 900, 24);
                var vpx = new Texture2D(900, 900, TextureFormat.RGB24, false);
                vc.targetTexture = vrt;
                float hh = bod != null && bod.height > 0.6f ? bod.height : 4.6f;
                void GrabVent(string nm)
                {
                    // in front of him (he faces fc), with the vent mouth behind him at -fc
                    vc.transform.position = ep + fc * (hh * 1.85f) + Vector3.up * (hh * 0.5f);
                    vc.transform.LookAt(ep + Vector3.up * (hh * 0.46f));
                    vc.Render();
                    RenderTexture.active = vrt;
                    vpx.ReadPixels(new Rect(0, 0, 900, 900), 0, 0); vpx.Apply();
                    RenderTexture.active = null;
                    System.IO.File.WriteAllBytes(System.IO.Path.Combine(odir, nm + ".png"), vpx.EncodeToPNG());
                }

                var vent = new MXVentExit { bod = bod, kind = "omega" };
                vent.Begin();
                var vMesh = new Mesh();
                bool crawl = false, s1 = false, s2 = false, s3 = false;
                float vt0 = Time.time; int frameN = 0;
                while (Time.time - vt0 < MXVentExit.Total + 3f)
                {
                    yield return null;
                    if (vent.stage < 3) vent.Tick(Time.deltaTime); else vent.ToRun(4.4f);
                    frameN++;
                    if (bod == null) break;
                    string cl2 = bod.clip != null ? bod.clip.ToLowerInvariant() : "";
                    if (cl2.Contains("sneak") || cl2.Contains("crawl")) crawl = true;
                    if (!s1 && vent.stage == 0 && vent.t > MXVentExit.CLIMB * 0.78f) { s1 = true; GrabVent("omega_vent_1"); }
                    if (!s2 && vent.stage == 1 && vent.t > MXVentExit.CLIMB + MXVentExit.STAND * 0.70f) { s2 = true; GrabVent("omega_vent_2"); }
                    if (!s3 && vent.stage == 2 && vent.t > MXVentExit.CLIMB + MXVentExit.STAND + MXVentExit.ROAR * 0.72f) { s3 = true; GrabVent("omega_vent_3"); }
                    if (vent.stage >= 3)
                    {
                        for (int w = 0; w < 24; w++) { vent.ToRun(4.4f); yield return null; }
                        GrabVent("omega_vent_4");
                        break;
                    }
                    if (frameN % 10 == 0)
                    {
                        float lo, hi;
                        float fy = level.FloorY(MX.Tile(e.transform.position), level.FloorAt(e.transform.position));
                        if (MXM2View.VertexBounds(bod.body, vMesh, out lo, out hi))
                            Debug.Log("VENT stage=" + vent.stage + " clip=" + bod.clip + " spd=" + bod.anim.speed.ToString("0.00") +
                                      " mesh=" + (lo - fy).ToString("0.00") + ".." + (hi - fy).ToString("0.00") +
                                      " h=" + (hi - lo).ToString("0.00"));
                    }
                }
                Debug.Log("VENT omega done frames=" + frameN + " crawl=" + crawl + " clip=" + (bod != null ? bod.clip : "-") +
                          " shots=" + (s1 ? 1 : 0) + (s2 ? 1 : 0) + (s3 ? 1 : 0));
                vc.targetTexture = null;
                Object.Destroy(vrt); Object.Destroy(vpx); Object.Destroy(vgo); Object.Destroy(vMesh);
                enemies.Remove(e); Object.Destroy(e.gameObject);
                Debug.Log("MXTOUR omega_vent done");
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
#endif
                yield break;
            }
            if (only == "introshots")
            {
                // SESSION QF4: the page intro is normally pre-empted by the opening cutscene, so this proves
                // the intro_vo-timed visuals still render: the tearing pages, the dead-tape static and the
                // MX MORTEM title card. Captured from the game view, because the intro is drawn in OnGUI.
                string idir = System.IO.Path.Combine(Application.dataPath, "../Omega3D/tour");
                System.IO.Directory.CreateDirectory(idir);
                StartChapter(0, false);
                for (int i = 0; i < 10; i++) yield return null;
                if (state == "cinema") EndCinema();
                state = "intro"; introVo = true; introPage = 4;
                float[] at = { INTRO_GLITCH + 0.4f, INTRO_STATIC + 0.5f, INTRO_TITLE + 0.8f };
                for (int i = 0; i < at.Length; i++)
                {
                    introT = at[i];
                    yield return null;
                    yield return new WaitForSeconds(0.25f);
                    introT = at[i];
                    string path = System.IO.Path.Combine(idir, "intro_" + (i + 1) + ".png");
                    ScreenCapture.CaptureScreenshot(path);
                    Debug.Log("INTRO shot " + (i + 1) + " t=" + at[i].ToString("0.0") + " state=" + state);
                    yield return new WaitForSeconds(0.6f);
                }
                state = "play";
                Debug.Log("MXTOUR introshots done");
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
#endif
                yield break;
            }
            if (only == "tapes")
            {
                // SESSION QF4: one tape from each of the four parts, played on a real VCR cart and shot
                // close so the subtitles can be read: speaker colour, stage directions and the (n/total)
                // counter per part are all in the frame.
                string tdir = System.IO.Path.Combine(Application.dataPath, "../Omega3D/tour");
                System.IO.Directory.CreateDirectory(tdir);
                StartChapter(0, false);
                for (int i = 0; i < 10; i++) yield return null;
                if (state == "cinema") EndCinema();
                state = "play"; animTest = true; dormantFlag = null;
                foreach (var e0 in enemies) if (e0 != null) { e0.stun = 9999f; e0.gameObject.SetActive(false); }
                level.blackout = false; level.RelightNow();
                for (int i = 0; i < 18; i++) yield return null;

                Vector2Int bt; int cl;
                if (!P2Clearest(new RectInt(0, 0, 0, 0), out bt, out cl)) { Debug.Log("TAPES no floor"); yield break; }
                Vector3 stage = MX.W(bt, level.FloorY(bt, 1) + 0.02f);
                Vector3 fc = level.FaceVec(bt); if (fc.sqrMagnitude < 0.01f) fc = Vector3.forward;

                var tgo = new GameObject("tapes_cam");
                var tcam = tgo.AddComponent<Camera>();
                tcam.fieldOfView = 32f; tcam.nearClipPlane = 0.03f; tcam.farClipPlane = 200f;
                tcam.cullingMask &= ~(1 << ViewModel.LAYER);
                // no post here: Bloom turned the emissive VHS screen into a pink blob and ate the subtitles
                var trt = new RenderTexture(1000, 640, 24);
                var tpx = new Texture2D(1000, 640, TextureFormat.RGB24, false);
                tcam.targetTexture = trt;
                var tl = new GameObject("tapes_light").AddComponent<Light>();
                tl.type = LightType.Point; tl.range = 9f; tl.intensity = 0.35f; tl.color = new Color(1f, 0.95f, 0.9f);

                int[] ids = { 1, 3, 5, 7 };
                for (int i = 0; i < ids.Length; i++)
                {
                    var it = new Item { type = "tape", key = "tour_tape_" + ids[i], id = ids[i], pos = stage };
                    it.go = new GameObject("tour_tape_" + ids[i]);
                    it.go.transform.position = stage;
                    BuildTapeTV(it, bt);
                    var tv = tapeTVs[tapeTVs.Count - 1];
                    tv.playing = true; tv.t = 4.2f; tv.line = -1; tv.lineT = 0f;
                    tv.tapeIn.gameObject.SetActive(false);
                    tv.voiced = MXVoice.TapeHasVoice(tv.tapeId);
                    player.transform.position = stage + fc * 3.2f;
                    player.transform.rotation = Quaternion.LookRotation(-fc);
                    Vector3 look = tv.screen.transform.position;
                    Vector3 front = -tv.root.forward;   // QF4: the screen (and its captions) face the cart's local -Z
                    tcam.transform.position = look + front * 1.55f + Vector3.up * 0.01f;
                    tcam.transform.LookAt(look);
                    tl.transform.position = look + front * 1.1f + Vector3.up * 1.6f + Vector3.Cross(Vector3.up, front) * 1.5f;
                    yield return new WaitForSeconds(7f);   // past the title card, onto a spoken line
                    tcam.Render();
                    RenderTexture.active = trt;
                    tpx.ReadPixels(new Rect(0, 0, 1000, 640), 0, 0); tpx.Apply();
                    RenderTexture.active = null;
                    System.IO.File.WriteAllBytes(System.IO.Path.Combine(tdir, "tapes_" + ids[i] + ".png"), tpx.EncodeToPNG());
                    Debug.Log("TAPES shot " + ids[i] + " part=" + tv.part + " counter=" + tv.indexInPart + "/" + tv.partTotal +
                              " lines=" + tv.lines.Count + " line=" + tv.line + " voiced=" + tv.voiced +
                              " who=" + tv.who.text + " body=" + tv.body.text.Replace('\n', ' '));
                    Object.Destroy(tv.root.gameObject);
                    yield return null;
                }
                tcam.targetTexture = null;
                Object.Destroy(trt); Object.Destroy(tpx); Object.Destroy(tgo); Object.Destroy(tl.gameObject);
                Debug.Log("MXTOUR tapes done");
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
#endif
                yield break;
            }
            if (only == "faces")
            {
                // SESSION QF2: every MX's face kit, re-skinned onto the live body, framed close and shot
                // twice - idle, then the scare state (red eyes wide, jaw open, 030 on Enraged). The log
                // says how many eye parts bound, whether a jaw shape was found and which mesh was picked.
                string fdir = System.IO.Path.Combine(Application.dataPath, "../Omega3D/tour");
                System.IO.Directory.CreateDirectory(fdir);
                StartChapter(0, false);
                for (int i = 0; i < 10; i++) yield return null;
                if (state == "cinema") EndCinema();
                state = "play"; animTest = true; dormantFlag = null;
                foreach (var e0 in enemies) if (e0 != null) { e0.stun = 9999f; e0.gameObject.SetActive(false); }
                level.blackout = false; level.RelightNow();
                for (int i = 0; i < 16; i++) yield return null;

                Vector2Int bt; int cl;
                if (!P2Clearest(new RectInt(0, 0, 0, 0), out bt, out cl)) { Debug.Log("FACES no floor"); yield break; }
                Vector3 stage = MX.W(bt, level.FloorY(bt, 1) + 0.02f);
                Vector3 fc = level.FaceVec(bt); if (fc.sqrMagnitude < 0.01f) fc = Vector3.forward;

                // QF3: stand the player just behind the lens. A chasing MX aims its head at the player, so
                // without this every chase frame was shot from behind - the tracking is right, the camera
                // was simply not where the MX was looking.
                player.transform.position = stage + fc * 3.6f;
                player.transform.rotation = Quaternion.LookRotation(-fc);
                var fgo = new GameObject("faces_cam");
                var fcam = fgo.AddComponent<Camera>();
                fcam.fieldOfView = 30f; fcam.nearClipPlane = 0.03f; fcam.farClipPlane = 200f;
                fcam.cullingMask &= ~(1 << ViewModel.LAYER);
                EnablePost(fcam);
                var frt = new RenderTexture(900, 900, 24);
                var fpx = new Texture2D(900, 900, TextureFormat.RGB24, false);
                fcam.targetTexture = frt;
                var fl = new GameObject("faces_light").AddComponent<Light>();
                fl.type = LightType.Point; fl.range = 12f; fl.intensity = 3f; fl.color = new Color(1f, 0.96f, 0.9f);
                void GrabFace(string nm, Vector3 look, float dist)
                {
                    fcam.transform.position = look + fc * dist + Vector3.up * 0.05f;
                    fcam.transform.LookAt(look);
                    fcam.Render();
                    RenderTexture.active = frt;
                    fpx.ReadPixels(new Rect(0, 0, 900, 900), 0, 0); fpx.Apply();
                    RenderTexture.active = null;
                    System.IO.File.WriteAllBytes(System.IO.Path.Combine(fdir, nm + ".png"), fpx.EncodeToPNG());
                }
                string[] fk = { "aagar", "allas", "echo", "exceller", "hush", "kabob", "omega", "snicker", "sudden", "teacher", "tick", "x", "vellum" };
                foreach (var kind in fk)
                {
                    if (!string.IsNullOrEmpty(extra) && kind != extra) continue;
                    var e = Enemy.Spawn(kind, bt, chRoot, null, false);
                    if (e == null) { Debug.Log("FACES no spawn " + kind); continue; }
                    e.enabled = false; e.stun = 0f;   // QF3: park the AI off, but do NOT look stunned to the face
                    e.transform.position = stage; e.transform.rotation = Quaternion.LookRotation(fc);
                    var bod = e.GetComponentInChildren<MXM2Body>();
                    for (int i = 0; i < 6; i++) yield return null;
                    string mx = bod != null ? bod.mx : MXM2View.NameFor(kind);
                    var face = bod != null ? bod.face : null;
                    Transform hd = bod != null && bod.head != null ? bod.head : e.transform;
                    // QF4 diagnostic: which clip is actually playing, and where the head/eyes ended up
                    string clipn = "";
                    if (bod != null && bod.anim != null)
                    {
                        var ci = bod.anim.GetCurrentAnimatorClipInfo(0);
                        if (ci.Length > 0 && ci[0].clip != null) clipn = ci[0].clip.name;
                    }
                    Debug.Log("FACES " + kind + " mx=" + mx + " kit=" + (face != null) + " eyes=" + (face != null ? face.eyeParts : -1) +
                              " head=" + hd.name + " clip=" + clipn + " headFwd=" + hd.forward.ToString("0.00") +
                              " headY=" + hd.position.y.ToString("0.00") + " eyeC=" + (face != null ? face.EyeBounds().center.ToString("0.00") : "-"));
                    // QF3: the SAME state machine the game runs - the enemy's state is set and MXM2Body drives
                    // the face from it - so these frames prove the real faces, not a hand-posed mock-up.
                    // QF3: frame the EYES themselves, wherever the kit put them. Framing off head height put
                    // Kabob's eyes above the top edge (his head is low and big).
                    Bounds eb = face != null ? face.EyeBounds() : new Bounds(hd.position, Vector3.one * 0.2f);
                    float fdist = Mathf.Max((bod != null ? bod.height : 3f) * 0.55f, eb.size.magnitude * 3.4f);
                    // QF3: Vellum and Hush fold their heads down at idle, which put the eye centre low and the
                    // camera above them. Frame those two on the head BONE, from the front.
                    // QF4: Vellum's idle is her own Look clip now, so she is framed like everyone else,
                    // on her eyes. Hush still folds his head down, so he keeps the head-bone framing.
                    Vector3 flook = mx == "Hush" ? hd.position + Vector3.up * 0.05f : eb.center;
                    if (e != null) e.state = "linger";
                    yield return new WaitForSeconds(0.7f);
                    fl.transform.position = hd.position + fc * 2.2f + Vector3.up * 0.1f;
                    GrabFace("faces_" + mx + "_1", flook, fdist);
                    Debug.Log("FACES " + mx + " idle state=" + (face != null ? face.lastState : "-") + " expr=" + (face != null ? face.lastExpr : "-"));
                    if (e != null) e.state = "chase";
                    yield return new WaitForSeconds(1.1f);
                    GrabFace("faces_" + mx + "_2", flook, fdist);
                    Debug.Log("FACES " + mx + " chase state=" + (face != null ? face.lastState : "-") + " expr=" + (face != null ? face.lastExpr : "-"));
                    if (face != null) { face.EyesNow("scare"); face.JawNow(1f); face.SetNow("Enraged"); }
                    yield return new WaitForSeconds(0.45f);
                    GrabFace("faces_" + mx + "_3", flook, fdist);
                    Debug.Log("FACES " + mx + " scare state=" + (face != null ? face.lastState : "-") + " expr=" + (face != null ? face.lastExpr : "-") +
                              " cell=" + (face != null ? face.screenCell : -9));
                    if (face != null) { face.EyesNow("idle"); face.JawNow(0f); }
                    enemies.Remove(e); Object.Destroy(e.gameObject);
                    yield return null;
                }
                fcam.targetTexture = null;
                Object.Destroy(frt); Object.Destroy(fpx); Object.Destroy(fgo); Object.Destroy(fl.gameObject);
                Debug.Log("MXTOUR faces done attached=" + MXFace.attached);
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
#endif
                yield break;
            }
            if (only == "items")
            {
                // SESSION QF3: all 18 collectables, grouped into three rows by their ACTUAL painted size and
                // each row framed from its own pitch, so a 5 cm battery fills as much of the frame as a 30 cm
                // document. Every item rests on a lit plinth (nothing floats), and the log prints each model's
                // measured size, so a scale error shows up in the text as well as in the frames.
                string idir = System.IO.Path.Combine(Application.dataPath, "../Omega3D/tour");
                System.IO.Directory.CreateDirectory(idir);
                StartChapter(0, false);
                for (int i = 0; i < 10; i++) yield return null;
                if (state == "cinema") EndCinema();
                state = "play"; animTest = true; dormantFlag = null;
                foreach (var e0 in enemies) if (e0 != null) { e0.stun = 9999f; e0.gameObject.SetActive(false); }
                level.blackout = false; level.RelightNow();
                for (int i = 0; i < 18; i++) yield return null;

                Vector3 fwd = player.transform.forward; fwd.y = 0;
                if (fwd.sqrMagnitude < 0.01f) fwd = Vector3.forward;
                fwd.Normalize();
                Vector3 right = Vector3.Cross(Vector3.up, fwd).normalized;
                Vector3 baseP = player.transform.position + fwd * 2.6f + Vector3.up * 1.45f;
                string[] types = { "card_red", "card_green", "card_yellow", "exitkey", "cassette", "battery",
                                   "cell", "fuse", "toy", "doc", "note", "part_gear", "part_spring", "part_core",
                                   "part_battery", "laser", "grapple", "hands" };
                var holder = new GameObject("items_row").transform;
                var made = new List<string>();
                var slots = new List<Transform>();
                var dims = new List<float>();
                var baseY = new List<float>();
                var label = new List<string>();
                for (int i = 0; i < types.Length; i++)
                {
                    var slot = new GameObject("slot_" + types[i]).transform;
                    slot.SetParent(holder, false);
                    slot.position = Vector3.zero;
                    Color tint = new Color(0, 0, 0, 0);
                    if (types[i].StartsWith("card_")) tint = CardCol(types[i].Substring(5));
                    else if (types[i] == "exitkey") tint = new Color(1f, 0.82f, 0.2f);
                    else if (types[i] == "part_battery") tint = new Color(1f, 0.5f, 0.15f);
                    var mm = MXItems.Build(types[i], slot, tint);
                    var b = new Bounds(Vector3.zero, Vector3.one * 0.02f);
                    bool any = false;
                    foreach (var r in slot.GetComponentsInChildren<Renderer>(true))
                    {
                        if (r == null) continue;
                        if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
                    }
                    float d = any ? Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z)) : 0.02f;
                    if (mm == null) Debug.Log("ITEMS no model for " + types[i]);
                    else made.Add(types[i]);
                    Debug.Log("ITEM " + types[i] + " size=" + d.ToString("0.000") + " model=" + (mm != null ? mm.name : "PRIMITIVE"));
                    slots.Add(slot); dims.Add(d); baseY.Add(any ? b.min.y : -0.01f); label.Add(types[i]);
                }
                Debug.Log("ITEMS built " + made.Count + "/" + types.Length + " : " + string.Join(",", made.ToArray()));

                // biggest first, then six to a row
                var order = new List<int>(); for (int i = 0; i < dims.Count; i++) order.Add(i);
                order.Sort((a, c) => dims[c].CompareTo(dims[a]));

                var lights = new List<Light>();
                var igo = new GameObject("items_cam");
                var icam = igo.AddComponent<Camera>();
                icam.fieldOfView = 45f; icam.nearClipPlane = 0.02f; icam.farClipPlane = 200f;
                icam.cullingMask &= ~(1 << ViewModel.LAYER);
                EnablePost(icam);
                var irt = new RenderTexture(1200, 600, 24);
                var ipx = new Texture2D(1200, 600, TextureFormat.RGB24, false);
                icam.targetTexture = irt;
                void GrabRow(string nm)
                {
                    icam.Render();
                    RenderTexture.active = irt;
                    ipx.ReadPixels(new Rect(0, 0, 1200, 600), 0, 0); ipx.Apply();
                    RenderTexture.active = null;
                    System.IO.File.WriteAllBytes(System.IO.Path.Combine(idir, nm + ".png"), ipx.EncodeToPNG());
                }
                for (int row = 0; row < 3; row++)
                {
                    int n = 0; float gmax = 0.02f;
                    for (int k = row * 6; k < Mathf.Min(order.Count, row * 6 + 6); k++) { n++; gmax = Mathf.Max(gmax, dims[order[k]]); }
                    if (n == 0) break;
                    // QF3: a fixed, generous pitch and a short stand-off. The adaptive version framed the row
                    // from 6.7 m and the items read as one dark speck in the middle of the entrance hall.
                    float pitch = Mathf.Max(0.26f, gmax * 1.15f);
                    float rowY = baseP.y - row * 0.42f;
                    var plinth = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    plinth.name = "items_plinth_" + row;
                    Object.Destroy(plinth.GetComponent<Collider>());
                    plinth.transform.position = new Vector3(baseP.x, rowY - 0.011f, baseP.z) - fwd * 0.05f;
                    plinth.transform.rotation = Quaternion.LookRotation(fwd);
                    // QF3: a thin plinth UNDER ITS OWN ROW only. The first version was 3.5 m deep, a black slab
                    // that covered the two rows stacked below it.
                    plinth.transform.localScale = new Vector3(pitch * (n + 0.35f), 0.02f, gmax * 1.5f + 0.05f);
                    var pr = plinth.GetComponent<Renderer>();
                    var pm = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                    pm.name = "items_plinth_mat";
                    if (pm.HasProperty("_BaseColor")) pm.SetColor("_BaseColor", new Color(0.16f, 0.16f, 0.18f));
                    if (pm.HasProperty("_Smoothness")) pm.SetFloat("_Smoothness", 0.1f);
                    pr.sharedMaterial = pm;
                    for (int k = 0; k < n; k++)
                    {
                        int idx = order[row * 6 + k];
                        var s = slots[idx];
                        s.position = baseP + right * ((k - (n - 1) * 0.5f) * pitch) + Vector3.up * (rowY - baseP.y) - Vector3.up * (baseY[idx] + 0.001f);
                        s.rotation = Quaternion.LookRotation(fwd);
                    }
                    Debug.Log("ITEMS row " + (row + 1) + " slots " + slots[order[row * 6]].position + " .. " + slots[order[row * 6 + n - 1]].position);
                    // frame this row: its width at the pitch, plus a margin
                    float halfW = pitch * n * 0.5f;
                    float dist = Mathf.Max(2.3f, halfW * 1.6f);
                    Vector3 look = new Vector3(baseP.x, rowY + gmax * 0.45f, baseP.z);
                    icam.transform.position = look + fwd * dist + Vector3.up * dist * 0.06f;
                    icam.transform.LookAt(look);
                    var lg = new GameObject("items_light_" + row);
                    var li = lg.AddComponent<Light>();
                    li.type = LightType.Point; li.range = Mathf.Max(1.6f, dist * 2.2f);
                    li.intensity = Mathf.Clamp(dist * 16f, 14f, 70f); li.color = new Color(1f, 0.97f, 0.92f);
                    li.shadows = LightShadows.None;
                    lg.transform.position = icam.transform.position + Vector3.up * 0.25f;
                    lights.Add(li);
                    yield return null;
                    GrabRow("items_" + (row + 1));
                    Debug.Log("ITEMS row " + (row + 1) + " n=" + n + " pitch=" + pitch.ToString("0.00") + " dist=" + dist.ToString("0.00"));
                }
                icam.targetTexture = null;
                Object.Destroy(irt); Object.Destroy(ipx); Object.Destroy(igo);
                foreach (var li in lights) if (li != null) Object.Destroy(li.gameObject);
                Object.Destroy(holder.gameObject);
                Debug.Log("MXTOUR items done");
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
#endif
                yield break;
            }

            if (only == "viewmodel")
            {
                // the technician's arms and the utility pack: each module, the swap, the effects
                string vmdir = System.IO.Path.Combine(Application.dataPath, "../Omega3D/tour");
                System.IO.Directory.CreateDirectory(vmdir);
                StartChapter(0, false);
                for (int i = 0; i < 10; i++) yield return null;
                if (state == "cinema") EndCinema();
                state = "play"; animTest = true;
                player.ShowArms(true);
                var vm = ViewModel.I;
                if (vm == null) PT("VM EXCEPTION no view model");
                else
                {
                    PT("VM tool=" + vm.tool + " hand=" + player.cam.transform.InverseTransformPoint(vm.HandMount.position) + " state=" + state);
                    vm.SelectNow(ViewModel.Tool.Magnet);
                    yield return PTWait(10);
                    yield return VMShot(vmdir, "vm_1_magnet");
                    player.handsCharge = player.handsMax;
                    Inp.autoE = true;
                    yield return PTWait(8);
                    yield return VMShot(vmdir, "vm_2_magnet_glow");
                    Inp.autoE = false;
                    player.handsCharge = 0f;
                    vm.SelectNow(ViewModel.Tool.Grapple);
                    yield return PTWait(10);
                    yield return VMShot(vmdir, "vm_3_grapple");
                    Vector3 anchor = player.cam.transform.position + player.cam.transform.forward * 3.4f + Vector3.up * 0.9f;
                    vm.DemoHook(anchor, 6f);
                    yield return PTWait(10);
                    yield return VMShot(vmdir, "vm_4_grapple_out");
                    vm.SelectNow(ViewModel.Tool.Laser);
                    yield return PTWait(10);
                    yield return VMShot(vmdir, "vm_5_laser");
                    player.laserShots = Player.LASER_MAX; player.laserCd = 0f;
                    player.FireLaser();
                    yield return VMShot(vmdir, "vm_6_laser_fire");
                    yield return PTWait(24);                  // let the beam fade before the swap shot
                    // mid-swap: the arm is down and the module has just changed under the hand
                    vm.SelectNow(ViewModel.Tool.Magnet);
                    vm.Select(ViewModel.Tool.Laser);
                    int guard = 0;
                    while (vm.SwapT >= 0f && vm.SwapT < 0.155f && guard++ < 120) yield return null;
                    PT("VM swap at " + vm.SwapT.ToString("0.00") + " after " + guard + " frames");
                    yield return VMShot(vmdir, "vm_7_midswap");
                    yield return PTWait(30);
                    PT("VM after swap tool=" + vm.tool);
                }
                animTest = false;
                Debug.Log("MXTOUR viewmodel done");
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
#endif
                yield break;
            }
            if (only == "body")
            {
                string bdir = System.IO.Path.Combine(Application.dataPath, "../Omega3D/tour");
                System.IO.Directory.CreateDirectory(bdir);
                StartChapter(part > 0 ? part : 2, false);
                for (int i = 0; i < 8; i++) yield return null;
                state = "play";
                animTest = true;
                foreach (var e in enemies) if (e != null) e.gameObject.SetActive(false);   // no chase, no blackout
                yield return PTWait(10);
                void Lit() { level.blackout = false; level.RelightNow(); }
                // 1) standing, looking straight down: chest, belt, legs, boots
                player.Teleport(MX.W(new Vector2Int(71, 39), 0.05f));
                player.Face(Vector3.forward);
                yield return PTWait(14);
                player.SnapLook(player.cam.transform.position + Vector3.down * 4f + player.transform.forward * 1.1f);
                yield return PTWait(10);
                Lit(); yield return PTWait(3); yield return PTShot(bdir, "body_1_down_stand");
                yield return BodySide(bdir, "dbg_stand");

                // 2) the walk cycle at 3.6 m/s
                PlayerBody.I.demoSpeed = 3.6f;
                yield return PTWait(20);
                Lit(); yield return PTWait(3); yield return PTShot(bdir, "body_2_walk");
                yield return BodySide(bdir, "dbg_walk");
                PlayerBody.I.demoSpeed = -1f;
                yield return PTWait(6);

                // 3) crouched: Ctrl held, camera down to 0.85 m, knees folded
                Inp.autoCtrl = true;
                yield return PTWait(32);
                Lit(); yield return PTWait(3); yield return PTShot(bdir, "body_3_crouch");
                yield return BodySide(bdir, "dbg_crouch");
                Inp.autoCtrl = false;
                yield return PTWait(20);

                // 4) a catwalk edge: the highest deck tile with open air beside it
                Vector2Int at = new Vector2Int(-1, -1), into = Vector2Int.zero;
                float hh = 0f;
                var dirs = new[] { Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down };
                for (int x = 1; x < level.W - 1; x++)
                    for (int y = 1; y < level.H - 1; y++)
                    {
                        var t = new Vector2Int(x, y);
                        if (!level.OnDeck(t) || level.IsWall(t)) continue;
                        float h = level.FloorY(t, 1);
                        if (h < 2.2f || h < hh) continue;
                        foreach (var d in dirs)
                        {
                            var n = t + d;
                            if (!level.InB(n) || level.IsWall(n) || level.OnDeck(n) || !level.Walkable(n)) continue;
                            at = t; into = d; hh = h; break;
                        }
                    }
                PT("BODY catwalk tile=" + at + " h=" + hh);
                if (at.x >= 0)
                {
                    player.Teleport(MX.W(at, hh + 0.05f));
                    player.Face(new Vector3(into.x, 0f, into.y));
                    yield return PTWait(14);
                    player.SnapLook(player.cam.transform.position + new Vector3(into.x, 0f, into.y) * 0.9f + Vector3.down * 3.6f);
                    yield return PTWait(10);
                    Lit(); yield return PTWait(3); yield return PTShot(bdir, "body_4_catwalk");
                }

                // 5) straight ahead: the body must stay out of the view
                player.SnapLook(player.transform.position + Vector3.up * 1.6f + player.transform.forward * 8f);
                yield return PTWait(8);
                Lit(); yield return PTWait(3); yield return PTShot(bdir, "body_5_forward");

                // the jumpscare poses of the body, from the side
                PlayerBody.I.ScareOn(true);
                PlayerBody.I.Grab(1f);
                yield return PTWait(10);
                yield return BodySide(bdir, "dbg_grab");
                PlayerBody.I.HeavyHit(1f);
                yield return PTWait(8);
                yield return BodySide(bdir, "dbg_hit");
                PlayerBody.I.ScareOn(false);
                yield return PTWait(4);

                // the security feed must not show the held arms either
                ui = "cams";
                yield return PTWait(24);
                yield return PTShot(bdir, "body_7_cams");
                ui = "";
                yield return PTWait(6);

                // 6) the shadow the body throws on a lit floor: back on the catwalk, torch off so the
                // room lamps are the only light and the body's own shadow is what falls under it
                // crouched, the folded body sits in front of the torch, so its shadow lands on the
                // floor ahead of the player: that is the player's own shadow on the ground
                Inp.autoCtrl = true;
                yield return PTWait(30);
                player.SnapLook(player.cam.transform.position + Vector3.down * 2.4f + player.transform.forward * 2.4f);
                yield return PTWait(14);
                Lit(); yield return PTWait(3); yield return PTShot(bdir, "body_6_shadow");
                Inp.autoCtrl = false;
                yield return PTWait(16);

                animTest = false;
                Debug.Log("MXTOUR body done");
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
#endif
                yield break;
            }
            if (only == "endtest")
            {
                string pdir = System.IO.Path.Combine(Application.dataPath, "../Omega3D/tour");
                yield return EndTest(pdir);
                Debug.Log("MXTOUR done 0");
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
#endif
                yield break;
            }
            if (only == "persist")
            {
                string pdir = System.IO.Path.Combine(Application.dataPath, "../Omega3D/tour");
                System.IO.Directory.CreateDirectory(pdir);
                yield return PersistTest();
                Debug.Log("MXTOUR done 0");
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
#endif
                yield break;
            }
            if (only == "dark")
            {
                string ddir = System.IO.Path.Combine(Application.dataPath, "../Omega3D/tour");
                System.IO.Directory.CreateDirectory(ddir);
                StartChapter(part > 0 ? part : 2, false);
                for (int i = 0; i < 8; i++) yield return null;
                state = "play";
                animTest = true;
                foreach (var e in enemies) if (e != null) e.gameObject.SetActive(false);
                yield return PTWait(10);
                // every lamp in the corridor out, the torch on: if the suit cannot be seen now it
                // never can be, because the flashlight is deliberately kept off the body layer
                level.blackout = true; level.RelightNow();
                player.flashOn = true; player.hidden = false;
                // every lamp in the building off, including the ones a blackout leaves alone, so the
                // torch really is the only light: a light under the player (torch, spill, body fill) stays
                void TorchOnly()
                {
                    int off = 0; string mine = "";
                    var ls = Object.FindObjectsByType<Light>(FindObjectsSortMode.None);
                    foreach (var l in ls)
                    {
                        if (l == null) continue;
                        if (l.transform.IsChildOf(player.transform))
                        {
                            if (l.name.Contains("BodyFill")) mine = "fill i=" + l.intensity.ToString("F1") + " m=" + l.cullingMask + " on=" + l.enabled;
                            continue;
                        }
                        l.enabled = false;
                        l.gameObject.SetActive(false);   // the level re-lights its lamps every frame
                        off++;
                    }
                    // nothing but the torch: no ambient lift, or the suit would be lit by the sky itself
                    RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
                    RenderSettings.ambientLight = Color.black;
                    level.blackout = true;
                    System.IO.File.AppendAllText(System.IO.Path.Combine(ddir, "darklog.txt"),
                        "TORCHONLY lights_off=" + off + " " + mine + "\n");
                }
                player.Teleport(MX.W(new Vector2Int(71, 39), 0.05f));
                player.Face(Vector3.forward);
                yield return PTWait(16);
                player.SnapLook(player.cam.transform.position + Vector3.down * 4f + player.transform.forward * 1.1f);
                yield return PTWait(12);
                TorchOnly();
                yield return PTWait(3); yield return PTShot(ddir, "dark_1_down_stand");
                yield return BodySide(ddir, "dark_2_side_stand");
                PlayerBody.I.demoSpeed = 3.6f;
                yield return PTWait(20);
                TorchOnly();
                yield return PTWait(3); yield return PTShot(ddir, "dark_3_down_walk");
                yield return BodySide(ddir, "dark_4_side_walk");
                PlayerBody.I.demoSpeed = -1f;
                yield return PTWait(8);
                player.SnapLook(player.transform.position + Vector3.up * 1.55f + player.transform.forward * 8f);
                yield return PTWait(10);
                TorchOnly();
                yield return PTWait(3); yield return PTShot(ddir, "dark_5_ahead");
                animTest = false;
                Debug.Log("MXTOUR dark done");
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
#endif
                yield break;
            }
            if (only == "hands")
            {
                string hdir = System.IO.Path.Combine(Application.dataPath, "../Omega3D/tour");
                System.IO.Directory.CreateDirectory(hdir);
                StartChapter(part > 0 ? part : 2, false);
                for (int i = 0; i < 8; i++) yield return null;
                state = "play";
                animTest = true;
                foreach (var e in enemies) if (e != null) e.gameObject.SetActive(false);
                yield return PTWait(10);
                level.blackout = true; level.RelightNow();
                player.flashOn = true; player.hidden = false;
                player.Teleport(MX.W(new Vector2Int(71, 39), 0.05f));
                player.Face(Vector3.forward);
                yield return PTWait(14);
                // the two hands have to read from the bottom corners at any pitch, and never sit
                // over the crosshair: forward, up and down with the same setup
                player.SnapLook(player.transform.position + Vector3.up * 1.6f + player.transform.forward * 8f);
                yield return PTWait(12);
                level.blackout = true; level.RelightNow();
                yield return PTWait(3); yield return PTShot(hdir, "hands_1_forward");
                player.SnapLook(player.cam.transform.position + Vector3.up * 7f + player.transform.forward * 2.2f);
                yield return PTWait(12);
                yield return PTShot(hdir, "hands_2_up");
                player.SnapLook(player.cam.transform.position + Vector3.down * 4.5f + player.transform.forward * 1.8f);
                yield return PTWait(12);
                yield return PTShot(hdir, "hands_3_down");
                // the three modules in the forward pose, with the active one in the right hand
                player.SnapLook(player.transform.position + Vector3.up * 1.6f + player.transform.forward * 8f);
                yield return PTWait(8);
                var tools = new[] { ViewModel.Tool.Magnet, ViewModel.Tool.Grapple, ViewModel.Tool.Laser };
                for (int i = 0; i < tools.Length; i++)
                {
                    if (ViewModel.I != null) ViewModel.I.SelectNow(tools[i]);
                    yield return PTWait(10);
                    yield return PTShot(hdir, "hands_" + (4 + i) + "_" + tools[i].ToString().ToLowerInvariant());
                }
                animTest = false;
                Debug.Log("MXTOUR hands done");
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
#endif
                yield break;
            }
            if (only == "m2rigs")
            {
                // SESSION M2: the imported Mixamo bodies side by side on a neutral floor, one shot each
                // for idle, walk and attack, so scale, materials, T-poses and feet can be judged
                string m2Dir = System.IO.Path.Combine(Application.dataPath, "../Omega3D/tour");
                Vector3 b0 = new Vector3(4000f, 0f, 4000f);
                var floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
                floor.name = "m2_floor";
                floor.transform.position = b0;
                floor.transform.localScale = Vector3.one * 3f;
                floor.GetComponent<Renderer>().sharedMaterial = MX.Mat(new Color(0.20f, 0.20f, 0.23f), 0.7f);
                var l1 = new GameObject("m2_light").AddComponent<Light>();
                l1.type = LightType.Directional; l1.intensity = 1.15f;
                l1.transform.rotation = Quaternion.Euler(45f, -40f, 0f);
                var l2 = new GameObject("m2_fill").AddComponent<Light>();
                l2.type = LightType.Directional; l2.intensity = 0.55f; l2.color = new Color(0.72f, 0.78f, 1f);
                l2.transform.rotation = Quaternion.Euler(12f, 150f, 0f);
                var m2CamGo = new GameObject("m2_cam");
                var m2Cam = m2CamGo.AddComponent<Camera>();
                m2Cam.clearFlags = CameraClearFlags.SolidColor;
                m2Cam.backgroundColor = new Color(0.07f, 0.07f, 0.09f);
                m2Cam.fieldOfView = 50f; m2Cam.nearClipPlane = 0.05f; m2Cam.farClipPlane = 80f;
                var m2Rt = new RenderTexture(900, 900, 24, RenderTextureFormat.ARGB32);
                m2Cam.targetTexture = m2Rt;
                var m2Tex = new Texture2D(900, 900, TextureFormat.RGB24, false);

                var made = new System.Collections.Generic.Dictionary<string, GameObject>();
                for (int i = 0; i < MXM2View.Names.Length; i++)
                {
                    var h = new GameObject("m2_" + MXM2View.Names[i]);
                    h.transform.position = b0 + new Vector3((i - 6) * 1.55f, 0f, 0f);
                    var g = MXM2View.Build(h.transform, MXM2View.Names[i], 1.9f);
                    if (g != null) made[MXM2View.Names[i]] = g;
                }
                yield return PTWait(4);
                m2Cam.transform.position = b0 + new Vector3(0f, 2.0f, -24f);
                m2Cam.transform.LookAt(b0 + new Vector3(0f, 1.0f, 0f));
                m2Cam.Render();
                RenderTexture.active = m2Rt;
                m2Tex.ReadPixels(new Rect(0, 0, m2Rt.width, m2Rt.height), 0, 0); m2Tex.Apply();
                RenderTexture.active = null;
                System.IO.File.WriteAllBytes(System.IO.Path.Combine(m2Dir, "m2_group.png"), m2Tex.EncodeToPNG());

                foreach (var mx in MXM2View.Names)
                {
                    GameObject g;
                    if (!made.TryGetValue(mx, out g) || g == null) continue;
                    var an = g.GetComponentInChildren<Animator>();
                    Vector3 c = g.transform.position + Vector3.up * 0.98f;
                    foreach (var st in new[] { "Idle", "Walk", "Attack" })
                    {
                        if (an != null) { an.speed = 0f; an.Play(st, 0, 0.45f); an.Update(0.05f); }
                        Vector3 off = st == "Idle" ? new Vector3(0f, 0.12f, -3.9f) : new Vector3(1.7f, 0.16f, -3.6f);
                        m2Cam.transform.position = c + off;
                        m2Cam.transform.LookAt(c);
                        m2Cam.Render();
                        RenderTexture.active = m2Rt;
                        m2Tex.ReadPixels(new Rect(0, 0, m2Rt.width, m2Rt.height), 0, 0); m2Tex.Apply();
                        RenderTexture.active = null;
                        System.IO.File.WriteAllBytes(System.IO.Path.Combine(m2Dir, "m2_" + mx + "_" + st.ToLowerInvariant() + ".png"), m2Tex.EncodeToPNG());
                    }
                }
                m2Cam.targetTexture = null;
                Object.Destroy(m2Rt); Object.Destroy(m2Tex);
                Object.Destroy(m2CamGo); Object.Destroy(l1.gameObject); Object.Destroy(l2.gameObject); Object.Destroy(floor);
                Debug.Log("MXTOUR m2rigs done, bodies=" + made.Count);
                yield return null;
            }
            if (only == "m2mx")
            {
                // SESSION M2: every MX exactly as the game now draws it - Mixamo body, its own Animator
                // Controller, the real in-game scale - in the poses a live MX actually asks for, plus a
                // low shot with the legs clear.
                string xdir = System.IO.Path.Combine(Application.dataPath, "../Omega3D/tour");
                System.IO.Directory.CreateDirectory(xdir);
                StartChapter(0, false); for (int i = 0; i < 8; i++) yield return null;
                state = "play";
                foreach (var e in enemies) if (e != null) e.gameObject.SetActive(false);
                level.blackout = false; level.RelightNow();
                Vector3 stage = player.transform.position; int bestClear = -1;
                for (int sx = 1; sx < level.W - 1; sx++)
                    for (int sy = 1; sy < level.H - 1; sy++)
                    {
                        var t0 = new Vector2Int(sx, sy);
                        if (level.IsWall(t0) || !level.Walkable(t0) || level.IsProp(t0)) continue;
                        int clear = 0;
                        for (int dx = -4; dx <= 4; dx++)
                            for (int dy = -4; dy <= 4; dy++)
                            {
                                var t1 = t0 + new Vector2Int(dx, dy);
                                if (level.InB(t1) && level.Walkable(t1) && !level.IsWall(t1) && !level.IsProp(t1)) clear++;
                            }
                        if (clear > bestClear) { bestClear = clear; stage = MX.W(t0, level.FloorY(t0, 1) + 0.02f); }
                    }
                Vector3 facing = level.FaceVec(MX.Tile(stage)); if (facing.sqrMagnitude < 0.01f) facing = Vector3.back;
                var m2camGo = new GameObject("m2mx_cam"); var m2cam = m2camGo.AddComponent<Camera>();
                m2cam.fieldOfView = 46f; m2cam.nearClipPlane = 0.05f; m2cam.farClipPlane = 150f;
                m2cam.clearFlags = CameraClearFlags.SolidColor; m2cam.backgroundColor = new Color(0.05f, 0.05f, 0.07f);
                m2cam.cullingMask &= ~(1 << ViewModel.LAYER);
                var k1 = new GameObject("m2mx_key").AddComponent<Light>();
                k1.type = LightType.Directional; k1.intensity = 1.45f;
                k1.transform.rotation = Quaternion.Euler(36f, -38f, 0f);
                var k2 = new GameObject("m2mx_fill").AddComponent<Light>();
                k2.type = LightType.Directional; k2.intensity = 0.55f; k2.color = new Color(0.7f, 0.78f, 1f);
                k2.transform.rotation = Quaternion.Euler(8f, 155f, 0f);
                var m2rt = new RenderTexture(760, 900, 24);
                var m2px = new Texture2D(760, 900, TextureFormat.RGB24, false);
                m2cam.targetTexture = m2rt;
                void Grab(string nm)
                {
                    m2cam.Render();
                    RenderTexture.active = m2rt;
                    m2px.ReadPixels(new Rect(0, 0, 760, 900), 0, 0); m2px.Apply();
                    RenderTexture.active = null;
                    System.IO.File.WriteAllBytes(System.IO.Path.Combine(xdir, nm + ".png"), m2px.EncodeToPNG());
                }
                string[] kinds = { "aagar", "allas", "echo", "exceller", "hush", "kabob", "omega", "snicker", "sudden", "teacher", "tick", "x", "vellum" };
                MXM2Body.forceAttach = true;
                foreach (var kind in kinds)
                {
                    var holder = new GameObject("m2mx_" + kind).transform;
                    holder.SetParent(chRoot, false);
                    holder.position = stage;
                    holder.rotation = Quaternion.LookRotation(facing);
                    MXModel.Build(kind, holder, 1f, null);
                    yield return null; yield return null;
                    var bod = holder.GetComponentInChildren<MXM2Body>();
                    if (bod == null) { Debug.Log("M2MX " + kind + " NO MIXAMO BODY"); Object.Destroy(holder.gameObject); continue; }
                    float h = bod.height;
                    Vector3 mid = stage + Vector3.up * (h * 0.52f);
                    Vector3 legs = stage + Vector3.up * (h * 0.17f);
                    yield return null; yield return null;
                    var bb = new Bounds(); bool anyB = false;
                    foreach (var r in bod.GetComponentsInChildren<Renderer>())
                    {
                        if (r == null) continue;
                        if (!anyB) { bb = r.bounds; anyB = true; } else bb.Encapsulate(r.bounds);
                    }
                    var beats = new[] { "Idle", "Walk", "Run", "Attack" };
                    string tag = "m2mx_" + kind + "_";
                    for (int b = 0; b < beats.Length; b++)
                    {
                        MXM2Body.forceState = beats[b];
                        MXM2Body.forceSpeed = beats[b] == "Walk" ? 2.1f : beats[b] == "Run" ? 4.0f : 0f;
                        for (int w = 0; w < 14; w++) yield return null;
                        m2cam.transform.position = mid + facing * (h * 1.42f);
                        m2cam.transform.LookAt(mid);
                        Grab(tag + beats[b].ToLowerInvariant());
                        if (b == 0)
                        {
                            m2cam.transform.position = mid + facing * (h * 0.62f) - Vector3.up * (h * 0.30f);
                            m2cam.transform.LookAt(legs);
                            Grab(tag + "legs");
                        }
                    }
                    Debug.Log("M2MX " + kind + " mx=" + bod.mx + " h=" + h.ToString("0.00") + " clip=" + bod.clip +
                              " animSpd=" + bod.anim.speed.ToString("0.00") +
                              " drawnY=" + (anyB ? bb.min.y.ToString("0.00") + ".." + bb.max.y.ToString("0.00") : "none") +
                              " floor=" + stage.y.ToString("0.00") + " clear=" + bestClear);
                    Object.Destroy(holder.gameObject);
                    yield return null;
                }
                MXM2Body.forceState = ""; MXM2Body.forceAttach = false;
                m2cam.targetTexture = null;
                Object.Destroy(m2rt); Object.Destroy(m2px); Object.Destroy(m2camGo);
                Object.Destroy(k1.gameObject); Object.Destroy(k2.gameObject);
                Debug.Log("MXTOUR m2mx done " + MXM2Body.attached);
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
#endif
                yield break;
            }
            if (only == "boardplay")
            {
                // SESSION P: the board can be SEEN from the seats, but can it be PLAYED there? Stand where
                // the audience stands, press E for real and see whether the memory game starts.
                string bdir = System.IO.Path.Combine(Application.dataPath, "../Omega3D/tour");
                System.IO.Directory.CreateDirectory(bdir);
                StartChapter(0, false);
                for (int i = 0; i < 10; i++) yield return null;
                if (state == "cinema") EndCinema();
                state = "play"; animTest = true;
                foreach (var e in enemies) if (e != null) e.gameObject.SetActive(false);
                SetFlag("theater_gen");
                for (int i = 0; i < 90; i++) yield return null;
                level.blackout = false; level.RelightNow();
                Bounds bb = new Bounds(); bool found = false;
                foreach (var kv in marquees)
                {
                    if (kv.Key == null || kv.Key.id != "stage_board") continue;
                    foreach (var r in kv.Value) { if (r == null) continue; if (!found) { bb = r.bounds; found = true; } else bb.Encapsulate(r.bounds); }
                }
                Puzzle board = null;
                foreach (var p in puzzles) if (p.id == "stage_board") board = p;
                Vector3 bp = found ? bb.center : MX.W(new Vector2Int(74, 42), 6.8f);
                SetFlag("curtain_up");
                for (int i = 0; i < 150; i++) yield return null;
                level.blackout = false; level.RelightNow();
                // the nearest floor a player can actually stand on, working out from under the board
                Vector3 anchor = board != null ? MX.W(board.tile, 0.05f) : MX.W(new Vector2Int(74, 42), 0.05f);
                Vector3 stand = anchor;
                for (float off = 1.0f; off <= 8f; off += 0.5f)
                {
                    var cand = anchor + new Vector3(-off, 0f, 0f);
                    var ct = MX.Tile(cand);
                    if (level.InB(ct) && level.Walkable(ct) && !level.IsProp(ct) && !level.IsWall(ct))
                    { stand = MX.W(ct, level.FloorY(ct, 1) + 0.05f); break; }
                }
                // aim where a player aims: at the pads themselves, not at the marquee above them
                Bounds pb = new Bounds(); bool pf = false; int npad = 0;
                foreach (var pad in pads)
                {
                    if (pad.p == null || pad.p.id != "stage_board") continue;
                    npad++;
                    if (pad.r == null) continue;
                    if (!pf) { pb = pad.r.bounds; pf = true; } else pb.Encapsulate(pad.r.bounds);
                }
                Vector3 pcentre = pf ? pb.center : bp;
                // where can the audience actually stand? (the stage front is a stair ramp)
                for (float off = 1.0f; off <= 10f; off += 1f)
                {
                    var pr = pcentre + new Vector3(-off, 0f, 0f);
                    var prt = MX.Tile(pr);
                    Debug.Log("BOARDPROBE off=" + off.ToString("0.0") + " tile=" + prt + " inb=" + level.InB(prt) +
                              " walk=" + level.Walkable(prt) + " prop=" + level.IsProp(prt) + " wall=" + level.IsWall(prt) +
                              " floorY=" + level.FloorY(prt, 1).ToString("0.00"));
                }
                // stand in front of the board on whatever floor is really there (the stage front is a
                // stair ramp, so the collision floor beats the nav grid here)
                for (float off = 2.5f; off <= 9f; off += 0.5f)
                {
                    // sample at FLOOR level, not at the height of the pads
                    var cand = new Vector3(pcentre.x - off, 0f, pcentre.z);
                    RaycastHit gh;
                    if (Physics.Raycast(cand + Vector3.up * 2.5f, Vector3.down, out gh, 6f, ~(1 << 2), QueryTriggerInteraction.Ignore))
                    { stand = gh.point + Vector3.up * 0.08f; break; }
                }
                Vector3 aimAt = pcentre;
                foreach (var pad in pads) if (pad.p != null && pad.p.id == "stage_board" && pad.r != null) { aimAt = pad.r.bounds.center; break; }
                player.Teleport(stand);
                yield return PTWait(12);
                player.SnapLook(aimAt);
                yield return PTWait(12);
                msg = ""; sub = "";
                Debug.Log("MXTOUR boardplay stand=" + stand.ToString("F2") + " playerY=" + player.transform.position.y.ToString("0.00") +
                          " puzzleY=" + (board != null ? J.GF(board.d, "y", 0f).ToString("0.00") : "-") +
                          " flat=" + (board != null ? MX.Flat(player.transform.position, MX.W(board.tile, 1.2f)).ToString("0.00") : "-") +
                          " gate_r=" + (board != null ? (J.GF(board.d, "r", 72f) / 24f).ToString("0.00") : "-") +
                          " pads=" + npad + " aim=" + aimAt.ToString("F2") + " camDist=" + Vector3.Distance(player.cam.transform.position, aimAt).ToString("0.00") +
                          " hover='" + (hoverPad != null ? hoverPad.label : "none") + "'" +
                          " ui='" + ui + "'");
                yield return PTShot(bdir, "p_boardplay_before");
                Inp.autoE = true;
                for (int i = 0; i < 100; i++) yield return null;
                Inp.autoE = false;
                Debug.Log("MXTOUR boardplay after E: ui='" + ui + "' simon_done=" + Flag("simon_done") +
                          " simonP=" + (simonP != null) + " phase='" + simonPhase + "' msg='" + msg + "' sub='" + sub + "'");
                yield return PTShot(bdir, "p_boardplay_after");
                animTest = false;
                Debug.Log("MXTOUR boardplay done");
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
#endif
                yield break;
            }
            if (only == "mxlive")
            {
                // SESSION P2: the 13 MXs as LIVE enemies - a real Enemy component, its own part of the
                // map, the level's own lights and post, and the Mixamo body swapped in by the very code
                // a run uses. Two frames each: the whole body from the side-front and a bust.
                string ldir = System.IO.Path.Combine(Application.dataPath, "../Omega3D/tour");
                System.IO.Directory.CreateDirectory(ldir);
                StartChapter(0, false);
                for (int i = 0; i < 10; i++) yield return null;
                if (state == "cinema") EndCinema();
                state = "play"; animTest = true;
                dormantFlag = null;   // the MXs are switched on, as the memory game does in a real run
                foreach (var e0 in enemies) if (e0 != null) { e0.stun = 9999f; e0.gameObject.SetActive(false); }
                level.blackout = false; level.RelightNow();
                for (int i = 0; i < 18; i++) yield return null;

                var lgo = new GameObject("mxlive_cam");
                var lcam = lgo.AddComponent<Camera>();
                lcam.fieldOfView = 44f; lcam.nearClipPlane = 0.05f; lcam.farClipPlane = 260f;
                lcam.cullingMask &= ~(1 << ViewModel.LAYER);
                EnablePost(lcam);
                var lrt = new RenderTexture(880, 880, 24);
                var lpx = new Texture2D(880, 880, TextureFormat.RGB24, false);
                lcam.targetTexture = lrt;
                // a lens position that can SEE the body: the angle swings until a ray to the MX is clear,
                // so a wall or a machine never fills the frame (Tick's theater shot was all wall)
                bool FrameAt(Camera cm, Vector3 mid, Vector3 wantDir, float dist)
                {
                    Vector3 best = mid + wantDir * dist; float bestScore = -9f; bool ok = false;
                    for (int a = 0; a < 16; a++)
                        for (int r = 0; r < 3; r++)
                        for (int up = 0; up < 3; up++)
                        {
                            float sgn = (a % 2 == 0) ? 1f : -1f;
                            var dir = Quaternion.Euler(0f, sgn * (a + 1) * 15f, 0f) * wantDir;
                            // rising above the camera's own floor clears seat backs and machinery
                            var p = mid + dir * (dist * (1f + r * 0.3f)) + Vector3.up * (dist * 0.32f * up);
                            var ct = MX.Tile(p);
                            if (!level.InB(ct) || level.IsWall(ct) || level.IsProp(ct)) continue;
                            if (Physics.CheckSphere(p, 0.35f, ~(1 << 2), QueryTriggerInteraction.Ignore)) continue;
                            float score = 2f - r - up * 0.4f;
                            Vector3 dd = mid - p;
                            if (Physics.Raycast(p, dd.normalized, Mathf.Max(0.1f, dd.magnitude - 0.4f), ~(1 << 2), QueryTriggerInteraction.Ignore)) score -= 1.5f;
                            // the map grid is the truth about walls: some of the level's walls and curtains
                            // are decor with no probe surface, and the ray slips between them
                            int steps = Mathf.CeilToInt(dd.magnitude / (MX.S * 0.5f));
                            for (int s2 = 1; s2 < steps; s2++)
                            {
                                var q = Vector3.Lerp(p, mid, s2 / (float)steps);
                                var qt = MX.Tile(q);
                                if (!level.InB(qt) || level.IsWall(qt)) { score -= 3f; break; }
                            }
                            if (score > bestScore) { bestScore = score; best = p; ok = score > 0f; }
                        }
                    cm.transform.position = best;
                    cm.transform.LookAt(mid);
                    return ok;
                }
                void GrabLive(string nm)
                {
                    lcam.Render();
                    RenderTexture.active = lrt;
                    lpx.ReadPixels(new Rect(0, 0, 880, 880), 0, 0); lpx.Apply();
                    RenderTexture.active = null;
                    System.IO.File.WriteAllBytes(System.IO.Path.Combine(ldir, nm + ".png"), lpx.EncodeToPNG());
                }
                string[] kl = { "aagar", "allas", "echo", "exceller", "hush", "kabob", "omega", "snicker", "sudden", "teacher", "tick", "x", "vellum" };
                int liveN = 0;
                var used = new List<Vector2Int>();
                foreach (var kind in kl)
                {
                    string an = MX.HOME_OF.ContainsKey(kind) ? MX.HOME_OF[kind] : "";
                    var area = string.IsNullOrEmpty(an) ? new RectInt(0, 0, 0, 0) : MX.Area(an);
                    Vector2Int bt; int cl;
                    if (!P2Clearest(area, out bt, out cl)) continue;
                    // the roamers (Omega, Hush, Allas, Omega 030) have no home: give each its own floor,
                    // well away from the one the last one used, so two MXs never share a shot
                    if (string.IsNullOrEmpty(an))
                    {
                        var cand = bt; int bestScore = -1;
                        for (int x = 4; x < level.W - 4; x += 3)
                            for (int y = 4; y < level.H - 4; y += 3)
                            {
                                var t = new Vector2Int(x, y);
                                if (level.IsWall(t) || !level.Walkable(t) || level.IsProp(t)) continue;
                                int score = ClearTilesP2(t, 2);
                                bool near = false;
                                foreach (var u in used) if (Mathf.Abs(u.x - t.x) + Mathf.Abs(u.y - t.y) < 12) { near = true; break; }
                                if (near) score -= 100;
                                if (score > bestScore) { bestScore = score; cand = t; }
                            }
                        bt = cand; cl = ClearTilesP2(bt, 3);
                    }
                    used.Add(bt);
                    var eL = Enemy.Spawn(kind, bt, chRoot, null, false);
                    if (eL == null) continue;
                    enemies.Add(eL);
                    eL.sleeping = false;
                    eL.transform.position = MX.W(bt, level.FloorY(bt, 1) + 0.02f);
                    Vector3 faceL = level.FaceVec(bt); if (faceL.sqrMagnitude < 0.01f) faceL = Vector3.forward;
                    eL.transform.rotation = Quaternion.LookRotation(faceL);
                    for (int i = 0; i < 24; i++) yield return null;   // real AI: pivot from linger into patrol
                    var bod = eL.GetComponentInChildren<MXM2Body>();
                    if (bod == null)
                    {
                        Debug.Log("MXLIVE " + kind + " NO MIXAMO BODY tile=" + bt);
                        enemies.Remove(eL); Object.Destroy(eL.gameObject); continue;
                    }
                    liveN++;
                    var bb2 = new Bounds(); bool anyB2 = false;
                    foreach (var r in bod.GetComponentsInChildren<Renderer>())
                    {
                        if (r == null || !r.enabled) continue;
                        if (!anyB2) { bb2 = r.bounds; anyB2 = true; } else bb2.Encapsulate(r.bounds);
                    }
                    float dh = bod.height;
                    // full body: from the side-front, far enough that the whole figure fits the 44 deg lens
                    Vector3 mid2 = eL.transform.position + Vector3.up * (dh * 0.48f);
                    Vector3 rt2 = Vector3.Cross(Vector3.up, eL.transform.forward).normalized;
                    Vector3 want2 = (rt2 * 1.2f + eL.transform.forward * 0.5f).normalized;
                    bool fullOK = FrameAt(lcam, mid2 + Vector3.up * (dh * 0.06f), want2, dh * 1.75f);
                    GrabLive("p2live_" + kind + "_full");
                    // the bust: the face, TV panel and all, framed close
                    Vector3 bust = eL.transform.position + Vector3.up * (dh * 0.84f);
                    bool bustOK = FrameAt(lcam, bust, (rt2 * 0.7f + eL.transform.forward * 1.1f).normalized, dh * 0.95f);
                    GrabLive("p2live_" + kind + "_bust");
                    // and the shot that matters most: the live MX through the PLAYER's own eyes, from a
                    // floor the player can really stand on, facing the MX it just walked into
                    Vector3 stand; int standT;
                    bool playerShot = false;
                    if (P2Stand(eL.transform.position, 3, 5, out stand, out standT))
                    {
                        player.Teleport(stand);
                        player.SnapLook(eL.transform.position + Vector3.up * (dh * 0.5f));
                        for (int i = 0; i < 6; i++) yield return null;
                        var pc = player.cam;
                        var rtb = pc.targetTexture;
                        pc.targetTexture = lrt; pc.Render();
                        RenderTexture.active = lrt;
                        lpx.ReadPixels(new Rect(0, 0, 880, 880), 0, 0); lpx.Apply();
                        RenderTexture.active = null;
                        pc.targetTexture = rtb;
                        System.IO.File.WriteAllBytes(System.IO.Path.Combine(ldir, "p2live_" + kind + "_player.png"), lpx.EncodeToPNG());
                        playerShot = true;
                    }
                    Debug.Log("MXLIVE " + kind + " mx=" + bod.mx + " area='" + an + "' tile=" + bt + " clear=" + cl +
                              " state='" + eL.state + "' clip='" + bod.clip + "' h=" + bod.height.ToString("0.00") +
                              " authored=" + bod.authored.ToString("0.00") +
                              " drawnY=" + (anyB2 ? bb2.min.y.ToString("0.00") + ".." + bb2.max.y.ToString("0.00") : "none") +
                              " drawnH=" + (anyB2 ? bb2.size.y.ToString("0.00") : "none") +
                              " floor=" + eL.transform.position.y.ToString("0.00") +
                              " distToPlayer=" + eL.Dist().ToString("0.0") + " dormant=" + MXsDormant +
                              " cam=" + (fullOK ? "clear" : "BLOCKED") + "/" + (bustOK ? "clear" : "BLOCKED") +
                              " camPos=" + lcam.transform.position.ToString("F1") + " mid=" + mid2.ToString("F1") +
                              " playerShot=" + playerShot);
                    enemies.Remove(eL);
                    Object.Destroy(eL.gameObject);
                    yield return null;
                }
                lcam.targetTexture = null;
                Object.Destroy(lrt); Object.Destroy(lpx); Object.Destroy(lgo);
                Debug.Log("MXTOUR mxlive done " + liveN + " live bodies, attached=" + MXM2Body.attached);
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
#endif
                yield break;
            }
            if (only == "mxchase")
            {
                // SESSION P2 item 2: every MX as a live enemy on the openest floor of its own part -
                // the player waits ~15 m off, then steps into view. Twelve seconds of the real Enemy
                // AI each (patrol -> notice -> chase -> grab) with four side frames, logging speed, the
                // clip per state, foot slide, clipping, float/sink and whether it faces where it moves.
                string cdir = System.IO.Path.Combine(Application.dataPath, "../Omega3D/tour");
                System.IO.Directory.CreateDirectory(cdir);
                StartChapter(0, false);
                for (int i = 0; i < 10; i++) yield return null;
                if (state == "cinema") EndCinema();
                state = "play"; animTest = true;
                dormantFlag = null;
                foreach (var e0 in enemies) if (e0 != null) { e0.stun = 9999f; e0.gameObject.SetActive(false); }
                level.blackout = false; level.RelightNow();
                for (int i = 0; i < 18; i++) yield return null;
                player.cc.enabled = true;

                var cgo = new GameObject("mxchase_cam");
                var chi = cgo.AddComponent<Camera>();
                chi.fieldOfView = 42f; chi.nearClipPlane = 0.05f; chi.farClipPlane = 260f;
                chi.cullingMask &= ~(1 << ViewModel.LAYER);
                var crt = new RenderTexture(900, 760, 24);
                var cpx = new Texture2D(900, 760, TextureFormat.RGB24, false);
                chi.targetTexture = crt;
                void GrabChase(string nm)
                {
                    chi.Render();
                    RenderTexture.active = crt;
                    cpx.ReadPixels(new Rect(0, 0, 900, 760), 0, 0); cpx.Apply();
                    RenderTexture.active = null;
                    System.IO.File.WriteAllBytes(System.IO.Path.Combine(cdir, nm + ".png"), cpx.EncodeToPNG());
                }
                string[] kc = { "aagar", "allas", "echo", "exceller", "hush", "kabob", "omega", "snicker", "sudden", "teacher", "tick", "x", "vellum" };
                MXM2Body.forceState = ""; MXM2Body.forceSpeed = 0f;
                foreach (var kind in kc)
                {
                    if (!string.IsNullOrEmpty(extra) && kind != extra) continue;
                    string an = MX.HOME_OF.ContainsKey(kind) ? MX.HOME_OF[kind] : "";
                    var area = string.IsNullOrEmpty(an) ? new RectInt(0, 0, 0, 0) : MX.Area(an);
                    Vector2Int bt; int cl;
                    if (!P2Clearest(area, out bt, out cl) && !P2Clearest(new RectInt(0, 0, 0, 0), out bt, out cl))
                    { Debug.Log("MXCHASE " + kind + " NO FLOOR"); continue; }
                    var e = Enemy.Spawn(kind, bt, chRoot, null, false);
                    if (e == null) { Debug.Log("MXCHASE " + kind + " NO SPAWN"); continue; }
                    enemies.Add(e);
                    e.sleeping = false;
                    e.transform.position = MX.W(bt, level.FloorY(bt, 1) + 0.02f);
                    Vector3 fc = level.FaceVec(bt); if (fc.sqrMagnitude < 0.01f) fc = Vector3.forward;
                    e.transform.rotation = Quaternion.LookRotation(fc);
                    Vector3 far, near2; int farT, nearT;
                    if (!P2Stand(e.transform.position, 6, 9, out far, out farT)) { far = e.transform.position - fc * 10f; farT = 5; }
                    if (!P2Stand(e.transform.position, 3, 5, out near2, out nearT)) { near2 = e.transform.position - fc * 8f; nearT = 4; }
                    player.Teleport(far);
                    player.SnapLook(e.transform.position + Vector3.up * 1.5f);
                    var bod = e.GetComponentInChildren<MXM2Body>();
                    // the toe bones sit inside the boots, and every MX's rest at a different height, so
                    // "planted" is measured against this MX's own settled toe height: the first frames
                    // of its own patrol are the baseline
                    float baseFoot = 999f;
                    for (int i = 0; i < 18; i++)
                    {
                        // the body squares itself to the authored height on its first frames; sampling
                        // before that reads a body still sitting at the world origin
                        if (i >= 8 && bod != null && bod.footL != null && bod.footR != null)
                            baseFoot = Mathf.Min(baseFoot, Mathf.Min(bod.footL.position.y, bod.footR.position.y) - e.transform.position.y);
                        yield return null;
                    }
                    // what the clips really cover per second, measured, then registered with the speed
                    // matcher - the same run then plays the legs at the speed the MX travels
                    float strideW = 0f, strideR = 0f;
                    if (bod != null)
                    {
                        e.stun = 4f;   // hold the AI still: only the clip drives the feet
                        yield return MeasureStride(bod, e, "Walk", v => strideW = v);
                        yield return MeasureStride(bod, e, "Run", v => strideR = v);
                        // the tour REPORTS the measurement, it does not overwrite the shipped table: a dev
                        // run must not change how the game plays, and the baked figures are the ones tested
                        e.stun = 0f; e.state = "linger"; e.wait = 0.2f;
                    }
                    int nShots = 0;
                    void ChaseShot()
                    {
                        nShots++;
                        float hh = bod != null ? bod.height : 2.5f;
                        Vector3 rt3 = Vector3.Cross(Vector3.up, e.transform.forward).normalized;
                        Vector3 mid3 = e.transform.position + Vector3.up * (hh * 0.5f);
                        chi.transform.position = mid3 + rt3 * (hh * 1.9f) + e.transform.forward * (hh * 0.35f);
                        chi.transform.LookAt(mid3);
                        GrabChase("p2chase_" + kind + "_" + nShots);
                    }
                    float t0 = Time.time;
                    bool noticed = false, seeded = false;
                    float maxSpd = 0f, spdSum = 0f, animSum = 0f;
                    int spdN = 0, frames = 0, wallF = 0, faceN = 0, stance = 0, animN = 0;
                    float slide = 0f, drift = 0f, travel = 0f, travelDown = 0f, faceSum = 0f, nearest = 999f;
                    var bakeMesh = new Mesh();
                    int sunk = 0;                          // frames the drawn body cut through the floor
                    float soakLo = 999f, soakHi = -999f;   // lowest drawn point of the body, vs the floor
                    float footLo = 999f, footHi = -999f;
                    string seq = "", last = "";
                    var clips = new System.Collections.Generic.Dictionary<string, float>();
                    Vector3 prevE = e.transform.position, prevL = Vector3.zero, prevR = Vector3.zero;
                    bool hadFeet = false;
                    while (Time.time - t0 < 12f && state == "play")
                    {
                        float tt = Time.time - t0;
                        if (!noticed && tt >= 3.5f)
                        {
                            // the player steps out of the dark into the MX's line of sight
                            noticed = true; player.Teleport(near2);
                            player.SnapLook(e.transform.position + Vector3.up * 1.5f);
                        }
                        // A few MXs only react to things a scripted standstill cannot produce (Aagar hears
                        // footsteps, Vellum keeps to her rehearsal). Those get the sighting seeded, so the
                        // movement and the clip can still be judged; the log says when that happened.
                        if (noticed && !seeded && e.state != "chase" && tt > 6.2f)
                        {
                            seeded = true; e.state = "chase"; e.target = player.transform.position; e.lost = 8f;
                        }
                        yield return null;
                        frames++;
                        Vector3 pe = e.transform.position;
                        float dt2 = Mathf.Max(0.0001f, Time.deltaTime);
                        float dF = MX.Flat(pe, prevE);
                        travel += dF;
                        float sp = dF / dt2;
                        maxSpd = Mathf.Max(maxSpd, sp); spdSum += sp; spdN++;
                        if (sp > 0.4f) { faceSum += Vector3.Dot(e.transform.forward, (pe - prevE).normalized); faceN++; }
                        if (bod != null)
                        {
                            float fy2 = level.FloorY(MX.Tile(pe), level.FloorAt(pe));
                            if (bod.footL != null && bod.footR != null)
                            {
                                float yl = bod.footL.position.y - fy2, yr = bod.footR.position.y - fy2;
                                float low = Mathf.Min(yl, yr);
                                footLo = Mathf.Min(footLo, low); footHi = Mathf.Max(footHi, low);
                                // the foot that is down must stay still in the world: if it drifts along
                                // the travel while the body moves, the clip's stride doesn't match the
                                // distance. Signed, so left/right swing noise cancels and real skating shows.
                                if (hadFeet && (bod.clip == "Walk" || bod.clip == "Run"))
                                {
                                    Vector3 mv = pe - prevE; mv.y = 0;
                                    Vector3 fdr = Vector3.zero; bool down = false;
                                    if (yl < yr && yl <= baseFoot + 0.10f) { fdr = bod.footL.position - prevL; down = true; }
                                    else if (yr <= yl && yr <= baseFoot + 0.10f) { fdr = bod.footR.position - prevR; down = true; }
                                    if (down)
                                    {
                                        fdr.y = 0;
                                        float along = mv.sqrMagnitude > 1e-6f ? Vector3.Dot(fdr, mv.normalized) : 0f;
                                        slide += Mathf.Abs(along); drift += along; travelDown += dF; stance++;
                                    }
                                }
                                prevL = bod.footL.position; prevR = bod.footR.position; hadFeet = true;
                            }
                            if (!string.IsNullOrEmpty(bod.clip))
                            { float cv; clips.TryGetValue(bod.clip, out cv); clips[bod.clip] = cv + dt2; }
                            animSum += bod.anim.speed; animN++;
                            // the drawn body's lowest point against the floor: a walk cycle that floats or
                            // sinks shows here, whatever the toe bones do
                            float mLo, mHi;
                            if (MXM2View.VertexBounds(bod.body, bakeMesh, out mLo, out mHi))
                            {
                                float off = mLo - fy2;
                                soakLo = Mathf.Min(soakLo, off); soakHi = Mathf.Max(soakHi, off);
                                if (off < -0.05f) sunk++;
                            }
                        }
                        var et = MX.Tile(pe);
                        if (level.IsWall(et) || level.IsProp(et)) wallF++;
                        if (e.state != last) { seq += (seq.Length > 0 ? ">" : "") + e.state; last = e.state; }
                        nearest = Mathf.Min(nearest, e.Dist());
                        bool want = (nShots == 0 && tt > 2f) || (nShots == 1 && tt > 6f) || (nShots == 2 && tt > 9f) || (nShots == 3 && e.Dist() < 3.6f);
                        if (want) ChaseShot();
                        if (e.Dist() < 1.9f) break;   // at the grab: the frame is in, stop before the kill
                        prevE = pe;
                    }
                    while (nShots < 4) ChaseShot();
                    string cl2 = "";
                    foreach (var kv in clips) cl2 += (cl2.Length > 0 ? "," : "") + kv.Key + ":" + (kv.Value / Mathf.Max(0.01f, Time.time - t0)).ToString("0.00");
                    Debug.Log("MXCHASE " + kind + " area='" + an + "' tile=" + bt + " clear=" + cl +
                              " far=" + farT + "t near=" + nearT + "t seq=" + seq + " noticed=" + noticed +
                              " nearest=" + nearest.ToString("0.00") + " maxSpd=" + maxSpd.ToString("0.00") +
                              " avgSpd=" + (spdSum / Mathf.Max(1, spdN)).ToString("0.00") +
                              " travel=" + travel.ToString("0.0") +
                              " slide=" + (travelDown > 0.05f ? (slide / travelDown).ToString("0.00") : "n/a") +
                              " drift=" + (travelDown > 0.05f ? (drift / travelDown).ToString("0.00") : "n/a") +
                              " stance=" + stance + " animSpd=" + (animN > 0 ? (animSum / animN).ToString("0.00") : "n/a") +
                              " baseFoot=" + (baseFoot < 900f ? baseFoot.ToString("0.00") : "n/a") +
                              " seeded=" + seeded + " stride=" + strideW.ToString("0.00") + "/" + strideR.ToString("0.00") +
                              " mesh=" + (soakLo < 900f ? soakLo.ToString("0.00") + ".." + soakHi.ToString("0.00") : "n/a") +
                              " foot=" + (footLo < 900f ? footLo.ToString("0.00") + ".." + footHi.ToString("0.00") : "n/a") +
                              " sunk=" + sunk + " wall=" + wallF + "/" + frames +
                              " face=" + (faceN > 0 ? (faceSum / faceN).ToString("0.00") : "n/a") +
                              " h=" + (bod != null ? bod.height.ToString("0.00") : "-") +
                              " clips=" + cl2 + " shots=" + nShots);
                    enemies.Remove(e);
                    Object.Destroy(e.gameObject);
                    yield return null;
                }
                chi.targetTexture = null;
                Object.Destroy(crt); Object.Destroy(cpx); Object.Destroy(cgo);
                Debug.Log("MXTOUR mxchase done");
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
#endif
                yield break;
            }
            if (only == "playtest")
            {
                string pdir = System.IO.Path.Combine(Application.dataPath, "../Omega3D/tour");
                System.IO.Directory.CreateDirectory(pdir);
                yield return PlayTest(pdir);
                Debug.Log("MXTOUR done 0");
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
#endif
                yield break;
            }
            state = "play";
            SetFlag("lights_tour");
            bool keepEnemies = only != null && only.Contains("live");   // "live" shoots the cast asleep in their pods
            if (!keepEnemies) foreach (var e in enemies) if (e != null) e.gameObject.SetActive(false);
            player.cc.enabled = false;
            string dir = System.IO.Path.Combine(Application.dataPath, "../Omega3D/tour");
            System.IO.Directory.CreateDirectory(dir);
            var camGo = new GameObject("TourCam");
            var cam = camGo.AddComponent<Camera>();
            cam.cullingMask &= ~(1 << ViewModel.LAYER);
            cam.fieldOfView = 70f; cam.nearClipPlane = 0.05f; cam.farClipPlane = 300f;
            EnablePost(cam);
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black;
            var rt = new RenderTexture(1280, 720, 24);
            var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            var shots = new List<string[]>();
            foreach (var kv in J.D(MXData.Map["areas"]))
            {
                var a = J.L(kv.Value); float x = J.F(a[0]), y = J.F(a[1]), w = J.F(a[2]), h = J.F(a[3]);
                float cx = x + w * 0.5f, cy = y + h * 0.5f;
                shots.Add(new[] { kv.Key + "_a", (x + 1.5f) + "", (y + h - 2f) + "", "3.4", cx + "", cy + "", "1.2" });
                shots.Add(new[] { kv.Key + "_b", (x + w - 2f) + "", (y + 1.5f) + "", "3.4", cx + "", cy + "", "1.2" });
            }
            shots.AddRange(TourShots);
            if (J.Has(MXData.Map, "stages"))
                foreach (var so in J.L(MXData.Map["stages"]))
                {
                    var sl = J.L(so); string fk = J.S(sl[5]);
                    float cx = (J.I(sl[1]) + J.I(sl[3])) * 0.5f, cy = (J.I(sl[2]) + J.I(sl[4])) * 0.5f, by = sl.Count > 7 ? J.F(sl[7]) : 0f;
                    float dx = fk == "E" ? 1 : fk == "W" ? -1 : 0, dy = fk == "S" ? 1 : fk == "N" ? -1 : 0;
                    shots.Add(new[] { "stage_" + J.S(sl[0]), (cx + dx * 4.5f) + "", (cy + dy * 4.5f) + "", (by + 2.0f) + "", cx + "", cy + "", (by + 2.6f) + "" });
                }
            // the Life Co. posters: square on to the big one in each wing
            // SESSION D vents and hooks: run the tour as sd_
            shots.Add(new[] { "se_reception", "43", "56", "1.7", "43", "53", "1.0" });
            shots.Add(new[] { "se_sign_back", "34.0", "50.0", "1.9", "35.6", "50.0", "2.6" });
            shots.Add(new[] { "se_lobby_wide", "39", "34", "2.6", "39", "24", "3.0" });
            shots.Add(new[] { "se_sign_show", "37.0", "50.0", "1.9", "35.6", "50.0", "2.6" });
            shots.Add(new[] { "se_sign_desk", "37.6", "49.0", "1.7", "36.4", "49.0", "0.7" });
            shots.Add(new[] { "sd_vent_theater", "67.0", "32.2", "1.55", "67.0", "34.15", "0.8" });
            shots.Add(new[] { "sd_vent_deckdrop", "160.0", "20.2", "7.0", "160.0", "15.6", "5.25" });
            shots.Add(new[] { "sd_vent_depot_floor", "158.0", "16.0", "1.5", "160.1", "16.0", "0.75" });
            // SESSION C room dressing: run the tour as sc_
            shots.Add(new[] { "sc_kitchen", "6", "44", "2.4", "12", "50", "1.4" });
            shots.Add(new[] { "sc_classrooms", "62", "6", "2.4", "68", "12", "1.4" });
            shots.Add(new[] { "sc_daycare", "83", "7", "2.4", "93", "12", "1.4" });
            shots.Add(new[] { "sc_playwing", "62", "30", "2.4", "68", "42", "1.4" });
            shots.Add(new[] { "sc_plaza", "88", "24", "2.4", "96", "31", "1.4" });
            shots.Add(new[] { "sc_production", "34", "35", "3.0", "46", "25", "1.8" });
            shots.Add(new[] { "sc_powerplant", "118", "8", "2.4", "126", "16", "1.4" });
            shots.Add(new[] { "sc_genhall", "70", "73", "2.4", "84", "78", "1.4" });
            shots.Add(new[] { "sc_innovation", "6", "6", "2.4", "13", "12", "1.4" });
            shots.Add(new[] { "sc_depot", "144", "8", "2.4", "151", "16", "1.4" });
            // SESSION B catwalks (part 3): run the tour as sb_|2
            shots.Add(new[] { "sb_express_deck", "99", "66", "2.6", "106", "63", "5.4" });
            shots.Add(new[] { "sb_express_lever", "102", "64", "6.8", "106", "63", "6.0" });
            shots.Add(new[] { "sb_depot_deck", "152", "19", "2.6", "160", "17", "5.4" });
            shots.Add(new[] { "sb_depot_lever", "156", "18", "6.8", "160", "17", "6.0" });
            // the two new catwalks (part 2 = storage, part 3 = classrooms): run the tour as sa_|2 and sa_|3
            shots.Add(new[] { "sa_storage_deck", "7", "31", "7.2", "5", "34", "6.2" });
            shots.Add(new[] { "sa_storage_lever", "10", "31", "7.4", "5", "34", "6.3" });
            shots.Add(new[] { "sa_class_deck", "66", "16", "2.6", "72", "19", "5.2" });
            shots.Add(new[] { "sa_class_lever", "71", "16", "7.0", "71", "19", "6.2" });
            shots.Add(new[] { "pst_lobby_mural", "37", "25", "2.2", "37", "23", "2.4" });
            shots.Add(new[] { "pst_plaza", "89", "26", "2.6", "84", "26", "2.9" });
            shots.Add(new[] { "pst_playwing", "72", "28", "2.4", "72", "24", "1.9" });
            shots.Add(new[] { "pst_daycare", "83", "9", "2.2", "83", "8", "2.4" });
            shots.Add(new[] { "pst_production", "58", "26", "2.4", "58", "30", "1.9" });
            shots.Add(new[] { "pst_genhall", "66", "70", "2.6", "62", "70", "2.5" });
            shots.Add(new[] { "x_plaque", "38.9", "46.2", "1.3", "38.9", "44.6", "0.5" });
            shots.Add(new[] { "x_tdoor_s", "63", "44", "1.7", "63", "50", "1.8" });
            shots.Add(new[] { "x_tdoor_n", "63", "42", "1.7", "63", "35", "1.8" });
            shots.Add(new[] { "x_mxpose", "36", "29", "1.7", "39", "25", "1.8" });
            shots.Add(new[] { "guide_move", "39.5", "57.6", "1.7", "39.5", "51", "1.8" });
            shots.Add(new[] { "guide_magnet", "41.5", "56.3", "1.6", "44.5", "54.5", "0.7" });
            shots.Add(new[] { "guide_laser", "37.5", "28.5", "1.7", "36", "26", "1.6" });
            shots.Add(new[] { "guide_grapple", "116.5", "45.5", "2.2", "125", "44", "6.5" });
            shots.Add(new[] { "guide_generator", "50.6", "43.1", "1.6", "50", "41", "0.6" });
            shots.Add(new[] { "guide_mask", "39.5", "31.2", "2.0", "39.5", "25", "2.8" });
            shots.Add(new[] { "guide_tape", "15.5", "50.3", "1.6", "14", "52", "1.0" });
            shots.Add(new[] { "x_theater_seats", "55", "42.5", "2.4", "74", "42.5", "2.2" });
            shots.Add(new[] { "p1_pantry", "12", "53.5", "2.2", "19.5", "56", "1.2" });
            shots.Add(new[] { "p1_desk", "9", "52", "1.8", "9", "55.5", "0.9" });
            shots.Add(new[] { "p1_stove_cam", "12.5", "46", "1.8", "12.5", "41", "4.2" });
            shots.Add(new[] { "p1_curtain", "62", "42.5", "2.0", "73", "42.5", "3" });
            shots.Add(new[] { "p1_rig", "72", "41", "7.4", "70", "38", "6" });
            shots.Add(new[] { "sx_theater_stair", "69.5", "37.2", "1.7", "69.5", "44", "5.2" });
            shots.Add(new[] { "sx_theater_hole", "74", "45.5", "7.4", "69.5", "41.5", "3" });
            shots.Add(new[] { "px2_nap", "98.5", "18.5", "1.8", "105", "15.3", "1.4" });
            shots.Add(new[] { "px3_switch", "67", "64.6", "1.8", "62.5", "65", "0.9" });
            shots.Add(new[] { "px3_train", "84", "64.3", "1.8", "88.5", "64", "1.6" });
            shots.Add(new[] { "px3_crane", "159", "7.5", "1.8", "155", "9", "1.0" });
            shots.Add(new[] { "px4_thermo", "140.5", "74.5", "1.8", "140.5", "72", "1.0" });
            shots.Add(new[] { "px4_frozen", "148", "78.5", "1.8", "153.5", "78.5", "1.5" });
            shots.Add(new[] { "pk_gift", "40", "27", "2.2", "40", "32", "3.5" });
            shots.Add(new[] { "pk_tickets", "36", "55", "1.8", "33.5", "59", "2.8" });
            shots.Add(new[] { "pk_map_c", "31", "28", "1.8", "31", "33", "2.4" });
            shots.Add(new[] { "pk_map_p", "89", "25", "1.8", "83", "25", "2.4" });
            shots.Add(new[] { "pk_cutout", "45.5", "54.5", "1.8", "45.5", "59", "1.8" });
            shots.Add(new[] { "pk_throne", "102", "26", "1.8", "108", "25", "1.8" });
            shots.Add(new[] { "pk_pit", "106", "29.5", "1.8", "106", "24", "1.2" });
            shots.Add(new[] { "pk_q_theater", "68", "29", "2.2", "67", "33", "1" });
            shots.Add(new[] { "pk_q_express", "75", "64.5", "2.0", "75", "60.5", "1" });
            shots.Add(new[] { "pk_parade", "95.5", "39", "3.5", "95.5", "26", "0.5" });
            shots.Add(new[] { "pk_rest", "45.5", "55", "1.8", "45.5", "51", "2" });
            shots.Add(new[] { "lb_view", "44", "29.5", "1.7", "38", "20", "2.5" });
            shots.Add(new[] { "st_omega", "39.5", "31", "2.2", "39.5", "20", "4.5" });
            shots.Add(new[] { "st_teacher", "65.5", "14.5", "2.2", "65.5", "19.5", "2.2" });
            shots.Add(new[] { "st_exceller", "29.5", "5.5", "2.2", "24.5", "5.5", "2.4" });
            shots.Add(new[] { "st_snicker", "5.5", "34.6", "2.2", "5.5", "30.5", "2.2" });
            shots.Add(new[] { "st_hush", "4", "31.9", "2.0", "4", "34.5", "1.6" });
            shots.Add(new[] { "st_pup", "69.5", "41", "2.2", "69.5", "36.5", "2.2" });
            shots.Add(new[] { "st_vellum", "91.5", "13.5", "2.2", "91.5", "18.5", "2.2" });
            shots.Add(new[] { "st_echo", "145.5", "9.5", "2.2", "140.5", "9.5", "2.2" });
            shots.Add(new[] { "st_sudden", "66", "65.5", "2.0", "66", "62.5", "2.2" });
            shots.Add(new[] { "st_tick", "73.5", "41", "7.6", "73.5", "36.5", "7.8" });
            shots.Add(new[] { "st_kabob", "15.5", "58", "2.4", "15.5", "53", "2.6" });
            shots.Add(new[] { "st_aagar", "41", "44.5", "2.0", "41", "40", "2.2" });
            shots.Add(new[] { "st_x", "88", "32", "2.2", "88", "27", "2.6" });
            shots.Add(new[] { "x_en_spawn", "39.5", "57.2", "1.7", "39.5", "50", "6" });
            shots.Add(new[] { "x_en_back", "39.5", "52.5", "1.7", "39.5", "60", "5" });
            shots.Add(new[] { "x_en_up", "35", "57", "1.7", "40", "55", "11" });
            shots.Add(new[] { "x_pr_wide", "24", "31", "3.6", "50", "20", "6" });
            shots.Add(new[] { "x_pr_north", "40", "31", "1.8", "40", "17", "8" });
            shots.Add(new[] { "x_pr_up", "30", "27", "1.7", "34", "24", "11" });
            shots.Add(new[] { "x_pr_east", "56", "20", "3.6", "30", "28", "4" });
            shots.Add(new[] { "x_th_back", "73", "40", "3.2", "54", "43", "6.5" });
            shots.Add(new[] { "x_th_up", "60", "45", "1.7", "64", "42.5", "13" });
            shots.Add(new[] { "x_th_entry", "47", "43", "1.8", "53", "42.5", "4.2" });
            shots.Add(new[] { "x_th_genon", "55", "45.5", "2.0", "74", "41", "4.5" });
            shots.Add(new[] { "x_seats_close", "61", "42.5", "1.6", "57", "40", "0.6" });
            shots.Add(new[] { "x_gen_hall", "67", "75.5", "1.7", "67", "73", "0.6" });
            shots.Add(new[] { "x_gen_close", "67", "74.7", "1.4", "67", "73", "0.5" });
            shots.Add(new[] { "x_seat_front", "63", "45.5", "1.4", "58", "45.5", "0.6" });
            shots.Add(new[] { "x_curtain", "66", "38", "2.5", "74", "38", "3" });
            shots.Add(new[] { "x_gh_all", "50", "14", "2.6", "32", "7", "1.4" });
            shots.Add(new[] { "x_gh_name", "36", "12", "1.8", "36", "3", "3.4" });
            shots.Add(new[] { "x_coldstore_all", "156", "83", "3.0", "132", "74", "1.2" });
            shots.Add(new[] { "x_powerplant_all", "135", "25", "2.8", "120", "10", "1.4" });
            shots.Add(new[] { "x_depot_all", "159", "25", "2.8", "146", "10", "1.4" });
            shots.Add(new[] { "x_fusebox", "17", "22", "1.6", "17", "20", "1.2" });
            shots.Add(new[] { "x_theater_stage", "70", "37.5", "4.5", "56", "45", "1.2" });
            shots.Add(new[] { "x_lobby_from_hall", "39.5", "31.5", "2.4", "39.5", "22", "2.5" });
            shots.Add(new[] { "x_entrance", "39.5", "57.5", "2.2", "39.5", "52", "2" });
            shots.Add(new[] { "x_lobby_gift", "39", "27.5", "2.4", "33", "32", "1.2" });
            shots.Add(new[] { "x_hall_omega", "38.5", "48.5", "2.2", "38.5", "43", "3" });
            shots.Add(new[] { "x_hall_statues", "30", "38", "2.6", "40", "45", "1.6" });
            shots.Add(new[] { "x_statue_close", "36", "42.5", "1.6", "36", "40", "1.4" });
            shots.Add(new[] { "x_hall_east", "30.5", "43.5", "2.2", "46", "44.5", "3.2" });
            shots.Add(new[] { "x_hall_west", "46.5", "43.5", "2.2", "31", "44.5", "3.2" });
            shots.Add(new[] { "x_hall_up", "31", "41", "1.6", "35", "47", "8" });
            shots.Add(new[] { "x_snick_statue", "36", "42.2", "1.7", "36", "40", "1.6" });
            shots.Add(new[] { "x_teacher_statue", "36", "44.2", "1.7", "36", "46", "1.6" });
            shots.Add(new[] { "x_exceller_statue", "41", "44.2", "1.7", "41", "46", "1.6" });
            shots.Add(new[] { "x_hall_corner", "30.5", "47.2", "3.4", "44", "39", "2" });
            shots.Add(new[] { "x_hall_wall", "38.5", "45.5", "1.8", "38.5", "48", "2.2" });
            shots.Add(new[] { "x_pod_teacher", "45", "32", "1.7", "45", "29", "2.2" });
            shots.Add(new[] { "live_pod_teacher", "45", "32", "1.7", "45", "29", "2.2" });
            shots.Add(new[] { "live_show", "39", "32.5", "2.2", "39", "23", "2.6" });
            shots.Add(new[] { "x_show", "39", "32.5", "2.2", "39", "23", "2.6" });
            shots.Add(new[] { "x_pod_omega", "39", "30.5", "1.8", "39", "25", "2.4" });
            shots.Add(new[] { "x_lobby_side", "39.5", "29.5", "1.7", "39.5", "25", "3" });
            shots.Add(new[] { "x_kitchen", "21", "57", "2.6", "8", "44", "1.4" });
            shots.Add(new[] { "x_kitchen_fridge", "18.5", "45.5", "1.6", "20", "41", "1.4" });
            shots.Add(new[] { "x_kitchen_stove", "14.5", "45", "1.6", "14.5", "41", "1.0" });
            shots.Add(new[] { "x_kitchen_door", "26", "44", "1.8", "18", "44", "1.6" });
            shots.Add(new[] { "x_kitchen_back", "4", "43", "2.0", "16", "57", "1.2" });
            shots.Add(new[] { "x_kitchen_up", "12", "50", "1.8", "12", "50.5", "6" });
            shots.Add(new[] { "x_storage", "16", "35", "2.4", "9", "25", "1.6" });
            shots.Add(new[] { "x_yard", "115", "41", "3", "140", "41", "4" });
            shots.Add(new[] { "x_yard_tank", "116.5", "47", "2.0", "125", "36", "2.5" });
            shots.Add(new[] { "x_yard_arm", "116.5", "42", "1.9", "120", "44.5", "0.6" });
            { var th = GameObject.Find("photo_throne"); Debug.Log("PARKDBG throne " + (th ? th.transform.position.ToString("F1") + " kids=" + th.transform.childCount + " active=" + th.activeInHierarchy : "MISSING") + " tile(109,25) wall=" + level.IsWall(new Vector2Int(110, 25)) + " " + level.IsWall(new Vector2Int(109, 25))); }
            foreach (var s in shots)
            {
                if (only.Trim() != "" && !System.Array.Exists(only.Split(new[] { '\n', ',', '\r' }, System.StringSplitOptions.RemoveEmptyEntries), o => s[0].StartsWith(o.Trim()))) continue;
                var p = MX.W(new Vector2(float.Parse(s[1]), float.Parse(s[2])), float.Parse(s[3]));
                var l = MX.W(new Vector2(float.Parse(s[4]), float.Parse(s[5])), float.Parse(s[6]));
                player.transform.position = new Vector3(p.x, 0.1f, p.z);
                bool genOn = s[0].Contains("_genon");
                for (int i = 0; i < 12; i++) { Grand.TickStage(genOn, genOn ? 0.5f : 0f); yield return null; }   // let lamps, tint and fog settle around the new spot
                camGo.transform.position = p;
                camGo.transform.rotation = Quaternion.LookRotation(l - p);
                cam.targetTexture = rt;
                cam.Render();
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); tex.Apply();
                RenderTexture.active = null; cam.targetTexture = null;
                if (s[0].StartsWith("guide_")) System.IO.File.WriteAllBytes(System.IO.Path.Combine(Application.dataPath, "MXMortem/Resources/Guide/" + s[0] + ".png"), tex.EncodeToPNG());
                else System.IO.File.WriteAllBytes(System.IO.Path.Combine(dir, s[0] + ".jpg"), tex.EncodeToJPG(80));
            }
            if (only == "omegatune")
            {
                // SESSION QF5 PART 1: Omega 090's own Idle/Walk/Run are hunched, deep-knee crouches that
                // draw him ~83% of his height and crumple the baggy pants. Every rig here is Humanoid, so
                // another MX's clip retargets onto him through an override controller. This auditions every
                // other MX for every locomotion slot and logs the DRAWN height and hip height against his
                // rest (bind) pose, so the pick is a measurement, not a guess.
                string odir = System.IO.Path.Combine(Application.dataPath, "../Omega3D/tour");
                System.IO.Directory.CreateDirectory(odir);
                StartChapter(0, false);
                for (int i = 0; i < 10; i++) yield return null;
                if (state == "cinema") EndCinema();
                state = "play"; animTest = true; dormantFlag = null;
                foreach (var e0 in enemies) if (e0 != null) { e0.stun = 9999f; e0.gameObject.SetActive(false); }
                level.blackout = false; level.RelightNow();
                for (int i = 0; i < 16; i++) yield return null;
                Vector2Int bt; int cl;
                if (!P2Clearest(new RectInt(0, 0, 0, 0), out bt, out cl)) { Debug.Log("OMEGATUNE no floor"); yield break; }
                Vector3 stage = MX.W(bt, level.FloorY(bt, 1) + 0.02f);
                Vector3 fc = level.FaceVec(bt); if (fc.sqrMagnitude < 0.01f) fc = Vector3.forward;
                player.transform.position = stage + fc * 5f;
                player.transform.rotation = Quaternion.LookRotation(-fc);

                var e = Enemy.Spawn("omega", bt, chRoot, null, false);
                if (e == null) { Debug.Log("OMEGATUNE no spawn"); yield break; }
                e.enabled = false; e.stun = 0f;
                e.transform.position = stage; e.transform.rotation = Quaternion.LookRotation(fc);
                var bod = e.GetComponentInChildren<MXM2Body>();
                if (bod == null) { Debug.Log("OMEGATUNE no mixamo body"); yield break; }
                for (int i = 0; i < 8; i++) yield return null;
                var hips = MXM2View.FindBone(bod.body, "mixamorig:Hips", "Hips");
                var top = MXM2View.FindBone(bod.body, "mixamorig:HeadTop_End", "HeadTop_End");
                float floor = e.transform.position.y;

                // rest: the avatar's own bind pose (animator off, so nothing is playing)
                bod.anim.enabled = false;
                for (int i = 0; i < 3; i++) yield return null;
                float restHip = hips != null ? hips.position.y - floor : 0f;
                float restTop = top != null ? top.position.y - floor : 0f;
                float restFoot = bod.FootY() - floor;
                bod.anim.enabled = true;
                for (int i = 0; i < 3; i++) yield return null;
                Debug.Log("OMEGATUNE rest hip=" + restHip.ToString("0.00") + " top=" + restTop.ToString("0.00") +
                          " height=" + (restTop - restFoot).ToString("0.00") + " floor=" + floor.ToString("0.00"));

                // every slot, sampled over a second of the clip: peak hip, peak head top and the lowest
                // foot, all against the floor. "h" is the height a player actually sees.
                MXM2Body.forceState = "Idle"; MXM2Body.forceMeasure = true;
                var srcs = new System.Collections.Generic.List<string>();
                srcs.Add("Omega090");
                foreach (var nm in MXM2View.Names) if (nm != "Omega090") srcs.Add(nm);
                if (!string.IsNullOrEmpty(extra)) { srcs.Clear(); srcs.Add(extra); }   // one candidate only
                foreach (var src in srcs)
                {
                    foreach (var slot in new[] { "Idle", "Walk", "Run" })
                    {
                        var c = MXM2Body.LoadSlot(src, slot);
                        if (c == null) { Debug.Log("OMEGATUNE " + src + " " + slot + " NO CLIP"); continue; }
                        MXM2Body.forceState = slot;
                        bod.OverrideSlot(slot, c);
                        for (int f = 0; f < 8; f++) yield return null;     // let the crossfade settle
                        // SESSION QF5: the squash is not in the bones' total span (his own clips measure about
                        // rest height) - it is the CROUCH: hips low, torso pitched forward, knees folded. So the
                        // numbers that matter are the MEAN hip height, the LOWEST the head gets and the torso's
                        // lean away from vertical across the clip, plus the drawn bounds as a silhouette check.
                        float hipSum = 0f, leanSum = 0f, drawSum = 0f, topMin = 99f, lFoot = 99f;
                        int n = 0;
                        for (int f = 0; f < 50; f++)
                        {
                            if (hips != null && top != null)
                            {
                                hipSum += hips.position.y - floor;
                                topMin = Mathf.Min(topMin, top.position.y - floor);
                                Vector3 up0 = top.position - hips.position;
                                leanSum += Vector3.Angle(up0, Vector3.up);
                                drawSum += bod.DrawnHeight();
                                n++;
                            }
                            lFoot = Mathf.Min(lFoot, bod.FootY() - floor);
                            yield return null;
                        }
                        if (n == 0) n = 1;
                        float mHip = hipSum / n, lean = leanSum / n, draw = drawSum / n;
                        Debug.Log("OMEGATUNE " + src + " " + slot + " clip='" + c.name + "' hipMean=" + mHip.ToString("0.00") +
                                  " (" + (restHip > 0.01f ? (mHip / restHip * 100f).ToString("0") : "?") + "%)" +
                                  " topMin=" + topMin.ToString("0.00") + " lean=" + lean.ToString("0.0") + "deg" +
                                  " drawn=" + draw.ToString("0.00") + " foot=" + lFoot.ToString("0.00") +
                                  " len=" + c.length.ToString("0.00"));
                    }
                }

                // frames of the pick (extra names the source folder; the default is Omega's own clips):
                // idle, walk and run, front and side, so the stance can be judged and not just measured
                string pick = string.IsNullOrEmpty(extra) ? "Omega090" : extra;
                for (int i = 0; i < 6; i++) yield return null;
                var ogo = new GameObject("omega_tune_cam");
                var ocam = ogo.AddComponent<Camera>();
                ocam.fieldOfView = 34f; ocam.nearClipPlane = 0.05f; ocam.farClipPlane = 220f;
                ocam.cullingMask &= ~(1 << ViewModel.LAYER);
                EnablePost(ocam);
                var ort = new RenderTexture(760, 1000, 24);
                var opx = new Texture2D(760, 1000, TextureFormat.RGB24, false);
                ocam.targetTexture = ort;
                var olight = new GameObject("omega_tune_light").AddComponent<Light>();
                olight.type = LightType.Point; olight.range = 26f; olight.intensity = 4f;
                olight.color = new Color(1f, 0.96f, 0.9f);
                olight.transform.position = stage + Vector3.up * (bod.height * 0.7f) + fc * 2f;
                var oright = Vector3.Cross(Vector3.up, fc).normalized;
                void GrabOmega(string nm, Vector3 from)
                {
                    ocam.transform.position = from;
                    ocam.transform.LookAt(stage + Vector3.up * (bod.height * 0.5f));
                    ocam.Render();
                    RenderTexture.active = ort;
                    opx.ReadPixels(new Rect(0, 0, 760, 1000), 0, 0); opx.Apply();
                    RenderTexture.active = null;
                    System.IO.File.WriteAllBytes(System.IO.Path.Combine(odir, nm + ".png"), opx.EncodeToPNG());
                }
                float d0 = bod.height * 1.55f;
                foreach (var slot in new[] { "Idle", "Walk", "Run" })
                {
                    var cc = MXM2Body.LoadSlot(pick, slot);
                    if (cc != null) { MXM2Body.forceState = slot; bod.OverrideSlot(slot, cc); }
                    for (int i = 0; i < 22; i++) yield return null;
                    GrabOmega("omega_" + pick + "_" + slot + "_front", stage + fc * d0 + Vector3.up * (bod.height * 0.5f));
                    GrabOmega("omega_" + pick + "_" + slot + "_side", stage + oright * d0 + Vector3.up * (bod.height * 0.5f));
                }
                Debug.Log("OMEGATUNE frames pick=" + pick + " h=" + bod.height.ToString("0.00"));
                MXM2Body.forceState = ""; MXM2Body.forceMeasure = false;
                ocam.targetTexture = null;
                Object.Destroy(ort); Object.Destroy(opx); Object.Destroy(ogo); Object.Destroy(olight.gameObject);
                enemies.Remove(e); Object.Destroy(e.gameObject);
                Debug.Log("MXTOUR omegatune done");
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
#endif
                yield break;
            }
            if (only == "vellumshots")
            {
                // SESSION QF6: Vellum's new body from head to boot. Close on her legs while she walks
                // (her own Walk) and runs (Allas's run, the most upright measured), then her full body in
                // idle (Omega030's idle), chase and scare. Everything lands in Omega3D/tour/qf6.
                string qdir = System.IO.Path.Combine(Application.dataPath, "../Omega3D/tour/qf6");
                System.IO.Directory.CreateDirectory(qdir);
                StartChapter(0, false);
                for (int i = 0; i < 10; i++) yield return null;
                if (state == "cinema") EndCinema();
                state = "play"; animTest = true; dormantFlag = null;
                foreach (var e0 in enemies) if (e0 != null) { e0.stun = 9999f; e0.gameObject.SetActive(false); }
                level.blackout = false; level.RelightNow();
                for (int i = 0; i < 16; i++) yield return null;
                Vector2Int bt; int cl;
                if (!P2Clearest(new RectInt(0, 0, 0, 0), out bt, out cl)) { Debug.Log("VELLUM no floor"); yield break; }
                Vector3 stage = MX.W(bt, level.FloorY(bt, 1) + 0.02f);
                Vector3 fc = level.FaceVec(bt); if (fc.sqrMagnitude < 0.01f) fc = Vector3.forward;
                player.transform.position = stage + fc * 5.5f;
                player.transform.rotation = Quaternion.LookRotation(-fc);
                var e = Enemy.Spawn("vellum", bt, chRoot, null, false);
                if (e == null) { Debug.Log("VELLUM no spawn"); yield break; }
                e.enabled = false; e.stun = 0f;
                e.transform.position = stage; e.transform.rotation = Quaternion.LookRotation(fc);
                var bod = e.GetComponentInChildren<MXM2Body>();
                if (bod == null) { Debug.Log("VELLUM no body"); yield break; }
                for (int i = 0; i < 10; i++) yield return null;
                float h = bod.height;
                var right = Vector3.Cross(Vector3.up, fc).normalized;
                var vgo = new GameObject("vellum_cam");
                var vcam = vgo.AddComponent<Camera>();
                vcam.fieldOfView = 34f; vcam.nearClipPlane = 0.03f; vcam.farClipPlane = 220f;
                vcam.cullingMask &= ~(1 << ViewModel.LAYER);
                EnablePost(vcam);
                var vrt = new RenderTexture(820, 1000, 24);
                var vpx = new Texture2D(820, 1000, TextureFormat.RGB24, false);
                vcam.targetTexture = vrt;
                var vlight = new GameObject("vellum_light").AddComponent<Light>();
                vlight.type = LightType.Point; vlight.range = 18f; vlight.intensity = 4.5f;
                vlight.color = new Color(1f, 0.97f, 0.92f);
                void GrabV(string nm, Vector3 from, Vector3 look, float fov)
                {
                    vcam.fieldOfView = fov;
                    vcam.transform.position = from; vcam.transform.LookAt(look);
                    vlight.transform.position = look + Vector3.up * (h * 0.2f) + fc * 1.2f;
                    vcam.Render();
                    RenderTexture.active = vrt;
                    vpx.ReadPixels(new Rect(0, 0, 820, 1000), 0, 0); vpx.Apply();
                    RenderTexture.active = null;
                    System.IO.File.WriteAllBytes(System.IO.Path.Combine(qdir, nm + ".png"), vpx.EncodeToPNG());
                    Debug.Log("VELLUMSHOT " + nm + " height=" + h.ToString("0.00") + " clip=" + bod.clip + " state=" + e.state);
                }
                // the legs: low camera, side and front, three frames each while she walks and runs
                Vector3 legs = stage + Vector3.up * (h * 0.16f);
                foreach (var st in new[] { "Walk", "Run" })
                {
                    if (st == "Run")
                    {
                        var rc = MXM2Body.LoadSlot("Allas", "Run");
                        if (rc == null) Debug.Log("VELLUM no Allas run clip");
                        else bod.OverrideSlot("Run", rc);
                    }
                    MXM2Body.forceState = st;
                    for (int i = 0; i < 26; i++) yield return null;
                    for (int i = 1; i <= 3; i++)
                    {
                        float off = (i - 2) * 0.012f;                      // walk the clip's phase a little
                        GrabV("vellum_feet_" + st.ToLower() + "_" + i,
                              legs + right * (h * 0.62f) + fc * (h * 0.10f * off * 100f) + Vector3.up * (h * 0.06f),
                              legs + right * (h * 0.10f), 26f);
                        for (int f = 0; f < 9; f++) yield return null;
                    }
                    // front view of the legs too
                    GrabV("vellum_feet_" + st.ToLower() + "_front",
                          legs + fc * (h * 0.62f) + Vector3.up * (h * 0.06f), legs, 26f);
                    for (int f = 0; f < 9; f++) yield return null;
                }
                // the whole MX: idle, chase, scare
                var idleClip = MXM2Body.LoadSlot("Omega030", "Idle");
                if (idleClip != null) bod.OverrideSlot("Idle", idleClip);
                MXM2Body.forceState = "Idle";
                for (int i = 0; i < 24; i++) yield return null;
                GrabV("vellum_full_idle", stage + right * (h * 1.7f) + Vector3.up * (h * 0.5f), stage + Vector3.up * (h * 0.5f), 32f);
                MXM2Body.forceState = "Run";
                e.state = "chase";
                for (int i = 0; i < 24; i++) yield return null;
                GrabV("vellum_full_chase", stage + right * (h * 1.7f) + Vector3.up * (h * 0.55f), stage + Vector3.up * (h * 0.5f), 32f);
                MXM2Body.forceState = "Scream";
                for (int i = 0; i < 16; i++) yield return null;
                GrabV("vellum_full_scare", stage + right * (h * 1.5f) + fc * (h * 0.35f) + Vector3.up * (h * 0.55f), stage + Vector3.up * (h * 0.55f), 28f);
                MXM2Body.forceState = ""; MXM2Body.forceMeasure = false;
                vcam.targetTexture = null;
                Object.Destroy(vrt); Object.Destroy(vpx); Object.Destroy(vgo); Object.Destroy(vlight.gameObject);
                enemies.Remove(e); Object.Destroy(e.gameObject);
                Debug.Log("MXTOUR vellumshots done");
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
#endif
                yield break;
            }
            if (only == "qf7")
            {
                // SESSION QF7: the proof shots for this session, straight into Omega3D/tour/qf7 - Vellum's
                // new weights (skirt on the hips, boots separate) and Omega's walk/run posture, measured
                // from the DRAWN body (head and hips bones of the mesh that is on screen), not the clip's
                // own numbers.
                string qdir = System.IO.Path.Combine(Application.dataPath, "../Omega3D/tour/qf7");
                System.IO.Directory.CreateDirectory(qdir);
                StartChapter(0, false);
                for (int i = 0; i < 10; i++) yield return null;
                if (state == "cinema") EndCinema();
                state = "play"; animTest = true; dormantFlag = null;
                foreach (var e0 in enemies) if (e0 != null) { e0.stun = 9999f; e0.gameObject.SetActive(false); }
                level.blackout = false; level.RelightNow();
                for (int i = 0; i < 16; i++) yield return null;
                Vector2Int bt; int cl;
                if (!P2Clearest(new RectInt(0, 0, 0, 0), out bt, out cl)) { Debug.Log("QF7 no floor"); yield break; }
                Vector3 stage = MX.W(bt, level.FloorY(bt, 1) + 0.02f);
                Vector3 fc = level.FaceVec(bt); if (fc.sqrMagnitude < 0.01f) fc = Vector3.forward;
                player.transform.position = stage + fc * 6f;
                player.transform.rotation = Quaternion.LookRotation(-fc);
                var right = Vector3.Cross(Vector3.up, fc).normalized;
                var cgo = new GameObject("qf7_cam");
                var q7cam = cgo.AddComponent<Camera>();
                q7cam.nearClipPlane = 0.03f; q7cam.farClipPlane = 240f;
                q7cam.cullingMask &= ~(1 << ViewModel.LAYER);
                EnablePost(q7cam);
                var q7rt = new RenderTexture(820, 1000, 24);
                var q7px = new Texture2D(820, 1000, TextureFormat.RGB24, false);
                q7cam.targetTexture = q7rt;
                var li = new GameObject("qf7_light").AddComponent<Light>();
                li.type = LightType.Point; li.range = 26f; li.intensity = 4.5f; li.color = new Color(1f, 0.97f, 0.92f);
                void Grab(string nm, Vector3 from, Vector3 look, float fov)
                {
                    q7cam.fieldOfView = fov;
                    q7cam.transform.position = from; q7cam.transform.LookAt(look);
                    li.transform.position = look + Vector3.up * 0.8f + fc * 1.4f;
                    q7cam.Render();
                    RenderTexture.active = q7rt;
                    q7px.ReadPixels(new Rect(0, 0, 820, 1000), 0, 0); q7px.Apply();
                    RenderTexture.active = null;
                    System.IO.File.WriteAllBytes(System.IO.Path.Combine(qdir, nm + ".png"), q7px.EncodeToPNG());
                }
                // ---- Vellum: her new skin, legs and full body
                var ve = Enemy.Spawn("vellum", bt, chRoot, null, false);
                if (ve != null)
                {
                    ve.enabled = false; ve.stun = 0f;
                    ve.transform.position = stage; ve.transform.rotation = Quaternion.LookRotation(fc);
                    var vb = ve.GetComponentInChildren<MXM2Body>();
                    for (int i = 0; i < 12; i++) yield return null;
                    if (vb != null)
                    {
                        float h = vb.height;
                        Vector3 legs = stage + Vector3.up * (h * 0.16f);
                        MXM2Body.forceState = "Run";
                        for (int i = 0; i < 30; i++) yield return null;
                        for (int i = 1; i <= 3; i++)
                        {
                            Grab("vellum_run_side_" + i,
                                 legs + right * (h * 0.55f) + fc * (i - 2) * (h * 0.06f) + Vector3.up * (h * 0.05f),
                                 legs + right * (h * 0.08f), 27f);
                            for (int f = 0; f < 10; f++) yield return null;
                        }
                        Grab("vellum_run_front", legs + fc * (h * 0.55f) + Vector3.up * (h * 0.05f), legs, 27f);
                        for (int f = 0; f < 10; f++) yield return null;
                        MXM2Body.forceState = "Walk";
                        for (int i = 0; i < 26; i++) yield return null;
                        Grab("vellum_walk_side", legs + right * (h * 0.55f) + Vector3.up * (h * 0.05f), legs + right * (h * 0.08f), 27f);
                        MXM2Body.forceState = "Idle";
                        for (int i = 0; i < 24; i++) yield return null;
                        Grab("vellum_idle_full", stage + right * (h * 1.7f) + Vector3.up * (h * 0.5f), stage + Vector3.up * (h * 0.5f), 32f);
                        Debug.Log("QF7 vellum body h=" + h.ToString("0.00") + " clip=" + vb.clip);
                    }
                    enemies.Remove(ve); Object.Destroy(ve.gameObject);
                    yield return null;
                }
                // ---- Omega: his walk and run, side and front, with the lean measured off the drawn body
                var oe = Enemy.Spawn("omega", bt, chRoot, null, false);
                if (oe != null)
                {
                    oe.enabled = false; oe.stun = 0f;
                    oe.transform.position = stage; oe.transform.rotation = Quaternion.LookRotation(fc);
                    var ob = oe.GetComponentInChildren<MXM2Body>();
                    for (int i = 0; i < 12; i++) yield return null;
                    if (ob != null)
                    {
                        float h = ob.height;
                        var hips = MXM2View.FindBone(ob.body, "mixamorig:Hips", "Hips");
                        var head = MXM2View.FindBone(ob.body, "mixamorig:Head", "Head");
                        foreach (var st in new[] { "Idle", "Walk", "Run" })
                        {
                            MXM2Body.forceState = st;
                            for (int i = 0; i < 26; i++) yield return null;
                            float lean = 0f, n = 0f, topY = 0f;
                            for (int f = 0; f < 24; f++)
                            {
                                if (hips != null && head != null)
                                {
                                    Vector3 up0 = head.position - hips.position;
                                    lean += Vector3.Angle(up0, Vector3.up); n++;
                                    topY = Mathf.Max(topY, head.position.y - stage.y);
                                }
                                yield return null;
                            }
                            lean = n > 0 ? lean / n : 0f;
                            // the mesh itself: how far forward the head sits of the feet
                            float fwd = (hips != null && head != null) ? Vector3.Dot(head.position - hips.position, fc) : 0f;
                            Debug.Log("QF7 omega " + st + " lean=" + lean.ToString("0.0") + "deg forward=" +
                                      (head != null && hips != null ? (head.position - hips.position).magnitude.ToString("0.00") : "-") +
                                      " headAboveHips=" + fwd.ToString("0.00") + " headY=" + topY.ToString("0.00") + " clip=" + ob.clip);
                            if (st == "Idle")
                                Grab("omega_idle_front", stage + fc * (h * 1.55f) + Vector3.up * (h * 0.5f), stage + Vector3.up * (h * 0.5f), 32f);
                            else
                                Grab("omega_" + st.ToLower() + "_side", stage + right * (h * 1.55f) + Vector3.up * (h * 0.5f), stage + Vector3.up * (h * 0.5f), 32f);
                            for (int f = 0; f < 8; f++) yield return null;
                        }
                    }
                    enemies.Remove(oe); Object.Destroy(oe.gameObject);
                }
                MXM2Body.forceState = "";
                q7cam.targetTexture = null;
                Object.Destroy(q7rt); Object.Destroy(q7px); Object.Destroy(cgo); Object.Destroy(li.gameObject);
                Debug.Log("MXTOUR qf7 done");
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
#endif
                yield break;
            }
            if (only == "qf7sweep")
            {
                // SESSION QF7 PART 2: Omega's walk and run still read hunched in the side shots even though
                // the clip-space lean said 6 degrees, so every candidate is re-measured here with the SAME
                // metric taken from the DRAWN body: the angle between the hips->head bone line and vertical.
                string sdir = System.IO.Path.Combine(Application.dataPath, "../Omega3D/tour/qf7");
                System.IO.Directory.CreateDirectory(sdir);
                StartChapter(0, false);
                for (int i = 0; i < 10; i++) yield return null;
                if (state == "cinema") EndCinema();
                state = "play"; animTest = true; dormantFlag = null;
                foreach (var e0 in enemies) if (e0 != null) { e0.stun = 9999f; e0.gameObject.SetActive(false); }
                level.blackout = false; level.RelightNow();
                for (int i = 0; i < 14; i++) yield return null;
                Vector2Int bt; int cl;
                if (!P2Clearest(new RectInt(0, 0, 0, 0), out bt, out cl)) { Debug.Log("QF7SWEEP no floor"); yield break; }
                Vector3 stage = MX.W(bt, level.FloorY(bt, 1) + 0.02f);
                Vector3 fc = level.FaceVec(bt); if (fc.sqrMagnitude < 0.01f) fc = Vector3.forward;
                player.transform.position = stage + fc * 6f;
                var oe = Enemy.Spawn("omega", bt, chRoot, null, false);
                if (oe == null) { Debug.Log("QF7SWEEP no spawn"); yield break; }
                oe.enabled = false; oe.stun = 0f;
                oe.transform.position = stage; oe.transform.rotation = Quaternion.LookRotation(fc);
                var ob = oe.GetComponentInChildren<MXM2Body>();
                for (int i = 0; i < 12; i++) yield return null;
                if (ob != null)
                {
                    var hips = MXM2View.FindBone(ob.body, "mixamorig:Hips", "Hips");
                    var head = MXM2View.FindBone(ob.body, "mixamorig:Head", "Head");
                    var cand = new System.Collections.Generic.Dictionary<string, string[]>();
                    cand["Idle"] = new[] { "Allas", "Omega030", "Snickee", "Sudden", "Echo", "Tick", "Aagar" };
                    cand["Walk"] = new[] { "Allas", "Vellum", "Snickee", "Sudden", "Kabob", "Aagar", "Echo", "Omega030" };
                    cand["Run"] = new[] { "Omega030", "Allas", "Snickee", "Exceller", "Kabob", "Omega090" };
                    foreach (var st in new[] { "Idle", "Walk", "Run" })
                    {
                        foreach (var src in cand[st])
                        {
                            var c = MXM2Body.LoadSlot(src, st);
                            if (c == null) { Debug.Log("QF7SWEEP " + st + " " + src + " NOCLIP"); continue; }
                            MXM2Body.forceState = st;
                            ob.OverrideSlot(st, c);
                            for (int f = 0; f < 14; f++) yield return null;
                            float lean = 0f, hipY = 0f, headY = 0f; int n = 0;
                            for (int f = 0; f < 22; f++)
                            {
                                if (hips != null && head != null)
                                {
                                    lean += Vector3.Angle(head.position - hips.position, Vector3.up);
                                    hipY += hips.position.y - stage.y; headY += head.position.y - stage.y; n++;
                                }
                                yield return null;
                            }
                            if (n == 0) n = 1;
                            Debug.Log("QF7SWEEP " + st + " " + src + " lean=" + (lean / n).ToString("0.0") +
                                      "deg hip=" + (hipY / n).ToString("0.00") + " head=" + (headY / n).ToString("0.00") +
                                      " len=" + c.length.ToString("0.00"));
                        }
                    }
                }
                enemies.Remove(oe); Object.Destroy(oe.gameObject);
                Debug.Log("MXTOUR qf7sweep done");
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
#endif
                yield break;
            }
            if (only == "qf8")
            {
                // SESSION QF8: the proof shots for the boot -> menu -> ending -> credits flow.
                string q8dir = System.IO.Path.Combine(Application.dataPath, "../Omega3D/tour/qf8");
                System.IO.Directory.CreateDirectory(q8dir);
                // the tour starts from a warmed-up session, so the boot shot is re-run from the top
                if (Boot3D.I != null) { Boot3D.I.Stop(); Boot3D.I.Restart(); }
                state = "boot"; bootT = 0f;
                // frozen on the moment the cassette is half way into the slot, so the shot is repeatable
                if (Boot3D.I != null) { Boot3D.I.t = 0.95f; Boot3D.I.hold = true; Boot3D.I.Tick(0f); }
                yield return PTWait(6);
                yield return PTShot(q8dir, "boot_tape");
                if (Boot3D.I != null) Boot3D.I.hold = false;
                yield return PTWait(150);                                 // the push into the glass has finished
                if (Boot3D.I != null) Boot3D.I.Stop();
                BeginTape();
                yield return PTWait(80);                                  // the tape picture with the captions
                yield return PTShot(q8dir, "boot_screen");
                introT = INTRO_TITLE + 0.05f;                             // the stinger cut to the menu
                yield return PTWait(45);
                yield return PTShot(q8dir, "title_menu");
                paused = true; gfxOpen = false;                           // OPTIONS
                yield return PTWait(25);
                yield return PTShot(q8dir, "options");
                paused = false; gfxOpen = false;
                EnterCredits(); creditsT = 4.5f;                          // CREDITS, a few seconds in
                yield return PTWait(40);
                yield return PTShot(q8dir, "credits");
                glitchT = 0f; state = "glitch";                           // the ending's tape-tear
                yield return PTWait(35);
                yield return PTShot(q8dir, "ending_glitch");
                Debug.Log("MXTOUR qf8 done");
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
#endif
                yield break;
            }
            if (only == "qf11")
            {
                // SESSION QF11: close every weak spot and sweep the bugs. Sub-run comes in extra.
                string q11dir = System.IO.Path.Combine(Application.dataPath, "../Omega3D/tour/qf11");
                System.IO.Directory.CreateDirectory(q11dir);
                string what = string.IsNullOrEmpty(extra) ? "before" : extra.Trim();
                if (only == "qf11" && part == 0 && what.StartsWith("cuts")) part = 0;
                StartChapter(part, false);
                for (int i = 0; i < 8; i++) yield return null;
                if (state == "cinema") EndCinema();
                state = "play"; animTest = true; dormantFlag = null;
                if (Boot3D.I != null) Boot3D.I.Stop();
                if (player != null && player.cam != null) player.cam.enabled = true;
                if (player != null) player.flashOn = true;
                level.blackout = false; level.RelightNow();
                RenderSettings.ambientLight = new Color(0.62f, 0.6f, 0.64f);
                RenderSettings.fog = false;
                foreach (var e0 in enemies) if (e0 != null) { e0.stun = 0f; }
                yield return null;
                yield return QF11(q11dir, what);
                Debug.Log("MXTOUR qf11 " + what + " done");
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
#endif
                yield break;
            }
            if (only == "qf10")
            {
                // SESSION QF10: the center room, the objective UI, the new puzzles, every cutscene and
                // every chase wall. Sub-run comes in extra: room / walk / ui / puzzles / cuts / walls.
                string q10dir = System.IO.Path.Combine(Application.dataPath, "../Omega3D/tour/qf10");
                System.IO.Directory.CreateDirectory(q10dir);
                string what = string.IsNullOrEmpty(extra) ? "room" : extra.Trim();
                StartChapter(part, false);
                for (int i = 0; i < 8; i++) yield return null;
                if (state == "cinema") EndCinema();
                state = "play"; animTest = true; dormantFlag = null;
                if (Boot3D.I != null) Boot3D.I.Stop();
                if (player != null && player.cam != null) player.cam.enabled = true;
                if (player != null) player.flashOn = true;
                level.blackout = false; level.RelightNow();
                RenderSettings.ambientLight = new Color(0.62f, 0.6f, 0.64f);
                RenderSettings.fog = false;
                foreach (var e0 in enemies) if (e0 != null) { e0.stun = 0f; }
                yield return null;
                yield return QF10(q10dir, what);
                Debug.Log("MXTOUR qf10 " + what + " done");
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
#endif
                yield break;
            }
            if (only == "qf9")
            {
                // SESSION QF9: intro stills, Omega's TV face, the chase walls, every cutscene, every death,
                // and the stride each walk clip really covers. Sub-run comes in extra: a / face / walls /
                // cuts / deaths / slide.
                string q9dir = System.IO.Path.Combine(Application.dataPath, "../Omega3D/tour/qf9");
                System.IO.Directory.CreateDirectory(q9dir);
                string what = string.IsNullOrEmpty(extra) ? "a" : extra.Trim();
                StartChapter(0, false);
                for (int i = 0; i < 8; i++) yield return null;
                if (state == "cinema") EndCinema();
                state = "play"; animTest = true; dormantFlag = null;
                // QF8 leaves the player camera off during the boot shot; the tour starts inside boot, so
                // every full-screen frame here would otherwise be a black screen behind the HUD.
                if (Boot3D.I != null) Boot3D.I.Stop();
                if (player != null && player.cam != null) player.cam.enabled = true;
                if (player != null) player.flashOn = true;      // the factory is dark and the flashlight is off by default at spawn
                level.blackout = false; level.RelightNow();
                // the chapter opens with the power off, so evidence frames need daylight to read at all
                RenderSettings.ambientLight = new Color(0.62f, 0.6f, 0.64f);
                RenderSettings.fog = false;
                foreach (var e0 in enemies) if (e0 != null) { e0.stun = 0f; }
                yield return null;
                if (what == "a") yield return QF9Intro(q9dir);
                else if (what == "face") yield return QF9Face(q9dir);
                else if (what == "walls") yield return QF9Walls(q9dir);
                else if (what == "cuts") yield return QF9Cuts(q9dir);
                else if (what == "deaths") yield return QF9Deaths(q9dir);
                else if (what == "slide") yield return QF9Slide(q9dir);
                else if (what == "brawl") yield return QF9Brawl(q9dir);
                Debug.Log("MXTOUR qf9 " + what + " done");
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
#endif
                yield break;
            }
            if (only == "camhud")
            {
                StartChapter(part > 0 ? part : 2, false); for (int i = 0; i < 6; i++) yield return null;
                state = "play"; animTest = true;
                foreach (var e in enemies) if (e != null) { e.gameObject.SetActive(true); e.grace = 999f; if (e.sleeping) e.Wake(false); }
                Destroy(camGo);
                // twitch check: how many frames does an MX's arm actually move?
                Enemy te = null; foreach (var e in enemies) if (e != null && e.kind != "sudden" && e.GetComponentInChildren<Animator>() != null) { te = e; break; }
                if (te != null)
                {
                    te.ForceChase(30f);
                    var arm = te.GetComponentInChildren<Animator>().GetBoneTransform(HumanBodyBones.LeftUpperArm);
                    Quaternion prev = arm.localRotation; int moved = 0, still = 0;
                    for (int f = 0; f < 240; f++) { yield return null; if (Quaternion.Angle(prev, arm.localRotation) > 0.01f) moved++; else still++; prev = arm.localRotation; }
                    Debug.Log("TWITCH " + te.kind + " pose changed on " + moved + " of " + (moved + still) + " frames");
                }
                camsForce = true; player.battery = 100f;
                for (int i = 0; i < 6; i++) yield return null;
                int hudN = 0;
                foreach (int ci in new[] { 0, 3, 6, 9, 12 })
                {
                    if (ci >= secCams.Count) break;
                    camIdx = ci; FlipCam();
                    for (int i = 0; i < 50; i++) yield return null;
                    ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(dir, "camhud_" + (hudN++) + ".png"));
                    yield return null; yield return null;
                }
                camIdx = 1; FlipCam(); for (int i = 0; i < 3; i++) yield return null;
                ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(dir, "camhud_static.png"));
                for (int i = 0; i < 10; i++) yield return null;
                Debug.Log("CAMHUD cams=" + secCams.Count);
                camsForce = false; animTest = false;
            }
            if (only == "anim" || only == "animoff")
            {
                MXFeet.on = only == "anim";
                // film the MXs moving: each kind walks (patrol) then chases, a side camera follows, frames saved to tour/anim_<kind>_<n>.jpg
                StartChapter(part > 0 ? part : 2, false); for (int i = 0; i < 6; i++) yield return null;
                state = "play"; animTest = true;
                var seen = new HashSet<string>();
                foreach (var e in enemies.ToArray())
                {
                    if (e == null || seen.Contains(e.kind)) continue; seen.Add(e.kind);
                    foreach (var o in enemies) if (o != null) o.gameObject.SetActive(o == e);
                    e.grace = 999f;
                    if (e.sleeping) e.Wake(false);
                    var et = MX.Tile(e.transform.position); Vector2Int far = et;
                    for (int tries = 0; tries < 400; tries++)
                    {
                        var c = et + new Vector2Int(Random.Range(-14, 15), Random.Range(-14, 15));
                        if (Level.I.Walkable(c) && Vector2Int.Distance(c, et) > 9f) { far = c; break; }
                    }
                    if (e.kind == "sudden")
                    {
                        // Sudden test: let him hop perch to perch for a while and count frames spent inside a wall
                        player.transform.position = MX.W(far, 0.1f);
                        int inWall = 0, frames = 0, hops = 0; Vector3 last = e.transform.position;
                        for (int f = 0; f < 1500; f++)
                        {
                            yield return null; frames++;
                            var sp = e.transform.position;
                            var core = sp + e.transform.up * 0.3f;
                            if (Level.I.IsWall(MX.Tile(sp)) || Level.I.IsWall(MX.Tile(core))) { inWall++; if (inWall < 6) Debug.Log("SUDDENWALL at " + MX.Tile(sp) + " h" + sp.y.ToString("0.0")); }
                            if ((sp - last).magnitude > 0.001f && f % 40 == 0) hops++;
                            last = sp;
                            if (f % 50 == 0)
                            {
                                var fw2 = e.transform.forward; fw2.y = 0; if (fw2.sqrMagnitude < 0.01f) fw2 = Vector3.forward; fw2.Normalize();
                                var cp = sp - fw2 * 4f + Vector3.up * 0.5f;
                                camGo.transform.position = cp; camGo.transform.rotation = Quaternion.LookRotation(sp - cp);
                                cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt;
                                tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); tex.Apply(); RenderTexture.active = null; cam.targetTexture = null;
                                System.IO.File.WriteAllBytes(System.IO.Path.Combine(dir, "anim_sudden_roam_" + (f / 50).ToString("00") + ".jpg"), tex.EncodeToJPG(70));
                            }
                        }
                        Debug.Log("SUDDENTEST frames " + frames + " inWall " + inWall + " moving-samples " + hops);
                        continue;
                    }
                    for (int mode = 0; mode < 2; mode++)
                    {
                        player.transform.position = MX.W(far, 0.1f);
                        if (mode == 0) { e.state = "patrol"; e.PickPatrol(); } else e.ForceChase(30f);
                        var prevPos = e.transform.position;
                        for (int f = 0; f < 40; f++)
                        {
                            for (int i = 0; i < 4; i++) yield return null;
                            var ep = e.transform.position; var fw = e.transform.forward; fw.y = 0; fw.Normalize();
                            var side = Vector3.Cross(Vector3.up, fw);
                            var cp = ep + side * 4.2f + fw * 1.2f + Vector3.up * 1.8f;
                            camGo.transform.position = cp; camGo.transform.rotation = Quaternion.LookRotation(ep + Vector3.up * 1.5f - cp);
                            if (mode == 1 && f % 5 == 0)
                            {
                                var an = e.GetComponentInChildren<Animator>();
                                var mv = e.transform.position - prevPos; mv.y = 0;
                                if (an != null && an.isHuman && mv.magnitude > 0.05f)
                                {
                                    var bf = an.bodyRotation * Vector3.forward; bf.y = 0;
                                    var hips = an.GetBoneTransform(HumanBodyBones.Hips);
                                    Debug.Log("MXDIR " + e.kind + " f" + f + " move-vs-root " + Mathf.Round(Vector3.Angle(mv, fw)) + " move-vs-body " + Mathf.Round(Vector3.Angle(mv, bf)) + " clip " + (e.rig != null ? e.rig.CurName() : "-"));
                                }
                            }
                            if (e.kind == "omega" && f % 8 == 0) Debug.Log("OMEGADBG m" + mode + " f" + f + " st=" + e.state + " sleep=" + e.sleeping + " pos=" + MX.Tile(e.transform.position) + " h" + e.transform.position.y.ToString("0.00") + " clip=" + (e.rig != null ? e.rig.CurName() : "-"));
                            prevPos = e.transform.position;
                            if (f % 3 != 0) continue;
                            cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt;
                            tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); tex.Apply(); RenderTexture.active = null; cam.targetTexture = null;
                            System.IO.File.WriteAllBytes(System.IO.Path.Combine(dir, "anim_" + e.kind + "_" + (mode == 0 ? "walk" : "chase") + "_" + (f / 3).ToString("00") + ".jpg"), tex.EncodeToJPG(70));
                        }
                    }
                }
                foreach (var e in enemies) if (e != null && e.feet != null) Debug.Log("FOOTSLIDE " + (MXFeet.on ? "ON " : "OFF ") + e.kind + " " + e.feet.slideAvg.ToString("0.00") + " m/s (n=" + e.feet.slideSamples + ")  walkMul=" + MXFeet.Mul(e.kind, "MX_Walk").ToString("0.00") + " runMul=" + MXFeet.Mul(e.kind, "MX_Jog").ToString("0.00"));
                MXFeet.on = true;
                animTest = false;
            }
            if (only == "ride")
            {
                StartEnding(2);
                for (int i = 0; i < 20; i++) yield return null;
                ePhase = "ride"; chaseMode = true;   // what you see while actually riding (chase darkness + show lighting)
                for (int i = 0; i < 30; i++) yield return null;
                var rs = new[] { new[] { new Vector3(10, 3.2f, 87f), new Vector3(10, 3f, 100f) }, new[] { new Vector3(2f, 2.2f, 90f), new Vector3(14, 3f, 97f) },
                                 new[] { new Vector3(10, 2.2f, 102f), new Vector3(10, 2.5f, 128f) }, new[] { new Vector3(24, 2.2f, 134f), new Vector3(24, 2.5f, 165f) },
                                 new[] { new Vector3(10, 1.8f, 112f), new Vector3(7, 2.8f, 118f) }, new[] { new Vector3(14, 1.8f, 130f), new Vector3(22, 3.5f, 132f) },
                                 new[] { new Vector3(24, 1.8f, 150f), new Vector3(21, 3f, 156f) }, new[] { new Vector3(24, 1.8f, 170f), new Vector3(27, 3f, 177f) } };
                int k = 0;
                foreach (var r in rs)
                {
                    camGo.transform.position = EO + r[0];
                    camGo.transform.rotation = Quaternion.LookRotation(r[1] - r[0]);
                    for (int i = 0; i < 4; i++) yield return null;
                    cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt;
                    tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); tex.Apply(); RenderTexture.active = null; cam.targetTexture = null;
                    System.IO.File.WriteAllBytes(System.IO.Path.Combine(dir, "ride_" + (k++) + ".jpg"), tex.EncodeToJPG(80));
                }
            }
            Debug.Log("MXTOUR done " + shots.Count);
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#endif
        }
    }
}
