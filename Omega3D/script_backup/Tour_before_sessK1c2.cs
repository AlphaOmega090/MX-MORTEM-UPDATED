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
                // SESSION K1: the theater stage after curtain_up - is the memory board there, lit and signed?
                string sdir = System.IO.Path.Combine(Application.dataPath, "../Omega3D/tour");
                System.IO.Directory.CreateDirectory(sdir);
                StartChapter(0, false);
                for (int i = 0; i < 10; i++) yield return null;
                if (state == "cinema") EndCinema();
                state = "play"; animTest = true;
                foreach (var e in enemies) if (e != null) e.gameObject.SetActive(false);
                SetFlag("theater_gen"); SetFlag("curtain_up");
                for (int i = 0; i < 150; i++) yield return null;
                level.blackout = false; level.RelightNow();
                GameObject board = null;
                foreach (var go in Object.FindObjectsByType<GameObject>(FindObjectsSortMode.None))
                    if (go.name == "stage_board") { board = go; break; }
                if (board == null)
                {
                    foreach (var go in Object.FindObjectsByType<GameObject>(FindObjectsSortMode.None))
                        if (go.name.ToLowerInvariant().Contains("simon") || go.name.ToLowerInvariant().Contains("stage_board")) { board = go; break; }
                }
                Vector3 bp = MX.W(new Vector2Int(74, 42), 6.8f);
                int nren = 0;
                if (board != null)
                {
                    var bb = new Bounds(board.transform.position, Vector3.one * 0.1f);
                    foreach (var r in board.GetComponentsInChildren<Renderer>(true)) { bb.Encapsulate(r.bounds); nren++; }
                    bp = bb.center;
                    Debug.Log("MXTOUR board found=" + board.name + " at=" + board.transform.position.ToString("F1") + " bb=" + bb.center.ToString("F1") + "/" + bb.size.ToString("F1") + " rend=" + nren + " active=" + board.activeInHierarchy);
                }
                else Debug.Log("MXTOUR board NOT FOUND, guessing " + bp.ToString("F1"));
                Vector3 face = level.FaceVec(new Vector2Int(74, 42)); if (face.sqrMagnitude < 0.01f) face = Vector3.back;
                player.Teleport(new Vector3(bp.x + face.x * 6.5f, bp.y - 1.1f, bp.z + face.z * 6.5f));
                player.Face(-face);
                yield return PTWait(14);
                player.SnapLook(bp);
                yield return PTWait(10);
                yield return PTShot(sdir, "k1_board_far");
                player.Teleport(new Vector3(bp.x + face.x * 3.2f, bp.y - 1.0f, bp.z + face.z * 3.2f));
                player.Face(-face);
                yield return PTWait(8);
                player.SnapLook(bp);
                yield return PTWait(8);
                yield return PTShot(sdir, "k1_board_near");
                Debug.Log("MXTOUR board done");
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
#endif
                yield break;
            }
            if (only.StartsWith("floors") && !only.StartsWith("floors2"))
            {
                // two floors: stand on the Production mezzanine and let MXs chase you up the stairs
                string fdir = System.IO.Path.Combine(Application.dataPath, "../Omega3D/tour");
                StartChapter(part > 0 ? part : 3, false); for (int i = 0; i < 6; i++) yield return null;
                state = "play";
                var keep = new List<Enemy>();
                foreach (var e in enemies) if (e != null) { if ((e.kind == "omega" || e.kind == "kabob" || e.kind == "teacher") && keep.Count < 3 && !keep.Exists(k => k.kind == e.kind)) keep.Add(e); else e.gameObject.SetActive(false); }
                enemies.Clear(); enemies.AddRange(keep);
                Vector3 up = MX.W(new Vector2Int(38, 17), level.FloorY(new Vector2Int(38, 17), 1) + 0.05f);
                player.Teleport(up);
                Vector2Int[] starts = { new Vector2Int(38, 17), new Vector2Int(30, 27), new Vector2Int(50, 28) };
                for (int i = 0; i < keep.Count; i++)
                {
                    var e = keep[i]; if (e.sleeping) e.Wake(false);
                    e.transform.position = MX.W(starts[i % starts.Length]); e.grace = 0f;
                }
                foreach (var st in level.stairs) Debug.Log("FLOORS stair bottom=" + st.bottom + " walk0=" + level.Walk(st.bottom, 0) + " dyn=" + level.dynBlock[st.bottom.x, st.bottom.y] + " top=" + st.top + " walk1=" + level.Walk(st.top, 1) + " deck=" + st.deck);
                var tp = Pathfinder.Find(new Vector2Int(30, 27), 0, new Vector2Int(38, 17), 1);
                Debug.Log("FLOORS testpath " + tp.Count + " : " + string.Join(" ", tp.ConvertAll(q => q.ToString()).ToArray()));
                var tp0 = Pathfinder.Find(new Vector2Int(30, 27), 0, new Vector2Int(22, 18), 0);
                Debug.Log("FLOORS testpath0 " + tp0.Count);
                var cgo = new GameObject("FloorCam"); var fc = cgo.AddComponent<Camera>(); fc.fieldOfView = 60f; fc.cullingMask &= ~(1 << ViewModel.LAYER);
                var frt = new RenderTexture(1280, 720, 24); var ftex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
                float t = 0f, nextLog = 0f, nextShot = 0f; int shot = 0;
                bool underTest = true;
                while (t < 40f && state == "play")
                {
                    float dt = Time.deltaTime; t += dt;
                    if (t > 4f) underTest = false;
                    foreach (var e in keep)
                    {
                        if (e == null) continue;
                        if (underTest && e.kind == "omega") { e.transform.position = MX.W(new Vector2Int(38, 17)); e.state = "linger"; continue; }   // right under you: must not grab through the floor
                        e.state = "chase"; e.target = player.transform.position; e.lost = Mathf.Max(e.lost, 3f);
                    }
                    if (t >= nextLog)
                    {
                        nextLog = t + 0.5f;
                        foreach (var e in keep) if (e != null) Debug.Log("FLOORS t=" + t.ToString("0.0") + " " + e.kind + " floor=" + level.FloorAt(e.transform.position) + " pos=" + e.transform.position.ToString("F1") + " tile=" + MX.Tile(e.transform.position) + " dist=" + e.Dist().ToString("0.0") + " state=" + e.state + " path=" + e.PathInfo + " dormant=" + MXsDormant + " inList=" + enemies.Contains(e));
                        Debug.Log("FLOORS t=" + t.ToString("0.0") + " player floor=" + level.FloorAt(player.transform.position) + " pos=" + player.transform.position.ToString("F1") + " game=" + state);
                    }
                    if (t >= nextShot)
                    {
                        nextShot = t + 2.5f;
                        cgo.transform.position = MX.W(new Vector2(31f, 27f), 7.5f);
                        cgo.transform.rotation = Quaternion.LookRotation(MX.W(new Vector2(30f, 18f), 4f) - cgo.transform.position);
                        fc.targetTexture = frt; fc.Render(); RenderTexture.active = frt;
                        ftex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); ftex.Apply(); RenderTexture.active = null; fc.targetTexture = null;
                        System.IO.File.WriteAllBytes(System.IO.Path.Combine(fdir, "floors_" + (shot++).ToString("00") + ".jpg"), ftex.EncodeToJPG(80));
                    }
                    yield return null;
                }
                Debug.Log("FLOORS end t=" + t.ToString("0.0") + " game=" + state + " deathBy=" + deathKind);
                Debug.Log("MXTOUR done 0");
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
#endif
                yield break;
            }
            if (only.StartsWith("doors"))
            {
                // PART 1: the Theater's red-keycard openings must stay shut without the card and open with it
                animTest = true;
                StartChapter(0, false); for (int i = 0; i < 8; i++) yield return null;
                state = "play";
                var chD1 = J.D(MXData.Chapters[0]);
                var tdoors = new List<Dictionary<string, object>>();
                foreach (var o in J.L(chD1["doors"])) { var dd = J.D(o); if (J.GS(dd, "card") == "red") tdoors.Add(dd); }
                Debug.Log("DOORS part1 redCardDoors=" + tdoors.Count + " cardsHeld=[" + string.Join(",", cards.ToArray()) + "]");
                foreach (var dd in tdoors)
                {
                    string id = J.GS(dd, "id");
                    var t0 = J.T(J.L(dd["tiles"])[0]);
                    var st1 = t0;
                    foreach (var dv in new[] { Vector2Int.down, Vector2Int.up, Vector2Int.left, Vector2Int.right })
                        if (level.Walkable(t0 + dv) && !level.IsProp(t0 + dv)) { st1 = t0 + dv; break; }
                    bool lockedStart = level.dynBlock[t0.x, t0.y];
                    player.Teleport(MX.W(st1, 0.05f));
                    for (int i = 0; i < 3; i++) yield return null;
                    Inp.autoE = true; for (int i = 0; i < 14; i++) yield return null; Inp.autoE = false;
                    for (int i = 0; i < 4; i++) yield return null;
                    Debug.Log("DOORS part1 NO-CARD door=" + id + " stand=" + st1 + " lockedAtStart=" + lockedStart + " lockedAfter=" + level.dynBlock[t0.x, t0.y] + " flag=" + Flag("door_" + id));
                }
                var card1 = items.Find(x => x.type == "card_red" && !x.taken);
                if (card1 != null) TakeItem(card1);
                for (int i = 0; i < 3; i++) yield return null;
                Debug.Log("DOORS part1 pickedCard=" + (card1 != null) + " cardsHeld=[" + string.Join(",", cards.ToArray()) + "] flagCardRed=" + Flag("card_red"));
                foreach (var dd in tdoors)
                {
                    string id = J.GS(dd, "id");
                    var t0 = J.T(J.L(dd["tiles"])[0]);
                    var st1 = t0;
                    foreach (var dv in new[] { Vector2Int.down, Vector2Int.up, Vector2Int.left, Vector2Int.right })
                        if (level.Walkable(t0 + dv) && !level.IsProp(t0 + dv)) { st1 = t0 + dv; break; }
                    player.Teleport(MX.W(st1, 0.05f));
                    for (int i = 0; i < 3; i++) yield return null;
                    var atT = MX.Tile(player.transform.position);
                    var nd = NearDoor(); var np = NearestPuzzle(); var lkd = LookDoor();
                    Debug.Log("DOORS part1 WITH-CARD pre door=" + id + " stand=" + st1 + " playerAt=" + atT + " nearDoor=" + (nd == null ? "-" : J.GS(nd.d, "id")) + " nearestPuzzle=" + (np == null ? "-" : np.id) + " lookDoorTile=" + (lkd == null ? "-" : lkd.tile.ToString()) + " prompt='" + PromptText() + "'");
                    Inp.autoE = true; for (int i = 0; i < 20; i++) yield return null; Inp.autoE = false;
                    for (int i = 0; i < 5; i++) yield return null;
                    Debug.Log("DOORS part1 WITH-CARD door=" + id + " lockedAfter=" + level.dynBlock[t0.x, t0.y] + " flag=" + Flag("door_" + id) + " say='" + (msg == null ? "" : msg) + "'");
                }
                var gen = puzzles.Find(x => x.id == "theater_gen");
                var genPath = gen == null ? null : Pathfinder.Find(MX.Tile(player.transform.position), 0, gen.tile, 0);
                Debug.Log("DOORS part1 AFTER-ALL genTile=" + (gen == null ? "-" : gen.tile.ToString()) + " playerTile=" + MX.Tile(player.transform.position) + " pathToGen=" + (genPath == null ? -1 : genPath.Count));
                // PART 2: the backstage (mask) route must still be open now that the part-1 doorways are real doors
                StartChapter(1, false); for (int i = 0; i < 8; i++) yield return null;
                state = "play";
                var back = new Vector2Int(76, 38);
                var st2 = Pathfinder.NearestWalkable(MX.Tile(player.transform.position));
                var path2 = Pathfinder.Find(st2, 0, back, 0);
                var shut = new List<string>();
                foreach (var t in new[] { new Vector2Int(62, 50), new Vector2Int(63, 50), new Vector2Int(64, 50), new Vector2Int(62, 35), new Vector2Int(63, 35), new Vector2Int(64, 35), new Vector2Int(52, 42) })
                    if (level.InB(t) && level.dynBlock[t.x, t.y]) shut.Add(t.ToString());
                var mask = items.Find(x => x.type == "mask" && !x.taken);
                Debug.Log("DOORS part2 start=" + st2 + " pathToBackstage=" + path2.Count + " blockedTiles=[" + string.Join(",", shut.ToArray()) + "] maskItem=" + (mask != null));
                player.Teleport(MX.W(back, 0.05f));
                for (int i = 0; i < 4; i++) yield return null;
                Debug.Log("DOORS part2 walkedIn tile=" + MX.Tile(player.transform.position) + " maskWithin4m=" + items.Exists(x => x.type == "mask" && !x.taken && MX.Flat(x.pos, player.transform.position) < 4f) + " game=" + state);
                Debug.Log("MXTOUR done 0");
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
#endif
                yield break;
            }
            if (only.StartsWith("audit"))
            {
                // can any locked door be got past without opening it? flood the player's walkable world
                // (ground + decks + stairs + vents + grapple hooks) with every door left as the chapter starts
                StartChapter(part, false); for (int i = 0; i < 8; i++) yield return null;
                var chA = J.D(MXData.Chapters[part]);
                int W = level.W, H = level.H, WH = W * H;
                bool[] ok0 = new bool[WH], ok1 = new bool[WH];
                for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
                {
                    var t = new Vector2Int(x, y); int k = y * W + x;
                    ok0[k] = level.Walkable(t) || level.IsVent(t);   // the player can crawl vents, the MXs cannot
                    ok1[k] = level.OnDeck(t) && !level.IsWall(t);
                }
                int[] comp = new int[WH * 2]; for (int i = 0; i < comp.Length; i++) comp[i] = -1;
                int[] OX = { 1, -1, 0, 0, 1, 1, -1, -1 }, OY = { 0, 0, 1, -1, 1, -1, 1, -1 };
                var bq = new Queue<int>(); int nc = 0;
                for (int s = 0; s < WH * 2; s++)
                {
                    int sf0 = s / WH, si0 = s % WH;
                    if (comp[s] >= 0 || (sf0 == 0 ? !ok0[si0] : !ok1[si0])) continue;
                    comp[s] = nc; bq.Clear(); bq.Enqueue(s);
                    while (bq.Count > 0)
                    {
                        int c = bq.Dequeue(), cf = c / WH, ci = c % WH, cx = ci % W, cy = ci / W;
                        var node = new Vector2Int(cx, cy);
                        for (int d = 0; d < 8; d++)
                        {
                            var nt = new Vector2Int(cx + OX[d], cy + OY[d]);
                            if (!level.InB(nt)) continue;
                            int ni = nt.y * W + nt.x;
                            if (cf == 0 ? !ok0[ni] : !ok1[ni]) continue;
                            // same corner rule as the MX pathfinder: no squeezing past a closed door diagonally
                            if (d >= 4)
                            {
                                var a1 = new Vector2Int(cx + OX[d], cy); var a2 = new Vector2Int(cx, cy + OY[d]);
                                if (!level.InB(a1) || !level.InB(a2)) continue;
                                if (cf == 0 ? (!ok0[a1.y * W + a1.x] || !ok0[a2.y * W + a2.x]) : (!ok1[a1.y * W + a1.x] || !ok1[a2.y * W + a2.x])) continue;
                            }
                            int nn = cf * WH + ni;
                            if (comp[nn] < 0) { comp[nn] = nc; bq.Enqueue(nn); }
                        }
                        foreach (var st in level.stairs)
                        {
                            int bi = st.bottom.y * W + st.bottom.x, ti = st.top.y * W + st.top.x;
                            int b0 = bi, t1 = WH + ti;
                            if (b0 == c && comp[t1] < 0 && ok1[ti]) { comp[t1] = nc; bq.Enqueue(t1); }
                            if (t1 == c && comp[b0] < 0 && ok0[bi]) { comp[b0] = nc; bq.Enqueue(b0); }
                        }
                        foreach (var hp in hookPts)
                        {
                            var at = MX.Tile(hp.anchor); var lt = MX.Tile(hp.land);
                            if (!level.InB(at) || !level.InB(lt)) continue;
                            int ai = at.y * W + at.x, li = lt.y * W + lt.x;
                            int from = ai, to = level.FloorAt(hp.land) == 1 ? WH + li : li;
                            if (from == c && comp[to] < 0 && ok0[ai]) { comp[to] = nc; bq.Enqueue(to); }
                        }
                    }
                    nc++;
                }
                foreach (var st in level.stairs)
                {
                    int bi = st.bottom.y * W + st.bottom.x, ti = st.top.y * W + st.top.x;
                    Debug.Log("AUDIT stair deck=" + st.deck + " bottom=" + st.bottom + " okGround=" + ok0[bi] + " dyn=" + level.dynBlock[st.bottom.x, st.bottom.y] + " comp=" + comp[bi] + " top=" + st.top + " okDeck=" + ok1[ti] + " comp=" + comp[WH + ti]);
                }
                var st0 = Pathfinder.NearestWalkable(J.T(chA["start"]));
                int spawnC = comp[st0.y * W + st0.x];
                Debug.Log("AUDIT " + chA["name"] + " components=" + nc + " spawn=" + st0 + " spawnComp=" + spawnC);
                foreach (var o in J.L(chA["doors"]))
                {
                    var dd = J.D(o); var tl = J.L(dd["tiles"]);
                    bool locked = false; foreach (var t0 in tl) { var tt = J.T(t0); if (level.dynBlock[tt.x, tt.y]) locked = true; }
                    var cs = new HashSet<int>();
                    foreach (var t0 in tl)
                    {
                        var tt = J.T(t0);
                        for (int d = 0; d < 8; d++)
                        {
                            var nt = new Vector2Int(tt.x + OX[d], tt.y + OY[d]); if (!level.InB(nt)) continue;
                            int ni = nt.y * W + nt.x;
                            if (ok0[ni] && comp[ni] >= 0) cs.Add(comp[ni]);
                            if (ok1[ni] && comp[WH + ni] >= 0) cs.Add(comp[WH + ni]);
                        }
                    }
                    string verdict = !locked ? "OPEN-AT-START" : cs.Count >= 2 ? "SEALED" : cs.Count == 1 ? "BYPASS: walk around it" : "NO-GATE";
                    Debug.Log("AUDIT door=" + J.GS(dd, "id") + " locked=" + locked + " tiles=" + tl.Count + " sides=" + cs.Count + " verdict=" + verdict);
                }
                foreach (var o in J.L(chA["puzzles"]))
                {
                    var pd = J.D(o); if (!J.Has(pd, "tile")) continue;
                    var pt = J.T(pd["tile"]); if (!level.InB(pt)) continue;
                    bool up = level.OnDeck(pt) && J.Has(pd, "y");
                    int ci = up ? WH + pt.y * W + pt.x : pt.y * W + pt.x;
                    Debug.Log("AUDIT puzzle=" + J.GS(pd, "id") + " tile=" + pt + " up=" + up + " comp=" + comp[ci] + " fromSpawn=" + (comp[ci] == spawnC));
                }
                if (J.Has(chA, "exit")) { var ex = Pathfinder.NearestWalkable(J.T(chA["exit"])); Debug.Log("AUDIT exit=" + ex + " comp=" + comp[ex.y * W + ex.x] + " fromSpawn=" + (comp[ex.y * W + ex.x] == spawnC)); }
                Debug.Log("MXTOUR done 0");
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
#endif
                yield break;
            }
            if (only.StartsWith("ground"))
            {
                // parts 1-3: on the ground floor the MXs must still walk to you from across the room
                animTest = true;
                int gFirst = part > 0 ? part - 1 : 0, gLast = part > 0 ? part : 3;
                for (int pi = gFirst; pi < gLast; pi++)
                {
                    StartChapter(pi, false); for (int i = 0; i < 8; i++) yield return null;
                    state = "play"; chaseMode = true;   // part 1 keeps the MXs switched off until the memory game, so put them in chase mode
                    var keep = new List<Enemy>(); var seen = new HashSet<string>();
                    foreach (var e in enemies) if (e != null) { if (e.kind != "pup" && keep.Count < 3 && seen.Add(e.kind)) keep.Add(e); else e.gameObject.SetActive(false); }
                    enemies.Clear(); enemies.AddRange(keep);
                    foreach (var e in keep) { if (e.sleeping) e.Wake(false); e.grace = 0f; }
                    if (keep.Count == 0) { Debug.Log("GROUND p" + (pi + 1) + " no MXs in chapter"); continue; }
                    var steps = J.L(J.Get(J.D(MXData.Chapters[pi]), "steps"));
                    int tried = 0;
                    foreach (var so in steps)
                    {
                        if (tried >= 3) break;
                        var sd = J.D(so); if (!J.Has(sd, "at")) continue;
                        var spot = Pathfinder.NearestWalkable(J.T(sd["at"]));
                        if (level.OnDeck(spot)) continue;
                        tried++;
                        state = "play"; player.Teleport(MX.W(spot, 0.05f));
                        foreach (var e in keep)
                        {
                            Vector2Int best = spot; bool got = false;
                            for (int r = 9; r <= 15 && !got; r++)
                                for (int dy = -r; dy <= r && !got; dy++) for (int dx = -r; dx <= r && !got; dx++)
                                {
                                    if (Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dy)) != r) continue;
                                    var c2 = new Vector2Int(spot.x + dx, spot.y + dy);
                                    if (!level.InB(c2) || !level.Walkable(c2) || level.OnDeck(c2)) continue;
                                    if (Pathfinder.Find(c2, 0, spot, 0, 900).Count == 0) continue;
                                    best = c2; got = true;
                                }
                            if (!got) continue;
                            e.transform.position = MX.W(best); e.grace = 0f; e.state = "chase"; e.target = player.transform.position; e.lost = 6f;
                        }
                        float minD = 999f, t = 0f, nextL = 0f; bool jam = false;
                        var lastP = keep[0].transform.position;
                        while (t < 11f && state == "play")
                        {
                            float dt = Time.deltaTime; t += dt;
                            foreach (var e in keep) { if (e == null) continue; e.state = "chase"; e.target = player.transform.position; e.lost = Mathf.Max(e.lost, 6f); minD = Mathf.Min(minD, e.Dist()); }
                            if (t >= nextL)
                            {
                                nextL = t + 2.5f;
                                if (keep[0] != null)
                                {
                                    if (t > 3f && Vector3.Distance(keep[0].transform.position, lastP) < 0.6f && minD > 4f) jam = true;   // stood still a whole tick while still far off
                                    lastP = keep[0].transform.position;
                                }
                                var sb = new System.Text.StringBuilder();
                                foreach (var e in keep) if (e != null) sb.Append(" " + e.kind + "@" + MX.Tile(e.transform.position) + "/" + e.Dist().ToString("0.0"));
                                Debug.Log("GROUND p" + (pi + 1) + " spot=" + spot + " t=" + t.ToString("0.0") + " min=" + minD.ToString("0.0") + " dormant=" + MXsDormant + " sle=" + keep[0].sleeping + sb);
                            }
                            yield return null;
                        }
                        Debug.Log("GROUND p" + (pi + 1) + " spot=" + spot + " RESULT min=" + minD.ToString("0.0") + " jam=" + jam + " game=" + state);
                    }
                }
                Debug.Log("MXTOUR done 0");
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
                var jssheet = new Texture2D(1920, 360, TextureFormat.RGB24, false);
                foreach (var k in new[] { "omega", "teacher", "kabob", "exceller", "snicker", "x", "echo", "hush", "tick", "sudden", "aagar", "pup", "vellum" })
                {
                    state = "play";
                    Die(k, null);
                    if (js == null) { PT("SCARE " + k + " NO JUMPSCARE"); state = "play"; continue; }
                    var sq = js.seq;
                    float[] want = { sq.beats[0] + 0.04f, sq.beats[1] + 0.07f, sq.beats[2] + 0.02f };
                    string[] tag = { "anticipation", "lunge", "confrontation" };
                    PT("SCARE " + k + " len=" + js.Length.ToString("0.00") + " rig=" + js.usedRig + " face=" + js.faceName + " bones=" + js.seq.bones.Length + " beats=" + sq.beats[0].ToString("0.00") + "/" + sq.beats[1].ToString("0.00") + "/" + sq.beats[2].ToString("0.00") + "/" + sq.beats[3].ToString("0.00"));
                    int shot = 0;
                    while (shot < 3 && deadT < SCARE_LEN + 0.05f && state == "dead")
                    {
                        yield return null;
                        if (deadT < want[shot]) continue;
                        player.cam.targetTexture = jsrt; player.cam.Render(); RenderTexture.active = jsrt;
                        jspx.ReadPixels(new Rect(0, 0, 640, 360), 0, 0); jspx.Apply(); RenderTexture.active = null; player.cam.targetTexture = null;
                        jssheet.SetPixels(shot * 640, 0, 640, 360, jspx.GetPixels());
                        PT("SCARE " + k + " shot" + shot + " " + tag[shot] + " t=" + deadT.ToString("0.00"));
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
                // first person, head down: the two hands and the module as the player sees them
                player.SnapLook(player.cam.transform.position + Vector3.down * 3.2f + player.transform.forward * 2.4f);
                yield return PTWait(12);
                level.blackout = true; level.RelightNow();
                yield return PTWait(3); yield return PTShot(hdir, "hands_1_fp");
                if (ViewModel.I != null) ViewModel.I.SelectNow(ViewModel.Tool.Magnet);
                yield return PTWait(8);
                yield return PTShot(hdir, "hands_2_fp_magnet");
                // a close look from the side at the right hand alone
                var hgo = new GameObject("HandCam");
                var hc = hgo.AddComponent<Camera>();
                hc.fieldOfView = 40f;
                hc.clearFlags = CameraClearFlags.SolidColor; hc.backgroundColor = Color.black;
                EnablePost(hc);
                Vector3 hp = PlayerBody.I != null && PlayerBody.I.HandR != null ? PlayerBody.I.HandR.position
                            : player.cam.transform.position + player.cam.transform.forward * 0.4f;
                hgo.transform.position = hp - player.transform.right * 0.55f - player.transform.forward * 0.30f + Vector3.up * 0.16f;
                hgo.transform.LookAt(hp);
                player.cam.enabled = false;
                yield return null; yield return null;
                yield return PTShot(hdir, "hands_3_side");
                player.cam.enabled = true;
                Object.Destroy(hgo);
                yield return PTWait(4);
                animTest = false;
                Debug.Log("MXTOUR hands done");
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
