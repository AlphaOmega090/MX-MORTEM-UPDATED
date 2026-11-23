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

        IEnumerator Tour()
        {
            PlayerPrefs.SetInt("mx_tour", 0); PlayerPrefs.Save();
            string only = PlayerPrefs.GetString("mx_tour_only", "");
            int part = 0;
            if (only.Contains("|")) { int.TryParse(only.Split('|')[1], out part); only = only.Split('|')[0]; }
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
            if (only == "scare")
            {
                // every MX kills you in turn; film the fight from your own eyes at each beat
                string sdir = System.IO.Path.Combine(Application.dataPath, "../Omega3D/tour");
                StartChapter(part > 0 ? part : 1, false); for (int i = 0; i < 6; i++) yield return null;
                foreach (var e in enemies) if (e != null) e.gameObject.SetActive(false);
                animTest = false;
                var srt = new RenderTexture(1280, 720, 24);
                var stex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
                foreach (var k in new[] { "omega", "teacher", "kabob", "exceller", "snicker", "x", "echo", "hush", "tick", "sudden", "aagar", "pup" })
                {
                    state = "play";
                    Inp.autoClick = k == "omega" || k == "kabob";   // mash the mouse for these two: proves your punches work
                    Die(k, null);
                    float[] at = { 0.12f, 0.45f, 0.75f, 1.02f, sKnock - 0.1f, sKnock + 0.25f, sKnock + 0.9f, SCARE_LEN - 0.4f };
                    Debug.Log("SCARE " + k + " state=" + state + " len=" + SCARE_LEN + " knock=" + sKnock);
                    int shot = 0;
                    while (deadT < SCARE_LEN + 0.05f && state == "dead")
                    {
                        yield return null;
                        if (shot < at.Length && deadT >= at[shot])
                        {
                            player.cam.targetTexture = srt; player.cam.Render(); RenderTexture.active = srt;
                            stex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); stex.Apply(); RenderTexture.active = null; player.cam.targetTexture = null;
                            System.IO.File.WriteAllBytes(System.IO.Path.Combine(sdir, "scare_" + k + "_" + shot + ".jpg"), stex.EncodeToJPG(70));
                            shot++;
                            // one full-screen grab per MX (includes the blood / claw overlays drawn on top)
                            if (shot == 7) ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(sdir, "scareui_" + k + ".png"));
                        }
                    }
                    Debug.Log("SCARE " + k + " done shots=" + shot + " punches=" + sPunches.Count + " scareGone=" + (scare == null));
                    Inp.autoClick = false;
                    if (scare != null) { StruggleEnd(); Destroy(scare); scare = null; }
                    state = "play";
                    for (int i = 0; i < 5; i++) yield return null;
                }
                Debug.Log("MXTOUR done 0");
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
            foreach (var e in enemies) if (e != null) e.gameObject.SetActive(false);
            player.cc.enabled = false;
            string dir = System.IO.Path.Combine(Application.dataPath, "../Omega3D/tour");
            System.IO.Directory.CreateDirectory(dir);
            var camGo = new GameObject("TourCam");
            var cam = camGo.AddComponent<Camera>();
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
            shots.Add(new[] { "x_seats_close", "61", "42.5", "1.6", "57", "40", "0.6" });
            shots.Add(new[] { "x_gen_hall", "67", "75.5", "1.7", "67", "73", "0.6" });
            shots.Add(new[] { "x_gen_close", "67", "74.7", "1.4", "67", "73", "0.5" });
            shots.Add(new[] { "x_seat_front", "63", "45.5", "1.4", "58", "45.5", "0.6" });
            shots.Add(new[] { "x_curtain", "66", "38", "2.5", "74", "38", "3" });
            shots.Add(new[] { "x_fusebox", "17", "22", "1.6", "17", "20", "1.2" });
            shots.Add(new[] { "x_theater_stage", "70", "37.5", "4.5", "56", "45", "1.2" });
            shots.Add(new[] { "x_lobby_from_hall", "39.5", "31.5", "2.4", "39.5", "22", "2.5" });
            shots.Add(new[] { "x_entrance", "39.5", "57.5", "2.2", "39.5", "52", "2" });
            shots.Add(new[] { "x_lobby_gift", "39", "27.5", "2.4", "33", "32", "1.2" });
            shots.Add(new[] { "x_hall_omega", "38.5", "48.5", "2.2", "38.5", "43", "3" });
            shots.Add(new[] { "x_hall_statues", "30", "38", "2.6", "40", "45", "1.6" });
            shots.Add(new[] { "x_statue_close", "36", "42.5", "1.6", "36", "40", "1.4" });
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
            foreach (var s in shots)
            {
                if (only.Trim() != "" && !System.Array.Exists(only.Split(new[] { '\n', ',', '\r' }, System.StringSplitOptions.RemoveEmptyEntries), o => s[0].StartsWith(o.Trim()))) continue;
                var p = MX.W(new Vector2(float.Parse(s[1]), float.Parse(s[2])), float.Parse(s[3]));
                var l = MX.W(new Vector2(float.Parse(s[4]), float.Parse(s[5])), float.Parse(s[6]));
                player.transform.position = new Vector3(p.x, 0.1f, p.z);
                for (int i = 0; i < 12; i++) yield return null;   // let lamps, tint and fog settle around the new spot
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
