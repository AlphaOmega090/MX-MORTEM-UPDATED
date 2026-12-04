// MX Mortem - automated play-through (development tool): Tools > MX Tour with "playtest" in Omega3D/tour_only.txt.
// Plays every part in order: goes to each objective, completes it, lets the cutscenes play, takes real screenshots
// (with the HUD) into Omega3D/tour/pt_*.png and logs everything as PLAYTEST lines in the Editor log.
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace MXMortem
{
    public partial class Game
    {
        int ptShot;
        void PT(string s) { Debug.Log("PLAYTEST " + s); }
        IEnumerator PTWait(int frames) { for (int i = 0; i < frames; i++) yield return null; }
        IEnumerator PTShot(string dir, string name)
        {
            yield return null;
            ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(dir, "pt_" + (ptShot++).ToString("00") + "_" + name + ".png"));
            yield return null; yield return null;
        }
        // let a cutscene run to the end, with two pictures from the middle of it
        IEnumerator PTCinema(string dir, string tag)
        {
            if (state != "cinema") yield break;
            string id = cinId; float t0 = Time.time; int pics = 0;
            PT("cutscene START " + id);
            while (state == "cinema" && Time.time - t0 < 40f)
            {
                if ((pics == 0 && cinI >= 1) || (pics == 1 && cinI >= cin.Count - 2)) { pics++; yield return PTShot(dir, tag + "_cut_" + id + "_" + pics); }
                yield return null;
            }
            PT("cutscene END " + id + " after " + (Time.time - t0).ToString("0.0") + "s, state=" + state);
        }

        IEnumerator PlayTest(string dir)
        {
            animTest = true;   // deaths are logged, not played
            player.cc.enabled = true;
            // ---- the opening, as from the title screen
            StartChapter(0, false);
            yield return PTWait(5);
            PT("opening cutscene played=" + PlayCinema("opening", "play"));
            yield return PTCinema(dir, "p1");
            for (int part = 0; part < MXData.Chapters.Count; part++)
            {
                if (chapter != part) { PT("ERROR expected part " + (part + 1) + " but chapter=" + (chapter + 1)); StartChapter(part, false); }
                Vector2Int arrived = MX.Tile(player.transform.position);
                state = "play";
                yield return PTWait(30);
                yield return PTShot(dir, "p" + (part + 1) + "_start");
                PT("part " + (part + 1) + " start pos=" + MX.Tile(player.transform.position) + " enemies=" + enemies.Count);
                var steps = J.L(J.Get(ch, "steps"));
                for (int si = 0; si < steps.Count; si++)
                {
                    var st = J.D(steps[si]);
                    string flag = J.GS(st, "flag");
                    var at = Pathfinder.NearestWalkable(J.T(st["at"]));
                    player.Teleport(MX.W(at, 0.05f));
                    yield return PTWait(25);
                    if (state == "dead") { PT("DIED at step " + si); state = "play"; }
                    if (flag == "exceller_down")
                    {
                        // the real thing: throw the Squeaky Bone at Exceller and watch the Pups take him down
                        Enemy exc = null; foreach (var e in enemies) if (e != null && e.kind == "exceller") exc = e;
                        if (exc == null) PT("ERROR no Exceller in part 2");
                        else
                        {
                            player.Teleport(exc.transform.position + exc.transform.forward * 8f);
                            Vector3 bp = exc.transform.position + exc.transform.forward * 3f; bp.y = 0.15f;
                            var l = new Lure { pos = bp, from = bp, fly = 0f, t = 6f, r = 29f, kind = "bone" };
                            l.go = MX.Prim(PrimitiveType.Sphere, chRoot, bp, Vector3.one * 0.3f, MX.Mat(Color.white, 0.5f, 0.8f));
                            lures.Add(l);
                            for (int i = 0; i < 30 && state != "cinema"; i++) yield return null;
                            PT("bone thrown at Exceller -> cutscene=" + (state == "cinema"));
                            yield return PTCinema(dir, "p2");
                            PT("exceller_down=" + Flag("exceller_down") + " exceller still hunting=" + enemies.Contains(exc));
                        }
                    }
                    else if (flag != "" && !Flag(flag)) SetFlag(flag);
                    yield return PTWait(20);
                    if (state == "cinema") yield return PTCinema(dir, "p" + (part + 1));
                    if (state == "dead") { PT("DIED after step " + si); state = "play"; }
                    if (si == 0 || si == steps.Count - 1 || si % 3 == 0) yield return PTShot(dir, "p" + (part + 1) + "_step" + si);
                    PT("part " + (part + 1) + " step " + si + " '" + J.GS(st, "text") + "' flag=" + flag + " state=" + state);
                    if (chapter != part) break;   // that step finished the part by itself (its end cutscene already ran)
                }
                if (chapter != part)
                {
                    PT("part " + (part + 1) + " ended by its last step -> now part " + (chapter + 1) + ", standing at " + MX.Tile(player.transform.position));
                    continue;
                }
                if (part == MXData.Chapters.Count - 1)
                {
                    yield return PTEnding(dir);
                    endAuto = false; Inp.autoE = false; Inp.autoClick = false; Inp.autoCtrl = false;
                    break;
                }
                // the end of the part: walk to the exit and finish
                if (J.Has(ch, "exit")) player.Teleport(MX.W(Pathfinder.NearestWalkable(J.T(ch["exit"])), 0.05f));
                yield return PTWait(10);
                if (chaseMode) { chaseMode = false; PT("chase was running at part end"); }
                Vector3 before = player.transform.position;
                int was = chapter;
                FinishPart();
                yield return PTWait(5);
                if (state == "cinema") yield return PTCinema(dir, "p" + (part + 1) + "_end");
                yield return PTWait(20);
                if (state == "end") { PT("reached THE END screen after part " + (part + 1)); yield return PTShot(dir, "the_end"); break; }
                PT("finished part " + (part + 1) + " -> now part " + (chapter + 1) + " state=" + state + " moved " + Vector3.Distance(before, player.transform.position).ToString("0.0") + "m (lift=" + J.Has(J.D(MXData.Chapters[was]), "lift") + ")");
            }
            animTest = false;
            PT("DONE deaths-blocked, total screenshots " + ptShot);
        }

        IEnumerator PTEnding(string dir)
        {
            // THE ENDING: through the secret door, then the autopilot plays it like a player would
            PT("going through the secret door");
            StartEnding(0);
            endAuto = true;
            string lastPhase = ""; float t0 = Time.time; int phasePics = 0;
            while (Time.time - t0 < 300f)
            {
                if (ePhase != lastPhase)
                {
                    PT("ending phase -> " + ePhase + " at " + (Time.time - t0).ToString("0.0") + "s  prompt='" + finPrompt + "' fade=" + fadeA.ToString("0.00") + " amb=" + RenderSettings.ambientLight + " fog=" + RenderSettings.fogDensity.ToString("0.000") + " lamps=" + level.lampMul.ToString("0.00") + " camEnabled=" + player.cam.enabled + " camParent=" + (player.cam.transform.parent != null ? player.cam.transform.parent.name : "none"));
                    lastPhase = ePhase;
                    if (phasePics < 40) { phasePics++; yield return PTWait(20); yield return PTShot(dir, "end_" + ePhase); }
                }
                if (ePhase == "ride" && Mathf.Repeat(Time.time - t0, 3f) < Time.deltaTime && phasePics < 40) { phasePics++; yield return PTShot(dir, "end_ride_" + phasePics); }
                if (state == "cinema" && Mathf.Repeat(Time.time - t0, 1.1f) < Time.deltaTime && phasePics < 40) { phasePics++; yield return PTShot(dir, "end_cine_" + cinId + "_" + phasePics); }
                if ((ePhase == "leap" || ePhase == "grab" || ePhase == "qte" || ePhase == "omegafall" || ePhase == "drop") && Mathf.Repeat(Time.time - t0, 0.6f) < Time.deltaTime && phasePics < 40) { phasePics++; yield return PTShot(dir, "end_lift_" + ePhase + "_" + phasePics); }
                if (state == "end") { PT("reached THE END after the real ending, " + (Time.time - t0).ToString("0") + "s"); yield return PTWait(30); yield return PTShot(dir, "the_end"); break; }
                if (!ending && state == "play") { PT("ERROR the ending stopped (died or broke) in phase " + ePhase); break; }
                yield return null;
            }
            if (Time.time - t0 >= 300f) PT("ERROR ending timed out in phase " + ePhase + " prompt='" + finPrompt + "'");
        }

        public IEnumerator EndTest(string dir)
        {
            animTest = true;
            StartChapter(MXData.Chapters.Count - 1, false);
            yield return PTWait(20);
            yield return PTEnding(dir);
            endAuto = false; Inp.autoE = false; Inp.autoClick = false; Inp.autoCtrl = false;
            animTest = false;
            PT("ENDTEST DONE");
        }

        // play one cutscene and photograph several moments of every shot
        public IEnumerator CineTest(string dir, string id, int part)
        {
            animTest = true;
            StartChapter(part, false);
            yield return PTWait(20);
            state = "play";
            if (!PlayCinema(id, "play")) { PT("cinetest: no cutscene " + id); yield break; }
            int lastI = -1, pic = 0; float t0 = Time.time;
            while (state == "cinema" && Time.time - t0 < 60f)
            {
                if (cinI != lastI) { lastI = cinI; }
                if (cinT > 0f && (Mathf.Repeat(cinT, 0.7f) < Time.deltaTime)) { yield return PTShot(dir, "cine_" + id + "_s" + cinI + "_" + (pic++)); }
                yield return null;
            }
            PT("cinetest " + id + " done, " + pic + " pictures");
            animTest = false;
        }

        // Verifies the run-scoped progress added for the persistence rework: a solved puzzle and a
        // picked-up item must survive a part change AND a checkpoint death, then clear on a new run.
        IEnumerator PersistTest()
        {
            animTest = true;
            StartChapter(0, false);
            yield return PTWait(12);

            string flag = "shutter_on";
            var card = items.Find(x => x.type == "card_red" && !x.taken);
            string key = card == null ? "" : card.key;
            SetFlag(flag);
            if (card != null) TakeItem(card);
            PT("PERSIST part1 key='" + key + "' taken=" + (card != null && card.taken) + " flag=" + Flag(flag) + " puzzles=" + puzzles.Count);

            StartChapter(1, false);
            yield return PTWait(12);
            PT("PERSIST part2 flag=" + Flag(flag) + " puzzles=" + puzzles.Count
               + " cardActive=" + items.Exists(x => x.key == key && x.go != null && x.go.activeSelf)
               + " cardTaken=" + items.Exists(x => x.key == key && x.taken));

            checkpoint = SaveCheckpoint();
            RestartFromCheckpoint();
            yield return PTWait(12);
            PT("PERSIST after-death flag=" + Flag(flag) + " puzzles=" + puzzles.Count
               + " cardActive=" + items.Exists(x => x.key == key && x.go != null && x.go.activeSelf)
               + " cardTaken=" + items.Exists(x => x.key == key && x.taken));

            ResetRun();
            StartChapter(0, false);
            yield return PTWait(12);
            PT("PERSIST after-reset flag=" + Flag(flag) + " puzzles=" + puzzles.Count
               + " items=" + items.Count + " cardActive=" + items.Exists(x => x.key == key && x.go != null && x.go.activeSelf));

            animTest = false;
            PT("PERSIST DONE");
        }


        // ================================================================ SESSION E/F probe (temporary)
        IEnumerator SecCheck(string dir)
        {
            animTest = true;
            StartChapter(3, false);
            yield return PTWait(45);
            state = "play";

            // ---------- BFS over the walkable map from the chapter start, and every objective must be on it
            int W = J.I(MXData.Map["W"]), H = J.I(MXData.Map["H"]);
            var seen = new bool[W, H];
            var q = new Queue<Vector2Int>();
            var st0 = MX.Tile(player.transform.position);
            if (!level.Walkable(st0)) st0 = Pathfinder.NearestWalkable(st0);
            q.Enqueue(st0); seen[st0.x, st0.y] = true;
            int reach = 0;
            while (q.Count > 0)
            {
                var c = q.Dequeue(); reach++;
                foreach (var d in new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right })
                {
                    var e = c + d;
                    if (e.x < 0 || e.y < 0 || e.x >= W || e.y >= H || seen[e.x, e.y] || !level.Walkable(e)) continue;
                    seen[e.x, e.y] = true; q.Enqueue(e);
                }
            }
            PT("SECBFS reachable=" + reach + " from=" + st0);
            int bad = 0, total = 0;
            foreach (var s2 in J.L(J.Get(ch, "steps")))
            {
                var at = Pathfinder.NearestWalkable(J.T(J.D(s2)["at"])); total++;
                if (!seen[at.x, at.y]) { bad++; PT("SECBFS UNREACHABLE step " + at); }
            }
            foreach (var it in J.L(J.Get(ch, "items")))
            {
                var at = Pathfinder.NearestWalkable(J.T(J.L(it)[1])); total++;
                if (!seen[at.x, at.y]) { bad++; PT("SECBFS UNREACHABLE item " + at); }
            }
            PT("SECBFS checked=" + total + " unreachable=" + bad);

            // ---------- what sits at EYE HEIGHT between the lobby floor and the stage
            foreach (var h in new[] { 0.9f, 1.6f, 2.0f })
            {
                foreach (var tgt in new[] { new Vector2(39, 20), new Vector2(36, 20), new Vector2(42, 20) })
                {
                    Vector3 from = MX.W(new Vector2(39f, 34f), h);
                    Vector3 to = MX.W(tgt, h);
                    RaycastHit hh;
                    if (Physics.Raycast(from, (to - from).normalized, out hh, (to - from).magnitude, ~0, QueryTriggerInteraction.Ignore))
                    {
                        string path = hh.collider.gameObject.name;
                        var tr = hh.collider.transform;
                        for (int i = 0; i < 4 && tr.parent != null; i++) { tr = tr.parent; path = tr.name + "/" + path; }
                        PT("SECEYE h=" + h + " to " + tgt + " hit=" + path + " at " + hh.point.ToString("0.0"));
                    }
                    else PT("SECEYE h=" + h + " to " + tgt + " clear");
                }
            }
            // every Props child whose bounds cover the middle of the hall
            int propN = 0;
            foreach (var r in UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                if (r.transform.root == null) continue;
                Vector3 c = r.bounds.center;
                if (c.x < 66f || c.x > 94f || c.z < -60f || c.z > -40f) continue;
                if (r.bounds.size.y < 0.8f || r.bounds.max.y > 5.5f) continue;
                propN++;
                if (propN <= 18) PT("SECPROP " + r.transform.root.name + "/" + (r.transform.parent == null ? "-" : r.transform.parent.name) + "/" + r.gameObject.name + " c=" + c.ToString("0.0") + " size=" + r.bounds.size.ToString("0.0"));
            }
            PT("SECPROP count=" + propN);

            // ---------- what blocks the view of the central stage from the lobby floor
            foreach (var tgt in new[] { new Vector2(39, 20), new Vector2(39, 22), new Vector2(39, 26), new Vector2(35, 20), new Vector2(43, 20) })
            {
                Vector3 from = MX.W(new Vector2(39f, 34f), 2.6f);
                Vector3 to = MX.W(tgt, 2.4f);
                RaycastHit hh;
                if (Physics.Raycast(from, (to - from).normalized, out hh, (to - from).magnitude, ~0, QueryTriggerInteraction.Ignore))
                    PT("SECBLOCK to " + tgt + " hit=" + hh.collider.name + " parent=" + (hh.collider.transform.parent == null ? "-" : hh.collider.transform.parent.name) + " at " + hh.point.ToString("0.0"));
                else PT("SECBLOCK to " + tgt + " clear");
            }

            // ---------- the catwalk hooks (land on a deck), through the real right-click aim path
            var cat = new List<HookPt>();
            foreach (var hp in hookPts)
            {
                var t = MX.Tile(hp.land);
                if (level.Walkable(t) && level.FloorY(t, 1) > 1.5f) cat.Add(hp);
            }
            PT("SECCAT catwalkHooks=" + cat.Count + " totalHooks=" + hookPts.Count);
            foreach (var hp in cat) PT("SECCAT land=" + MX.Tile(hp.land) + " anchor=" + MX.Tile(hp.anchor) + " dy=" + (hp.anchor.y - hp.land.y).ToString("0.00") + " landY=" + hp.land.y.ToString("0.00"));
            foreach (var hp in cat)
            {
                yield return AimHookTest(hp, "catwalk" + MX.Tile(hp.land));
                if (jsGrappled) break;
            }
            PT("SECHECK done");
            yield return PTWait(5);
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#endif
        }

        bool jsGrappled;

        IEnumerator AimHookTest(HookPt hp, string tag)
        {
            jsGrappled = false;
            if (hp == null) { PT("SECHOOK " + tag + " none"); yield break; }
            Vector3 back = hp.land - hp.anchor; back.y = 0f;
            if (back.sqrMagnitude < 0.01f) back = Vector3.forward;
            back.Normalize();
            var starts = new[] { hp.land, hp.land + back * 2.5f + Vector3.up * 0.05f, hp.land + back * 4.0f + Vector3.up * 0.05f };
            int tries = 0;
            foreach (var st in starts)
            {
                tries++;
                player.Teleport(st);
                yield return PTWait(12);
                player.LookToward(hp.anchor, 1f);
                yield return PTWait(4);
                aimHook = null;
                yield return PTWait(2);
                PT("SECHOOK " + tag + " try" + tries + " from " + MX.Tile(player.transform.position) + " aimHook=" + (aimHook == null ? "NONE" : "ok"));
                if (aimHook == null) continue;
                Inp.autoRClick = true;
                int f0 = Time.frameCount;
                while (!player.grappling && Time.frameCount - f0 < 16) yield return null;
                Inp.autoRClick = false;
                bool started = player.grappling;
                PT("SECHOOK " + tag + " rightClickGrapple=" + started + " from " + MX.Tile(player.transform.position));
                if (!started) continue;
                float t0 = Time.time;
                while (player.grappling && Time.time - t0 < 14f) yield return null;
                yield return PTWait(30);
                PT("SECHOOK " + tag + " LANDED " + MX.Tile(player.transform.position) + " expected=" + MX.Tile(hp.land) + " in " + (Time.time - t0).ToString("0.0") + "s y=" + player.transform.position.y.ToString("0.00") + " state=" + state);
                jsGrappled = true;
                yield break;
            }
            PT("SECHOOK " + tag + " FAILED " + tries + " starts");
        }

        // ================================================================ SESSION H model/rig inspection (temporary)
        IEnumerator MxInspect(string dir)
        {
            animTest = true;
            yield return PTWait(6);
            var kinds = new[] { "omega", "teacher", "kabob", "exceller", "snicker", "x", "echo", "hush", "tick", "sudden", "aagar", "pup", "vellum" };
            foreach (var k in kinds)
            {
                var root = new GameObject("insp_" + k).transform;
                var made = MXModel.Build(k, root, 1f, null);
                var rig = root.GetComponentInChildren<OmegaRig>();
                var rends = root.GetComponentsInChildren<Renderer>();
                float h = 0f, ymax = 0f, ymin = 0f;
                if (rends.Length > 0)
                {
                    var b = rends[0].bounds; for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);
                    h = b.size.y; ymax = b.max.y; ymin = b.min.y;
                }
                var names = new List<string>();
                foreach (var tr in root.GetComponentsInChildren<Transform>())
                {
                    string n = tr.name.ToLowerInvariant();
                    if (n.Contains("head") || n.Contains("screen") || n.Contains("tv") || n.Contains("jaw") || n.Contains("eye") || n.Contains("cable") || n.Contains("hair"))
                    {
                        Vector3 lp = root.InverseTransformPoint(tr.position);
                        names.Add(tr.name + "@" + lp.y.ToString("0.00"));
                    }
                }
                string headName = "none", headY = "-";
                if (rig != null && rig.head != null) { headName = rig.head.name; headY = root.InverseTransformPoint(rig.head.position).y.ToString("0.00"); }
                var bones = new List<string>();
                foreach (var tr in root.GetComponentsInChildren<Transform>())
                {
                    if (bones.Count > 14 || tr == root) continue;
                    if (tr.GetComponent<Renderer>() != null) continue;
                    bones.Add(tr.name);
                }
                PT("MXINSPECT " + k + " h=" + h.ToString("0.00") + " ytop=" + ymax.ToString("0.00") + " rig=" + (rig != null) + " head=" + headName + "@" + headY + " jaw=" + (rig != null && rig.HasJaw) + " rends=" + rends.Length);
                PT("MXINSPECT " + k + " parts: " + string.Join(", ", names.ToArray()));
                PT("MXINSPECT " + k + " bones: " + string.Join(", ", bones.ToArray()));
                Object.Destroy(root.gameObject);
                yield return null;
            }
            Debug.Log("MXTOUR mxinspect done");
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#endif
            yield break;
        }
    }
}
