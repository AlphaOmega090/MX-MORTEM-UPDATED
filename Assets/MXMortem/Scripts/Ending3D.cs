// MX Mortem - the one ending (Part 3, after the sprinkler valves):
//   secret door -> Allas's tube -> she tricks you into opening it and calls Omega -> Omega bursts out of the wall ->
//   Kabob tackles him (and we never see what happens) -> a Huggy-sized vent chase -> the Daycare ->
//   the MX Express station: shut + barricade the door, start the ride, get in -> Omega breaks in and chases the ride ->
//   a Seek-style corridor chase (eyes on the walls, obstacles, follow the blue light) -> magnet the cracked ceiling down
//   on Omega -> the freight lift goes down... and Omega's ending: he grabs the lift, you laser him, it falls. Black.
// Everything is one set built off the map, so every beat plays out the same way every time.
using System.Collections.Generic;
using UnityEngine;

namespace MXMortem
{
    public partial class Game
    {
        bool ending;                 // the ending runs inside the "finale" state
        public int endStage;         // restart point after a death: 0 lab, 1 vent, 2 daycare, 3 corridor
        Transform eRoof; Light eFallGlow;
        readonly System.Collections.Generic.List<Transform> eCables = new System.Collections.Generic.List<Transform>();
        Transform eRoot, eOmega, eKabob, eAllas, eTube, eCart, eCage, eGate, eCover, eRubble, eOmegaHead;
        OmegaRig eRig, eKRig;
        MXM2Body eOmegaBod;      // SESSION QF2: the Mixamo body the ending's Omega is seen in
        MXM2Body eKabobBod;      // SESSION QF11: Kabob fights with a real Mixamo body too
        MXVentExit eOmegaVent;   // the climb-up / stand-up / roar he leaves the vent with
        string eOmegaClip = "";  // the clip currently on that body
        readonly Vector3 EO = new Vector3(-700f, -120f, 0f);
        string ePhase = "";
        float eT, eHold, eBangT, eRideS, eRideV, eOmS, eRoarT;
        bool eDoorShut, eDoorBroken, eRideOn, eRoared, eCollapsed, eInCage, eKabobGone;
        float eLaneX;                // the lane with the blue light
        Transform eDoorL, eDoorR, ePlanks;
        readonly List<Vector3> eP = new List<Vector3>();
        readonly List<float> eCum = new List<float>();
        readonly List<Light> eLabLights = new List<Light>(), eFlick = new List<Light>();
        readonly List<Transform> eDebris = new List<Transform>();
        readonly List<Vector3> eDebrisV = new List<Vector3>();
        readonly Queue<string[]> eLines = new Queue<string[]>();
        float eLineT;
        float sVentIn, sVentOut, sDoor, sCart0, sCartEnd, sSeek;

        Vector3 EW(float x, float y, float z) { return EO + new Vector3(x, y, z); }
        Vector3 ELocal(Vector3 w) { return w - EO; }

        // ---------------------------------------------------------------- start / restart
        void StartEnding(int stage)
        {
            if (stage == 0)
            {
                SetFlag("ending_ready");
                checkpoint = SaveCheckpoint();
            }
            endStage = stage;
            if (eRoot != null) Destroy(eRoot.gameObject);
            if (fin != null) { Destroy(fin.gameObject); fin = null; }
            ending = true;
            chaseMode = false;
            state = "finale";
            // if a cutscene left the eye on the floor, the whole ending would play from the origin
            if (player.cam.transform.parent == null)
            {
                player.cam.transform.SetParent(player.transform, false);
                player.cam.transform.localPosition = new Vector3(0f, 1.6f, 0f);
                player.cam.transform.localRotation = Quaternion.identity;
            }
            ui = "";
            player.battery = 100f; player.stamina = 100f; player.maskOn = false; player.flashOn = true; player.hidden = false;
            player.lockMove = false; player.noLaser = true; player.laserCd = 0f;
            eLaneX = Random.value < 0.5f ? 21.5f : 26.5f;
            BuildEndPath();
            BuildEndingSet();
            eLines.Clear(); eLineT = 0f; subT = 0f; msgT = 0f;
            eDoorShut = eDoorBroken = eRideOn = eRoared = eCollapsed = eInCage = false;
            eKabobGone = stage > 0;
            eHold = eBangT = eRoarT = 0f; eT = 0f; phaseT = 0f;
            eRideS = sCart0; eRideV = 0f; eNearCd = 0f;
            zipped = grabbed = false; cageV = 0f; hangY = -3.7f; omegaVy = 0f; fallV = 0f; camPitch = 0f; camRoll = 0f;
            fadeA = 1f; finPrompt = "";
            switch (stage)
            {
                case 0:
                    player.Teleport(EW(0, 0.05f, 2.5f)); player.Face(Vector3.forward);
                    eOmega.gameObject.SetActive(false);
                    EPhase("intro");
                    Say("A hidden room behind the fountain... and someone in a tube.", 3.5f);
                    break;
                case 1:
                    LabDark();
                    player.Teleport(EW(-4f, 0.05f, 17.5f)); player.Face(Vector3.forward);
                    eOmS = Mathf.Max(0f, sVentIn - 9f);
                    EPhase("chase");
                    finPrompt = "RUN! Through the vent!";
                    break;
                case 2:
                    LabDark();
                    player.Teleport(EW(10f, 0.05f, 68f)); player.Face(Vector3.forward);
                    eOmS = Project(new Vector3(10, 0, 68)) - 13f;
                    EPhase("chase");
                    finPrompt = "Get to the MX Express ride! Shut the door behind you!";
                    break;
                default:
                    LabDark();
                    eDoorShut = eDoorBroken = true; eRideOn = true;
                    if (eDoorL != null) eDoorL.gameObject.SetActive(false);
                    if (eDoorR != null) eDoorR.gameObject.SetActive(false);
                    eRideS = sCartEnd; PlaceCart();
                    player.Teleport(EW(24f, 0.05f, 188f)); player.Face(Vector3.forward);
                    eOmS = Project(new Vector3(24, 0, 188)) - 10f;
                    EPhase("seek");
                    finPrompt = "Get to the lift!";
                    break;
            }
            PlaceOmega(0f);
        }

        void EPhase(string p) { ePhase = p; phaseT = 0f; }

        void ELine(string who, string text, float d) { eLines.Enqueue(new[] { who, text, d.ToString(System.Globalization.CultureInfo.InvariantCulture) }); }

        void LabDark()
        {
            foreach (var l in eLabLights) if (l != null) l.enabled = false;
            if (eKabob != null) eKabob.gameObject.SetActive(false);
            if (eAllas != null) eAllas.gameObject.SetActive(false);
            if (eTube != null) eTube.localPosition = new Vector3(0, 4.6f, 12f);
            if (eCover != null) eCover.gameObject.SetActive(false);
            eKabobGone = true;
        }

        // ---------------------------------------------------------------- the path Omega follows (and that measures how far along you are)
        void BuildEndPath()
        {
            eP.Clear(); eCum.Clear();
            var pts = new[] {
                new Vector3(5f, 0, 8f), new Vector3(0f, 0, 11f), new Vector3(-4f, 0, 13.5f), new Vector3(-4f, 0, 16f),
                new Vector3(-4f, 0, 40f), new Vector3(10f, 0, 40f), new Vector3(10f, 0, 64f), new Vector3(10f, 0, 86f),
                new Vector3(10f, 0, 96f), new Vector3(10f, 0, 130f), new Vector3(24f, 0, 130f), new Vector3(24f, 0, 239f),
                new Vector3(eLaneX, 0, 241.5f), new Vector3(eLaneX, 0, 251f), new Vector3(24f, 0, 253.5f), new Vector3(24f, 0, 280f) };
            eP.AddRange(pts);
            float c = 0f; eCum.Add(0f);
            for (int i = 1; i < eP.Count; i++) { c += Vector3.Distance(eP[i - 1], eP[i]); eCum.Add(c); }
            sVentIn = Project(new Vector3(-4, 0, 16.5f));
            sVentOut = Project(new Vector3(10, 0, 64f));
            sDoor = Project(new Vector3(10, 0, 86f));
            sCart0 = Project(new Vector3(10, 0, 95f));
            sCartEnd = Project(new Vector3(24, 0, 184f));
            sSeek = Project(new Vector3(24, 0, 186f));
        }

        Vector3 PathAt(float s)
        {
            if (eCum.Count == 0 || eP.Count == 0) return Vector3.zero;
            s = Mathf.Clamp(s, 0f, eCum[eCum.Count - 1]);
            for (int i = 1; i < eP.Count; i++)
                if (s <= eCum[i]) { float k = (s - eCum[i - 1]) / Mathf.Max(0.001f, eCum[i] - eCum[i - 1]); return Vector3.Lerp(eP[i - 1], eP[i], k); }
            return eP[eP.Count - 1];
        }

        Vector3 PathDir(float s)
        {
            Vector3 a = PathAt(s - 0.6f), b = PathAt(s + 0.6f);
            Vector3 d = b - a; d.y = 0;
            return d.sqrMagnitude > 1e-4f ? d.normalized : Vector3.forward;
        }

        float Project(Vector3 lp)
        {
            lp.y = 0;
            float best = 1e9f, bs = 0f;
            for (int i = 1; i < eP.Count; i++)
            {
                Vector3 a = eP[i - 1], b = eP[i], ab = b - a;
                float t = Mathf.Clamp01(Vector3.Dot(lp - a, ab) / Mathf.Max(1e-4f, ab.sqrMagnitude));
                float d = (a + ab * t - lp).sqrMagnitude;
                if (d < best) { best = d; bs = eCum[i - 1] + t * ab.magnitude; }
            }
            return bs;
        }

        void PlaceOmega(float spd)
        {
            if (eOmega == null) return;
            Vector3 lp = PathAt(eOmS);
            bool vent = eOmS > sVentIn - 1.5f && eOmS < sVentOut + 0.5f;
            eOmega.position = EO + lp;
            Vector3 d = PathDir(eOmS);
            eOmega.rotation = Quaternion.LookRotation(d);
            float sc = vent ? 0.55f : 1f;
            eOmega.localScale = Vector3.one * Mathf.MoveTowards(eOmega.localScale.x, sc, Time.deltaTime * 2.5f);
            if (spd < 0.1f) OmegaCue("CS_Roar", 1f);
            else OmegaCue("Run", Mathf.Clamp(spd / 4.2f, 0.6f, 1.9f));   // upright, tunnel or not
        }

        // SESSION QF2: Omega's clips go on the Mixamo body when he has one (the ending gives him one)
        // and on the old rig otherwise, so a missing body can never leave the ending without an MX.
        // CS_* clips play through MXCutAnim; Run is a plain state so the legs can be rate-matched.
        void OmegaCue(string clip, float rate)
        {
            if (eOmegaBod != null && eOmegaBod.anim != null)
            {
                if (eOmegaClip != clip)
                {
                    if (clip.StartsWith("CS_")) MXCutAnim.Play(eOmegaBod, clip, 0.16f);
                    else MXCutAnim.State(eOmegaBod, clip, 0.2f);
                    eOmegaClip = clip;
                }
                eOmegaBod.anim.speed = clip == "Run" ? rate : 1f;
                return;
            }
            if (eRig == null) return;
            if (clip == "Run") eRig.Loop("Run", rate);
            else eRig.Once("Roar", rate);
        }

        // ---------------------------------------------------------------- building the set
        GameObject EBox(Vector3 c, Vector3 s, Material m) { return MX.Prim(PrimitiveType.Cube, eRoot, c, s, m, true); }
        GameObject EDeco(PrimitiveType t, Vector3 c, Vector3 s, Material m) { return MX.Prim(t, eRoot, c, s, m); }

        Light ELight(Vector3 lp, Color c, float range, float inten, bool flicker)
        {
            var l = new GameObject("end_light").AddComponent<Light>();
            l.transform.SetParent(eRoot, false);
            l.transform.localPosition = lp;
            l.type = LightType.Point; l.range = range; l.intensity = inten; l.color = c; l.shadows = LightShadows.None;
            if (flicker) eFlick.Add(l);
            return l;
        }

        // an axis-aligned tunnel along the points: floor, ceiling and side walls, with closed outer corners
        void ETunnel(Vector3[] pts, float w, float h, Material wallM, Material floorM, Material ceilM)
        {
            float t = 0.3f, hw = w * 0.5f;
            for (int i = 1; i < pts.Length; i++)
            {
                Vector3 a = pts[i - 1], b = pts[i], d = (b - a).normalized, n = new Vector3(d.z, 0, -d.x);
                float len = Vector3.Distance(a, b);
                Vector3 mid = (a + b) * 0.5f;
                bool alongZ = Mathf.Abs(d.z) > 0.5f;
                // floor + ceiling run the full length plus the corner squares
                Vector3 fs = alongZ ? new Vector3(w + 2 * t, 0.2f, len + w) : new Vector3(len + w, 0.2f, w + 2 * t);
                EBox(mid + new Vector3(0, -0.1f, 0), fs, floorM);
                EBox(mid + new Vector3(0, h + 0.1f, 0), fs, ceilM);
                // side walls skip the corner squares (an inner corner would block the turn)
                float a0 = i > 1 ? hw : 0f, b0 = i < pts.Length - 1 ? hw : 0f;
                float wl = len - a0 - b0;
                Vector3 wm = a + d * (a0 + wl * 0.5f);
                foreach (float sd in new[] { -1f, 1f })
                {
                    Vector3 c = wm + n * sd * (hw + t * 0.5f) + Vector3.up * h * 0.5f;
                    EBox(c, alongZ ? new Vector3(t, h, wl) : new Vector3(wl, h, t), wallM);
                }
            }
            // corners: wall off the two sides that aren't the way in or the way out
            for (int i = 1; i < pts.Length - 1; i++)
            {
                Vector3 c = pts[i], din = (pts[i] - pts[i - 1]).normalized, dout = (pts[i + 1] - pts[i]).normalized;
                foreach (var side in new[] { din, -dout })
                {
                    Vector3 wc = c + side * (hw + t * 0.5f) + Vector3.up * h * 0.5f;
                    EBox(wc, Mathf.Abs(side.z) > 0.5f ? new Vector3(w + 2 * t, h, t) : new Vector3(t, h, w + 2 * t), wallM);
                }
            }
        }

        // a room (floor, ceiling, 4 walls) with optional openings: each opening = side (0 -z, 1 +z, 2 -x, 3 +x), centre along that side, width, height
        void ERoom(float x0, float x1, float z0, float z1, float h, Material wallM, Material floorM, Material ceilM, params float[][] holes)
        {
            float t = 0.3f;
            EBox(new Vector3((x0 + x1) * 0.5f, -0.1f, (z0 + z1) * 0.5f), new Vector3(x1 - x0 + 2 * t, 0.2f, z1 - z0 + 2 * t), floorM);
            EBox(new Vector3((x0 + x1) * 0.5f, h + 0.1f, (z0 + z1) * 0.5f), new Vector3(x1 - x0 + 2 * t, 0.2f, z1 - z0 + 2 * t), ceilM);
            for (int side = 0; side < 4; side++)
            {
                bool zs = side < 2;
                float fixedC = side == 0 ? z0 - t * 0.5f : side == 1 ? z1 + t * 0.5f : side == 2 ? x0 - t * 0.5f : x1 + t * 0.5f;
                float lo = zs ? x0 - t : z0 - t, hi = zs ? x1 + t : z1 + t;
                var cuts = new List<float[]>();
                foreach (var ho in holes) if ((int)ho[0] == side) cuts.Add(ho);
                cuts.Sort((p, q) => p[1].CompareTo(q[1]));
                float cur = lo;
                foreach (var ho in cuts)
                {
                    float hl = ho[1] - ho[2] * 0.5f, hr = ho[1] + ho[2] * 0.5f;
                    if (hl > cur) WallPiece(zs, fixedC, cur, hl, 0f, h, wallM);
                    WallPiece(zs, fixedC, hl, hr, ho[3], h, wallM);      // lintel above the opening
                    cur = hr;
                }
                if (hi > cur) WallPiece(zs, fixedC, cur, hi, 0f, h, wallM);
            }
        }

        void WallPiece(bool alongX, float fixedC, float a, float b, float y0, float y1, Material m)
        {
            if (b - a < 0.01f || y1 - y0 < 0.01f) return;
            float mid = (a + b) * 0.5f, ym = (y0 + y1) * 0.5f;
            if (alongX) EBox(new Vector3(mid, ym, fixedC), new Vector3(b - a, y1 - y0, 0.3f), m);
            else EBox(new Vector3(fixedC, ym, mid), new Vector3(0.3f, y1 - y0, b - a), m);
        }

        void BuildEndingSet()
        {
            eRoot = new GameObject("Ending").transform;
            eRoot.SetParent(chRoot, false);
            eRoot.position = EO;
            eLabLights.Clear(); eFlick.Clear(); eDebris.Clear(); eDebrisV.Clear();
            var labWall = MX.Mat(new Color(0.16f, 0.2f, 0.22f), 0.3f);
            var labFloor = MX.Mat(new Color(0.11f, 0.11f, 0.13f), 0.5f);
            var dark = MX.Mat(new Color(0.03f, 0.03f, 0.035f));
            var steel = MX.Mat(new Color(0.32f, 0.33f, 0.36f), 0.55f, 0f, 0.85f);
            var ventM = MX.Mat(new Color(0.42f, 0.44f, 0.47f), 0.6f, 0f, 0.85f);
            var ventFloor = MX.Mat(new Color(0.3f, 0.31f, 0.33f), 0.6f, 0f, 0.85f);
            var yel = MX.Mat(new Color(0.95f, 0.75f, 0.1f), 0.45f);
            var blk = MX.Mat(new Color(0.06f, 0.06f, 0.07f), 0.4f);
            var purple = MX.Mat(new Color(0.42f, 0.0f, 0.62f), 0.45f);
            var gold = MX.Mat(new Color(0.85f, 0.65f, 0.2f), 0.7f, 0f, 0.9f);
            var white = MX.Mat(new Color(0.92f, 0.9f, 0.86f), 0.4f);

            // ======================= 1. Allas's lab
            ERoom(-7f, 7f, 0f, 16f, 7f, labWall, labFloor, labWall,
                new[] { 2f, 4f, 2.2f, 3.4f },        // Kabob's door (left)
                new[] { 3f, 8f, 3f, 3.4f },          // Omega's wall vent (right)
                new[] { 1f, -4f, 2.6f, 2.6f });      // the escape vent (back wall)
            EBox(new Vector3(-13f, 1.7f, 4f), new Vector3(0.3f, 3.4f, 2.4f), dark);
            EBox(new Vector3(8.8f, 1.7f, 8f), new Vector3(0.3f, 3.4f, 3.2f), dark);
            // the secret door you came through, behind you
            EDeco(PrimitiveType.Cube, new Vector3(0, 1.5f, 0.05f), new Vector3(2.2f, 3f, 0.08f), MX.Mat(new Color(0.18f, 0.25f, 0.2f), 0.3f));
            EDeco(PrimitiveType.Cube, new Vector3(0, 3.05f, 0.08f), new Vector3(2.5f, 0.15f, 0.12f), steel);
            // Omega's vent cover on the right wall
            eCover = new GameObject("vent_cover").transform; eCover.SetParent(eRoot, false);
            eCover.localPosition = new Vector3(6.95f, 1.7f, 8f); eCover.localRotation = Quaternion.Euler(0, 90, 0);
            MX.Prim(PrimitiveType.Cube, eCover, Vector3.zero, new Vector3(3f, 3.3f, 0.05f), steel);
            for (int i = 0; i < 10; i++) MX.Prim(PrimitiveType.Cube, eCover, new Vector3(0, -1.4f + i * 0.31f, -0.04f), new Vector3(2.8f, 0.1f, 0.04f), blk).transform.localRotation = Quaternion.Euler(35f, 0, 0);
            // the escape vent's frame
            foreach (float sx in new[] { -5.35f, -2.65f }) EDeco(PrimitiveType.Cube, new Vector3(sx, 1.3f, 15.85f), new Vector3(0.12f, 2.6f, 0.12f), steel);
            EDeco(PrimitiveType.Cube, new Vector3(-4f, 2.62f, 15.85f), new Vector3(2.8f, 0.12f, 0.12f), steel);
            MX.Text(eRoot, new Vector3(-4f, 3.1f, 15.8f), "VENT C-12", new Color(1f, 0.85f, 0.25f), 0.03f, 96).transform.localRotation = Quaternion.identity;
            // Allas's tube
            EDeco(PrimitiveType.Cylinder, new Vector3(0, 0.15f, 12f), new Vector3(2.8f, 0.15f, 2.8f), steel);
            EDeco(PrimitiveType.Cylinder, new Vector3(0, 0.33f, 12f), new Vector3(2.6f, 0.04f, 2.6f), MX.Mat(new Color(0.85f, 0.2f, 0.6f), 0.8f, 1f));
            EDeco(PrimitiveType.Cylinder, new Vector3(0, 4.8f, 12f), new Vector3(2.8f, 0.15f, 2.8f), steel);
            for (int i = 0; i < 4; i++) EDeco(PrimitiveType.Cylinder, new Vector3(Mathf.Cos(i * 1.57f) * 1.15f, 2.4f, 12f + Mathf.Sin(i * 1.57f) * 1.15f), new Vector3(0.12f, 2.3f, 0.12f), steel);
            eTube = new GameObject("tube_glass").transform; eTube.SetParent(eRoot, false); eTube.localPosition = new Vector3(0, 0.35f, 12f);
            var glass = MX.Prim(PrimitiveType.Cylinder, eTube, new Vector3(0, 2.2f, 0), new Vector3(2.4f, 2.2f, 2.4f), MX.Glass(new Color(0.9f, 0.5f, 0.85f), 0.22f), true);
            MX.Text(eRoot, new Vector3(0, 5.3f, 10.6f), "SPECIMEN: ALLAS", new Color(1f, 0.45f, 0.8f), 0.03f, 96).transform.localRotation = Quaternion.identity;
            var al = new GameObject("pod_allas").transform;      // "pod_" = she stands still in her friendly pose
            al.SetParent(eRoot, false); al.localPosition = new Vector3(0, 0.4f, 12f); al.localRotation = Quaternion.Euler(0, 180, 0);
            MXModel.Build("allas", al, 0.95f, null);
            eAllas = al;
            // lab benches with monitors, cables
            foreach (var bp in new[] { new Vector3(4.6f, 0, 3f), new Vector3(-4.6f, 0, 9.5f), new Vector3(4.6f, 0, 13f) })
            {
                EBox(bp + new Vector3(0, 0.45f, 0), new Vector3(1.2f, 0.9f, 2.6f), steel);
                EDeco(PrimitiveType.Cube, bp + new Vector3(0, 1.2f, 0), new Vector3(0.06f, 0.5f, 0.7f), MX.Mat(new Color(0.2f, 0.9f, 0.6f), 0.9f, 1.8f));
            }
            for (int i = 0; i < 4; i++) EDeco(PrimitiveType.Cylinder, new Vector3(-1.5f + i, 0.03f, 6f + i * 1.3f), new Vector3(0.08f, 3f, 0.08f), blk).transform.localRotation = Quaternion.Euler(90, 30 * i, 0);
            eLabLights.Add(ELight(new Vector3(0, 5.5f, 12f), new Color(1f, 0.35f, 0.75f), 9f, 2.2f, false));
            eLabLights.Add(ELight(new Vector3(0, 6f, 4f), new Color(0.55f, 0.6f, 0.75f), 13f, 1.6f, true));
            eLabLights.Add(ELight(new Vector3(-5f, 5f, 12f), new Color(0.55f, 0.25f, 0.9f), 10f, 1.2f, true));

            // Kabob, waiting behind his door
            eKabob = new GameObject("EndKabob").transform; eKabob.SetParent(eRoot, false);
            eKabob.localPosition = new Vector3(-11.5f, 0, 4f); eKabob.localRotation = Quaternion.Euler(0, 90, 0);
            var eKabobHead = MXModel.Build("kabob", eKabob, 1f, null);
            eKRig = eKabob.GetComponentInChildren<OmegaRig>();
            // SESSION QF11: the brawl had only the hidden rig, so every Kabob clip played to nothing.
            eKabobBod = MXM2Body.Attach(eKabob, eKRig, eKabobHead, "kabob", 1f, true);
            if (eKabobBod != null) MX.SetLayer(eKabobBod.gameObject, 2);
            MX.SetLayer(eKabob.gameObject, 2);

            // ======================= 2. the vent (Huggy-sized: you run it bent forward, he crawls it)
            ETunnel(new[] { new Vector3(-4, 0, 15.85f), new Vector3(-4, 0, 40), new Vector3(10, 0, 40), new Vector3(10, 0, 64.15f) }, 2.6f, 2.6f, ventM, ventFloor, ventM);
            for (float z = 20f; z < 40f; z += 4f) { EDeco(PrimitiveType.Cube, new Vector3(-4, 2.55f, z), new Vector3(2.6f, 0.05f, 0.15f), blk); ELight(new Vector3(-4, 2.2f, z), new Color(1f, 0.55f, 0.3f), 4f, 0.5f, true); }
            for (float x = 0f; x < 10f; x += 4f) EDeco(PrimitiveType.Cube, new Vector3(x, 2.55f, 40), new Vector3(0.15f, 0.05f, 2.6f), blk);
            for (float z = 44f; z < 64f; z += 4f) { EDeco(PrimitiveType.Cube, new Vector3(10, 2.55f, z), new Vector3(2.6f, 0.05f, 0.15f), blk); ELight(new Vector3(10, 2.2f, z), new Color(0.4f, 0.9f, 1f), 4f, 0.45f, true); }
            ELight(new Vector3(3, 2.2f, 40), new Color(1f, 0.25f, 0.2f), 5f, 0.7f, true);

            // ======================= 3. the Daycare
            var dayWall = MX.Mat(new Color(0.85f, 0.78f, 0.62f), 0.3f);
            var dayFloor = MX.Mat(new Color(0.45f, 0.65f, 0.75f), 0.35f);
            ERoom(0f, 20f, 64f, 86f, 6f, dayWall, dayFloor, MX.Mat(new Color(0.75f, 0.7f, 0.62f), 0.2f),
                new[] { 0f, 10f, 2.6f, 2.6f }, new[] { 1f, 10f, 3.4f, 5f });
            Color[] dc = { new Color(0.95f, 0.35f, 0.35f), new Color(0.3f, 0.6f, 0.95f), new Color(0.98f, 0.82f, 0.25f), new Color(0.35f, 0.8f, 0.45f), new Color(0.75f, 0.45f, 0.9f) };
            for (int x = 0; x < 10; x++) for (int z = 0; z < 11; z++)
                    if ((x + z) % 2 == 0) EDeco(PrimitiveType.Cube, new Vector3(1 + x * 2f, 0.005f, 65 + z * 2f), new Vector3(1.96f, 0.01f, 1.96f), MX.Mat(dc[(x * 3 + z) % 5] * 0.85f, 0.3f));
            for (int i = 0; i < 5; i++)
                foreach (float sx in new[] { 0.02f, 19.98f })
                    EDeco(PrimitiveType.Cube, new Vector3(sx, 1.2f + i * 0.0f, 66f + i * 4f), new Vector3(0.04f, 0.5f, 3.6f), MX.Mat(dc[i], 0.4f));
            MX.Text(eRoot, new Vector3(10f, 4.6f, 85.75f), "LIFE CO. DAYCARE", new Color(1f, 0.6f, 0.75f), 0.055f, 128).transform.localRotation = Quaternion.Euler(0, 180, 0);
            MX.Text(eRoot, new Vector3(10f, 4.4f, 64.3f), "NAP TIME IS QUIET TIME", new Color(0.35f, 0.5f, 0.9f), 0.04f, 96).transform.localRotation = Quaternion.identity;
            // little tables, chairs, ABC blocks, cubbies, nap mats, a rocking pony
            foreach (var tp in new[] { new Vector3(4, 0, 70), new Vector3(16, 0, 70), new Vector3(4, 0, 79), new Vector3(16, 0, 79) })
            {
                EBox(tp + new Vector3(0, 0.55f, 0), new Vector3(2f, 0.1f, 1.4f), MX.Mat(dc[(int)tp.x % 5], 0.4f));
                foreach (var lp in new[] { new Vector3(-0.85f, 0, -0.55f), new Vector3(0.85f, 0, -0.55f), new Vector3(-0.85f, 0, 0.55f), new Vector3(0.85f, 0, 0.55f) })
                    EDeco(PrimitiveType.Cylinder, tp + lp + Vector3.up * 0.25f, new Vector3(0.08f, 0.25f, 0.08f), white);
                foreach (float cz in new[] { -1.1f, 1.1f }) EDeco(PrimitiveType.Cube, tp + new Vector3(0, 0.3f, cz), new Vector3(0.5f, 0.06f, 0.5f), MX.Mat(dc[((int)tp.z + 1) % 5], 0.4f));
            }
            string abc = "ABCMX";
            for (int i = 0; i < 9; i++)
            {
                var bp = new Vector3(1.8f + (i % 3) * 0.8f, 0.35f + (i / 3) * 0.0f, 83.5f - (i / 3) * 0.8f);
                EBox(bp, Vector3.one * 0.7f, MX.Mat(dc[i % 5], 0.3f));
                MX.Text(eRoot, bp + new Vector3(0, 0, -0.36f), abc[i % 5].ToString(), Color.white, 0.05f).transform.localRotation = Quaternion.identity;
            }
            for (int i = 0; i < 6; i++)
            {
                EBox(new Vector3(19.4f, 1f, 67f + i * 1.3f), new Vector3(0.9f, 2f, 1.2f), white);
                EDeco(PrimitiveType.Cube, new Vector3(18.94f, 1.2f, 67f + i * 1.3f), new Vector3(0.02f, 0.6f, 0.9f), MX.Mat(dc[i % 5], 0.4f));
            }
            for (int i = 0; i < 4; i++) EDeco(PrimitiveType.Cube, new Vector3(13f + i * 1.5f, 0.04f, 83f), new Vector3(1.2f, 0.08f, 2.2f), MX.Mat(dc[(i + 2) % 5] * 0.9f, 0.2f));
            EDeco(PrimitiveType.Sphere, new Vector3(7f, 0.8f, 75f), new Vector3(1.2f, 0.7f, 0.5f), MX.Mat(new Color(0.9f, 0.85f, 0.75f), 0.3f));
            EDeco(PrimitiveType.Sphere, new Vector3(7.65f, 1.25f, 75f), new Vector3(0.45f, 0.5f, 0.4f), MX.Mat(new Color(0.9f, 0.85f, 0.75f), 0.3f));
            EDeco(PrimitiveType.Cylinder, new Vector3(7f, 0.15f, 75f), new Vector3(1.5f, 0.05f, 0.4f), MX.Mat(new Color(0.85f, 0.3f, 0.3f), 0.4f)).transform.localRotation = Quaternion.Euler(90, 0, 90);
            ELight(new Vector3(5, 5.4f, 70), new Color(1f, 0.85f, 0.7f), 11f, 1.3f, true);
            ELight(new Vector3(15, 5.4f, 80), new Color(1f, 0.75f, 0.85f), 11f, 1.2f, true);
            ELight(new Vector3(10, 4.6f, 85f), new Color(0.3f, 1f, 0.5f), 6f, 1.6f, false);   // the exit sign glow

            // ======================= 4. the MX Express station
            ERoom(0f, 20f, 86f, 100f, 7f, MX.Mat(new Color(0.28f, 0.12f, 0.32f), 0.35f), MX.Mat(new Color(0.12f, 0.1f, 0.14f), 0.5f), MX.Mat(new Color(0.15f, 0.08f, 0.18f), 0.3f),
                new[] { 0f, 10f, 3.4f, 5f }, new[] { 1f, 10f, 7f, 7f });
            MX.Text(eRoot, new Vector3(10f, 6.2f, 99.75f), "MX EXPRESS", new Color(1f, 0.82f, 0.3f), 0.08f, 128).transform.localRotation = Quaternion.Euler(0, 180, 0);
            for (int i = 0; i < 14; i++) EDeco(PrimitiveType.Sphere, new Vector3(4.2f + i * 0.9f, 6.75f, 99.7f), Vector3.one * 0.16f, MX.Mat(new Color(1f, 0.85f, 0.5f), 0.5f, 2.5f));
            // the sliding door (open) and its barricade planks (hidden)
            eDoorL = new GameObject("door_l").transform; eDoorL.SetParent(eRoot, false); eDoorL.localPosition = new Vector3(7.5f, 0, 86.25f);
            eDoorR = new GameObject("door_r").transform; eDoorR.SetParent(eRoot, false); eDoorR.localPosition = new Vector3(12.5f, 0, 86.25f);
            foreach (var dt2 in new[] { eDoorL, eDoorR })
            {
                MX.Prim(PrimitiveType.Cube, dt2, new Vector3(0, 2.5f, 0), new Vector3(1.75f, 5f, 0.2f), MX.Mat(new Color(0.55f, 0.52f, 0.5f), 0.5f, 0f, 0.7f), true);
                for (int i = 0; i < 4; i++) MX.Prim(PrimitiveType.Cube, dt2, new Vector3(0, 0.3f + i * 0.25f, 0.11f), new Vector3(1.7f, 0.12f, 0.01f), i % 2 == 0 ? yel : blk);
            }
            ePlanks = new GameObject("planks").transform; ePlanks.SetParent(eRoot, false); ePlanks.localPosition = new Vector3(10f, 0, 86.5f);
            var wood = MX.Mat(new Color(0.55f, 0.38f, 0.2f), 0.2f);
            for (int i = 0; i < 3; i++) MX.Prim(PrimitiveType.Cube, ePlanks, new Vector3(0, 1.2f + i * 1.2f, 0), new Vector3(4.2f, 0.3f, 0.12f), wood).transform.localRotation = Quaternion.Euler(0, 0, i == 1 ? -12f : 10f);
            ePlanks.gameObject.SetActive(false);
            // queue rails, ticket booth, the control lever
            for (int i = 0; i < 4; i++) EDeco(PrimitiveType.Cylinder, new Vector3(3f, 0.5f, 88f + i * 2.5f), new Vector3(0.06f, 0.5f, 0.06f), gold);
            EDeco(PrimitiveType.Cube, new Vector3(3f, 1f, 91.75f), new Vector3(0.05f, 0.05f, 7.5f), gold);
            EBox(new Vector3(2f, 1.3f, 97.5f), new Vector3(2.6f, 2.6f, 2.6f), purple);
            MX.Text(eRoot, new Vector3(2f, 2.2f, 96.15f), "TICKETS", new Color(1f, 0.85f, 0.3f), 0.03f).transform.localRotation = Quaternion.identity;
            EBox(new Vector3(16f, 0.6f, 92f), new Vector3(0.9f, 1.2f, 0.6f), steel);
            var lever = EDeco(PrimitiveType.Cylinder, new Vector3(16f, 1.45f, 91.9f), new Vector3(0.07f, 0.35f, 0.07f), blk);
            lever.name = "ride_lever"; lever.transform.localRotation = Quaternion.Euler(-35, 0, 0);
            EDeco(PrimitiveType.Sphere, new Vector3(16f, 1.75f, 91.7f), Vector3.one * 0.16f, MX.Mat(Color.red, 0.5f, 2f)).name = "ride_knob";
            MX.Text(eRoot, new Vector3(16f, 1.3f, 91.68f), "START RIDE", Color.white, 0.012f).transform.localRotation = Quaternion.identity;
            ELight(new Vector3(10, 6f, 92f), new Color(0.75f, 0.4f, 1f), 13f, 1.4f, true);
            ELight(new Vector3(16, 2.5f, 91f), new Color(1f, 0.3f, 0.25f), 4f, 1.2f, false);

            // ======================= 5. the ride tunnel and the corridor after it
            var tunW = MX.Mat(new Color(0.12f, 0.1f, 0.16f), 0.3f);
            var tunF = MX.Mat(new Color(0.08f, 0.08f, 0.1f), 0.5f);
            ETunnel(new[] { new Vector3(10, 0, 99.85f), new Vector3(10, 0, 130), new Vector3(24, 0, 130), new Vector3(24, 0, 239.15f) }, 7f, 7f, tunW, tunF, tunW);
            // rails
            foreach (var seg in new[] { new[] { new Vector3(10, 0, 92), new Vector3(10, 0, 130) }, new[] { new Vector3(10, 0, 130), new Vector3(24, 0, 130) }, new[] { new Vector3(24, 0, 130), new Vector3(24, 0, 185) } })
            {
                Vector3 a = seg[0], b = seg[1], d = (b - a).normalized, n = new Vector3(d.z, 0, -d.x);
                float len = Vector3.Distance(a, b);
                foreach (float sd in new[] { -0.6f, 0.6f })
                    EDeco(PrimitiveType.Cube, (a + b) * 0.5f + n * sd + Vector3.up * 0.06f, Mathf.Abs(d.z) > 0.5f ? new Vector3(0.1f, 0.12f, len + 1.2f) : new Vector3(len + 1.2f, 0.12f, 0.1f), steel);
                for (float u = 0; u < len; u += 1.2f)
                    EDeco(PrimitiveType.Cube, a + d * u + Vector3.up * 0.02f, Mathf.Abs(d.z) > 0.5f ? new Vector3(1.7f, 0.05f, 0.25f) : new Vector3(0.25f, 0.05f, 1.7f), MX.Mat(new Color(0.25f, 0.18f, 0.12f), 0.2f));
            }
            EBox(new Vector3(24f, 0.6f, 185.2f), new Vector3(2.4f, 1.2f, 0.5f), yel);   // buffer stop
            RideDecor(gold, blk, white);
            // low beams across the track: duck (CTRL) or get knocked back in your seat
            eBeams.Clear(); eBeamHit.Clear();
            foreach (var bp in new[] { new Vector3(10f, 0, 114f), new Vector3(10f, 0, 125f), new Vector3(24f, 0, 145f), new Vector3(24f, 0, 160f), new Vector3(24f, 0, 174f) })
            {
                bool alongZ = true;
                EDeco(PrimitiveType.Cube, bp + Vector3.up * 2.0f, alongZ ? new Vector3(6.8f, 0.35f, 0.35f) : new Vector3(0.35f, 0.35f, 6.8f), MX.Mat(new Color(0.25f, 0.22f, 0.2f), 0.3f, 0f, 0.5f));
                for (int i = 0; i < 9; i++) EDeco(PrimitiveType.Cube, bp + new Vector3(-3f + i * 0.75f, 2.0f, -0.18f), new Vector3(0.38f, 0.37f, 0.02f), i % 2 == 0 ? yel : blk);
                MX.Text(eRoot, bp + new Vector3(0, 2.55f, -0.2f), "DUCK!", new Color(1f, 0.85f, 0.25f), 0.03f, 96).transform.localRotation = Quaternion.identity;
                eBeams.Add(Project(bp)); eBeamHit.Add(false);
            }
            // ride scenery: show cut-outs and coloured lamps
            for (int i = 0; i < 7; i++)
            {
                Vector3 c = i < 3 ? new Vector3(i % 2 == 0 ? 6.8f : 13.2f, 0, 104 + i * 9f) : new Vector3(i % 2 == 0 ? 20.8f : 27.2f, 0, 138 + (i - 3) * 11f);
                var cut = EDeco(PrimitiveType.Cylinder, c + Vector3.up * 2.6f, new Vector3(1.6f, 0.04f, 1.6f), MX.Mat(dc[i % 5], 0.4f));
                cut.transform.localRotation = Quaternion.Euler(90, c.x < 17 ? (c.x < 10 ? 90 : -90) : (c.x < 24 ? 90 : -90), 0);
                EDeco(PrimitiveType.Sphere, c + Vector3.up * 2.9f + (c.x < (i < 3 ? 10 : 24) ? Vector3.right : Vector3.left) * 0.05f, new Vector3(0.12f, 0.5f, 0.5f), white);
                ELight(c + Vector3.up * 5.5f + (c.x < (i < 3 ? 10 : 24) ? Vector3.right : Vector3.left) * 1.5f, dc[i % 5], 9f, 1.4f, true);
            }

            // ======================= 6. the Seek-style corridor (z 186 - 239)
            // old Life Co. posters on the walls, with words scrawled over them in red paint
            Color[] posterC = { new Color(0.55f, 0.15f, 0.65f), new Color(0.95f, 0.75f, 0.2f), new Color(0.2f, 0.6f, 0.75f), new Color(0.85f, 0.3f, 0.35f), new Color(0.3f, 0.7f, 0.4f) };
            string[] posterT = { "LIFE CO.\nTOYS THAT\nLOVE YOU BACK", "MEET\nOMEGA 090!", "SMILE!\nYOU'RE ON\nCAMERA", "MX EXPRESS\nRIDE NOW!", "BE HAPPY.\nSTAY HAPPY." };
            string[] scrawl = { "RUN", "ESCAPE", "DON'T LOOK BACK", "HE'S BEHIND YOU", "GET TO THE LIFT", "RUN", "NO TIME", "KEEP GOING", "DON'T STOP", "ESCAPE" };
            var paint = new Color(0.75f, 0.03f, 0.02f);
            for (int i = 0; i < 14; i++)
            {
                float z = 189f + i * 3.6f;
                bool left = i % 2 == 0;
                float sx = left ? 20.54f : 27.46f, inward = left ? 1f : -1f;
                float y = 2.2f + (i * 37 % 10) / 10f;
                var pst = EDeco(PrimitiveType.Cube, new Vector3(sx, y, z), new Vector3(0.02f, 1.7f, 1.2f), MX.Mat(posterC[i % 5], 0.3f, 0.25f));
                pst.transform.localRotation = Quaternion.Euler((i % 3 - 1) * 3f, 0, 0);
                var pt = MX.Text(eRoot, new Vector3(sx + inward * 0.03f, y + 0.35f, z), posterT[i % 5], new Color(1f, 1f, 1f, 0.9f), 0.012f, 64);
                pt.transform.localRotation = Quaternion.Euler(0, left ? -90f : 90f, 0);
                var sc = MX.Text(eRoot, new Vector3(sx + inward * 0.05f, y - 0.1f + (i % 2) * 0.3f, z + (i % 3 - 1) * 0.3f), scrawl[i % scrawl.Length], paint, 0.045f + (i % 3) * 0.01f, 96);
                sc.transform.localRotation = Quaternion.Euler(0, left ? -90f : 90f, (i % 5 - 2) * 6f);
                // paint drips
                for (int dd = 0; dd < 3; dd++) EDeco(PrimitiveType.Cube, new Vector3(sx + inward * 0.04f, y - 0.55f - dd * 0.12f, z - 0.4f + dd * 0.35f), new Vector3(0.01f, 0.35f + dd * 0.1f, 0.04f), MX.Mat(paint, 0.6f, 0.3f));
            }
            for (float z = 196f; z < 239f; z += 10f)
                foreach (float sx in new[] { 20.6f, 27.4f })
                    EDeco(PrimitiveType.Cube, new Vector3(sx, 3.5f, z), new Vector3(0.25f, 7f, 0.4f), blk);   // the room frames
            for (float z = 192f; z < 239f; z += 8f) ELight(new Vector3(24, 6.4f, z), new Color(1f, 0.2f, 0.12f), 9f, 1.4f, true);
            EBox(new Vector3(21.9f, 0.7f, 200f), new Vector3(2.8f, 1.4f, 1.2f), MX.Mat(new Color(0.4f, 0.3f, 0.2f), 0.2f));   // crates: weave left, right
            EBox(new Vector3(26.1f, 0.7f, 207f), new Vector3(2.8f, 1.4f, 1.2f), MX.Mat(new Color(0.4f, 0.3f, 0.2f), 0.2f));
            EBox(new Vector3(24f, 0.25f, 216f), new Vector3(6.8f, 0.5f, 0.5f), yel);                                         // a beam to jump
            MX.Text(eRoot, new Vector3(24f, 1.2f, 215.6f), "JUMP!", new Color(1f, 0.85f, 0.25f), 0.03f).transform.localRotation = Quaternion.identity;
            EBox(new Vector3(24f, 0.9f, 226f), new Vector3(2.6f, 1.8f, 1.6f), MX.Mat(new Color(0.3f, 0.3f, 0.33f), 0.4f, 0f, 0.6f));   // a fallen cabinet in the middle
            // QF9: the corridor's side walls stop at z 239.15 and the fork's front wall starts at 240.4, so a
            // sprint could slip out of the side there. Close both 1.25 m gaps flush with the tunnel walls.
            EBox(new Vector3(20.5f, 3.5f, 239.8f), new Vector3(0.3f, 7f, 1.6f), tunW);
            EBox(new Vector3(27.5f, 3.5f, 239.8f), new Vector3(0.3f, 7f, 1.6f), tunW);

            // ======================= 7. the fork: follow the blue light
            float wrongX = eLaneX < 24f ? 26.5f : 21.5f;
            EBox(new Vector3(19.85f, 3.5f, 246.5f), new Vector3(0.3f, 7f, 15f), tunW);
            EBox(new Vector3(28.15f, 3.5f, 246.5f), new Vector3(0.3f, 7f, 15f), tunW);
            EBox(new Vector3(24f, -0.1f, 246.5f), new Vector3(8.6f, 0.2f, 15f), tunF);
            EBox(new Vector3(24f, 7.1f, 246.5f), new Vector3(8.6f, 0.2f, 15f), tunW);
            foreach (var pc in new[] { new Vector2(20.1f, 0.6f), new Vector2(24f, 2.6f), new Vector2(27.9f, 0.6f) })
                EBox(new Vector3(pc.x, 3.5f, 240.4f), new Vector3(pc.y, 7f, 0.3f), tunW);
            EBox(new Vector3(21.5f, 6.25f, 240.4f), new Vector3(2.6f, 1.5f, 0.3f), tunW);
            EBox(new Vector3(26.5f, 6.25f, 240.4f), new Vector3(2.6f, 1.5f, 0.3f), tunW);
            EBox(new Vector3(24f, 3.5f, 245.7f), new Vector3(0.3f, 7f, 10.6f), tunW);
            var blueM = MX.Mat(new Color(0.3f, 0.65f, 1f), 0.6f, 3f);
            EDeco(PrimitiveType.Cube, new Vector3(eLaneX, 5.65f, 240.2f), new Vector3(2.4f, 0.12f, 0.1f), blueM);
            for (float z = 242f; z < 251f; z += 2.5f) { EDeco(PrimitiveType.Cube, new Vector3(eLaneX, 0.02f, z), new Vector3(0.3f, 0.02f, 1.2f), blueM); }
            ELight(new Vector3(eLaneX, 3.5f, 243f), new Color(0.3f, 0.6f, 1f), 7f, 2.4f, false);
            ELight(new Vector3(eLaneX, 3.5f, 249f), new Color(0.3f, 0.6f, 1f), 7f, 2.2f, false);
            ELight(new Vector3(wrongX, 3.5f, 245f), new Color(1f, 0.08f, 0.05f), 6f, 1.6f, true);
            // the wrong way is caved in: a pile of crates and a fallen shelf, "DEAD END" scrawled over it
            EBox(new Vector3(wrongX, 1.3f, 243.5f), new Vector3(3.4f, 2.6f, 1.2f), MX.Mat(new Color(0.35f, 0.26f, 0.18f), 0.2f));
            EBox(new Vector3(wrongX, 3.4f, 243.6f), new Vector3(3.2f, 1.6f, 0.9f), MX.Mat(new Color(0.3f, 0.3f, 0.33f), 0.4f, 0f, 0.6f)).transform.localRotation = Quaternion.Euler(0, 0, 12f);
            MX.Text(eRoot, new Vector3(wrongX, 2.0f, 242.85f), "DEAD END", new Color(0.75f, 0.03f, 0.02f), 0.04f, 96).transform.localRotation = Quaternion.identity;
            MX.Text(eRoot, new Vector3(eLaneX, 5.3f, 240.1f), "THIS WAY\nTO THE LIFT", new Color(0.75f, 0.03f, 0.02f), 0.03f, 96).transform.localRotation = Quaternion.identity;

            // ======================= 8. the cracked ceiling room and the freight lift
            var roomW = MX.Mat(new Color(0.2f, 0.19f, 0.2f), 0.3f);
            EBox(new Vector3(24f, -0.1f, 266.75f), new Vector3(10.6f, 0.2f, 27.7f), tunF);    // floor (stops at the shaft)
            EBox(new Vector3(18.85f, 3.5f, 268.6f), new Vector3(0.3f, 7f, 31.5f), roomW);
            EBox(new Vector3(29.15f, 3.5f, 268.6f), new Vector3(0.3f, 7f, 31.5f), roomW);
            EBox(new Vector3(24f, 3.5f, 284.45f), new Vector3(10.6f, 7f, 0.3f), roomW);
            foreach (var pc in new[] { new Vector2(19.4f, 1.1f), new Vector2(28.6f, 1.1f) }) EBox(new Vector3(pc.x, 3.5f, 253.2f), new Vector3(pc.y, 7f, 0.3f), roomW);
            EBox(new Vector3(24f, 7.1f, 258.5f), new Vector3(10.6f, 0.2f, 11f), roomW);
            EBox(new Vector3(24f, 7.1f, 277.5f), new Vector3(10.6f, 0.2f, 15f), roomW);
            // the cracked section (z 264 - 270): sagging slabs held up by two bent yellow props, with cracks and dust
            for (int i = 0; i < 12; i++)
            {
                var slab = MX.Prim(PrimitiveType.Cube, eRoot, new Vector3(19.8f + (i % 4) * 2.8f, 6.6f - Random.value * 0.4f, 264.8f + (i / 4) * 2.1f), new Vector3(2.7f, 0.7f, 2f), roomW);
                slab.transform.localRotation = Quaternion.Euler(Random.Range(-8f, 8f), 0, Random.Range(-8f, 8f));
                eDebris.Add(slab.transform); eDebrisV.Add(Vector3.zero);
            }
            for (int i = 0; i < 8; i++) EDeco(PrimitiveType.Cube, new Vector3(20f + i * 1.2f, 6.2f, 264f + (i * 7 % 6)), new Vector3(0.05f, 0.02f, 1.8f), blk).transform.localRotation = Quaternion.Euler(0, i * 37f, 0);
            foreach (float sx in new[] { 20.5f, 27.5f })
            {
                var prop = EDeco(PrimitiveType.Cube, new Vector3(sx, 3.2f, 267f), new Vector3(0.3f, 6.4f, 0.3f), yel);
                prop.transform.localRotation = Quaternion.Euler(6f, 0, sx < 24 ? 5f : -5f);
                prop.name = "ceil_prop";
                eDebris.Add(prop.transform); eDebrisV.Add(Vector3.zero);
            }
            for (int i = 0; i < 6; i++) { var st = EDeco(PrimitiveType.Cube, new Vector3(19.5f + i * 1.8f, 0.02f, 263.5f), new Vector3(0.9f, 0.02f, 0.3f), i % 2 == 0 ? yel : blk); }
            for (int i = 0; i < 6; i++) EDeco(PrimitiveType.Cube, new Vector3(19.5f + i * 1.8f, 0.02f, 270.5f), new Vector3(0.9f, 0.02f, 0.3f), i % 2 == 0 ? yel : blk);
            MX.Text(eRoot, new Vector3(24f, 4.2f, 253.4f), "DANGER - UNSTABLE CEILING", new Color(1f, 0.8f, 0.2f), 0.035f, 96).transform.localRotation = Quaternion.Euler(0, 180, 0);
            // the support release: a big blue magnet plate on a pylon
            EBox(new Vector3(27.6f, 1f, 275f), new Vector3(0.8f, 2f, 0.8f), steel);
            var mag = EDeco(PrimitiveType.Cylinder, new Vector3(27.1f, 1.6f, 275f), new Vector3(0.7f, 0.04f, 0.7f), MX.Mat(new Color(0.25f, 0.6f, 1f), 0.6f, 3f));
            mag.transform.localRotation = Quaternion.Euler(0, 0, 90);
            MX.Text(eRoot, new Vector3(27.05f, 2.3f, 275f), "SUPPORT RELEASE", new Color(0.6f, 0.85f, 1f), 0.014f).transform.localRotation = Quaternion.Euler(0, -90, 0);
            ELight(new Vector3(26.5f, 2.2f, 275f), new Color(0.3f, 0.6f, 1f), 5f, 2f, false);
            ELight(new Vector3(24f, 5.5f, 259f), new Color(1f, 0.55f, 0.25f), 11f, 1.3f, true);
            ELight(new Vector3(24f, 5.5f, 276f), new Color(1f, 0.25f, 0.2f), 11f, 1.3f, true);
            // the shaft under the lift
            foreach (float sx in new[] { 21.9f, 26.1f }) EBox(new Vector3(sx, -24f, 282.4f), new Vector3(0.3f, 48f, 4.2f), steel);
            EBox(new Vector3(24f, -24f, 284.45f), new Vector3(4.4f, 48f, 0.3f), steel);
            EBox(new Vector3(24f, -24f, 280.3f), new Vector3(4.4f, 47.6f, 0.3f), steel);   // under the room floor's edge
            EBox(new Vector3(24f, -48.5f, 282.4f), new Vector3(4.4f, 1f, 4.4f), tunF);
            // a mine shaft: rough timber frames every few metres, with hanging lanterns
            var timber = MX.Mat(new Color(0.32f, 0.22f, 0.13f), 0.15f);
            var lantern = MX.Mat(new Color(1f, 0.6f, 0.2f), 0.5f, 3f);
            for (float y = -46f; y < -1f; y += 4f)
            {
                foreach (float sx in new[] { 22.15f, 25.85f }) EDeco(PrimitiveType.Cube, new Vector3(sx, y, 282.4f), new Vector3(0.22f, 0.25f, 3.9f), timber);
                EDeco(PrimitiveType.Cube, new Vector3(24f, y, 284.2f), new Vector3(3.9f, 0.25f, 0.22f), timber);
                foreach (float sz in new[] { 280.75f, 284.05f }) EDeco(PrimitiveType.Cube, new Vector3(22.15f, y + 2f, sz), new Vector3(0.2f, 4f, 0.2f), timber);
                if (((int)y & 7) == 2) EDeco(PrimitiveType.Sphere, new Vector3(22.4f, y + 1.4f, 283.8f), new Vector3(0.18f, 0.26f, 0.18f), lantern);
            }
            foreach (float y in new[] { -10f, -28f, -44f }) ELight(new Vector3(24f, y, 282.4f), y < -30f ? new Color(1f, 0.2f, 0.15f) : new Color(1f, 0.6f, 0.3f), 14f, 2f, false);
            MX.Text(eRoot, new Vector3(24f, 5.5f, 284.25f), "MINE LIFT  B-0", new Color(1f, 0.85f, 0.25f), 0.05f, 128).transform.localRotation = Quaternion.Euler(0, 180, 0);
            // the cage: a rusty mine lift - riveted steel frame, mesh walls with cross braces, plank floor,
            // a yellow scissor gate, a caged work lamp, a button box, and two thick cables over a pulley
            eCage = new GameObject("freight_lift").transform; eCage.SetParent(eRoot, false); eCage.localPosition = new Vector3(24f, 0f, 282.4f);
            var rust = MX.Mat(new Color(0.36f, 0.22f, 0.14f), 0.35f, 0f, 0.6f);
            var dkSteel = MX.Mat(new Color(0.16f, 0.16f, 0.17f), 0.45f, 0f, 0.8f);
            var plank = MX.Mat(new Color(0.38f, 0.27f, 0.16f), 0.15f);
            MX.Prim(PrimitiveType.Cube, eCage, new Vector3(0, -0.15f, 0), new Vector3(3.5f, 0.12f, 3.5f), dkSteel, true);
            for (int i = 0; i < 7; i++) MX.Prim(PrimitiveType.Cube, eCage, new Vector3(-1.5f + i * 0.5f, -0.06f, 0), new Vector3(0.46f, 0.06f, 3.3f), plank);
            for (int i = 0; i < 7; i++) MX.Prim(PrimitiveType.Cube, eCage, new Vector3(-1.5f + i * 0.5f, -0.02f, -1.62f), new Vector3(0.5f, 0.02f, 0.18f), i % 2 == 0 ? yel : blk);
            foreach (var c in new[] { new Vector2(-1, -1), new Vector2(1, -1), new Vector2(-1, 1), new Vector2(1, 1) })
            {
                MX.Prim(PrimitiveType.Cube, eCage, new Vector3(c.x * 1.68f, 1.6f, c.y * 1.68f), new Vector3(0.18f, 3.3f, 0.18f), rust);
                for (int r = 0; r < 6; r++) MX.Prim(PrimitiveType.Sphere, eCage, new Vector3(c.x * 1.6f, 0.3f + r * 0.55f, c.y * 1.6f), Vector3.one * 0.05f, dkSteel);
            }
            // mesh walls (back + sides) with an X brace
            System.Action<Vector3, Vector3> Mesh = (center, along) =>
            {
                for (int i = 0; i <= 12; i++) MX.Prim(PrimitiveType.Cube, eCage, center + along * (-1.6f + i * 0.267f), new Vector3(0.02f, 3.2f, 0.02f), dkSteel);
                for (int j = 0; j <= 10; j++) MX.Prim(PrimitiveType.Cube, eCage, center + Vector3.up * (-1.5f + j * 0.3f), Mathf.Abs(along.x) > 0.5f ? new Vector3(3.3f, 0.02f, 0.02f) : new Vector3(0.02f, 0.02f, 3.3f), dkSteel);
                foreach (float sgn in new[] { -1f, 1f })
                {
                    var br = MX.Prim(PrimitiveType.Cube, eCage, center, Mathf.Abs(along.x) > 0.5f ? new Vector3(4.4f, 0.1f, 0.06f) : new Vector3(0.06f, 0.1f, 4.4f), rust);
                    br.transform.localRotation = Mathf.Abs(along.x) > 0.5f ? Quaternion.Euler(0, 0, sgn * 43f) : Quaternion.Euler(sgn * 43f, 0, 0);
                }
            };
            Mesh(new Vector3(0, 1.6f, 1.68f), Vector3.right);
            Mesh(new Vector3(-1.68f, 1.6f, 0), Vector3.forward);
            Mesh(new Vector3(1.68f, 1.6f, 0), Vector3.forward);
            foreach (var w in new[] { new Vector3(0, 1.6f, 1.72f), new Vector3(-1.72f, 1.6f, 0), new Vector3(1.72f, 1.6f, 0) })
            {
                var bc = new GameObject("cage_wall").AddComponent<BoxCollider>();
                bc.transform.SetParent(eCage, false); bc.transform.localPosition = w;
                bc.size = w.z != 0 ? new Vector3(3.4f, 3.2f, 0.1f) : new Vector3(0.1f, 3.2f, 3.4f);
            }
            // the roof: a riveted grid he can tear open
            eRoof = new GameObject("lift_roof").transform; eRoof.SetParent(eCage, false); eRoof.localPosition = new Vector3(0, 3.28f, 0);
            MX.Prim(PrimitiveType.Cube, eRoof, Vector3.zero, new Vector3(3.5f, 0.1f, 0.14f), rust);
            for (int i = 0; i < 6; i++) MX.Prim(PrimitiveType.Cube, eRoof, new Vector3(-1.6f + i * 0.64f, 0, 0), new Vector3(0.1f, 0.1f, 3.4f), rust);
            for (int i = 0; i < 6; i++) MX.Prim(PrimitiveType.Cube, eRoof, new Vector3(0, 0.02f, -1.6f + i * 0.64f), new Vector3(3.4f, 0.04f, 0.05f), dkSteel);
            // header beam, pulley wheel and the two cables
            MX.Prim(PrimitiveType.Cube, eCage, new Vector3(0, 3.6f, 0), new Vector3(3.6f, 0.3f, 0.3f), rust);
            var wheel = MX.Prim(PrimitiveType.Cylinder, eCage, new Vector3(0, 4.15f, 0), new Vector3(0.9f, 0.08f, 0.9f), dkSteel);
            wheel.transform.localRotation = Quaternion.Euler(0, 0, 90f);
            eCables.Clear();
            foreach (float cx in new[] { -0.35f, 0.35f })
            {
                var cb = MX.Prim(PrimitiveType.Cylinder, eCage, new Vector3(cx, 11.5f, 0), new Vector3(0.07f, 7.2f, 0.07f), blk);
                eCables.Add(cb.transform);
            }
            // a caged work lamp and the button box
            MX.Prim(PrimitiveType.Cylinder, eCage, new Vector3(0, 2.95f, 0.6f), new Vector3(0.02f, 0.15f, 0.02f), blk);
            MX.Prim(PrimitiveType.Sphere, eCage, new Vector3(0, 2.72f, 0.6f), new Vector3(0.2f, 0.26f, 0.2f), MX.Mat(new Color(1f, 0.6f, 0.25f), 0.5f, 3f));
            for (int i = 0; i < 4; i++) MX.Prim(PrimitiveType.Cube, eCage, new Vector3(Mathf.Cos(i * 1.57f) * 0.13f, 2.72f, 0.6f + Mathf.Sin(i * 1.57f) * 0.13f), new Vector3(0.015f, 0.32f, 0.015f), blk);
            MX.Prim(PrimitiveType.Cube, eCage, new Vector3(1.58f, 1.3f, 0.9f), new Vector3(0.12f, 0.6f, 0.4f), yel);
            MX.Prim(PrimitiveType.Sphere, eCage, new Vector3(1.51f, 1.42f, 0.82f), Vector3.one * 0.08f, MX.Mat(new Color(0.2f, 1f, 0.3f), 0.5f, 2f));
            MX.Prim(PrimitiveType.Sphere, eCage, new Vector3(1.51f, 1.2f, 0.82f), Vector3.one * 0.08f, MX.Mat(new Color(1f, 0.15f, 0.1f), 0.5f, 2f));
            // the scissor gate
            eGate = new GameObject("gate").transform; eGate.SetParent(eCage, false); eGate.localPosition = new Vector3(0, 0, -1.72f);
            for (int i = 0; i < 8; i++)
                foreach (float sg in new[] { -1f, 1f })
                {
                    var bar = MX.Prim(PrimitiveType.Cube, eGate, new Vector3(-1.45f + i * 0.41f, 1.6f, 0), new Vector3(0.05f, 3.4f, 0.03f), yel);
                    bar.transform.localRotation = Quaternion.Euler(0, 0, sg * 14f);
                }
            foreach (float gy in new[] { 0.1f, 3.1f }) MX.Prim(PrimitiveType.Cube, eGate, new Vector3(0, gy, 0), new Vector3(3.4f, 0.1f, 0.06f), yel);
            MX.Prim(PrimitiveType.Cube, eGate, new Vector3(0, 1.6f, 0), new Vector3(3.3f, 3.2f, 0.08f), MX.Glass(new Color(0.8f, 0.8f, 0.6f), 0.02f), true);
            var cl = ELight(new Vector3(24f, 3f, 282.4f), new Color(1f, 0.85f, 0.6f), 5f, 1.3f, true);
            cl.transform.SetParent(eCage, true);
            // rubble pile + buried Omega (shown after the collapse)
            eRubble = new GameObject("rubble").transform; eRubble.SetParent(eRoot, false); eRubble.localPosition = new Vector3(24f, 0, 267f);
            for (int i = 0; i < 14; i++)
                MX.Prim(PrimitiveType.Cube, eRubble, new Vector3(Random.Range(-4f, 4f), Random.Range(0.3f, 1.6f), Random.Range(-2.6f, 2.6f)), new Vector3(Random.Range(1f, 2.6f), Random.Range(0.4f, 1f), Random.Range(1f, 2f)), roomW)
                    .transform.localRotation = Quaternion.Euler(Random.Range(-25f, 25f), Random.Range(0, 180f), Random.Range(-25f, 25f));
            eRubble.gameObject.SetActive(false);

            // ======================= Omega
            eOmega = new GameObject("EndOmega").transform; eOmega.SetParent(eRoot, false);
            eOmegaHead = MXModel.Build("omega", eOmega, 1f, null);
            eRig = eOmega.GetComponentInChildren<OmegaRig>();
            if (eRig != null) eRig.SetRed(true);
            MX.SetLayer(eOmega.gameObject, 2);
            // SESSION QF2: the ending's Omega wears his Mixamo body, so the vent exit can play the real
            // cutscene clips and the chase is the same skinned mesh the rest of the game shows.
            eOmegaBod = MXM2Body.Attach(eOmega, eRig, eOmegaHead, "omega", 1f, true);
            if (eOmegaBod != null) MX.SetLayer(eOmegaBod.gameObject, 2);
            // the cart
            eCart = new GameObject("ride_cart").transform; eCart.SetParent(eRoot, false);
            var cartM = MX.Mat(new Color(0.85f, 0.15f, 0.22f), 0.55f);
            MX.Prim(PrimitiveType.Cube, eCart, new Vector3(0, 0.55f, 0), new Vector3(1.9f, 0.7f, 3f), cartM);
            MX.Prim(PrimitiveType.Cube, eCart, new Vector3(0, 1.1f, 1.3f), new Vector3(1.9f, 0.6f, 0.4f), cartM);
            MX.Prim(PrimitiveType.Cube, eCart, new Vector3(0, 1.0f, -0.6f), new Vector3(1.6f, 0.5f, 0.2f), MX.Mat(new Color(0.2f, 0.05f, 0.08f), 0.3f));
            MX.Prim(PrimitiveType.Cube, eCart, new Vector3(0, 0.92f, 0.1f), new Vector3(1.92f, 0.05f, 3.02f), gold);
            foreach (float wx in new[] { -0.75f, 0.75f }) foreach (float wz in new[] { -1.1f, 1.1f })
                    MX.Prim(PrimitiveType.Cylinder, eCart, new Vector3(wx, 0.2f, wz), new Vector3(0.35f, 0.08f, 0.35f), blk).transform.localRotation = Quaternion.Euler(0, 0, 90);
            MX.Text(eCart, new Vector3(0, 1.1f, 1.51f), "MX", new Color(1f, 0.85f, 0.3f), 0.03f).transform.localRotation = Quaternion.Euler(0, 180, 0);
            var head = new GameObject("cart_lamp").AddComponent<Light>();
            head.transform.SetParent(eCart, false); head.transform.localPosition = new Vector3(0, 1.2f, 1.6f); head.transform.localRotation = Quaternion.identity;
            head.type = LightType.Spot; head.spotAngle = 60f; head.range = 18f; head.intensity = 3f; head.color = new Color(1f, 0.9f, 0.7f); head.enabled = false;
            eRideS = sCart0; PlaceCart();
        }

        readonly System.Collections.Generic.List<float> eBeams = new System.Collections.Generic.List<float>();
        readonly System.Collections.Generic.List<bool> eBeamHit = new System.Collections.Generic.List<bool>();
        float rideLaserCd;
        float eNearCd;   // near-miss stingers: a chase needs near misses, not just the final hit

        void PlaceCart()
        {
            if (eCart == null) return;
            if (eCum.Count < 2) BuildEndPath();   // the ride path is rebuilt whenever the ending set is; never index an empty path
            if (eCum.Count < 2) return;
            eCart.position = EO + PathAt(eRideS);
            eCart.rotation = Quaternion.LookRotation(PathDir(eRideS));
        }

        // sparks: little glowing bits that fly out and fall, updated in SparksTick
        readonly System.Collections.Generic.List<Transform> eSparks = new System.Collections.Generic.List<Transform>();
        readonly System.Collections.Generic.List<Vector3> eSparkV = new System.Collections.Generic.List<Vector3>();
        void Sparks(Vector3 at, int n)
        {
            if (eRoot == null) return;
            var m = MX.Mat(new Color(1f, 0.75f, 0.3f), 0.5f, 5f);
            for (int i = 0; i < n; i++)
            {
                var g = MX.Prim(PrimitiveType.Cube, eRoot, Vector3.zero, Vector3.one * 0.05f, m);
                g.transform.position = at;
                eSparks.Add(g.transform);
                eSparkV.Add(new Vector3(Random.Range(-3f, 3f), Random.Range(1f, 5f), Random.Range(-3f, 3f)));
            }
            Sfx.Play("zap", 0.4f, Random.Range(1.4f, 2f));
        }
        void SparksTick(float dt)
        {
            for (int i = eSparks.Count - 1; i >= 0; i--)
            {
                var t = eSparks[i];
                if (t == null) { eSparks.RemoveAt(i); eSparkV.RemoveAt(i); continue; }
                var v = eSparkV[i]; v.y -= 12f * dt; eSparkV[i] = v;
                t.position += v * dt;
                t.localScale *= 1f - dt * 1.2f;
                if (t.localScale.x < 0.01f) { Destroy(t.gameObject); eSparks.RemoveAt(i); eSparkV.RemoveAt(i); }
            }
        }

        void EndDie(string why)
        {
            if (endAuto) Debug.Log("PLAYTEST ENDING DEATH in phase " + ePhase + " t=" + phaseT.ToString("0.0") + ": " + why + "  player=" + ELocal(player.transform.position) + " omega=" + (eOmega != null ? ELocal(eOmega.position).ToString() : "-") + " eOmS=" + eOmS.ToString("0.0") + " ps=" + Project(ELocal(player.transform.position)).ToString("0.0") + " sSeek=" + sSeek.ToString("0.0"));
            finPrompt = ""; fadeA = 0f;
            player.noLaser = false; player.lockMove = false;
            ending = false;
            state = "play";
            Die("omega", why);
        }

        // ---------------------------------------------------------------- every frame
        void TickEnding(float raw)
        {
            float dt = raw * (ePhase == "qte" ? 0.3f : 1f);
            eT += dt; phaseT += dt;
            RideTick(raw);
            SparksTick(raw);
            if (endAuto) EndAutopilot(raw);
            msgT -= raw; subT -= raw;
            shake = Mathf.Max(0f, shake - raw * 1.5f);
            if (ePhase != "black" && ePhase != "drop") fadeA = Mathf.Max(0f, fadeA - raw * 1.2f);
            foreach (var l in eFlick) if (l != null) l.enabled = Random.value > (ePhase == "brawl" || ePhase == "grab" ? 0.3f : 0.03f);
            // queued dialogue lines play one after another
            eLineT -= raw;
            if (eLineT <= 0f && eLines.Count > 0)
            {
                var ln = eLines.Dequeue();
                float d = float.Parse(ln[2], System.Globalization.CultureInfo.InvariantCulture);
                subWho = ln[0]; sub = ln[1]; subT = d; eLineT = d; LineVoice(ln[1]);
            }
            // you can sprint for the whole ending (no stamina worries in the big chase)
            player.stamina = 100f; player.exhausted = false; player.maskOn = false;

            Vector3 pl = ELocal(player.transform.position);
            bool cam = ePhase != "drop" && ePhase != "black";
            if (cam)
            {
                if (ePhase == "ride") { player.Teleport(eCart.position + eCart.rotation * new Vector3(0, 0.55f, -0.25f)); player.lockMove = true; }
                else if (eInCage)
                {
                    Vector3 local = eCage.InverseTransformPoint(player.transform.position);
                    local.x = Mathf.Clamp(local.x, -1.3f, 1.3f); local.z = Mathf.Clamp(local.z, -1.3f, 1.3f); local.y = 0.02f;
                    player.Teleport(eCage.TransformPoint(local));
                }
                player.Tick(raw, true);
                pl = ELocal(player.transform.position);
                if (pl.y < -6f && !eInCage) { EndDie("You fell."); return; }
            }
            float ps = Project(pl);

            switch (ePhase)
            {
                // ------------------------------------------------ the lab
                case "intro":
                    player.lockMove = false;
                    {
                        float d = MX.Flat(pl, new Vector3(0, 0, 12f));
                        finPrompt = d < 3.2f ? "E: open the tube" : "";
                        if (d < 3.2f && Inp.Down(K.E))
                        {
                            finPrompt = "";
                            Sfx.Play("whoosh", 1f, 0.6f); Sfx.Play("creak", 0.8f, 0.7f);
                            ELine("allas", "...Saldgs? You actually came.", 3.2f);
                            ELine("allas", "Do you know how long I've waited for someone to open that tube?", 4f);
                            ELine("allas", "Ly locked me in it. Omega guarded it. And YOU just let me out.", 4f);
                            ELine("allas", "Thank you. Really. I don't need you anymore.", 3.6f);
                            ELine("allas", "OMEGA! Saldgs is right HERE!", 3f);
                            EPhase("tube");
                        }
                    }
                    break;
                case "tube":
                    player.lockMove = true;
                    eTube.localPosition = new Vector3(0, Mathf.Lerp(0.35f, 4.6f, Mathf.Clamp01(phaseT / 2.5f)), 12f);
                    if (phaseT > 2.5f) eAllas.localPosition = new Vector3(0, Mathf.Lerp(0.4f, 1.3f, Mathf.Clamp01((phaseT - 2.5f) / 2f)) + Mathf.Sin(eT * 2f) * 0.08f, Mathf.Lerp(12f, 9.5f, Mathf.Clamp01((phaseT - 2.5f) / 2.5f)));
                    if (phaseT > 17f)
                    {
                        // she floats up out of reach, laughing (the rise is added on top of where she hovers - it used to be reset every frame and the ending froze here)
                        eAllas.localPosition += Vector3.up * (phaseT - 17f) * 3f;
                        if (eAllas.localPosition.y > 7.5f) { eAllas.gameObject.SetActive(false); Sfx.Play("stinger", 1f); eOmega.gameObject.SetActive(true); eOmS = 0f; PlaceOmega(0f); eOmega.position = EW(9.5f, 0, 8f); eOmega.rotation = Quaternion.LookRotation(Vector3.left); EPhase("burst"); }
                    }
                    break;
                case "burst":
                    player.lockMove = false;
                    if (phaseT < 1.4f) { eCover.localPosition = new Vector3(6.95f, 1.7f, 8f + Random.Range(-0.03f, 0.03f)); if (Mathf.Repeat(phaseT, 0.35f) < dt) { Sfx.Play("slam", 0.6f, 0.8f); Shake(0.3f); } }
                    else
                    {
                        if (eCover.gameObject.activeSelf) { Sfx.Play("slam", 1f, 0.7f); Shake(0.9f); }
                        eCover.gameObject.SetActive(false);
                        // SESSION QF2: the vent exit is the Mixamo sequence - he hauls himself out
                        // (CS_ClimbUp), finds his feet (CS_StandUp), roars (CS_Roar) and then runs
                        // upright. The old rig's Run/Sneak loop is gone from this beat.
                        if (eOmegaVent == null)
                        {
                            if (eOmegaBod == null) eOmegaBod = MXM2Body.Attach(eOmega, eRig, eOmegaHead, "omega", 1f, true);
                            eOmegaVent = new MXVentExit { bod = eOmegaBod, kind = "omega" };
                            eOmegaVent.Begin();
                        }
                        eOmegaVent.Tick(dt);
                        float k = Mathf.Clamp01(eOmegaVent.t / MXVentExit.Total);
                        eOmega.position = EW(Mathf.Lerp(9.5f, 6.2f, k), 0, 8f);
                        eOmega.localScale = Vector3.one * Mathf.Lerp(0.84f, 1f, Mathf.Clamp01(eOmegaVent.t / 0.7f));
                        if (eOmegaVent.stage == 2 && !eRoared)
                        {
                            eRoared = true;
                            Sfx.Play("scream", 0.9f, 0.6f);
                            subWho = "omega"; sub = "SAAALDGS!"; subT = 2.5f;
                        }
                        if (eOmegaVent.stage >= 3) { eOmegaClip = ""; EPhase("roar"); }
                    }
                    break;
                case "roar":
                    if (phaseT > 1.2f) { EPhase("charge"); finPrompt = "RUN!"; }
                    break;
                case "charge":
                    {
                        // he comes for you... and Kabob comes out of nowhere
                        Vector3 to = pl - ELocal(eOmega.position); to.y = 0;
                        if (to.magnitude > 0.1f) eOmega.rotation = Quaternion.LookRotation(to);
                        eOmega.position += to.normalized * 3.2f * dt;
                        OmegaCue("Run", 1.2f);
                        if (phaseT > 0.6f)
                        {
                            Vector3 kt = eOmega.position - eKabob.position; kt.y = 0;
                            if (kt.magnitude > 0.1f) eKabob.rotation = Quaternion.LookRotation(kt);
                            eKabob.position += kt.normalized * 10f * dt;
                            if (eKRig != null) eKRig.Loop("Run", 1.8f);
                            if (phaseT < 0.7f) Sfx.Play("whoosh", 1f, 0.7f);
                            if (kt.magnitude < 1.6f)
                            {
                                Sfx.Play("slam", 1f, 0.5f); Shake(1f);
                                finPrompt = "INTO THE VENT behind the tank!";
                                EPhase("brawl");
                                PlayCinema("kabob_fight", "finale");   // you see the fight before you run
                            }
                        }
                        if (MX.Flat(eOmega.position, player.transform.position) < 1.6f) { EndDie("Omega got you."); return; }
                    }
                    break;
                case "brawl":
                    {
                        // they wrestle and crash around the lab... you don't stay to see how it ends
                        Vector3 c = EW(3.2f + Mathf.Sin(eT * 1.3f) * 0.8f, 0, 7.5f + Mathf.Cos(eT * 0.9f) * 0.6f);
                        eOmega.position = Vector3.Lerp(eOmega.position, c, dt * 3f);
                        eKabob.position = Vector3.Lerp(eKabob.position, c + new Vector3(-1.1f, 0, Mathf.Sin(eT * 5f) * 0.2f), dt * 4f);
                        eOmega.rotation = Quaternion.LookRotation(Vector3.left); eKabob.rotation = Quaternion.LookRotation(Vector3.right);
                        OmegaCue("CS_Roar", 1f);
                        if (eKRig != null) eKRig.Loop("Run", 2.2f);
                        if (Mathf.Repeat(phaseT, 0.55f) < dt) { Sfx.At("slam", eOmega.position, 1f); Shake(0.35f); }
                        if (ps > sVentIn + 2.5f || phaseT > 10f)
                        {
                            // behind you: a crash, a scream, the lights die. Then silence. Then him.
                            Sfx.Play("slam", 1f, 0.4f); Sfx.Play("scream", 0.8f, 0.5f);
                            LabDark();
                            eOmS = Project(ELocal(eOmega.position));
                            endStage = 1;
                            subWho = "omega"; sub = "You can't hide in there, Saldgs."; subT = 3f;
                            finPrompt = "RUN! Through the vent!";
                            EPhase("chase");
                        }
                    }
                    break;

                // ------------------------------------------------ vent -> daycare -> station (on foot)
                case "chase":
                    {
                        if (finPrompt != "" && phaseT > 3.5f && finPrompt.StartsWith("RUN")) finPrompt = "";
                        if (ps > sVentOut + 3f && endStage < 2) { endStage = 2; finPrompt = "Get to the MX Express ride! Shut the door behind you!"; phaseT = 0f; }
                        if (endStage >= 2 && phaseT > 4f && finPrompt.StartsWith("Get to")) finPrompt = "";
                        OmegaFollow(ps, dt, true);
                        if (EndCaught()) return;
                        // the station door
                        bool inStation = pl.z > 86.4f && pl.z < 99f && pl.x > 0f && pl.x < 20f;
                        if (!eDoorShut && inStation && MX.Flat(pl, new Vector3(10, 0, 86.5f)) < 3.2f)
                        {
                            finPrompt = "HOLD E: shut and barricade the door";
                            if (Inp.Held(K.E)) { eHold += raw; if (eHold > 0.9f) ShutDoor(); } else eHold = 0f;
                        }
                        else if (!eRideOn && inStation && MX.Flat(pl, new Vector3(16, 0, 92)) < 2.2f)
                        {
                            finPrompt = "E: start the ride";
                            if (Inp.Down(K.E))
                            {
                                eRideOn = true; Sfx.Play("zap", 1f); Sfx.Play("chime", 0.8f);
                                var lv = eRoot.Find("ride_lever"); if (lv != null) lv.localRotation = Quaternion.Euler(35, 0, 0);
                                var kn = eRoot.Find("ride_knob"); if (kn != null) { kn.localPosition = new Vector3(16f, 1.75f, 92.1f); kn.GetComponent<Renderer>().sharedMaterial = MX.Mat(new Color(0.2f, 1f, 0.35f), 0.5f, 2f); }
                                var lamp = eCart.Find("cart_lamp"); if (lamp != null) lamp.GetComponent<Light>().enabled = true;
                                Say("The ride hums to life. Get in!", 2.5f);
                            }
                        }
                        else if (eRideOn && MX.Flat(pl, ELocal(eCart.position)) < 2.6f)
                        {
                            finPrompt = "E: get in the ride";
                            if (Inp.Down(K.E)) { finPrompt = ""; eRideV = 0f; Sfx.Play("door", 0.8f); EPhase("ride"); }
                        }
                        else if (finPrompt.StartsWith("HOLD E") || finPrompt.StartsWith("E: ")) finPrompt = inStation ? (eDoorShut ? (eRideOn ? "Get in the ride!" : "Pull the START RIDE lever!") : "") : "";
                    }
                    break;

                // ------------------------------------------------ the ride: he breaks in and chases it down the tunnel
                case "ride":
                    {
                        float len = sCartEnd - sCart0;
                        float u = (eRideS - sCart0) / len;
                        float bend = Mathf.Abs(eRideS - Project(new Vector3(10, 0, 130))) < 9f || Mathf.Abs(eRideS - Project(new Vector3(24, 0, 130))) < 9f ? 1f : 0f;
                        float want = phaseT < 1.5f ? 2f : (bend > 0f ? 4.2f : 8.5f);
                        eRideV = Mathf.MoveTowards(eRideV, want, dt * 3f);
                        eRideS += eRideV * dt;
                        PlaceCart();
                        if (Mathf.Repeat(eT, 0.45f) < dt) Sfx.At("step", eCart.position, 0.3f);
                        // you're not just a passenger: duck under the beams, and laser Omega to knock him back
                        if (phaseT < 4f) finPrompt = "CTRL: duck the beams   -   LEFT CLICK: laser Omega back!";
                        else finPrompt = "";
                        bool ducking = Inp.Held(K.Ctrl) || Inp.Held(K.C);
                        for (int bi = 0; bi < eBeams.Count; bi++)
                        {
                            float ahead = eBeams[bi] - eRideS;
                            if (ahead > 0f && ahead < 7f && !eBeamHit[bi]) finPrompt = "DUCK!  ( hold CTRL )";
                            if (!eBeamHit[bi] && ahead <= 0.6f)
                            {
                                eBeamHit[bi] = true;
                                if (!ducking) { Sfx.Play("slam", 1f, 0.8f); Shake(0.9f); eRideV *= 0.35f; Say("OW! You hit the beam - he's gaining!", 2f); }
                                else Sfx.Play("whoosh", 0.8f, 1.3f);
                            }
                        }
                        rideLaserCd -= dt;
                        if (Inp.MouseDown(0) && rideLaserCd <= 0f && eDoorBroken)
                        {
                            rideLaserCd = 1.4f;
                            player.FireLaser(); player.battery = 100f;
                            Vector3 oh = eOmega.position + Vector3.up * 3f;
                            if (Vector3.Angle(player.cam.transform.forward, oh - player.cam.transform.position) < 22f)
                            {
                                eOmS -= 5f; PlaceOmega(0f);
                                eOmegaClip = ""; OmegaCue("CS_Roar", 1f);
                                Sfx.Play("zap", 1f); Sfx.Play("scream", 0.8f, 0.8f);
                                subWho = "omega"; sub = Random.value < 0.5f ? "ARGH!" : "YOU LITTLE-!"; subT = 1.2f;
                            }
                        }
                        if (!eDoorBroken && phaseT > 2.2f) BreakDoor();
                        if (eDoorBroken)
                        {
                            float gap = 5f + 2.8f * Mathf.Sin(phaseT * 0.8f) + (bend > 0f ? -2f : 0f);
                            float target = eRideS - Mathf.Max(2.2f, gap);
                            float spd = eOmS < target - 1f ? 11f : Mathf.Max(eRideV, 4f);
                            eOmS = Mathf.MoveTowards(eOmS, target, spd * dt);
                            PlaceOmega(spd);
                            if (Mathf.Repeat(phaseT, 0.32f) < dt) { Sfx.At("step", eOmega.position, 1f); if (eRideS - eOmS < 5f) Shake(0.2f); }
                            if (eRideS - eOmS < 3.5f && Random.value < dt * 0.6f) { subWho = "omega"; sub = Random.value < 0.5f ? "SALDGS!" : "GET BACK HERE!"; subT = 1.6f; }
                            // modern chase beat: a close pass gets its own sting + camera kick,
                            // so the player feels every near miss instead of one long continuous rumble
                            eNearCd -= dt;
                            if (eRideS - eOmS < 4.2f && eNearCd <= 0f)
                            {
                                eNearCd = 4.5f;
                                Sfx.Play("stinger", 0.5f, 1.18f); Shake(0.55f);
                                subWho = "omega"; sub = "HE'S RIGHT BEHIND YOU!"; subT = 1.3f;
                            }
                        }
                        if (u >= 1f)
                        {
                            // the buffer stop: you're thrown out, and he's right behind
                            Sfx.Play("slam", 1f, 0.6f); Shake(1f);
                            player.lockMove = false;
                            player.Teleport(EW(24f, 0.05f, 187.2f)); player.Face(Vector3.forward);
                            eOmS = Mathf.Min(eOmS, sSeek - 8f);
                            endStage = 3;
                            finPrompt = "Get to the lift!";
                            EPhase("seek");
                        }
                    }
                    break;

                // ------------------------------------------------ the corridor chase, the fork, the cracked ceiling
                case "seek":
                    {
                        if (phaseT > 4f && finPrompt.StartsWith("RUN")) finPrompt = "";
                        float wrongX = eLaneX < 24f ? 26.5f : 21.5f;
                        // (the wrong way is simply blocked now - no instant death)
                        // in the cracked-ceiling room, he stops under the cracks to roar at you (your chance)
                        Vector3 ol = ELocal(eOmega.position);
                        bool inZone = ol.z > 263.8f && ol.z < 270.6f;
                        if (!eRoared && inZone && pl.z > 271f) { eRoared = true; eRoarT = 2.6f; if (eRig != null) eRig.Once("Roar", 1.2f); Sfx.Play("scream", 0.9f, 0.6f); subWho = "omega"; sub = "NOWHERE LEFT TO RUN!"; subT = 2.4f; }
                        if (eRoarT > 0f) { eRoarT -= dt; PlaceOmega(0f); }
                        else OmegaFollow(ps, dt, false);
                        if (EndCaught()) return;
                        bool atJack = MX.Flat(pl, new Vector3(27.6f, 0, 275f)) < 3f;
                        if (atJack)
                        {
                            if (inZone)
                            {
                                finPrompt = "NOW!  HOLD E - magnet the supports down!";
                                if (Inp.Held(K.E)) { eHold += raw; if (eHold > 0.45f) Collapse(); } else eHold = 0f;
                            }
                            else finPrompt = eRoared ? "HOLD E when he's under the cracked ceiling!" : "Wait for him to get under the cracked ceiling...";
                        }
                        else if (pl.z > 256f && !atJack) finPrompt = "The SUPPORT RELEASE - the blue magnet on the right!";
                    }
                    break;
                case "buried":
                    {
                        for (int i = 0; i < eDebris.Count; i++)
                        {
                            var t = eDebris[i]; if (t == null || !t.gameObject.activeSelf) continue;
                            Vector3 v = eDebrisV[i]; v.y -= 18f * dt; t.position += v * dt; t.Rotate(v.y * 4f * dt, 0, v.y * 2f * dt);
                            if (t.position.y < EO.y + 0.4f) { t.position = new Vector3(t.position.x, EO.y + 0.4f, t.position.z); v = Vector3.zero; }
                            eDebrisV[i] = v;
                        }
                        if (phaseT > 0.5f && !eRubble.gameObject.activeSelf)
                        {
                            eRubble.gameObject.SetActive(true);
                            eOmega.gameObject.SetActive(false);
                            Sfx.Play("slam", 1f, 0.4f);
                        }
                        if (phaseT > 1.5f) finPrompt = "Get in the lift!";
                        // the gate rises
                        eGate.localPosition = new Vector3(0, Mathf.Min(3.3f, (phaseT - 1f) * 2f) * (phaseT > 1f ? 1f : 0f), -1.72f);
                        Vector3 cl = eCage.InverseTransformPoint(player.transform.position);
                        if (phaseT > 2f && Mathf.Abs(cl.x) < 1.4f && cl.z > -1.3f && cl.z < 1.4f)
                        {
                            eInCage = true; finPrompt = "";
                            Sfx.Play("slam", 0.9f, 1.1f);
                            Say("The gate slams. The lift starts to sink.", 2.5f);
                            EPhase("descend");
                        }
                    }
                    break;
                case "descend":
                    eGate.localPosition = new Vector3(0, Mathf.MoveTowards(eGate.localPosition.y, 0f, dt * 5f), -1.72f);
                    cageV = Mathf.MoveTowards(cageV, -1.2f, dt);
                    eCage.position += Vector3.up * cageV * dt;
                    if (phaseT > 3.2f)
                    {
                        // the rubble bursts and he dives down the shaft after you
                        eRubble.gameObject.SetActive(false);
                        eOmega.gameObject.SetActive(true);
                        eOmega.localScale = Vector3.one;
                        eOmega.position = EW(24f, 0.2f, 267f);
                        eOmega.rotation = Quaternion.LookRotation(Vector3.forward);
                        if (eRig != null) { eRig.Once("JumpAttack", 1.2f); eRig.SetRed(true); }
                        Sfx.Play("slam", 1f, 0.5f); Sfx.Play("scream", 1f, 0.6f); Shake(1.1f);
                        subWho = "omega"; sub = "SAAALDGS!!!"; subT = 2.5f;
                        zipFrom = eOmega.position;
                        EPhase("leap");
                    }
                    break;
                case "leap":
                    {
                        // he dives down the shaft and slams onto the lift's ROOF
                        eCage.position += Vector3.up * cageV * dt;
                        float k = Mathf.Clamp01(phaseT / 0.9f);
                        Vector3 roof = eCage.TransformPoint(new Vector3(0, 3.35f, 0.4f));
                        eOmega.position = Vector3.Lerp(zipFrom, roof, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 2.5f;
                        eOmega.rotation = Quaternion.LookRotation(Vector3.back);
                        player.LookToward(eOmega.position + Vector3.up * 1.5f, dt * 4f);
                        if (k >= 1f)
                        {
                            grabbed = true;
                            eOmega.SetParent(eCage, true);
                            eOmega.localPosition = new Vector3(0, 3.35f, 0.4f);
                            cageV = -0.3f;   // the whole lift drops under his weight
                            Sfx.Play("slam", 1f, 0.5f); Sfx.Play("creak", 1f, 0.5f); Shake(1.4f);
                            Sparks(eCage.TransformPoint(new Vector3(0, 3.4f, 0)), 18);
                            subWho = "omega"; sub = "GOT YOU NOW!"; subT = 2f;
                            EPhase("grab");
                        }
                    }
                    break;
                case "grab":
                    {
                        // he punches the roof in, tears it off and reaches down through the hole
                        cageV = Mathf.MoveTowards(cageV, -1.6f, dt * 0.9f);
                        eCage.position += Vector3.up * cageV * dt;
                        bool torn = phaseT > 2.2f;
                        if (!torn)
                        {
                            if (Mathf.Repeat(phaseT, 0.55f) < dt)
                            {
                                Sfx.Play("slam", 1f, Random.Range(0.6f, 0.9f)); Shake(0.6f);
                                Sparks(eCage.TransformPoint(new Vector3(Random.Range(-1f, 1f), 3.35f, Random.Range(-1f, 1f))), 8);
                                if (eRoof != null) eRoof.localRotation = Quaternion.Euler(Random.Range(-6f, 6f) * phaseT, 0, Random.Range(-6f, 6f) * phaseT);
                            }
                            eOmega.localPosition = new Vector3(0, 3.35f + Mathf.Abs(Mathf.Sin(phaseT * 11f)) * 0.15f, 0.4f);
                            if (eRig != null) eRig.Loop("Roar", 1.3f);
                        }
                        else
                        {
                            if (eRoof != null && eRoof.gameObject.activeSelf)
                            {
                                // the roof is ripped away and flung up the shaft
                                eRoof.gameObject.SetActive(false);
                                Sfx.Play("slam", 1f, 0.4f); Sfx.Play("scream", 0.9f, 0.6f); Shake(1f);
                                Sparks(eCage.TransformPoint(new Vector3(0, 3.3f, 0)), 24);
                                // one cable snaps: the lift lurches and tilts
                                if (eCables.Count > 0 && eCables[0] != null) eCables[0].gameObject.SetActive(false);
                                Sfx.Play("zap", 1f, 0.6f); cageV = -3f;
                            }
                            eCage.localRotation = Quaternion.Slerp(eCage.localRotation, Quaternion.Euler(0, 0, 7f), dt * 3f);
                            // crouched on the edge, leaning in, reaching for you
                            float lean = Mathf.Clamp01((phaseT - 2.2f) / 1.2f);
                            eOmega.localPosition = new Vector3(0, Mathf.Lerp(3.35f, 2.3f, lean), Mathf.Lerp(0.4f, 1.1f, lean));
                            eOmega.localRotation = Quaternion.Euler(Mathf.Lerp(0f, 35f, lean), 180f, 0);
                            if (eRig != null) { eRig.reaching = true; eRig.reachTarget = player.cam.transform.position; }
                            if (lean >= 1f)
                            {
                                player.laserCd = 0f; player.battery = 100f;
                                finPrompt = "LASER HIM!   ( LEFT CLICK )";
                                subWho = "omega"; sub = "THE SHOW MUST GO ON, SALDGS."; subT = 2.4f;
                                EPhase("qte");
                            }
                        }
                        player.LookToward((eOmegaHead != null ? eOmegaHead.position : eOmega.position + Vector3.up * 3f), dt * 3f);
                    }
                    break;
                case "qte":
                    cageV = Mathf.MoveTowards(cageV, -2.4f, dt * 0.5f);
                    eCage.position += Vector3.up * cageV * dt;
                    if (eRig != null) { eRig.reaching = true; eRig.reachTarget = player.cam.transform.position; }
                    eOmega.localPosition = new Vector3(Mathf.Sin(eT * 7f) * 0.05f, 2.3f - Mathf.Clamp01(phaseT / 4f) * 0.5f, 1.1f);   // he's getting closer
                    if (Mathf.Repeat(phaseT, 0.7f) < dt) Sparks(eCage.TransformPoint(new Vector3(0.35f, 3.8f, 0)), 5);
                    if (endAuto) player.LookToward(eOmegaHead != null ? eOmegaHead.position : eOmega.position + Vector3.up * 3f, 1f);
                    if (phaseT > 6f) { EndDie("Omega pulled you out of the lift."); return; }
                    if (Inp.MouseDown(0))
                    {
                        player.FireLaser();
                        Vector3 head = eOmegaHead != null ? eOmegaHead.position : eOmega.position + Vector3.up * 3.6f;
                        if (endAuto) Debug.Log("PLAYTEST laser angle " + Vector3.Angle(player.cam.transform.forward, head - player.cam.transform.position).ToString("0") + " head=" + head + " cam=" + player.cam.transform.position + " fwd=" + player.cam.transform.forward);
                        if (Vector3.Angle(player.cam.transform.forward, head - player.cam.transform.position) < 34f)
                        {
                            if (eRig != null) { eRig.reaching = false; eRig.Scare(); }
                            Sfx.Play("zap", 1f); Sfx.Play("scream", 1f, 0.55f); Shake(0.8f);
                            subWho = "omega"; sub = "SALDGS!!!"; subT = 2f;
                            finPrompt = "";
                            EPhase("omegafall");
                        }
                        else Say("Aim at his face!", 1.5f);
                    }
                    break;
                case "omegafall":
                    {
                        // the laser hits; he thrashes - and the last cable gives way under him
                        eOmega.localPosition = new Vector3(Mathf.Sin(eT * 25f) * 0.12f, 2.6f, 1.1f);
                        eOmega.localRotation = Quaternion.Euler(-20f + Mathf.Sin(eT * 18f) * 15f, 180f, Mathf.Sin(eT * 13f) * 12f);
                        cageV = Mathf.MoveTowards(cageV, -1f, dt * 2f);
                        eCage.position += Vector3.up * cageV * dt;
                        player.LookToward(eOmega.position + Vector3.up * 2.5f, dt * 3f);
                        if (phaseT > 1.3f)
                        {
                            if (eCables.Count > 1 && eCables[1] != null) eCables[1].gameObject.SetActive(false);
                            Sparks(eCage.TransformPoint(new Vector3(0.35f, 3.8f, 0)), 30);
                            Sfx.Play("zap", 1f, 0.5f); Sfx.Play("slam", 1f, 0.5f); Sfx.Play("creak", 1f, 0.35f); Shake(1.2f);
                            subWho = "omega"; sub = "NO-!"; subT = 1.5f;
                            Say("The last cable SNAPS.", 2f);
                            camPitch = player.cam.transform.eulerAngles.x; if (camPitch > 180f) camPitch -= 360f;
                            fallV = 2f;
                            EPhase("drop");
                        }
                    }
                    break;
                case "drop":
                    {
                        // everything falls: the lift, Omega, and you - into the dark
                        cageV -= 16f * dt;
                        eCage.position += Vector3.up * cageV * dt;
                        eCage.localRotation = Quaternion.Euler(Mathf.Min(25f, phaseT * 22f), 0, 7f + Mathf.Min(12f, phaseT * 9f));
                        // he loses his grip and tumbles just above you
                        eOmega.localPosition = new Vector3(Mathf.Sin(phaseT * 3f) * 0.8f, 3.2f + phaseT * 1.6f, 1.1f);
                        eOmega.localRotation = Quaternion.Euler(phaseT * 140f, 180f + phaseT * 40f, phaseT * 60f);
                        fallV += 21f * dt;
                        camRoll = Mathf.MoveTowards(camRoll, 14f, dt * 12f);
                        var pt = player.transform;
                        pt.position += Vector3.down * fallV * dt;
                        if (eFallGlow == null)
                        {
                            eFallGlow = new GameObject("omega_glow").AddComponent<Light>();
                            eFallGlow.transform.SetParent(eOmega, false); eFallGlow.transform.localPosition = new Vector3(0, 3.2f, 0.6f);
                            eFallGlow.type = LightType.Point; eFallGlow.range = 9f; eFallGlow.intensity = 6f; eFallGlow.color = new Color(1f, 0.15f, 0.1f); eFallGlow.shadows = LightShadows.None;
                        }
                        eFallGlow.intensity = 5f + Mathf.Sin(eT * 30f) * 2f;
                        // looking UP at him as everything falls
                        Vector3 toOm = (eOmega.position + Vector3.up * 2.5f) - player.cam.transform.position;
                        player.cam.transform.rotation = Quaternion.Slerp(player.cam.transform.rotation, Quaternion.LookRotation(toOm) * Quaternion.Euler(0, 0, camRoll), dt * 5f);
                        shake = Mathf.Max(shake, 0.25f);
                        if (Mathf.Repeat(phaseT, 0.3f) < dt) Sparks(eCage.TransformPoint(new Vector3(Random.Range(-1.5f, 1.5f), 3.2f, Random.Range(-1.5f, 1.5f))), 6);
                        if (pt.position.y < EO.y - 46.5f || phaseT > 4f)
                        {
                            fadeA = 1f;
                            Sfx.Play("slam", 1f, 0.45f); Sfx.Play("slam", 1f, 0.3f);
                            shake = 0f;
                            EPhase("black");
                        }
                    }
                    break;
                case "black":
                    fadeA = 1f;
                    if (phaseT > 4f)
                    {
                        SetFlag("finale_done");
                        player.noLaser = false; player.lockMove = false;
                        finPrompt = "";
                        ending = false;
                        state = "glitch";
                    }
                    return;
            }
        }

        // Omega runs the path after you. A sprint keeps you ahead; stop and he closes in.
        void OmegaFollow(float ps, float dt, bool doorBlocks)
        {
            float gap = ps - eOmS;
            bool vent = eOmS > sVentIn - 1.5f && eOmS < sVentOut + 0.5f;
            float spd = gap > 16f ? 8.5f : gap < 5f ? (vent ? 4.3f : 5.0f) : (vent ? 4.8f : 5.6f);
            if (phaseT < 1.2f && ePhase == "seek") spd = 3f;
            if (ePhase == "seek" && gap < 5f) spd = 5.0f;   // right behind you he can't quite close the gap if you keep sprinting
            // in the last room he leaves the path and comes straight at you
            Vector3 ol = ELocal(eOmega.position);
            if (ePhase == "seek" && ol.z > 271f)
            {
                Vector3 to = ELocal(player.transform.position) - ol; to.y = 0;
                if (to.magnitude > 0.1f) { eOmega.rotation = Quaternion.LookRotation(to); eOmega.position += to.normalized * 5.2f * dt; }
                if (eRig != null) eRig.Loop("Run", 1.3f);
                if (Mathf.Repeat(eT, 0.32f) < dt) Sfx.At("step", eOmega.position, 1f);
                return;
            }
            float next = eOmS + spd * dt;
            if (doorBlocks && eDoorShut && !eDoorBroken && next > sDoor - 1.6f)
            {
                next = Mathf.Max(eOmS, sDoor - 1.6f);
                eBangT += dt;
                if (Mathf.Repeat(eBangT, 0.75f) < dt)
                {
                    Sfx.At("slam", EW(10f, 2f, 86f), 1f); Shake(0.35f);
                    if (eDoorL != null) eDoorL.localPosition = new Vector3(9.12f, 0, 86.25f + Random.Range(0.05f, 0.18f));
                    if (eDoorR != null) eDoorR.localPosition = new Vector3(10.88f, 0, 86.25f + Random.Range(0.05f, 0.18f));
                }
                if (eBangT > 28f) BreakDoor();
                spd = 0f;
            }
            eOmS = next;
            PlaceOmega(spd);
            if (spd > 0.1f && Mathf.Repeat(eT, vent ? 0.45f : 0.32f) < dt) Sfx.At("step", eOmega.position, vent ? 0.6f : 1f);
        }

        bool EndCaught()
        {
            if (eOmega == null || !eOmega.gameObject.activeSelf) return false;
            Vector3 a = eOmega.position, b = player.transform.position;
            float r = eOmega.localScale.x < 0.8f ? 1.3f : 1.7f;
            if (MX.Flat(a, b) < r && Mathf.Abs(a.y - b.y) < 3f) { EndDie("Omega caught you."); return true; }
            return false;
        }

        void ShutDoor()
        {
            eDoorShut = true; eHold = 0f;
            eDoorL.localPosition = new Vector3(9.12f, 0, 86.25f);
            eDoorR.localPosition = new Vector3(10.88f, 0, 86.25f);
            ePlanks.gameObject.SetActive(true);
            Sfx.Play("slam", 1f, 0.8f); Sfx.Play("knock", 1f);
            Shake(0.3f);
            finPrompt = "Pull the START RIDE lever!";
            Say("Door barricaded. That won't hold him for long.", 2.5f);
        }

        void BreakDoor()
        {
            if (eDoorBroken) return;
            eDoorBroken = true; eDoorShut = true;
            foreach (var d in new[] { eDoorL, eDoorR }) if (d != null) d.gameObject.SetActive(false);
            if (ePlanks != null) ePlanks.gameObject.SetActive(false);
            Sfx.Play("slam", 1f, 0.5f); Sfx.Play("scream", 0.9f, 0.6f); Shake(1f);
            eOmS = Mathf.Max(eOmS, sDoor - 1f);
            if (eRig != null) eRig.Once("Roar", 1.3f);
            subWho = "omega"; sub = "YOU CAN'T LOCK ME OUT, SALDGS!"; subT = 2.5f;
        }

        void Collapse()
        {
            eCollapsed = true; eHold = 0f;
            finPrompt = "";
            Sfx.Play("zap", 1f, 0.7f); Sfx.Play("slam", 1f, 0.5f); Sfx.Play("creak", 1f, 0.4f); Shake(1.3f);
            for (int i = 0; i < eDebris.Count; i++) eDebrisV[i] = new Vector3(Random.Range(-1f, 1f), -1f, Random.Range(-1f, 1f));
            if (eRig != null) eRig.Scare();
            subWho = "omega"; sub = "NO-!"; subT = 1.5f;
            EPhase("buried");
        }
    }
}
