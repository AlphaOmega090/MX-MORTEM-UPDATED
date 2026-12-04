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
            PT("opening cutscene skipped by QF5 (the VHS intro plays instead): " + (MXData.Story["CUTSCENES"] != null));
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
                    // the utility pack: fit the module this step is about before playing it
                    if (ViewModel.I != null)
                    {
                        string txt = J.GS(st, "text").ToLowerInvariant();
                        var want = ViewModel.Tool.Magnet;
                        if (txt.Contains("hook") || txt.Contains("grapple") || txt.Contains("swing")) want = ViewModel.Tool.Grapple;
                        else if (txt.Contains("laser") || txt.Contains("stun")) want = ViewModel.Tool.Laser;
                        ViewModel.I.SelectNow(want);
                    }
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
                if (state == "credits") { PT("reached THE END screen after part " + (part + 1)); yield return PTShot(dir, "the_end"); break; }
                PT("finished part " + (part + 1) + " -> now part " + (chapter + 1) + " state=" + state + " moved " + Vector3.Distance(before, player.transform.position).ToString("0.0") + "m (lift=" + J.Has(J.D(MXData.Chapters[was]), "lift") + ")");
            }
            animTest = false;
            PT("DONE deaths-blocked, total screenshots " + ptShot);
        }

        IEnumerator PTEnding(string dir)
        {
            // THE ENDING: through the secret door, then the autopilot plays it like a player would
            if (ViewModel.I != null) ViewModel.I.SelectNow(ViewModel.Tool.Magnet);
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
                if (state == "credits") { PT("reached THE END after the real ending, " + (Time.time - t0).ToString("0") + "s"); yield return PTWait(30); yield return PTShot(dir, "the_end"); break; }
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


    }
}
