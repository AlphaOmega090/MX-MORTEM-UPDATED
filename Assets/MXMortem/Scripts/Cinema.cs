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
        Enemy cinExceller; Vector3 cinBone; string cinPrev = "play"; float c11CamLogT;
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
                    Game.I.LineVoice(s.line);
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

        // SESSION QF11: the fight contract is that BOTH fighters are fully in frame on every beat. The
        // camera is placed for the composition, then this pulls it straight back along its own view
        // direction until every corner of both skinned meshes sits inside the picture between the bars.
        void C11FrameBoth(float xm = 0.045f, float ym = 0.13f)
        {
            if (eOmega == null || eKabob == null || player.cam == null) return;
            var cam = player.cam;
            Vector3 mid = (eOmega.position + eKabob.position) * 0.5f + Vector3.up * 1.25f;
            Vector3 dir = mid - cam.transform.position;
            if (dir.sqrMagnitude < 0.0001f) return;
            cam.transform.rotation = Quaternion.LookRotation(dir);
            for (int it = 0; it < 10; it++)
            {
                bool ok = true;
                foreach (var t in new[] { eOmega, eKabob })
                {
                    var rend = t.GetComponentInChildren<Renderer>();
                    if (rend == null) continue;
                    var b = rend.bounds;
                    for (int ci = 0; ci < 8; ci++)
                    {
                        var p = new Vector3((ci & 1) == 0 ? b.min.x : b.max.x,
                                            (ci & 2) == 0 ? b.min.y : b.max.y,
                                            (ci & 4) == 0 ? b.min.z : b.max.z);
                        var vp = cam.WorldToViewportPoint(p);
                        if (vp.z <= 0.05f || vp.x < xm || vp.x > 1f - xm || vp.y < ym || vp.y > 1f - ym) { ok = false; break; }
                    }
                    if (!ok) break;
                }
                if (ok) return;
                cam.transform.position -= (mid - cam.transform.position).normalized * 0.4f;
            }
        }

        // SESSION QF11: keep one actor fully inside the frame (face and feet included) for the
        // cutscenes where the composition used to crop him. Same idea as the fight helper.
        void CinemaFrameOne(Enemy a, float xm = 0.055f, float ym = 0.12f)
        {
            if (a == null || player.cam == null) return;
            var cam = player.cam;
            var rend = a.GetComponentInChildren<Renderer>();
            if (rend == null) return;
            var b = rend.bounds;
            Vector3 mid = b.center;
            Vector3 dir = mid - cam.transform.position;
            if (dir.sqrMagnitude < 0.0001f) return;
            cam.transform.rotation = Quaternion.LookRotation(dir);
            for (int it = 0; it < 12; it++)
            {
                bool ok = true;
                for (int ci = 0; ci < 8; ci++)
                {
                    var p = new Vector3((ci & 1) == 0 ? b.min.x : b.max.x,
                                        (ci & 2) == 0 ? b.min.y : b.max.y,
                                        (ci & 4) == 0 ? b.min.z : b.max.z);
                    var vp = cam.WorldToViewportPoint(p);
                    if (vp.z <= 0.04f || vp.x < xm || vp.x > 1f - xm || vp.y < ym || vp.y > 1f - ym) { ok = false; break; }
                }
                if (ok) return;
                cam.transform.position -= (mid - cam.transform.position).normalized * 0.45f;
            }
        }

        // SESSION QF11: pick a camera that actually has a clear line to the fight. The old hard-coded
        // positions sat inside the lab's tank and behind its west wall, so the clamp in TickCinema put
        // the camera against blue geometry for two of the six beats. This samples a ring around the
        // fighters and keeps the closest clear position where both whole bodies fit.
        Vector3 C11PickFightCam(float minR, float maxR, float prefDeg, float spread, float targetH)
        {
            if (eOmega == null || eKabob == null || player.cam == null) return Vector3.zero;
            var cam = player.cam;
            Vector3 mid = (eOmega.position + eKabob.position) * 0.5f + Vector3.up * 1.9f;
            Vector3 best = Vector3.zero; float bestScore = -1e9f;
            for (int ri = 0; ri <= 3; ri++)
            {
                float r = Mathf.Lerp(minR, maxR, ri / 3f);
                for (float off = -spread; off <= spread + 0.1f; off += 15f)
                {
                    float ang = (prefDeg + off) * Mathf.Deg2Rad;
                    for (int hi = 0; hi < 2; hi++)
                    {
                        Vector3 pos = mid + new Vector3(Mathf.Cos(ang) * r, 0f, Mathf.Sin(ang) * r) + Vector3.up * (hi == 0 ? 0.3f : 1.1f);
                        if (Physics.CheckSphere(pos, 0.28f, ~(1 << 2), QueryTriggerInteraction.Ignore)) continue;
                        if (Physics.Linecast(mid, pos, out RaycastHit h1, ~(1 << 2), QueryTriggerInteraction.Ignore) && !FighterCol(h1.collider)) continue;
                        cam.transform.position = pos;
                        cam.transform.rotation = Quaternion.LookRotation(mid - pos);
                        float minH = 1f;
                        bool ok = true;
                        foreach (var t in new[] { eOmega, eKabob })
                        {
                            var rend = t.GetComponentInChildren<Renderer>();
                            if (rend == null) { ok = false; break; }
                            var b = rend.bounds;
                            float lo = 1f, hiY = 0f;
                            for (int ci = 0; ci < 8; ci++)
                            {
                                var p = new Vector3((ci & 1) == 0 ? b.min.x : b.max.x,
                                                    (ci & 2) == 0 ? b.min.y : b.max.y,
                                                    (ci & 4) == 0 ? b.min.z : b.max.z);
                                var vp = cam.WorldToViewportPoint(p);
                                if (vp.z <= 0.05f || vp.x < 0.06f || vp.x > 0.94f || vp.y < 0.09f || vp.y > 0.91f) { ok = false; break; }
                                lo = Mathf.Min(lo, vp.y); hiY = Mathf.Max(hiY, vp.y);
                            }
                            if (!ok) break;
                            minH = Mathf.Min(minH, hiY - lo);
                        }
                        if (!ok) continue;
                        float score = -Mathf.Abs(minH - targetH) - Mathf.Abs(off) * 0.0008f;
                        if (score > bestScore) { bestScore = score; best = pos; }
                    }
                }
            }
            return best;
        }

        bool FighterCol(Collider c)
        {
            if (c == null) return false;
            var t = c.transform;
            return (eOmega != null && t.IsChildOf(eOmega.transform)) || (eKabob != null && t.IsChildOf(eKabob.transform));
        }

        // Pick a clear, front-on camera for a single walking actor. Used by exceller_down, whose old
        // side camera sat behind a curtain and cropped the face at the frame edge.
        Vector3 C11PickActorCam(Transform a, float minR, float maxR)
        {
            if (a == null || player.cam == null) return Vector3.zero;
            Renderer best = null; float bv = 0f;
            foreach (var r in a.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                var s = r.bounds.size; float v = s.x * s.y * s.z;
                if (v > bv) { bv = v; best = r; }
            }
            if (best == null) foreach (var r in a.GetComponentsInChildren<Renderer>())
            {
                if (r is SkinnedMeshRenderer) continue;
                var s = r.bounds.size; float v = s.x * s.y * s.z;
                if (v > bv) { bv = v; best = r; }
            }
            if (best == null) return Vector3.zero;
            Vector3 center = best.bounds.center;
            Vector3 fwd = a.forward; fwd.y = 0f; if (fwd.sqrMagnitude < 0.01f) fwd = Vector3.forward; fwd.Normalize();
            var cam = player.cam;
            Vector3 found = Vector3.zero; float scoreBest = -1e9f;
            for (float ang = 0f; ang < 360f; ang += 15f)
            {
                Vector3 rad = new Vector3(Mathf.Cos(ang * Mathf.Deg2Rad), 0f, Mathf.Sin(ang * Mathf.Deg2Rad));
                float front = Vector3.Dot(rad, fwd);
                if (front < 0.55f) continue;
                for (int ri = 0; ri <= 2; ri++)
                {
                    float r = Mathf.Lerp(minR, maxR, ri / 2f);
                    Vector3 pos = center + rad * r + Vector3.up * 0.15f;
                    if (Physics.CheckSphere(pos, 0.25f, ~(1 << 2), QueryTriggerInteraction.Ignore)) continue;
                    if (Physics.Linecast(center, pos, out RaycastHit h, ~(1 << 2), QueryTriggerInteraction.Ignore) && (h.collider == null || !h.collider.transform.IsChildOf(a))) continue;
                    cam.transform.position = pos;
                    cam.transform.rotation = Quaternion.LookRotation(center - pos);
                    var b = best.bounds; bool ok = true;
                    for (int ci = 0; ci < 8; ci++)
                    {
                        var p = new Vector3((ci & 1) == 0 ? b.min.x : b.max.x,
                                            (ci & 2) == 0 ? b.min.y : b.max.y,
                                            (ci & 4) == 0 ? b.min.z : b.max.z);
                        var vp = cam.WorldToViewportPoint(p);
                        if (vp.z <= 0.05f || vp.x < 0.07f || vp.x > 0.93f || vp.y < 0.1f || vp.y > 0.9f) { ok = false; break; }
                    }
                    if (!ok) continue;
                    float sc = -Mathf.Abs(r - (minR + maxR) * 0.5f) + front * 1.5f;
                    if (sc > scoreBest) { scoreBest = sc; found = pos; }
                }
            }
            return found;
        }

        // A single-actor camera: frame the biggest visible mesh of the actor, not the pair.
        void C11UseActorCam(Transform a, Vector3 pos)
        {
            if (a == null || pos == Vector3.zero || player.cam == null) return;
            Renderer best = null; float bv = 0f;
            // Only the skinned body: Omega can carry a screen/TV prop whose flat bounds sit
            // metres away, which used to point the camera at the sign instead of at him.
            foreach (var r in a.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                var sz = r.bounds.size; float v = sz.x * sz.y * sz.z;
                if (v > bv) { bv = v; best = r; }
            }
            if (best == null) foreach (var r in a.GetComponentsInChildren<Renderer>())
            {
                if (r is SkinnedMeshRenderer) continue;
                var sz = r.bounds.size; float v = sz.x * sz.y * sz.z;
                if (v > bv) { bv = v; best = r; }
            }
            Vector3 look = best != null ? best.bounds.center : a.position + Vector3.up * 1.4f;
            if (Time.realtimeSinceStartup - c11CamLogT > 0.5f)
            {
                c11CamLogT = Time.realtimeSinceStartup;
                Debug.Log("QF11 ACTORCAM actor=" + a.name + " pos=" + pos.ToString("0.00") + " look=" + look.ToString("0.00") +
                          " actorPos=" + a.position.ToString("0.00") + " bounds=" + (best != null ? best.bounds.size.ToString("0.00") : "none") +
                          " fov=" + player.cam.fieldOfView.ToString("0.0") + " shot=" + cinI + " t=" + cinT.ToString("0.0"));
            }
            player.cam.transform.position = pos;
            player.cam.transform.rotation = Quaternion.LookRotation(look - pos);
            if (cinFill != null)
            {
                cinFill.transform.position = look + Vector3.up * 0.9f;
                cinFill.range = 12f; cinFill.intensity = 5f;
            }
        }

        bool C11Head(Transform a, out Vector3 head)
        {
            head = Vector3.zero;
            if (a == null) return false;
            var bod = a.GetComponentInChildren<MXM2Body>();
            var hd = bod != null ? MXM2View.FindBone(bod.body, "mixamorig:Head", "Head") : null;
            if (hd == null && bod != null) hd = MXM2View.FindBone(bod.body, "mixamorig:Neck", "Neck");
            if (hd == null) return false;
            head = hd.position;
            return true;
        }

        // Pick a close, clear camera in front of an actor's face. This is for one-actor shots
        // (the hanging Omega, the roar) where framing the full mesh put the camera in the ceiling.
        Vector3 C11PickHeadCam(Transform a, float minR, float maxR)
        {
            Vector3 head;
            if (!C11Head(a, out head) || player.cam == null) return Vector3.zero;
            Vector3 fw = a.forward; fw.y = 0f; if (fw.sqrMagnitude < 0.01f) fw = Vector3.forward; fw.Normalize();
            Vector3 best = Vector3.zero; float scoreBest = -1e9f;
            for (float ang = -75f; ang <= 75f; ang += 15f)
            {
                Vector3 rad = Quaternion.AngleAxis(ang, Vector3.up) * fw;
                for (int ri = 0; ri < 3; ri++)
                {
                    float r = Mathf.Lerp(minR, maxR, ri / 2f);
                    Vector3 pos = head + rad * r + Vector3.up * 0.12f;
                    if (Physics.CheckSphere(pos, 0.28f, ~(1 << 2), QueryTriggerInteraction.Ignore)) continue;
                    if (Physics.Linecast(head, pos, out RaycastHit h, ~(1 << 2), QueryTriggerInteraction.Ignore) &&
                        (h.collider == null || !h.collider.transform.IsChildOf(a))) continue;
                    float sc = Mathf.Cos(ang * Mathf.Deg2Rad) * 2f - Mathf.Abs(r - (minR + maxR) * 0.5f) * 0.15f;
                    if (sc > scoreBest) { scoreBest = sc; best = pos; }
                }
            }
            return best;
        }

        Vector3 C11BodyCenter(Transform a)
        {
            if (a == null) return Vector3.zero;
            Renderer best = null; float bv = 0f;
            foreach (var r in a.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                var z = r.bounds.size; float v = z.x * z.y * z.z;
                if (v > bv) { bv = v; best = r; }
            }
            return best != null ? best.bounds.center : a.position + Vector3.up * 1.4f;
        }

        // A clear side-on head camera. The roar happens in a stairwell where the only open
        // line is the room side (proven by the QF11 angle test).
        Vector3 C11HeadSideCam(Transform a, float dist, float up)
        {
            Vector3 head;
            if (!C11Head(a, out head)) return Vector3.zero;
            Vector3 fw = a.forward; fw.y = 0f; if (fw.sqrMagnitude < 0.01f) fw = Vector3.forward; fw.Normalize();
            Vector3 sd = Vector3.Cross(Vector3.up, fw);
            return head + sd * dist + Vector3.up * up;
        }

        void C11UseHeadCam(Transform a, Vector3 pos, float lookY = 0f)
        {
            Vector3 head;
            if (a == null || pos == Vector3.zero || player.cam == null || !C11Head(a, out head)) return;
            Vector3 look = lookY > 0f ? head + Vector3.up * lookY : head;
            player.cam.transform.position = pos;
            player.cam.transform.rotation = Quaternion.LookRotation(look - pos);
            if (cinFill != null)
            {
                cinFill.transform.position = look + player.cam.transform.forward * 1.2f;
                cinFill.range = 8f; cinFill.intensity = 4.5f;
            }
        }

        void C11UseFightCam(Vector3 pos, float lookY = 1.72f)
        {
            if (pos == Vector3.zero || player.cam == null || eOmega == null || eKabob == null) return;
            Vector3 mid = (eOmega.position + eKabob.position) * 0.5f + Vector3.up * lookY;
            player.cam.transform.position = pos;
            player.cam.transform.rotation = Quaternion.LookRotation(mid - pos);
            if (cinFill != null)
            {
                cinFill.transform.position = mid + Vector3.up * 0.9f;
                cinFill.range = 14f; cinFill.intensity = 6f;
            }
        }

        // A closed, lit arena at an unused coordinate so no level prop can block a camera or clip a
        // fighter. Concrete, hazard stripes, ceiling lamps: read as the lab's loading bay.
        void C11BuildArena(Vector3 st)
        {
            var root = new GameObject("qf11_arena").transform;
            root.SetParent(cinRoot, false); root.position = st;
            var floor = MX.Mat(new Color(0.16f, 0.17f, 0.19f), 0.15f, 0.35f);
            var wall = MX.Mat(new Color(0.24f, 0.25f, 0.28f), 0.1f, 0.2f);
            var dark = MX.Mat(new Color(0.1f, 0.11f, 0.13f), 0.5f, 0.4f);
            var stripe = MX.Mat(new Color(0.95f, 0.68f, 0.08f), 0.3f, 0f, 0.35f);
            MX.Prim(PrimitiveType.Cube, root, new Vector3(0f, -0.15f, 0f), new Vector3(18f, 0.3f, 16f), floor);
            MX.Prim(PrimitiveType.Cube, root, new Vector3(-5.5f, 3.5f, 0f), new Vector3(0.4f, 7f, 16f), wall);
            MX.Prim(PrimitiveType.Cube, root, new Vector3(8.2f, 3.5f, 0f), new Vector3(0.4f, 7f, 16f), wall);
            MX.Prim(PrimitiveType.Cube, root, new Vector3(0f, 3.5f, -8.2f), new Vector3(16f, 7f, 0.4f), wall);
            MX.Prim(PrimitiveType.Cube, root, new Vector3(0f, 3.5f, 8.2f), new Vector3(16f, 7f, 0.4f), wall);
            MX.Prim(PrimitiveType.Cube, root, new Vector3(0f, 6.6f, 0f), new Vector3(16f, 0.4f, 16f), dark);
            // painted fight square and the pipes running along the back wall
            for (int i = 0; i < 4; i++)
            {
                bool zs = i < 2;
                MX.Prim(PrimitiveType.Cube, root, new Vector3(zs ? 0f : (i == 2 ? -4.2f : 4.2f), 0.012f, zs ? (i == 0 ? -3.1f : 3.1f) : 0f),
                        zs ? new Vector3(8.6f, 0.024f, 0.14f) : new Vector3(0.14f, 0.024f, 6.2f), stripe);
            }
            for (int i = 0; i < 3; i++)
                MX.Prim(PrimitiveType.Cube, root, new Vector3(-5.28f, 1.2f + i * 1.35f, -2.5f), new Vector3(0.12f, 0.14f, 10f), dark);
            // three hanging work lamps, each with a real point light
            for (int i = 0; i < 3; i++)
            {
                float x = -3f + i * 3f;
                MX.Prim(PrimitiveType.Cube, root, new Vector3(x, 5.5f, 0f), new Vector3(0.5f, 0.12f, 0.5f), MX.Mat(new Color(1f, 0.95f, 0.8f), 0f, 0f, 2.2f));
                var l = new GameObject("arena_lamp").AddComponent<Light>();
                l.transform.SetParent(root, false); l.transform.position = new Vector3(x, 5.1f, 0f);
                l.type = LightType.Point; l.range = 11f; l.intensity = i == 1 ? 3.6f : 2.8f; l.color = new Color(1f, 0.9f, 0.78f); l.shadows = LightShadows.None;
            }
            var rim = new GameObject("arena_rim").AddComponent<Light>();
            rim.transform.SetParent(root, false); rim.transform.position = new Vector3(-4.2f, 3.2f, 5.6f);
            rim.type = LightType.Point; rim.range = 12f; rim.intensity = 2.6f; rim.color = new Color(0.4f, 0.55f, 1f); rim.shadows = LightShadows.None;
        }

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
                    // SESSION QF11: the side camera sat behind a curtain flat (the first frame showed a
                    // cropped muzzle at the edge). Put the camera on the open path the bone was thrown
                    // down, looking back at his face, and let the framing helper pull it back until the
                    // whole body is inside the picture.
                    Vector3 mid = (start + stop) * 0.5f;
                    var a = S(3f, bone + dir * 2.2f + side * 1.3f + Vector3.up * 1.7f, mid + Vector3.up * 1.35f,
                                 bone + dir * 1.6f + side * 1.1f + Vector3.up * 1.6f, mid + Vector3.up * 1.3f);
                    Vector3 ecamOff = Vector3.zero;
                    a.tick = k =>
                    {
                        ex.transform.position = Vector3.Lerp(start, stop, k);
                        ex.transform.rotation = Quaternion.LookRotation(dir);
                        if (ex.rig != null) { ex.rig.Drive(k < 0.95f ? 1.4f : 0f, "patrol", Time.deltaTime); ex.rig.Express("lurch"); }
                        if (Mathf.Repeat(k * 4f, 1f) < 0.05f) Sfx.Play("stomp", 0.6f);
                        var r0 = ex.GetComponentInChildren<Renderer>();
                        if (ecamOff == Vector3.zero)
                        {
                            var p = C11PickActorCam(ex.transform, 5.0f, 7.5f);
                            if (p != Vector3.zero && r0 != null) ecamOff = p - r0.bounds.center;
                        }
                        if (ecamOff != Vector3.zero && r0 != null && player.cam != null)
                        {
                            player.cam.transform.position = r0.bounds.center + ecamOff;
                            player.cam.transform.rotation = Quaternion.LookRotation(r0.bounds.center - player.cam.transform.position);
                        }
                        else CinemaFrameOne(ex);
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
                    // the old shot pointed straight up the shaft at the lift's underside. Step out
                    // into the room and look back into the open car, high enough to see the floor.
                    Vector2Int lt = J.T(ch["exit"]);
                    Vector3 lf = level.FaceVec(lt); if (lf.sqrMagnitude < 0.01f) lf = Vector3.forward;
                    var a = S(3.5f, lp + lf * 2.8f + Vector3.up * 2.2f, lp + Vector3.up * 1.1f,
                                 lp + lf * 3.1f + Vector3.up * 2.15f, lp + Vector3.up * 1.15f);
                    a.on = () => Sfx.Play("drone", 0.7f);
                    a.tick = k => { cinFade = Mathf.Max(cinFade, k); if (k > 0.45f && k < 0.47f) Sfx.Play("stomp", 1f, 0.7f); };
                    a.who = "allas"; a.line = "You're under the kitchen. The vents lead to the Security Office."; a.dark = true;
                    L.Add(a);
                    break;
                }

                // -------------------------------------------------------- Part 3: the Lift Key drops, and Omega 090 gets out
                case "omega_wakes":
                {
                    Game.I.SalLine("omega_10");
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
                    // QF11: the old camera looked 2 m below the hanging body, so its frame was an empty
                    // ceiling. Raise the eye and aim at the head and torso hanging through the hole.
                    var c = S(2.8f, op + look * 3.2f + Vector3.up * (ceil - 2.2f), op + Vector3.up * (ceil - 2.0f), op + look * 3.0f + Vector3.up * (ceil - 2.2f), op + Vector3.up * (ceil - 2.0f));
                    Vector3 hangCam = Vector3.zero;
                    c.on = () => { om = Actor("omega", op + Vector3.up * (ceil - 1.0f), look); om.transform.rotation = hanging; Sfx.Play("omega", 0.8f, 0.8f); };
                    c.tick = k =>
                    {
                        if (om == null) return;
                        om.transform.position = op + Vector3.up * (ceil - 1.0f - Mathf.SmoothStep(0f, 0.25f, k));
                        om.transform.rotation = hanging * Quaternion.Euler(0, Mathf.Sin(k * 9f) * 25f * (1f - k), 0);
                        if (om.rig != null) { om.rig.SetRed(true); om.rig.Drive(0f, "linger", Time.deltaTime); om.rig.Express("hang"); }
                        // frame the hanging head/torso, from a clear line, not the curtain flat
                        if (hangCam == Vector3.zero) hangCam = C11PickHeadCam(om.transform, 3.6f, 5.0f);
                        C11UseHeadCam(om.transform, hangCam == Vector3.zero ? op + look * 2.7f + side * 1.0f + Vector3.up * (ceil - 2.6f) : hangCam);
                    };
                    L.Add(c);
                    // ...then shoves himself out, flips in the air and lands crouched
                    bool landed = false;
                    // the old 6.5 m + 2 m side camera sat behind the staircase; use the clear line the
                    // ceiling shot already has, lowered to the landing body (about 1.2 m up)
                    var d = S(2.2f, op + look * 4.0f + side * 1.0f + Vector3.up * 1.9f, op + Vector3.up * 1.65f, op + look * 3.7f + side * 0.9f + Vector3.up * 1.8f, op + Vector3.up * 1.6f);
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
                    // QF11: straight ahead is a window wall; frame the roar from the room's open diagonal.
                    var e = S(2.4f, op + look * 3.4f + side * 3.2f + Vector3.up * 2.2f, op + Vector3.up * 2.5f, op + look * 3.2f + side * 3.0f + Vector3.up * 2.1f, op + Vector3.up * 2.45f);
                    e.who = "omega"; e.line = "Saldgs! Welcome back to the show.";
                    bool roared = false;
                    Vector3 roarCam = Vector3.zero;
                    // QF11: the hanging actor's body keeps its ceiling offset after the landing, so reusing
                    // it left only a 22 m-high renderer above the floor. Spawn a fresh grounded body for
                    // the roar and take it out again when the chase starts.
                    Vector3 roarSpot = op + look * 3.0f;
                    Enemy roarActor = null; bool roarMade = false;
                    e.on = () =>
                    {
                        if (roarMade) return;
                        roarMade = true;
                        if (om != null) om.gameObject.SetActive(false);
                        roarActor = Actor("omega", roarSpot, -look);
                        if (roarActor != null) roarActor.transform.rotation = Quaternion.LookRotation(-look);
                    };
                    e.tick = k =>
                    {
                        if (roarActor == null) return;
                        roarActor.transform.position = roarSpot;
                        roarActor.transform.rotation = Quaternion.LookRotation(-look);
                        if (roarActor.rig != null) { if (!roared) { roared = true; Sfx.Play("scream", 0.8f, 0.6f); } roarActor.rig.Drive(0f, "chase", Time.deltaTime); roarActor.rig.Express("scream"); }
                        // the service door blocks the +look side; -look is the open stairwell corridor
                        if (roarCam == Vector3.zero) roarCam = roarSpot - look * 4.0f + Vector3.up * 2.2f;
                        player.cam.transform.position = roarCam;
                        player.cam.transform.rotation = Quaternion.LookRotation(roarSpot + Vector3.up * 1.7f - roarCam);
                        if (cinFill != null)
                        {
                            cinFill.transform.position = roarSpot + Vector3.up * 2.4f;
                            cinFill.range = 12f; cinFill.intensity = 5f;
                        }
                    };
                    L.Add(e);
                    // and comes for you, almost on all fours
                    // use the roar's proven clear stairwell line (the +look side crosses pillars)
                    Vector3 chaseCam = roarSpot - look * 5.0f + Vector3.up * 2.2f;
                    var f2 = S(2.2f, chaseCam, roarSpot + Vector3.up * 1.7f, chaseCam, roarSpot - look * 0.8f + Vector3.up * 1.7f);
                    f2.tick = k =>
                    {
                        // QF11: this shot used to move the hidden hanging body; drive the live grounded
                        // Omega instead, or the cut ends on an empty room.
                        if (roarActor == null) return;
                        Vector3 fp = roarSpot - look * (k * 0.8f);
                        roarActor.transform.position = fp;
                        roarActor.transform.rotation = Quaternion.LookRotation(-look);
                        // keep the feet planted: the Crawl loop lifted the whole body off the floor
                        if (roarActor.rig != null) { roarActor.rig.Drive(0f, "chase", Time.deltaTime); roarActor.rig.Express("lunge"); }
                        player.cam.transform.position = chaseCam;
                        player.cam.transform.rotation = Quaternion.LookRotation(fp + Vector3.up * 1.4f - chaseCam);
                        if (Mathf.Repeat(k * 7f, 1f) < 0.1f) Sfx.Play("stomp", 0.6f, 1.2f);
                    };
                    L.Add(f2);
                    L.Add(S(1.0f, Eye(), EyeLook(), Eye(), EyeLook()));
                    break;
                }

                // -------------------------------------------------------- the chase shutter slams on Omega
                case "shutter":
                {
                    Game.I.SalLine("omega_01");
                    if (cinGates == null) cinGates = new List<Vector2Int>();
                    if (cinGates.Count == 0 && ch != null)
                    {
                        var ccfg = J.D(J.Get(ch, "chase_cfg"));
                        var fin = ccfg != null ? J.D(J.Get(ccfg, "final")) : null;
                        if (fin != null && J.Has(fin, "gates")) foreach (var g in J.L(J.Get(fin, "gates"))) cinGates.Add(J.T(g));
                    }
                    if (cinGates.Count == 0) return null;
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
                    // SESSION QF11: the whole fight is re-staged on the clear floor in front of the lab's
                    // west wall, in seven beats, with the owner's real Mixamo performances. The old version
                    // moved them around the tank and used the rig's muscle poses - on screen that was the
                    // hidden rig, so both actors stood in an idle. Now every beat plays a downloaded clip.
                    var kbBod = eKabobBod != null ? eKabobBod : eKabob.GetComponentInChildren<MXM2Body>();
                    var omBod = eOmegaBod != null ? eOmegaBod : eOmega.GetComponentInChildren<MXM2Body>();
                    // SESSION QF11: the lab floor around the tank is crowded with props, and every camera
                    // that could see both fighters from the west wall sat inside one of them. Stage the fight
                    // on a purpose-built arena far from the level, then put both actors back when it ends.
                    Vector3 ST = new Vector3(500f, 200f, 500f);
                    Vector3 eoHome = eOmega.position, ekHome = eKabob.position;
                    Quaternion eoHomeR = eOmega.rotation, ekHomeR = eKabob.rotation;
                    Vector3 K0 = ST + new Vector3(-1.35f, 0f, 0f), O0 = ST + new Vector3(1.35f, 0f, 0f);
                    Vector3 KL = K0 + Vector3.right * 1.45f;    // end of the lunge (1.25 m gap: arms connect)
                    Vector3 KH = K0 + Vector3.right * 0.6f;     // knocked back by the uppercut
                    Vector3 K4 = K0 + Vector3.right * 1.1f;     // the hook
                    Vector3 K5 = K0 - Vector3.right * 0.6f;     // after the shove
                    Vector3 K6 = ST + new Vector3(-4.3f, 0f, 0f);   // into the arena wall
                    Quaternion faceO = Quaternion.LookRotation(Vector3.right);
                    Quaternion faceK = Quaternion.LookRotation(Vector3.left);
                    float ground = O0.y;
                    bool b1 = false, b2 = false, b2b = false, b3 = false, b3b = false, b4 = false, b4b = false, b4c = false;
                    bool b5 = false, b6 = false, b6hit = false, b7 = false, b7up = false, b7pt = false;
                    Vector3 c1 = Vector3.zero, c2 = Vector3.zero, c3 = Vector3.zero, c4 = Vector3.zero, c5 = Vector3.zero, c6 = Vector3.zero, c7 = Vector3.zero;
                    // 1. stare-down: a wide, both feet on the floor, Taunt against Roar
                    var a = S(2.3f, ST + new Vector3(0f, 2.8f, -6.2f), ST + Vector3.up * 1.75f, ST + new Vector3(0.3f, 2.75f, -6.0f), ST + Vector3.up * 1.75f);
                    a.who = "kabob"; a.line = "NOT THIS ONE, OMEGA!";
                    a.on = () =>
                    {
                        C11BuildArena(ST);
                    };
                    a.tick = k =>
                    {
                        eKabob.position = K0; eKabob.rotation = faceO;
                        eOmega.position = O0; eOmega.rotation = faceK;
                        if (!b1) { b1 = true; QF11Clips.Play(kbBod, QF11Clips.Fight.Stare, 0.15f); QF11Clips.Play(omBod, QF11Clips.Fight.OmegaRoar, 0.15f); }
                        C11UseFightCam(c1 == Vector3.zero ? (c1 = ST + new Vector3(0f, 2.8f, -6.2f)) : c1);
                    };
                    L.Add(a);
                    // 2. Kabob lunges with a jab; Omega blocks (over-shoulder)
                    var b = S(2.1f, ST + new Vector3(-5.0f, 3.0f, -4.2f), O0 + Vector3.up * 1.8f, ST + new Vector3(-4.8f, 2.95f, -4.0f), O0 + Vector3.up * 1.8f);
                    b.tick = k =>
                    {
                        eKabob.position = Vector3.Lerp(K0, KL, Ease(Mathf.Clamp01(k * 1.5f)));
                        eKabob.rotation = faceO;
                        eOmega.position = O0; eOmega.rotation = faceK;
                        if (!b2) { b2 = true; QF11Clips.Play(kbBod, QF11Clips.Fight.KabobLunge, 0.1f); }
                        if (k > 0.42f && !b2b) { b2b = true; QF11Clips.Play(omBod, QF11Clips.Fight.OmegaBlock, 0.1f); Sfx.Play("knock", 0.7f, 0.8f); }
                        C11UseFightCam(c2 == Vector3.zero ? (c2 = ST + new Vector3(-5.0f, 3.0f, -4.2f)) : c2, 2.25f);
                    };
                    L.Add(b);
                    // 3. Omega's uppercut; Kabob's hit reaction (close-up)
                    var c = S(1.8f, ST + new Vector3(0f, 2.6f, -5.1f), ST + Vector3.up * 1.85f, ST + new Vector3(0.2f, 2.55f, -4.8f), ST + Vector3.up * 1.8f);
                    c.tick = k =>
                    {
                        eKabob.position = Vector3.Lerp(KL, KH, Ease(Mathf.Clamp01(k * 1.1f)));
                        eKabob.rotation = faceO;
                        eOmega.position = O0; eOmega.rotation = faceK;
                        if (!b3) { b3 = true; QF11Clips.Play(omBod, QF11Clips.Fight.OmegaCounter, 0.1f); }
                        if (k > 0.2f && !b3b) { b3b = true; QF11Clips.Play(kbBod, QF11Clips.Fight.KabobHit, 0.08f); Sfx.Play("slam", 0.8f, 0.7f); Sfx.Play("scream", 0.4f, 0.9f); }
                        C11UseFightCam(c3 == Vector3.zero ? (c3 = ST + new Vector3(0f, 2.6f, -5.1f)) : c3, 1.9f);
                    };
                    L.Add(c);
                    // 4. Kabob hooks; Omega blocks, then shoves him off
                    var d = S(2.1f, ST + new Vector3(0f, 2.85f, 6.2f), ST + Vector3.up * 1.78f, ST + new Vector3(-0.2f, 2.8f, 6.0f), ST + Vector3.up * 1.78f);
                    d.tick = k =>
                    {
                        eKabob.position = Vector3.Lerp(KH, K4, Ease(Mathf.Clamp01(k * 1.3f)));
                        eKabob.rotation = faceO;
                        eOmega.position = O0; eOmega.rotation = faceK;
                        if (!b4) { b4 = true; QF11Clips.Play(kbBod, QF11Clips.Fight.KabobHook, 0.1f); }
                        if (k > 0.22f && !b4b) { b4b = true; QF11Clips.Play(omBod, QF11Clips.Fight.OmegaBlock, 0.1f); Sfx.Play("knock", 0.8f, 0.7f); }
                        if (k > 0.58f && !b4c) { b4c = true; QF11Clips.Play(omBod, QF11Clips.Fight.OmegaShove, 0.08f); Sfx.Play("whoosh", 0.8f, 0.7f); }
                        C11UseFightCam(c4 == Vector3.zero ? (c4 = ST + new Vector3(0f, 2.85f, 6.2f)) : c4, 1.9f);
                    };
                    L.Add(d);
                    // 5. the shove drives Kabob back across the floor
                    var e = S(1.9f, ST + new Vector3(0f, 2.6f, 5.0f), ST + Vector3.up * 1.85f, ST + new Vector3(0f, 2.55f, 4.8f), ST + Vector3.up * 1.8f);
                    e.tick = k =>
                    {
                        eKabob.position = Vector3.Lerp(K4, K5, Ease(Mathf.Clamp01(k * 1.2f)));
                        eKabob.rotation = faceO;
                        eOmega.position = O0; eOmega.rotation = faceK;
                        if (!b5) { b5 = true; QF11Clips.Play(kbBod, QF11Clips.Fight.KabobHit, 0.08f); }
                        C11UseFightCam(c5 == Vector3.zero ? (c5 = ST + new Vector3(0f, 2.6f, 5.0f)) : c5, 2.0f);
                    };
                    L.Add(e);
                    // 6. Omega hurls him into the wall (wide); the wall stops him
                    var f = S(2.4f, ST + new Vector3(0.8f, 3.1f, -7.4f), ST + Vector3.up * 1.9f, ST + new Vector3(1.0f, 3.05f, -7.2f), ST + Vector3.up * 1.9f);
                    f.tick = k =>
                    {
                        float fl = Mathf.Clamp01(k / 0.58f);
                        eKabob.position = Vector3.Lerp(K5, K6, fl) + Vector3.up * Mathf.Sin(fl * Mathf.PI) * 1.15f;
                        eKabob.rotation = faceO;
                        eOmega.position = O0; eOmega.rotation = faceK;
                        if (!b6) { b6 = true; QF11Clips.Play(kbBod, QF11Clips.Fight.KabobFly, 0.1f); }
                        if (fl >= 1f && !b6hit) { b6hit = true; Sfx.Play("slam", 1f, 0.4f); Sfx.Play("knock", 1f, 0.5f); Shake(0.4f); }
                        C11UseFightCam(c6 == Vector3.zero ? (c6 = ST + new Vector3(0.8f, 3.1f, -7.4f)) : c6, 1.85f);
                    };
                    L.Add(f);
                    // 7. Omega roars over him; Kabob gets up and points to the vent
                    var g = S(6.4f, ST + new Vector3(-1.0f, 2.8f, -6.6f), ST + Vector3.up * 1.75f, ST + new Vector3(-1.0f, 2.75f, -6.4f), ST + Vector3.up * 1.75f);
                    g.who = "kabob"; g.line = "They don't know... they don't know when the time is right... Boss.";
                    g.tick = k =>
                    {
                        eKabob.position = K6; eKabob.rotation = faceO;
                        eOmega.position = O0; eOmega.rotation = faceK;
                        if (!b7) { b7 = true; QF11Clips.Play(omBod, QF11Clips.Fight.OmegaRoar, 0.12f); Sfx.Play("scream", 0.9f, 0.6f); MXVoice.Sal("kabob_end", 1f, true); }
                        if (k > 0.12f && !b7up) { b7up = true; QF11Clips.Play(kbBod, QF11Clips.Fight.KabobGetUp, 0.1f); }
                        if (k > 0.62f && !b7pt) { b7pt = true; QF11Clips.Play(kbBod, QF11Clips.Fight.KabobPoint, 0.1f); }
                        C11UseFightCam(c7 == Vector3.zero ? (c7 = ST + new Vector3(-1.0f, 2.8f, -6.6f)) : c7, 1.9f);
                    };
                    L.Add(g);
                    cinEnd.Add(() =>
                    {
                        // hand both bodies back so the brawl loop and the chase keep animating
                        if (eOmegaBod != null) MXCutAnim.Stop(eOmegaBod, 0.2f);
                        if (eKabobBod != null) MXCutAnim.Stop(eKabobBod, 0.2f);
                        eOmega.position = eoHome; eOmega.rotation = eoHomeR;
                        eKabob.position = ekHome; eKabob.rotation = ekHomeR;
                    });
                    break;
                }
                default: return null;
            }
            return L;
        }
        List<Vector2Int> cinGates;
    }
}
