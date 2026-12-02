// MX Mortem - in-engine cutscenes. The camera leaves your head and flies through the factory while the MXs act things out:
// shots with camera moves, actors (real MX models), sound, lights, and only a spoken line where a character talks.
// Black bars top and bottom; hold SPACE to skip. Each cutscene ends right back in your own eyes.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace MXMortem
{
    public partial class Game
    {
        class Shot
        {
            public float d = 3f;
            public Vector3 p0, l0, p1, l1;
            public string who = "", line = "", cap = "";
            public Action on;              // when the shot starts
            public Action<float> tick;     // every frame, with the shot's progress 0..1
            public bool linear;            // constant-speed camera instead of ease in/out
            public bool dark;              // no fill light (scenes that are meant to be dark)
            public string pose, pose2;     // expressive muscle poses for the first / later actor in this shot
        }
        List<Shot> cin;
        int cinI; float cinT, cinSkip, cinFade, cinTotalT;
        string cinAfter = "play", cinId = "";
        Transform cinRoot;
        Transform camParent; Vector3 camLP; Quaternion camLR; Light cinFill;
        Enemy cinExceller; Vector3 cinBone; string cinPrev = "play";
        readonly List<Action> cinEnd = new List<Action>();
        readonly List<Enemy> cinActors = new List<Enemy>();   // actors spawned for this cutscene, driven by Shot.pose
        // SESSION QF2: the cutscene clip each actor's Mixamo body is currently performing, so a pose is
        // only pushed when it changes instead of restarting the performance every frame.
        readonly Dictionary<Enemy, string> cinPoseClip = new Dictionary<Enemy, string>();

        // The old rig only posed the hidden skeleton; on screen the actor is a Mixamo body, so the same
        // beat is played as a real clip (roar, knocked down, point, look around, ...).
        void CinemaPose(Enemy a, string poseName)
        {
            if (a == null || string.IsNullOrEmpty(poseName)) return;
            var bod = a.GetComponentInChildren<MXM2Body>();
            if (bod == null) return;
            string clip = MXCutAnim.ClipForPose(poseName);
            if (clip == null) return;
            string cur;
            cinPoseClip.TryGetValue(a, out cur);
            if (cur == clip) return;
            cinPoseClip[a] = clip;
            MXCutAnim.Play(bod, clip, 0.2f);
        }

        static Vector3 V(float x, float y, float h) { return MX.W(new Vector2(x, y), h); }
        static float Ease(float k) { k = Mathf.Clamp01(k); return k * k * (3f - 2f * k); }

        Shot S(float d, Vector3 p0, Vector3 l0, Vector3 p1, Vector3 l1) { return new Shot { d = d, p0 = p0, l0 = l0, p1 = p1, l1 = l1 }; }

        // an MX that only acts: no AI, not in the enemies list
        Enemy Actor(string kind, Vector3 pos, Vector3 face)
        {
            var e = Enemy.Spawn(kind, MX.Tile(pos), cinRoot, null, false);
            e.enabled = false;
            e.transform.position = pos;
            face.y = 0f; if (face.sqrMagnitude > 0.001f) e.transform.rotation = Quaternion.LookRotation(face);
            cinActors.Add(e);
            return e;
        }

        public bool PlayCinema(string id, string after)
        {
            if (cinRoot != null) Destroy(cinRoot.gameObject);
            cinRoot = new GameObject("Cinema_" + id).transform;
            cinRoot.SetParent(chRoot != null ? chRoot : transform, false);
            cinEnd.Clear();
            cinActors.Clear();
            List<Shot> shots = null;
            try { shots = BuildCinema(id); }
            catch (Exception ex) { Debug.LogWarning("Cinema " + id + " failed: " + ex.Message); shots = null; }
            if (shots == null || shots.Count == 0) { Destroy(cinRoot.gameObject); cinRoot = null; cin = null; cinI = 0; return false; }
            cin = shots; cinI = 0; cinT = -1f; cinSkip = 0f; cinFade = 1f; cinTotalT = 0f;
            // a soft key light that follows what the camera is looking at, so the actors read even in a power cut
            cinFill = new GameObject("cinema_key").AddComponent<Light>();
            cinFill.transform.SetParent(cinRoot, false);
            cinFill.type = LightType.Point; cinFill.range = 11f; cinFill.intensity = 3.2f; cinFill.color = new Color(1f, 0.9f, 0.8f); cinFill.shadows = LightShadows.None;
            cinAfter = after; cinId = id; cinPrev = state;
            var cam = player.cam.transform;
            // a cutscene that starts while another one is still running must not record the loose
            // camera as its "home": it would be put back parentless, stuck at the world origin
            if (cam.parent != null) { camParent = cam.parent; camLP = cam.localPosition; camLR = cam.localRotation; }
            else if (camParent == null) { camParent = player.transform; camLP = new Vector3(0f, 1.6f, 0f); camLR = Quaternion.identity; }
            cam.SetParent(null, true);
            player.ShowArms(false);
            ui = ""; msg = ""; sub = "";
            state = "cinema";
            return true;
        }

        void TickCinema(float dt)
        {
            if (cin == null || cinI < 0 || cinI >= cin.Count || cin[cinI] == null)
            {
                Debug.LogWarning("Cinema " + cinId + " has no valid active shot; ending it.");
                EndCinema();
                return;
            }
            cinTotalT += dt;
            // the MXs that aren't acting stand still while the camera is away
            foreach (var e in enemies) if (e != null && e.rig != null && e.enabled && e != cinExceller) e.rig.Drive(0f, e.sleeping ? "sleep" : "linger", dt);
            if (Inp.Held(K.Space) || Inp.Held(K.Enter)) cinSkip += dt; else cinSkip = 0f;
            if (cinSkip > 0.6f) { EndCinema(); return; }
            var s = cin[cinI];
            if (cinT < 0f) { cinT = 0f; s.on?.Invoke(); }
            cinT += dt;
            float k = Mathf.Clamp01(cinT / s.d), e2 = s.linear ? k : Ease(k);
            var cam = player.cam.transform;
            Vector3 p = Vector3.Lerp(s.p0, s.p1, e2), l = Vector3.Lerp(s.l0, s.l1, e2);
            // never put the camera inside a wall: pull it in front of whatever is between it and the subject
            Vector3 back = p - l; float bl = back.magnitude;
            if (bl > 0.05f && Physics.Raycast(l, back / bl, out RaycastHit wh, bl, ~(1 << 2), QueryTriggerInteraction.Ignore)) p = wh.point - back / bl * 0.35f;
            cam.position = p;
            if ((l - p).sqrMagnitude > 0.0001f) cam.rotation = Quaternion.LookRotation(l - p);
            if (cinFill != null) { cinFill.enabled = !s.dark; cinFill.transform.position = Vector3.Lerp(l, p, 0.35f) + Vector3.up * 1.6f; }
            s.tick?.Invoke(k);
            // act with the limbs, not just the camera: each shot names a pose for its actors
            if (!string.IsNullOrEmpty(s.pose) || !string.IsNullOrEmpty(s.pose2))
            {
                string p0 = s.pose, pN = string.IsNullOrEmpty(s.pose2) ? s.pose : s.pose2;
                for (int i = 0; i < cinActors.Count; i++)
                {
                    var a = cinActors[i];
                    string poseName = i == 0 ? p0 : pN;
                    if (a != null && a.rig != null && !string.IsNullOrEmpty(poseName)) a.rig.Express(poseName);
                    CinemaPose(a, poseName);
                }
            }
            // fade in at the start, out at the very end
            bool last = cinI == cin.Count - 1;
            cinFade = Mathf.Max(Mathf.Clamp01(1f - cinTotalT / 0.5f), last ? Mathf.Clamp01((cinT - (s.d - 0.5f)) / 0.5f) : 0f);
            if (cinT >= s.d)
            {
                cinI++; cinT = -1f;
                if (cinI >= cin.Count) EndCinema();
            }
        }

        public void SkipCinemaDebug() { if (state == "cinema") EndCinema(); }

        void EndCinema()
        {
            // finish every shot's lasting effects even when skipped; tolerate an already-cleared shot list
            if (cin != null)
            {
                for (int i = Mathf.Max(0, cinI + 1); i < cin.Count; i++)
                {
                    if (cin[i] == null) continue;
                    cin[i].on?.Invoke();
                    cin[i].tick?.Invoke(1f);
                }
                if (cinI >= 0 && cinI < cin.Count && cin[cinI] != null) cin[cinI].tick?.Invoke(1f);
            }
            foreach (var a in cinActors)
            {
                if (a == null) continue;
                if (a.rig != null) a.rig.Express("clear");
                var bodA = a.GetComponentInChildren<MXM2Body>();
                if (bodA != null) MXCutAnim.Stop(bodA, 0.25f);   // hand the body back to its state machine
            }
            cinPoseClip.Clear();
            cinActors.Clear();
            foreach (var e in enemies) if (e != null && e.rig != null) e.rig.Express("clear");
            if (cinExceller != null && cinExceller.rig != null) cinExceller.rig.Express("clear");
            if (eRig != null) eRig.Express("clear");
            if (eKRig != null) eKRig.Express("clear");
            foreach (var a in cinEnd) a();
            cinEnd.Clear();
            var cam = player.cam.transform;
            cam.SetParent(camParent, false);
            cam.localPosition = camLP; cam.localRotation = camLR;
            player.ShowArms(true);
            if (cinRoot != null) Destroy(cinRoot.gameObject);
            cinRoot = null;
            cin = null;
            cinI = 0;
            Level.lampFocus = null;
            level.RelightNow();
            if (cinPrev == "finale") { state = "finale"; return; }   // a cutscene inside the ending: the ending carries on
            state = "play";
            AfterCut(cinAfter);
        }

        void AfterCut(string after)
        {
            if (after == "chase") BeginChase();
            else if (after == "next") GoNext();
            else if (after == "end") state = "glitch";
            else if (after == "finale") StartFinale();
        }

        void DrawCinema(float w, float h)
        {
            float bar = h * 0.11f;
            Box(new Rect(0, 0, w, bar), Color.black);
            Box(new Rect(0, h - bar, w, bar), Color.black);
            if (cin != null && cinI < cin.Count)
            {
                var s = cin[cinI];
                float a = Mathf.Clamp01(cinT / 0.3f) * Mathf.Clamp01((s.d - cinT) / 0.3f);
                if (s.line != "")
                {
                    Color c = s.who != "" ? MXData.KindColor(s.who) : new Color(0.95f, 0.92f, 0.85f);
                    string nm = s.who != "" ? MXData.Name(s.who).ToUpper() + ":  " : "";
                    Lbl(new Rect(w * 0.1f, h - bar + 8, w * 0.8f, bar - 16), nm + s.line, new GUIStyle(sMid) { fontSize = 24, alignment = TextAnchor.MiddleCenter }, new Color(c.r, c.g, c.b, a));
                }
                if (s.cap != "") Lbl(new Rect(48, bar + 18, w * 0.6f, 30), s.cap, new GUIStyle(sSmall) { fontSize = 16, wordWrap = false, alignment = TextAnchor.MiddleLeft }, new Color(1f, 1f, 1f, 0.75f * a));
            }
            Lbl(new Rect(0, h - 26, w - 20, 22), cinSkip > 0f ? "skipping..." : "hold SPACE to skip", new GUIStyle(sSmall) { fontSize = 11, alignment = TextAnchor.MiddleRight }, new Color(1, 1, 1, 0.3f));
            if (cinFade > 0.001f) Box(new Rect(0, 0, w, h), new Color(0, 0, 0, cinFade));
        }

        Vector3 Eye() { return player.transform.position + Vector3.up * 1.6f; }
        Vector3 EyeLook() { var f = player.transform.forward; f.y = 0; return Eye() + f.normalized * 3f; }

        Dictionary<string, object> FindPuzzle(string type, string flag = null)
        {
            foreach (var o in J.L(J.Get(ch, "puzzles")))
            {
                var d = J.D(o);
                if (J.GS(d, "type") == type && (flag == null || J.GS(d, "flag") == flag)) return d;
            }
            return null;
        }

        // ================================================================ the scenes
        List<Shot> BuildCinema(string id)
        {
            var L = new List<Shot>();
            switch (id)
            {
                // -------------------------------------------------------- the opening: the night shift begins
                case "opening":
                case "return":
                {
                    var ex = J.T(MXData.Map["exit"]);
                    Vector2 ent = new Vector2(ex.x + 0.5f, ex.y);
                    // QF10: the old shot sat 1.6 m inside the exit and stared at the closed door (a flat blue wall).
                    // Now it starts at the door and walks inward, looking down the entrance hall.
                    var a = S(5f, V(ent.x, ent.y - 0.9f, 1.7f), V(ent.x, ent.y - 12f, 1.9f), V(ent.x, ent.y - 5.5f, 1.75f), V(ent.x, ent.y - 16f, 2.1f));
                    a.cap = "LIFE CO.  -  11:58 PM";
                    a.on = () => { Sfx.Play("drone", 0.5f); Sfx.Play("door", 0.6f); };
                    L.Add(a);
                    // through the Hall of MX: Omega's golden statue
                    var b = S(5.5f, V(ent.x, ent.y - 3f, 2.0f), V(38.9f, 43.9f, 2.6f), V(ent.x + 2f, 48f, 4.2f), V(38.9f, 43.9f, 2.2f));
                    L.Add(b);
                    // the MX Lobby: every MX asleep in its pod
                    Vector3 C = V(39.5f, 24.5f, 0f);
                    var c = S(6.5f, C, C, C, C); c.linear = true;
                    c.tick = k =>
                    {
                        float ang = Mathf.Lerp(200f, 290f, k) * Mathf.Deg2Rad;
                        var cp = C + new Vector3(Mathf.Cos(ang), 0, Mathf.Sin(ang)) * 7.5f + Vector3.up * 3.2f;
                        player.cam.transform.position = cp;
                        player.cam.transform.rotation = Quaternion.LookRotation(C + Vector3.up * 2.2f - cp);
                    };
                    c.on = () => Sfx.Play("heart", 0.35f);
                    L.Add(c);
                    // one of them... isn't quite asleep
                    Enemy sleeper = null; float best = 1e9f;
                    foreach (var e in enemies) if (e != null && e.sleeping && e.kind != "omega") { float dd = Vector3.Distance(e.transform.position, C); if (dd < best) { best = dd; sleeper = e; } }
                    if (sleeper != null)
                    {
                        var sp = sleeper.transform.position; var fw = sleeper.transform.forward;
                        var headP = sp + Vector3.up * 1.75f;
                        Light glow = null;
                        var d2 = S(4.5f, headP + fw * 2.6f + Vector3.up * 0.3f, headP, headP + fw * 1.6f + Vector3.up * 0.1f, headP);
                        d2.who = "allas"; d2.line = "Saldgs... they won't stay asleep tonight.";
                        d2.on = () =>
                        {
                            var lg = new GameObject("eyeglow"); lg.transform.SetParent(cinRoot, false); lg.transform.position = headP + fw * 0.35f;
                            glow = lg.AddComponent<Light>(); glow.type = LightType.Point; glow.range = 2.5f; glow.color = new Color(1f, 0.15f, 0.1f); glow.intensity = 0f;
                            Sfx.Play("allas", 0.5f);
                        };
                        d2.tick = k => { if (glow != null) { glow.intensity = k > 0.65f ? 6f * (0.6f + 0.4f * Mathf.Sin(Time.time * 30f)) : 0f; if (k > 0.65f && k < 0.68f) Sfx.Play("stinger", 0.6f); } };
                        L.Add(d2);
                    }
                    // back to your own eyes
                    var e3 = S(2.2f, Eye() + Vector3.up * 2.5f - player.transform.forward * 3f, EyeLook(), Eye(), EyeLook());
                    L.Add(e3);
                    break;
                }

                // -------------------------------------------------------- end of Part 1: the memory board, then every light dies
                case "lights_out":
                {
                    var sim = FindPuzzle("simon");
                    Vector2Int bt = sim != null ? J.T(sim["tile"]) : MX.Tile(player.transform.position);
                    Vector3 face = level.FaceVec(bt); if (face.sqrMagnitude < 0.01f) face = Vector3.back;
                    Vector3 bp = MX.W(bt, 1.9f);
                    TextMesh smile = null;
                    var a = S(3.2f, bp + face * 4.5f + Vector3.up * 0.2f, bp, bp + face * 3.2f, bp);
                    a.on = () => { smile = MX.Text(cinRoot, bp + face * 0.3f, ":)", new Color(1f, 0.9f, 0.2f), 0.3f); smile.transform.rotation = Quaternion.LookRotation(-face); Sfx.Play("chime", 0.8f); };
                    a.tick = k => { if (smile != null) smile.gameObject.SetActive(Mathf.Repeat(k * 8f, 1f) < 0.6f); };
                    L.Add(a);
                    // the Theater, wide: the lights go out row by row
                    float startMul = level.lampMul;
                    var b = S(4.5f, V(55f, 42.5f, 3.2f), V(75f, 42.5f, 2.2f), V(57f, 42.5f, 3.0f), V(75f, 42.5f, 2.0f));
                    int lastStep = -1;
                    b.tick = k =>
                    {
                        int st = Mathf.Min(4, Mathf.FloorToInt(k * 5f));
                        if (st != lastStep) { lastStep = st; if (st > 0) Sfx.Play("slam", 0.5f, 0.7f + st * 0.1f); }
                        level.lampMul = startMul * (1f - st / 4f);
                        Grand.TickStage(st < 2 && Flag("theater_gen"), Time.deltaTime);
                    };
                    L.Add(b);
                    // darkness... and eyes between the seats
                    var eyes = new List<GameObject>();
                    var c = S(4.5f, V(68f, 42.5f, 1.4f), V(58f, 42.5f, 1.0f), V(67f, 42.5f, 1.3f), V(58f, 43f, 0.9f)); c.dark = true;
                    c.on = () =>
                    {
                        var em = MX.Mat(new Color(0.8f, 1f, 0.3f), 0.5f, 6f);
                        var spots = new[] { new Vector2(64f, 41f), new Vector2(60f, 44f), new Vector2(62f, 40f), new Vector2(58f, 45f), new Vector2(65f, 45f), new Vector2(57f, 40f) };
                        foreach (var sp in spots)
                        {
                            var g = new GameObject("eyes"); g.transform.SetParent(cinRoot, false); g.transform.position = V(sp.x, sp.y, 0.75f);
                            MX.Prim(PrimitiveType.Sphere, g.transform, new Vector3(-0.08f, 0, 0), Vector3.one * 0.06f, em);
                            MX.Prim(PrimitiveType.Sphere, g.transform, new Vector3(0.08f, 0, 0), Vector3.one * 0.06f, em);
                            g.transform.LookAt(V(68f, 42.5f, 1.4f));
                            g.SetActive(false); eyes.Add(g);
                        }
                    };
                    bool howled = false;
                    c.tick = k =>
                    {
                        level.lampMul = 0f;
                        for (int i = 0; i < eyes.Count; i++) eyes[i].SetActive(k > 0.15f + i * 0.1f);
                        if (k > 0.75f && !howled) { howled = true; Sfx.Play("pup", 1f); Sfx.Play("pup", 0.8f, 1.2f); }
                    };
                    L.Add(c);
                    var d = S(1.5f, Eye(), EyeLook(), Eye(), EyeLook());
                    L.Add(d);
                    cinEnd.Add(() => { level.lampMul = startMul; });
                    break;
                }

                // -------------------------------------------------------- Part 2 climax: the Pups pile onto Exceller
                case "exceller_down":
                {
                    var ex = cinExceller;
                    if (ex == null) return null;
                    Vector3 start = ex.transform.position, bone = cinBone;
                    Vector3 dir = bone - start; dir.y = 0; if (dir.sqrMagnitude < 0.01f) dir = Vector3.forward;
                    dir.Normalize();
                    Vector3 stop = bone - dir * 1.1f;
                    Vector3 side = Vector3.Cross(Vector3.up, dir);
                    var a = S(3f, bone + side * 3.5f + Vector3.up * 0.5f, start + Vector3.up * 2.5f, bone + side * 3f + Vector3.up * 0.4f, stop + Vector3.up * 2.8f);
                    a.tick = k =>
                    {
                        ex.transform.position = Vector3.Lerp(start, stop, k);
                        ex.transform.rotation = Quaternion.LookRotation(dir);
                        if (ex.rig != null) { ex.rig.Drive(k < 0.95f ? 1.4f : 0f, "patrol", Time.deltaTime); ex.rig.Express("lurch"); }
                        if (Mathf.Repeat(k * 4f, 1f) < 0.05f) Sfx.Play("stomp", 0.6f);
                    };
                    L.Add(a);
                    // the Pups come running from every side
                    var pups = new List<Enemy>(); var from = new List<Vector3>(); var ring = new List<Vector3>();
                    int n = 7;
                    for (int i = 0; i < n; i++)
                    {
                        float ang = i * Mathf.PI * 2f / n;
                        var o = new Vector3(Mathf.Cos(ang), 0, Mathf.Sin(ang));
                        var ft = Pathfinder.NearestWalkable(MX.Tile(stop + o * 10f));
                        var fp = MX.W(ft);
                        var pe = Actor("pup", fp, stop - fp);
                        pups.Add(pe); from.Add(fp); ring.Add(stop + o * 1.3f);
                        pe.gameObject.SetActive(false);
                    }
                    var spot = new GameObject("fight_light").AddComponent<Light>();
                    spot.transform.SetParent(cinRoot, false); spot.transform.position = stop + Vector3.up * 5f;
                    spot.type = LightType.Point; spot.range = 14f; spot.intensity = 5f; spot.color = new Color(1f, 0.85f, 0.7f); spot.shadows = LightShadows.None;
                    var b = S(3.2f, stop + side * 7f + Vector3.up * 5f - dir * 3f, stop + Vector3.up * 1f, stop + side * 6f + Vector3.up * 4.5f + dir * 1f, stop + Vector3.up * 1.2f);
                    b.pose = b.pose2 = "crawl";   // the pups bound in on all fours
                    b.on = () => { foreach (var p in pups) p.gameObject.SetActive(true); Sfx.Play("pup", 1f); Sfx.Play("pup", 0.8f, 1.3f); };
                    b.tick = k =>
                    {
                        for (int i = 0; i < pups.Count; i++)
                        {
                            float kk = Mathf.Clamp01(k * 1.3f - i * 0.04f);
                            var pos = Vector3.Lerp(from[i], ring[i], kk);
                            pos.y = Mathf.Abs(Mathf.Sin(kk * 18f)) * 0.25f * (1f - kk);
                            pups[i].transform.position = pos;
                            var lk = stop - pos; lk.y = 0; if (lk.sqrMagnitude > 0.01f) pups[i].transform.rotation = Quaternion.LookRotation(lk);
                        }
                        if (ex.rig != null) ex.rig.Drive(0f, "linger", Time.deltaTime);
                    };
                    L.Add(b);
                    // they leap onto him; he roars, staggers and goes down
                    var c = S(4f, stop + side * 4f + Vector3.up * 1.6f + dir * 2f, stop + Vector3.up * 2.4f, stop + side * 5f + Vector3.up * 2.2f + dir * 2.5f, stop + Vector3.up * 1.0f);
                    c.pose = c.pose2 = "claw";   // the pups sink their claws in as he falls
                    bool roared = false, thud = false;
                    c.tick = k =>
                    {
                        if (!roared) { roared = true; if (ex.rig != null) { ex.rig.Drive(0f, "chase", Time.deltaTime); ex.rig.Express("scream"); } Sfx.Play("exceller", 1f); Sfx.Play("scream", 0.5f, 0.6f); }
                        else if (ex.rig != null) { ex.rig.Drive(0f, "chase", Time.deltaTime); ex.rig.Express(k > 0.55f ? "claw" : "scream"); }
                        for (int i = 0; i < pups.Count; i++)
                        {
                            float kk = Mathf.Clamp01(k * 2f - i * 0.08f);
                            float ang = i * 1.7f;
                            var onHim = stop + Vector3.up * (1.2f + (i % 3) * 0.6f) + new Vector3(Mathf.Cos(ang), 0, Mathf.Sin(ang)) * 0.45f;
                            var pos = Vector3.Lerp(ring[i], onHim, kk) + Vector3.up * Mathf.Sin(kk * Mathf.PI) * 0.8f;
                            pos += UnityEngine.Random.insideUnitSphere * 0.05f * kk;
                            pups[i].transform.position = pos;
                        }
                        // the fall: tip over backwards from the feet
                        float f = Mathf.Clamp01((k - 0.55f) / 0.35f);
                        f = f * f;
                        ex.transform.position = stop + UnityEngine.Random.insideUnitSphere * 0.04f * (1f - f);
                        ex.transform.rotation = Quaternion.LookRotation(dir) * Quaternion.Euler(-82f * f, 0, 6f * Mathf.Sin(k * 30f) * (1f - f));
                        if (f >= 1f && !thud) { thud = true; Sfx.Play("stomp", 1f, 0.6f); Sfx.Play("slam", 0.8f, 0.5f); }
                        level.lampMul = Mathf.Repeat(Time.time * 7f, 1f) < 0.3f ? 0.3f : 1f;
                    };
                    L.Add(c);
                    var d = S(3.2f, stop + side * 5f + Vector3.up * 2.2f + dir * 2.5f, stop + Vector3.up * 0.6f, stop + side * 8f + Vector3.up * 3.5f + dir * 5f, stop + Vector3.up * 0.4f);
                    d.pose = d.pose2 = "crouch";
                    d.tick = k =>
                    {
                        level.lampMul = 1f;
                        for (int i = 0; i < pups.Count; i++)
                        {
                            float ang = i * 1.7f;
                            var lie = stop + dir * (-0.4f - (i % 3) * 0.7f) + Vector3.up * (0.6f + Mathf.Abs(Mathf.Sin(Time.time * 9f + i)) * 0.12f) + new Vector3(Mathf.Cos(ang), 0, Mathf.Sin(ang)) * 0.5f;
                            pups[i].transform.position = Vector3.Lerp(pups[i].transform.position, lie, 0.15f);
                        }
                    };
                    L.Add(d);
                    L.Add(S(1.5f, Eye(), EyeLook(), Eye(), EyeLook()));
                    cinEnd.Add(() =>
                    {
                        // he stays down, buried under Pups
                        ex.transform.position = stop;
                        ex.transform.rotation = Quaternion.LookRotation(dir) * Quaternion.Euler(-82f, 0, 0);
                        enemies.Remove(ex); ex.enabled = false;
                        foreach (var p in pups) { p.transform.SetParent(chRoot, true); p.gameObject.SetActive(true); }
                        level.lampMul = 1f;
                        cinExceller = null;
                        SetFlag("exceller_down");
                    });
                    break;
                }

                // -------------------------------------------------------- the service lift drops
                case "lift_down":
                {
                    Vector3 lp = MX.W(J.T(ch["exit"]));
                    var a = S(3.5f, lp + Vector3.up * 1.6f, lp + Vector3.up * 6f + Vector3.forward * 0.1f, lp + Vector3.up * 1.6f, lp + Vector3.up * 6f + Vector3.forward * 0.1f);
                    a.on = () => Sfx.Play("drone", 0.7f);
                    a.tick = k => { cinFade = Mathf.Max(cinFade, k); if (k > 0.45f && k < 0.47f) Sfx.Play("stomp", 1f, 0.7f); };
                    a.who = "allas"; a.line = "You're under the kitchen. The vents lead to the Security Office."; a.dark = true;
                    L.Add(a);
                    break;
                }

                // -------------------------------------------------------- Part 3: the Lift Key drops, and Omega 090 gets out
                case "omega_wakes":
                {
                    var asm = FindPuzzle("assembler", "liftkey_built");
                    Vector2Int at = asm != null ? J.T(asm["tile"]) : MX.Tile(player.transform.position);
                    Vector3 af = level.FaceVec(at); if (af.sqrMagnitude < 0.01f) af = Vector3.back;
                    Vector3 ap = MX.W(at, 1.1f);
                    var a = S(2.6f, ap + af * 2.8f + Vector3.up * 0.6f, ap, ap + af * 2.2f + Vector3.up * 0.4f, ap);
                    a.on = () => { Sfx.Play("slam", 0.7f, 1.3f); Sfx.Play("chime", 0.6f); };
                    L.Add(a);
                    var cfg = J.D(J.Get(ch, "chase_cfg"));
                    Vector2Int ot = cfg != null && J.Has(cfg, "omega_start") ? J.T(cfg["omega_start"]) : at;
                    Vector3 op = MX.W(ot);
                    float ceil = level.Ceil(ot);
                    Vector3 look = V(39.5f, 30f, 0f) - op; look.y = 0; if (look.sqrMagnitude < 0.01f) look = Vector3.back; look.Normalize();
                    ChaseAlarm.Create(cinRoot, op, ceil, look);   // Mimic-style doorway and alarm wash for the chase
                    GameObject cover = null; bool clang = false;
                    var b = S(2.8f, op + look * 7f + Vector3.up * 1.5f, op + Vector3.up * (ceil * 0.6f), op + look * 6.5f + Vector3.up * 1.3f, op + Vector3.up * 0.4f);
                    b.on = () => { cover = MX.Prim(PrimitiveType.Cube, cinRoot, op + Vector3.up * (ceil - 0.08f), new Vector3(1.3f, 0.06f, 1.3f), MX.Mat(new Color(0.55f, 0.56f, 0.6f), 0.6f, 0f, 0.8f)); Sfx.Play("knock", 0.9f); };
                    b.tick = k =>
                    {
                        if (cover == null) return;
                        float f = Mathf.Clamp01((k - 0.3f) / 0.25f);
                        cover.transform.position = op + Vector3.up * Mathf.Lerp(ceil - 0.08f, 0.04f, f * f);
                        cover.transform.rotation = Quaternion.Euler(f * 25f, f * 40f, 0);
                        if (f >= 1f && !clang) { clang = true; Sfx.Play("slam", 1f, 0.8f); }
                    };
                    L.Add(b);
                    // his head pokes out of the hole, upside down, and looks around...
                    Enemy om = null;
                    Quaternion upright = Quaternion.LookRotation(look), hanging = upright * Quaternion.Euler(0, 0, 180f);
                    Vector3 side = Vector3.Cross(Vector3.up, look);
                    // QF10: the body used to hang entirely above the ceiling mesh, so the hole shot showed
                    // an empty ceiling. Hang him from the lip instead: feet at the hole, head and torso
                    // down in the room, which is what the camera (and the player) can actually see.
                    var c = S(2.8f, op + look * 4.6f + side * 1.2f + Vector3.up * (ceil - 4.4f), op + Vector3.up * (ceil - 3.4f), op + look * 4.0f + side * 0.8f + Vector3.up * (ceil - 4.2f), op + Vector3.up * (ceil - 3.0f));
                    c.on = () => { om = Actor("omega", op + Vector3.up * (ceil - 1.0f), look); om.transform.rotation = hanging; Sfx.Play("omega", 0.8f, 0.8f); };
                    c.tick = k =>
                    {
                        if (om == null) return;
                        om.transform.position = op + Vector3.up * (ceil - 1.0f - Mathf.SmoothStep(0f, 0.25f, k));
                        om.transform.rotation = hanging * Quaternion.Euler(0, Mathf.Sin(k * 9f) * 25f * (1f - k), 0);
                        if (om.rig != null) { om.rig.SetRed(true); om.rig.Drive(0f, "linger", Time.deltaTime); om.rig.Express("hang"); }
                    };
                    L.Add(c);
                    // ...then shoves himself out, flips in the air and lands crouched
                    bool landed = false;
                    // the old 6.5 m + 2 m side camera sat behind the staircase; use the clear line the
                    // ceiling shot already has, lowered to the landing body (about 1.2 m up)
                    var d = S(2.2f, op + look * 4.6f + side * 1.2f + Vector3.up * 2.2f, op + Vector3.up * 1.1f, op + look * 4.2f + side * 1.0f + Vector3.up * 1.9f, op + Vector3.up * 1.0f);
                    d.tick = k =>
                    {
                        if (om == null) return;
                        float push = Mathf.Clamp01(k / 0.45f), flip = Mathf.Clamp01((k - 0.45f) / 0.4f);
                        float y = Mathf.Lerp(ceil - 1.25f, ceil - 1.0f, push);
                        if (flip > 0f) y = Mathf.Lerp(ceil - 1.0f, 0f, flip * flip);
                        om.transform.position = op + Vector3.up * y + look * flip * 0.8f;
                        om.transform.rotation = Quaternion.Slerp(hanging, upright, flip);
                        if (push < 1f && Mathf.Repeat(k * 6f, 1f) < 0.08f) Sfx.Play("slam", 0.5f, 1.4f);
                        if (flip >= 1f && !landed) { landed = true; Sfx.Play("stomp", 1f, 0.7f); Sfx.Play("slam", 0.8f, 0.6f); }
                        if (om.rig != null) { om.rig.Drive(0f, "linger", Time.deltaTime); om.rig.Express(flip < 0.5f ? "climb" : "crouch"); }
                    };
                    L.Add(d);
                    // he roars at you
                    // the roar used to aim at 3.2-3.6 m, so Omega's face (about 1.6 m) sat under the frame
                    var e = S(2.4f, op + look * 3.4f + Vector3.up * 1.1f, op + Vector3.up * 1.7f, op + look * 2.8f + Vector3.up * 1.0f, op + Vector3.up * 1.8f);
                    e.who = "omega"; e.line = "Saldgs! Welcome back to the show.";
                    bool roared = false;
                    e.tick = k =>
                    {
                        if (om == null) return;
                        om.transform.position = op + look * 0.8f; om.transform.rotation = upright;
                        if (om.rig != null) { if (!roared) { roared = true; Sfx.Play("scream", 0.8f, 0.6f); } om.rig.Drive(0f, "chase", Time.deltaTime); om.rig.Express("scream"); }
                    };
                    L.Add(e);
                    // and comes for you, almost on all fours
                    var f2 = S(2.2f, op + look * 9f + Vector3.up * 0.7f, op + look * 1f + Vector3.up * 1.2f, op + look * 11f + Vector3.up * 0.6f, op + look * 8f + Vector3.up * 1.0f);
                    f2.tick = k =>
                    {
                        if (om == null) return;
                        om.transform.position = op + look * (0.8f + k * 9.5f); om.transform.rotation = upright;
                        if (om.rig != null) { if (om.rig.Has("Crawl")) om.rig.Loop("Crawl", 1.5f); else om.rig.Drive(5f, "chase", Time.deltaTime); om.rig.Express("lunge"); }
                        if (Mathf.Repeat(k * 7f, 1f) < 0.1f) Sfx.Play("stomp", 0.6f, 1.2f);
                    };
                    L.Add(f2);
                    L.Add(S(1.0f, Eye(), EyeLook(), Eye(), EyeLook()));
                    break;
                }

                // -------------------------------------------------------- the chase shutter slams on Omega
                case "shutter":
                {
                    if (cinGates == null || cinGates.Count == 0) return null;
                    Vector3 gc = Vector3.zero; foreach (var t in cinGates) gc += MX.W(t); gc /= cinGates.Count;
                    Vector3 toP = player.transform.position - gc; toP.y = 0; if (toP.sqrMagnitude < 0.01f) toP = Vector3.back; toP.Normalize();
                    Enemy om = null;
                    var a = S(3.6f, gc + toP * 4f + Vector3.up * 1.7f, gc + Vector3.up * 2f, gc + toP * 2.8f + Vector3.up * 1.9f, gc + Vector3.up * 2.4f);
                    a.who = "omega"; a.line = "...clever. You always were the smart one.";
                    a.on = () => { om = Actor("omega", gc - toP * 1.6f, toP); Sfx.Play("slam", 1f, 0.7f); };
                    a.tick = k => { if (om != null && om.rig != null) { om.rig.SetRed(true); om.rig.Drive(0f, "linger", Time.deltaTime); om.rig.Express("point"); } if (k > 0.5f && k < 0.52f) Sfx.Play("knock", 1f, 0.6f); };
                    L.Add(a);
                    L.Add(S(1.2f, Eye(), EyeLook(), Eye(), EyeLook()));
                    break;
                }
                // -------------------------------------------------------- the ending: Kabob takes on Omega
                case "kabob_fight":
                {
                    if (eOmega == null || eKabob == null) return null;
                    Vector3 o0 = eOmega.position, k0 = eKabob.position;
                    Vector3 hit = (o0 + k0) * 0.5f; hit.y = o0.y;
                    Vector3 across = o0 - k0; across.y = 0; if (across.sqrMagnitude < 0.01f) across = Vector3.right; across.Normalize();
                    Vector3 side = Vector3.Cross(Vector3.up, across);
                    Vector3 tank = EW(0f, 0f, 12f);
                    // 1. Kabob slams into him from the side
                    var a = S(1.8f, hit + side * 4.5f + Vector3.up * 1.2f, hit + Vector3.up * 2.2f, hit + side * 3.8f + Vector3.up * 1.0f, hit + Vector3.up * 2.4f);
                    a.who = "kabob"; a.line = "NOT THIS ONE, OMEGA!";
                    bool smack = false;
                    a.tick = k =>
                    {
                        float t = Mathf.Clamp01(k * 1.6f);
                        eKabob.position = Vector3.Lerp(k0, hit - across * 0.6f, t);
                        eKabob.rotation = Quaternion.LookRotation(across);
                        if (eKRig != null) { eKRig.Loop("Run", 1.8f); eKRig.Express(t >= 1f ? "grab" : "lunge"); }
                        if (eRig != null) eRig.Express(t >= 1f ? "scream" : "stare");
                        if (t >= 1f)
                        {
                            if (!smack) { smack = true; Sfx.Play("slam", 1f, 0.5f); Sfx.Play("scream", 0.6f, 0.7f); }
                            float s2 = Mathf.Clamp01((k - 0.62f) / 0.38f);
                            eOmega.position = Vector3.Lerp(o0, o0 + across * 1.6f, s2);
                            eOmega.rotation = Quaternion.LookRotation(-across) * Quaternion.Euler(-12f * Mathf.Sin(s2 * Mathf.PI), 0, 0);
                            eKabob.position = Vector3.Lerp(hit - across * 0.6f, o0 + across * 0.5f, s2);
                        }
                        else { eOmega.rotation = Quaternion.LookRotation(-across); if (eRig != null) eRig.Loop("Roar", 0.6f); }
                    };
                    L.Add(a);
                    // 2. Omega grabs him and hurls him into the tank
                    Vector3 o1 = o0 + across * 1.6f;
                    bool crash = false;
                    var b = S(2.6f, o1 + side * -5f + Vector3.up * 1.6f, o1 + Vector3.up * 2.4f, o1 + side * -5.5f - across * 1f + Vector3.up * 2f, tank + Vector3.up * 1.6f);
                    b.tick = k =>
                    {
                        eOmega.position = o1;
                        Vector3 tt = tank - o1; tt.y = 0;
                        eOmega.rotation = Quaternion.Slerp(Quaternion.LookRotation(-across), Quaternion.LookRotation(tt), Mathf.Clamp01(k * 2f));
                        if (eRig != null) { eRig.Loop("Roar", 1.1f); eRig.Express("grab"); }
                        if (eKRig != null) eKRig.Express("scream");
                        if (k < 0.35f) eKabob.position = o1 + across * 0.5f + Vector3.up * k * 3f;
                        else
                        {
                            float f = Mathf.Clamp01((k - 0.35f) / 0.35f);
                            eKabob.position = Vector3.Lerp(o1 + across * 0.5f + Vector3.up * 1.05f, tank + (o1 - tank).normalized * 1.1f, f) + Vector3.up * Mathf.Sin(f * Mathf.PI) * 1.5f;
                            eKabob.rotation = Quaternion.LookRotation(tt) * Quaternion.Euler(-60f * f, 0, 0);
                            if (f >= 1f && !crash) { crash = true; Sfx.Play("slam", 1f, 0.4f); Sfx.Play("knock", 1f, 0.5f); }
                        }
                    };
                    L.Add(b);
                    // 3. Kabob gets back up and drags Omega down by the arm
                    Vector3 kb = tank + (o1 - tank).normalized * 1.1f; kb.y = o1.y;
                    var c = S(2.4f, (kb + o1) * 0.5f + side * 4f + Vector3.up * 1.4f, (kb + o1) * 0.5f + Vector3.up * 1.8f, (kb + o1) * 0.5f + side * 3.2f + Vector3.up * 1.2f, (kb + o1) * 0.5f + Vector3.up * 1.6f);
                    c.tick = k =>
                    {
                        eKabob.position = Vector3.Lerp(kb, o1 - (o1 - kb).normalized * 0.9f, Mathf.Clamp01(k * 1.5f));
                        eKabob.rotation = Quaternion.LookRotation(o1 - kb);
                        float pull = Mathf.Clamp01((k - 0.55f) / 0.45f);
                        if (eKRig != null) { eKRig.Loop("Run", 2.2f); eKRig.Express(pull > 0.1f ? "claw" : "lunge"); }
                        if (eRig != null) eRig.Express(pull > 0.1f ? "scream" : "stare");
                        eOmega.position = o1 + Vector3.up * Mathf.Sin(Time.time * 30f) * 0.03f;
                        eOmega.rotation = Quaternion.LookRotation(kb - o1) * Quaternion.Euler(25f * pull, 0, 10f * pull);
                        if (pull > 0f && pull < 0.05f) { Sfx.Play("slam", 0.9f, 0.6f); Sfx.Play("omega", 0.8f, 0.7f); }
                    };
                    L.Add(c);
                    // 4. "GO, KID!" - and you run
                    var d = S(2.4f, Eye(), (kb + o1) * 0.5f + Vector3.up * 1.8f, Eye(), (kb + o1) * 0.5f + Vector3.up * 1.6f);
                    d.who = "kabob"; d.line = "GO, KID! The vent behind the tank - GO!";
                    d.tick = k => { eOmega.position = o1 + Vector3.up * Mathf.Sin(Time.time * 30f) * 0.03f; if (eRig != null) { eRig.Loop("Roar", 1.3f); eRig.Express("stare"); } if (eKRig != null) { eKRig.Loop("Run", 2.4f); eKRig.Express("point"); } };
                    L.Add(d);
                    break;
                }
                default: return null;
            }
            return L;
        }
        List<Vector2Int> cinGates;
    }
}
