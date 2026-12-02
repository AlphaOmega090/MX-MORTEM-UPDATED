// MX Mortem - the death fight (after FNAF 2 Reimagined / Poppy Playtime): every MX has its OWN kill, and it HURTS.
// It lunges, you trade punches (your GrabPack fists vs its), it lands the blow that puts you on the floor,
// and from your back you watch it finish you its own way:
//   Omega 090 - his TV face opens into a bear-trap jaw that snaps shut on you
//   Omega 030 - beats you with her teaching stick      Exceller - a black maw full of bone teeth
//   Aagar     - his real jaw: bites and shakes you       Pups     - the whole pack, from every side
//   X - lifts you by the throat   Snickee - snaps your neck   Hush - grabs your face   Tick/Sudden/Echo - claws
// Every hit lands on YOU: blood on your vision, claw slashes, bloodied gloves, a heartbeat that races until it stops.
// Timelines: Resources/Omega/mx_scares.json (the MX_Attack_<who> clips in Omega3D/mx_anims.blend are keyed from it).
using System.Collections.Generic;
using UnityEngine;

namespace MXMortem
{
    public partial class Game
    {
        // ------------------------------------------------------------------ per-MX fight scripts
        class Fight
        {
            public float len = 3.8f, knock = 1.8f, flinch = 1f;
            public bool dark, drop;
            public string ground = "over";
            public readonly List<KeyValuePair<float, string>> ev = new List<KeyValuePair<float, string>>();
            public readonly List<KeyValuePair<float, string>> fin = new List<KeyValuePair<float, string>>();
            public readonly List<KeyValuePair<float, string>> fx = new List<KeyValuePair<float, string>>();
        }
        static Dictionary<string, Fight> fights;
        static Fight FightOf(string kind)
        {
            if (fights == null)
            {
                fights = new Dictionary<string, Fight>();
                var ta = Resources.Load<TextAsset>("Omega/mx_scares");
                var d = ta != null ? J.D(MiniJson.Parse(ta.text)) : null;
                if (d != null)
                    foreach (var kv in d)
                    {
                        var s = J.D(kv.Value); var f = new Fight();
                        f.len = J.GF(s, "len", 3.8f); f.knock = J.GF(s, "knock", 1.8f); f.flinch = J.GF(s, "flinch", 1f);
                        f.ground = J.GS(s, "ground", "over"); f.dark = J.Has(s, "dark"); f.drop = J.Has(s, "drop");
                        foreach (var e in J.L(J.Get(s, "ev"))) { var l = J.L(e); f.ev.Add(new KeyValuePair<float, string>(J.F(l[0]), J.S(l[1]))); }
                        foreach (var e in J.L(J.Get(s, "fin"))) { var l = J.L(e); f.fin.Add(new KeyValuePair<float, string>(J.F(l[0]), J.S(l[1]))); }
                        foreach (var e in J.L(J.Get(s, "fx"))) { var l = J.L(e); f.fx.Add(new KeyValuePair<float, string>(J.F(l[0]), J.S(l[1]))); }
                        fights[kv.Key] = f;
                    }
            }
            return fights.TryGetValue(kind, out var ff) ? ff : (fights.TryGetValue("omega", out var fo) ? fo : new Fight());
        }

        public float SCARE_LEN { get { return fnaf != null ? fnaf.Length : js != null ? js.Length : (sFight != null ? sFight.len : 3.8f) + sIntroLen; } }
        public float sKnock { get { return sFight != null ? sFight.knock : 1.8f; } }
        public float sFlash, sDark;     // read by DrawDeath

        Fight sFight;
        string sKind;
        Transform sArms, sL, sR, sHead, sHand, sForearm, sStick;
        Light sLight, sMouthLight;
        Vector3 sP0, sF, sRight, sCamLocal0, sAim, sJolt;
        float sEyeH, sLastT, sShakeT, sHurt, sHeartT, sRoll, sLift, sYank, sYankSide, sGrabDark;
        bool sFirst, sDeadBeat;
        public float sHitStop;                     // Game.Update slows time while this runs: the impact "hangs"
        Vector3 sJoltV, sRec, sRecV;               // camera kick and its velocity (a spring), the MX's head recoil (a spring)
        float sPushB, sPunchCd, sLastPunch = -9f, sFov0 = 72f, sFovK, sVol0 = 1f, sMuffle, sHaul;
        int sNextHand = -1;
        readonly List<Vector2> sPunches = new List<Vector2>();   // x = when it lands, y = which fist (-1 left, 1 right)
        OmegaRig sRig;
        Transform sGrip;
        Material sGlove, sSleeve;
        readonly HashSet<int> sFired = new HashSet<int>();

        static float Sm(float u) { u = Mathf.Clamp01(u); return u * u * (3f - 2f * u); }
        static float Jab(float t, float te, float outT = 0.09f, float back = 0.16f)
        {
            if (t < te - outT || t > te + back) return 0f;
            return t < te ? Sm((t - (te - outT)) / outT) : 1f - Sm((t - te) / back);
        }
        static float Kick(float t, float te, float rise = 0.04f, float decay = 0.3f)
        {
            if (t < te || t > te + rise + decay) return 0f;
            return t < te + rise ? (t - te) / rise : 1f - Sm((t - te - rise) / decay);
        }

        // ------------------------------------------------------------------ mouths: a bear trap / a maw, built from parts
        class Maw
        {
            public Transform root, upper, lower;
            public readonly List<Transform> strands = new List<Transform>();
            public readonly List<Transform[]> tips = new List<Transform[]>();
            public float open, want, size = 0.5f, grow;
            public Light glow;
        }
        Maw sMaw;

        Maw BuildMaw(float size, Material plate, Material tooth, Material flesh, Material spit, Color glow)
        {
            var m = new Maw { size = size };
            m.root = new GameObject("Maw").transform;
            m.root.SetParent(scare.transform, false);
            m.upper = new GameObject("Upper").transform; m.upper.SetParent(m.root, false);
            m.lower = new GameObject("Lower").transform; m.lower.SetParent(m.root, false);
            // the throat
            MX.Prim(PrimitiveType.Sphere, m.root, new Vector3(0, 0, 0.18f), new Vector3(0.85f, 0.55f, 0.5f), flesh);
            MX.Prim(PrimitiveType.Sphere, m.lower, new Vector3(0, -0.06f, 0.42f), new Vector3(0.38f, 0.1f, 0.5f), flesh);   // tongue
            const int N = 13;
            var upT = new Transform[N]; var loT = new Transform[N];
            for (int j = 0; j < 2; j++)
            {
                var jaw = j == 0 ? m.upper : m.lower;
                float sy = j == 0 ? 1f : -1f;
                for (int i = 0; i < N; i++)
                {
                    float a = Mathf.PI * i / (N - 1);                       // a half circle: the trap's serrated rim
                    var p = new Vector3(Mathf.Cos(a) * 0.5f, 0.02f * sy, Mathf.Sin(a) * 0.5f);
                    var seg = MX.Prim(PrimitiveType.Cube, jaw, p, new Vector3(0.14f, 0.07f, 0.1f), plate).transform;
                    seg.localRotation = Quaternion.Euler(0, -Mathf.Rad2Deg * a + 90f, 0);
                    var th = MX.Prim(PrimitiveType.Cube, jaw, p + new Vector3(0, -0.06f * sy, 0) - new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 0.02f,
                        new Vector3(0.075f, 0.075f, 0.03f), tooth).transform;   // a diamond, half sunk in the rim = a fang
                    th.localRotation = Quaternion.Euler(0, -Mathf.Rad2Deg * a + 90f, 45f);
                    th.localScale = new Vector3(0.07f, 0.07f, 0.03f) * (1f + 0.6f * Mathf.Sin(a));   // the front fangs are the biggest
                    if (j == 0) upT[i] = th; else loT[i] = th;
                }
                // the plate between the rims
                MX.Prim(PrimitiveType.Cube, jaw, new Vector3(0, 0.05f * sy, 0.25f), new Vector3(0.95f, 0.04f, 0.5f), plate);
            }
            MX.Prim(PrimitiveType.Cylinder, m.root, Vector3.zero, new Vector3(0.12f, 0.55f, 0.12f), plate).transform.localRotation = Quaternion.Euler(0, 0, 90);   // hinge pin
            foreach (int i in new[] { 3, 5, 7, 9 })     // drool strung between the fangs
            {
                var s = MX.Prim(PrimitiveType.Cylinder, m.root, Vector3.zero, Vector3.one * 0.015f, spit).transform;
                m.strands.Add(s); m.tips.Add(new[] { upT[i], loT[i] });
            }
            m.glow = new GameObject("MawGlow").AddComponent<Light>();
            m.glow.transform.SetParent(m.root, false);
            m.glow.transform.localPosition = new Vector3(0, 0, 0.3f);
            m.glow.type = LightType.Point; m.glow.color = glow; m.glow.range = 1.2f * size / 0.5f; m.glow.intensity = 0f; m.glow.shadows = LightShadows.None;
            m.root.localScale = Vector3.zero;
            MX.SetLayer(m.root.gameObject, 2);
            return m;
        }

        void MawTick(Maw m, Vector3 eye, float dt, float t)
        {
            if (m == null || sHead == null) return;
            m.grow = Mathf.MoveTowards(m.grow, m.want > 0.01f || m.open > 0.05f ? 1f : m.grow, dt * 4f);
            m.open = Mathf.MoveTowards(m.open, m.want, dt * (m.want < m.open ? 18f : 2.2f));   // creaks open... SNAPS shut
            float tremble = m.open > 0.2f ? Mathf.Sin(t * 60f) * 3f : 0f;
            float ang = 75f * m.open + tremble;
            m.upper.localRotation = Quaternion.Euler(-ang * 0.6f, 0, 0);
            m.lower.localRotation = Quaternion.Euler(ang * 0.4f, 0, 0);
            Vector3 toEye = (eye - sHead.position).normalized;
            m.root.position = sHead.position + toEye * (m.size * 0.55f) - Vector3.up * m.size * 0.1f;
            m.root.rotation = Quaternion.LookRotation(toEye, Vector3.up);
            m.root.localScale = Vector3.one * (m.size * Sm(m.grow)) / Mathf.Max(0.001f, scare.transform.lossyScale.x);
            m.glow.intensity = 3f * m.open;
            for (int i = 0; i < m.strands.Count; i++)
            {
                var a = m.tips[i][0].position; var b = m.tips[i][1].position;
                var s = m.strands[i];
                float d = Vector3.Distance(a, b);
                bool show = m.open > 0.12f && m.open < 0.95f + i * 0.02f;     // they stretch... and snap as it gapes
                s.gameObject.SetActive(show);
                if (!show) continue;
                s.position = (a + b) * 0.5f + Vector3.down * d * 0.08f;
                s.rotation = Quaternion.FromToRotation(Vector3.up, (b - a).normalized);
                s.localScale = Vector3.zero;   // reset, then size in world terms
                var w = m.root.lossyScale.x;
                s.localScale = new Vector3(0.018f, d * 0.5f / Mathf.Max(0.001f, w), 0.018f);
            }
        }

        // ------------------------------------------------------------------ the pup pack
        readonly List<Transform> sPack = new List<Transform>();
        readonly List<float> sPackT = new List<float>();
        readonly List<float> sPackAng = new List<float>();

        // ------------------------------------------------------------------ start
        void StruggleStart(string kind)
        {
            sKind = kind;
            sFight = FightOf(kind);
            sFired.Clear(); sFlash = 0f; sDark = 0f; sFirst = true; sLastT = 0f; sHurt = 0f; sHeartT = 0.2f; sDeadBeat = false;
            sRoll = 0f; sLift = 0f; sYank = 0f; sGrabDark = 0f; sJolt = Vector3.zero;
            sJoltV = Vector3.zero; sRec = sRecV = Vector3.zero; sPushB = 0f; sPunchCd = 0f; sLastPunch = -9f; sFovK = 0f; sMuffle = 0f; sHaul = 0f; sHitStop = 0f;
            sPunches.Clear(); sNextHand = -1;
            sFov0 = player.cam.fieldOfView; sVol0 = AudioListener.volume;
            sSplats.Clear();
            var cam = player.cam.transform;
            sCamLocal0 = cam.localPosition;
            sEyeH = cam.position.y - player.transform.position.y;
            sP0 = player.transform.position;
            sF = cam.forward; sF.y = 0f; if (sF.sqrMagnitude < 0.01f) sF = player.transform.forward; sF.Normalize();
            sRight = Vector3.Cross(Vector3.up, sF);
            sAim = cam.forward;
            player.ShowArms(false);

            scare.transform.SetParent(chRoot != null ? chRoot : null, true);
            scare.transform.position = sP0 + sF * 2.4f;
            scare.transform.rotation = Quaternion.LookRotation(-sF);
            var an = scare.GetComponentInChildren<Animator>();
            bool human = an != null && an.isHuman;
            sHead = human ? an.GetBoneTransform(HumanBodyBones.Head) : null;
            sHand = human ? an.GetBoneTransform(HumanBodyBones.RightHand) : null;
            sForearm = human ? an.GetBoneTransform(HumanBodyBones.RightLowerArm) : null;
            var oldL = scare.GetComponent<Light>();
            Color eye = oldL != null ? oldL.color : Color.white;
            if (oldL != null) Destroy(oldL);
            sRig = scare.GetComponentInChildren<OmegaRig>();
            float hs = human ? an.humanScale * an.transform.lossyScale.y : 1f;

            // its weapon / its mouth
            sMaw = null; sStick = null;
            if (kind == "exceller")
                sMaw = BuildMaw(0.8f * Mathf.Max(0.7f, hs), MX.Mat(new Color(0.03f, 0.03f, 0.04f), 0.5f), MX.Mat(new Color(0.9f, 0.86f, 0.74f), 0.4f),
                    MX.Mat(new Color(0.45f, 0.02f, 0.03f), 0.7f, 1.2f), MX.Mat(new Color(0.7f, 0.65f, 0.6f), 0.9f), new Color(1f, 0.05f, 0.02f));
            if (kind == "teacher" && sHand != null)
            {
                sStick = MX.Prim(PrimitiveType.Cylinder, scare.transform, Vector3.zero, Vector3.one, MX.Mat(new Color(0.45f, 0.28f, 0.13f), 0.3f)).transform;
                MX.SetLayer(sStick.gameObject, 2);
            }
            if (kind == "pup") SpawnPack();
            sGrip = null;
            foreach (var e in sFight.fx) if (e.Value == "headgrab")
            {
                sGrip = new GameObject("GripHands").transform;
                sGrip.SetParent(cam, false);
                var glove = MX.Mat(kind == "omega" ? new Color(0.18f, 0.2f, 0.85f) : new Color(0.3f, 0.3f, 0.32f), 0.4f);
                for (int sd = -1; sd <= 1; sd += 2)
                {
                    var h = new GameObject("Grip").transform; h.SetParent(sGrip, false);
                    h.localPosition = new Vector3(sd * 0.36f, 0.02f, 0.2f);
                    h.localRotation = Quaternion.Euler(0, -sd * 35f, sd * 10f);
                    MX.Prim(PrimitiveType.Cube, h, Vector3.zero, new Vector3(0.09f, 0.34f, 0.26f), glove);                               // palm over your ear
                    for (int fi = 0; fi < 4; fi++)                                                                                     // fingers curling over your face
                        MX.Prim(PrimitiveType.Cube, h, new Vector3(-sd * 0.06f, 0.12f - fi * 0.075f, 0.16f), new Vector3(0.07f, 0.06f, 0.16f), glove).transform.localRotation = Quaternion.Euler(0, sd * 40f, 0);
                    MX.Prim(PrimitiveType.Cube, h, new Vector3(-sd * 0.04f, -0.2f, 0.1f), new Vector3(0.07f, 0.07f, 0.14f), glove);            // thumb under your jaw
                }
                MX.SetLayer(sGrip.gameObject, 2);
                sGrip.gameObject.SetActive(false);
                break;
            }
            sMouthLight = null;
            if (kind == "aagar" && sHead != null)
            {
                sMouthLight = new GameObject("MouthGlow").AddComponent<Light>();
                sMouthLight.transform.SetParent(sHead, false);
                sMouthLight.type = LightType.Point; sMouthLight.color = new Color(1f, 0.12f, 0.08f); sMouthLight.range = 1.4f; sMouthLight.intensity = 0f; sMouthLight.shadows = LightShadows.None;
            }

            // Saldgs' arms: black jacket sleeves, blue GrabPack fists (their own materials: they get bloody)
            sArms = new GameObject("StruggleArms").transform;
            sArms.SetParent(cam, false);
            sSleeve = new Material(MX.Mat(new Color(0.09f, 0.1f, 0.13f), 0.15f));
            sGlove = new Material(MX.Mat(new Color(0.12f, 0.3f, 0.75f), 0.45f));
            var dark = MX.Mat(new Color(0.12f, 0.12f, 0.14f), 0.3f);
            sL = MakeArm("L", sSleeve, sGlove, dark, -1f);
            sR = MakeArm("R", sSleeve, sGlove, dark, 1f);
            var fl = new GameObject("FaceLight").AddComponent<Light>();
            fl.transform.SetParent(chRoot != null ? chRoot : null, false);
            fl.type = LightType.Point; fl.range = 3.5f; fl.intensity = 2.2f; fl.shadows = LightShadows.None;
            fl.color = Color.Lerp(Color.white, eye, 0.45f);
            sLight = fl;
            MX.SetLayer(sArms.gameObject, 2);
            MakeHurtTextures();
            if (!sDidIntro)   // the cinematic snap already played the sting; don't double it
            {
                Sfx.Play("scream", kind == "hush" ? 0.35f : 1f, kind == "pup" ? 1.6f : 1f);
                Sfx.Play("slam", 0.8f);
            }
            StruggleTick(0f);
        }

        Transform MakeArm(string n, Material sleeve, Material hand, Material dark, float side)
        {
            var root = new GameObject("Arm" + n).transform;
            root.SetParent(sArms, false);
            root.localScale = Vector3.one * 0.72f;
            MX.Prim(PrimitiveType.Capsule, root, new Vector3(0, 0, -0.27f), new Vector3(0.11f, 0.25f, 0.11f), sleeve).transform.localRotation = Quaternion.Euler(90f, 0, 0);
            MX.Prim(PrimitiveType.Cylinder, root, new Vector3(0, 0, -0.05f), new Vector3(0.12f, 0.03f, 0.12f), hand).transform.localRotation = Quaternion.Euler(90f, 0, 0);
            MX.Prim(PrimitiveType.Cube, root, new Vector3(0, 0, 0.04f), new Vector3(0.12f, 0.1f, 0.11f), hand);
            for (int f = 0; f < 4; f++)
                MX.Prim(PrimitiveType.Cube, root, new Vector3(-0.04f + f * 0.027f, 0.035f, 0.1f), new Vector3(0.024f, 0.035f, 0.03f), hand);
            MX.Prim(PrimitiveType.Cube, root, new Vector3(side * -0.055f, -0.01f, 0.075f), new Vector3(0.03f, 0.03f, 0.05f), dark);
            return root;
        }

        void SpawnPack()
        {
            foreach (var p in sPack) if (p != null) Destroy(p.gameObject);
            sPack.Clear(); sPackT.Clear(); sPackAng.Clear();
            float[] angs = { 75f, -80f, 145f, -150f };   // left, right, behind-left, behind-right
            for (int i = 0; i < angs.Length; i++)
            {
                var g = new GameObject("PackPup" + i).transform;
                g.SetParent(chRoot != null ? chRoot : null, false);
                MXModel.Build("pup", g, 1f, null);
                MX.SetLayer(g.gameObject, 2);
                var dir = Quaternion.AngleAxis(angs[i], Vector3.up) * sF;
                g.position = sP0 + dir * 2.6f;
                g.rotation = Quaternion.LookRotation(-dir);
                sPack.Add(g); sPackT.Add(0f); sPackAng.Add(angs[i]);
            }
        }

        // ------------------------------------------------------------------ hurting you
        class Splat { public Vector2 pos; public float size, rot, a, drip; public int tex; }
        readonly List<Splat> sSplats = new List<Splat>();
        static Texture2D texSplat, texSplat2, texSlash, texVig;

        static void MakeHurtTextures()
        {
            if (texSplat != null) return;
            texSplat = SplatTex(1234, 256); texSplat2 = SplatTex(98765, 256);
            int S = 256;
            texSlash = new Texture2D(S, S, TextureFormat.RGBA32, false);
            var px = new Color[S * S];
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float a = 0f;
                    for (int k = 0; k < 3; k++)
                    {
                        // three claw rakes, tapered at both ends
                        float u = (x + y) / (2f * S);
                        float d = Mathf.Abs((x - y) / 1.414f - (k - 1) * 34f + Mathf.Sin(u * 9f + k) * 4f);
                        float w = 9f * Mathf.Sin(Mathf.Clamp01(u * 1.15f - 0.05f) * Mathf.PI);
                        a = Mathf.Max(a, Mathf.Clamp01((w - d) / 3f));
                    }
                    px[y * S + x] = new Color(0.55f, 0.0f, 0.02f, a);
                }
            texSlash.SetPixels(px); texSlash.Apply();
            int V = 128;
            texVig = new Texture2D(V, V, TextureFormat.RGBA32, false);
            var pv = new Color[V * V];
            for (int y = 0; y < V; y++)
                for (int x = 0; x < V; x++)
                {
                    float r = new Vector2(x / (V - 1f) - 0.5f, y / (V - 1f) - 0.5f).magnitude * 2f;
                    pv[y * V + x] = new Color(0.25f, 0f, 0f, Mathf.SmoothStep(0f, 1f, (r - 0.62f) / 0.5f));
                }
            texVig.SetPixels(pv); texVig.Apply();
        }

        static Texture2D SplatTex(int seed, int S)
        {
            var rnd = new System.Random(seed);
            System.Func<float> R = () => (float)rnd.NextDouble();
            var blobs = new List<Vector4>();   // x, y, radius, darkness
            for (int i = 0; i < 9; i++) blobs.Add(new Vector4(S * (0.4f + R() * 0.2f), S * (0.4f + R() * 0.2f), S * (0.08f + R() * 0.12f), 1f));
            for (int i = 0; i < 30; i++) { float a = R() * 6.283f, d = S * (0.2f + R() * 0.28f); blobs.Add(new Vector4(S / 2f + Mathf.Cos(a) * d, S / 2f + Mathf.Sin(a) * d, S * (0.006f + R() * 0.025f), 1f)); }
            var tex = new Texture2D(S, S, TextureFormat.RGBA32, false);
            var px = new Color[S * S];
            // drips running down
            var drips = new List<Vector3>();
            for (int i = 0; i < 5; i++) drips.Add(new Vector3(S * (0.35f + R() * 0.3f), S * (0.08f + R() * 0.3f), S * (0.012f + R() * 0.012f)));
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float a = 0f;
                    foreach (var b in blobs) { float d = Mathf.Sqrt((x - b.x) * (x - b.x) + (y - b.y) * (y - b.y)); a = Mathf.Max(a, Mathf.Clamp01((b.z - d) / 2.5f)); }
                    foreach (var dr in drips) if (y > dr.y && y < S * 0.5f && Mathf.Abs(x - dr.x) < dr.z * (0.5f + 0.5f * (y - dr.y) / (S * 0.5f - dr.y))) a = Mathf.Max(a, 0.9f);
                    float n = Mathf.PerlinNoise(x * 0.05f + seed, y * 0.05f);
                    px[y * S + x] = new Color(0.32f + 0.18f * n, 0f, 0.01f, a * 0.92f);
                }
            tex.SetPixels(px); tex.Apply();
            return tex;
        }

        void Hurt(float amount, string how, float side, bool final = false)
        {
            sHurt = Mathf.Min(1f, sHurt + amount);
            int n = final ? 3 : (how == "claw" ? 0 : 1);
            for (int i = 0; i < n; i++)
            {
                var s = new Splat { drip = 0.004f + Random.value * 0.012f };
                float cx = 0.5f + side * (0.18f + Random.value * 0.2f) + (Random.value - 0.5f) * 0.25f;
                if (final && i == 0) cx = 0.5f;
                s.pos = new Vector2(Mathf.Clamp(cx, 0.08f, 0.92f), 0.25f + Random.value * 0.5f);
                s.size = (final && i == 0 ? 0.6f : 0.18f + Random.value * 0.17f);
                s.rot = Random.value * 360f; s.a = 0.85f; s.tex = Random.value < 0.5f ? 0 : 1;
                sSplats.Add(s);
            }
            if (how == "claw" || how == "stick")
            {
                var c = new Splat { pos = new Vector2(0.5f + side * 0.22f, 0.45f + (Random.value - 0.5f) * 0.2f), size = 0.55f, rot = side * 25f + (Random.value - 0.5f) * 40f, a = 1f, tex = 2 };
                sSplats.Add(c);
            }
            sFlash = Mathf.Max(sFlash, final ? 0.7f : 0.35f);
            shake = Mathf.Max(shake, final ? 1.6f : 1f);
            // the hit knocks your head around
            sJoltV += new Vector3((Random.value < 0.5f ? -1f : 1f) * (6f + 8f * Random.value), side * (10f + 10f * Random.value), side * (8f + 10f * Random.value)) * (final ? 1.6f : 1f) * 22f;
            sFovK -= final ? 14f : 8f;
            sHitStop = Mathf.Max(sHitStop, final ? 0.12f : 0.06f);
            if (sGlove != null) sGlove.color = Color.Lerp(new Color(0.12f, 0.3f, 0.75f), new Color(0.35f, 0.03f, 0.05f), sHurt * 0.85f);
            if (sSleeve != null) sSleeve.color = Color.Lerp(new Color(0.09f, 0.1f, 0.13f), new Color(0.2f, 0.02f, 0.03f), sHurt * 0.6f);
            Sfx.Play(how == "stick" ? "knock" : "slam", 1f, how == "stick" ? 0.55f : (how == "claw" ? 1.5f : 1.0f));
            if (how == "claw") Sfx.Play("whoosh", 0.8f, 1.6f);
            if (sRig != null) sRig.Express(final ? "scream" : "claw");   // the MX reacts with its whole body, not just camera shake
            if (final) { Sfx.Play("scream", 1f, sKind == "pup" ? 1.6f : 0.85f); Sfx.Play("stomp", 1f, 0.5f); sDeadBeat = true; }
        }

        // called from DrawDeath while the fight plays
        public void DrawHurt(float w, float h)
        {
            if (texVig == null) return;
            var keep = GUI.color; var mat = GUI.matrix;
            GUI.color = new Color(1, 1, 1, Mathf.Clamp01(0.15f + sHurt * 0.6f));
            GUI.DrawTexture(new Rect(0, 0, w, h), texVig);
            foreach (var s in sSplats)
            {
                var tex = s.tex == 0 ? texSplat : (s.tex == 1 ? texSplat2 : texSlash);
                float sz = s.size * h;
                var c = new Vector2(s.pos.x * w, s.pos.y * h);
                GUI.matrix = mat;
                GUIUtility.RotateAroundPivot(s.rot, c);
                GUI.color = new Color(1, 1, 1, s.a);
                GUI.DrawTexture(new Rect(c.x - sz / 2f, c.y - sz / 2f, sz, sz), tex);
            }
            GUI.matrix = mat;
            if (sGrabDark > 0f) { GUI.color = new Color(0, 0, 0, sGrabDark); GUI.DrawTexture(new Rect(0, 0, w, h), Texture2D.whiteTexture); }
            if (sFight != null && deadT > 0.25f && deadT < sFight.knock - 0.05f)
            {
                GUI.color = Color.white;
                float pulse = 0.6f + 0.4f * Mathf.Sin(Time.unscaledTime * 12f);
                Lbl(new Rect(0, h * 0.82f, w, 44), "FIGHT BACK!  CLICK  (LEFT / RIGHT FIST)", sMid, new Color(1f, 0.85f, 0.85f, pulse));
            }
            GUI.color = keep;
        }

        void Fire(int id, System.Action a) { if (sFired.Add(id)) a(); }

        // ------------------------------------------------------------------ every frame of the fight
        void StruggleTick(float t)
        {
            if (scare == null || sFight == null) return;
            var f = sFight;
            float dt = Mathf.Max(0f, t - sLastT); sLastT = t;
            float tk = f.knock, L = f.len;
            sFlash = Mathf.Max(0f, sFlash - dt * 3f);
            sShakeT = Mathf.Max(0f, sShakeT - dt);
            // your head is on a spring: every hit rocks it, it wobbles back
            for (int it = 0; it < 2; it++)
            {
                float h2 = dt * 0.5f;
                sJoltV += (-170f * sJolt - 13f * sJoltV) * h2; sJolt += sJoltV * h2;
                sRecV += (-260f * sRec - 16f * sRecV) * h2; sRec += sRecV * h2;
            }
            if (sRig != null) sRig.hitRecoil = sRec;
            sFovK = Mathf.Lerp(sFovK, 0f, 1f - Mathf.Exp(-dt * 6f));
            player.cam.fieldOfView = sFov0 + sFovK;
            sPushB = Mathf.MoveTowards(sPushB, 0f, dt * 0.9f);
            sMuffle = Mathf.MoveTowards(sMuffle, 0f, dt * 0.55f);
            AudioListener.volume = sVol0 * (1f - 0.65f * sMuffle);
            sYank = Mathf.MoveTowards(sYank, 0f, dt * 2.5f);
            sGrabDark = Mathf.MoveTowards(sGrabDark, 0f, dt * 1.4f);
            foreach (var s in sSplats) { s.a = Mathf.Max(0.45f, s.a - dt * 0.25f); s.pos.y += s.drip * dt; }   // the blood runs down your vision

            // heartbeat: faster the more you're hurt... until it stops
            if (!sDeadBeat) { sHeartT -= dt; if (sHeartT <= 0f) { Sfx.Play("heart", 0.6f + sHurt * 0.4f, 1f + sHurt * 0.3f); sHeartT = Mathf.Lerp(0.8f, 0.3f, sHurt); } }

            // ---- events: your punches, its punches
            float pushBack = 0f, leanIn = 0f, armsKnock = 0f;
            float jy = 0f, jr = 0f, jp = 0f;
            sPunchCd -= dt;
            if (t > 0.2f && t < tk - 0.05f && sPunchCd <= 0f)
            {
                bool lb = Inp.MouseDown(0), rb = Inp.MouseDown(1);
                if (lb || rb)
                {
                    int sd = lb && !rb ? -1 : (rb && !lb ? 1 : sNextHand);
                    sNextHand = -sd; sPunches.Add(new Vector2(t + 0.09f, sd)); sPunchCd = 0.2f; sLastPunch = t;
                    Sfx.Play("whoosh", 0.5f, 1.5f);
                }
            }
            for (int pi = 0; pi < sPunches.Count; pi++)
            {
                var pu = sPunches[pi];
                if (t >= pu.x) Fire(2000 + pi, () =>
                {
                    // it lands: its head snaps back (Hush doesn't even move), you feel it in your knuckles
                    Sfx.Play("knock", 1f, 0.6f + Random.value * 0.2f); Sfx.Play("stomp", 0.4f, 1.8f);
                    float fl = f.flinch;
                    sRecV += new Vector3(-(70f + 40f * Random.value), -pu.y * (50f + 30f * Random.value), pu.y * 30f) * 9f * fl;
                    sPushB = Mathf.Min(0.45f, sPushB + (0.16f * fl + 0.03f));
                    sHitStop = Mathf.Max(sHitStop, 0.035f);
                    sJoltV += new Vector3(3f, pu.y * -4f, 0) * 20f;
                });
            }
            pushBack += sPushB;
            for (int i = 0; i < f.ev.Count; i++)
            {
                float te = f.ev[i].Key; string ty = f.ev[i].Value;
                if (ty.StartsWith("pl"))
                {
                    float sd = ty == "plR" ? 1f : -1f;
                    if (t >= te - 0.09f) Fire(i, () => { if (t - sLastPunch > 0.5f) sPunches.Add(new Vector2(te, sd)); });   // you froze - Saldgs swings on instinct
                }
                else if (ty.StartsWith("mx"))
                {
                    float side = ty == "mxL" ? 1f : -1f;
                    if (t >= te) Fire(i, () => { Hurt(0.12f, "blood", side); });
                    leanIn += Jab(t, te, 0.12f, 0.2f) * 0.12f;
                    armsKnock = Mathf.Max(armsKnock, Kick(t, te, 0.03f, 0.35f));
                }
                else if (ty == "screech")
                {
                    if (t >= te) Fire(i, () => { Sfx.Play("scream", 0.9f, 1.35f); sShakeT = 0.55f; });
                }
            }
            // ---- the knockdown, and hitting the floor
            if (t >= tk) Fire(100, () => { Sfx.Play("whoosh", 0.8f, 0.7f); Hurt(0.15f, "blood", Random.value < 0.5f ? -1f : 1f); });
            if (t >= tk + 0.5f) Fire(101, () => { Sfx.Play("stomp", 1f, 0.6f); Sfx.Play("slam", 0.5f, 0.5f); shake = 1.2f; sJoltV += new Vector3(12f, 0, 6f) * 25f; sHitStop = 0.08f; sMuffle = 1f; Sfx.Play("tone0", 0.25f, 5.5f); });   // your head hits the floor: ears ring, sound goes dull
            // concussion: your vision blacks out and swims back, twice
            float blink = Mathf.Max(Mathf.Sin(Mathf.Clamp01((t - tk - 0.55f) / 0.35f) * Mathf.PI) * 0.8f, Mathf.Sin(Mathf.Clamp01((t - tk - 1.1f) / 0.3f) * Mathf.PI) * 0.5f);
            if (t > tk + 0.5f) sGrabDark = Mathf.Max(sGrabDark, blink);
            float kk = Kick(t, tk, 0.04f, 0.4f);
            jr += 25f * kk; jp -= 14f * kk;
            // its finisher moves (the clip's strikes) knock your view
            for (int i = 0; i < f.fin.Count; i++)
            {
                float k = Kick(t, f.fin[i].Key, 0.03f, 0.3f);
                string ty = f.fin[i].Value;
                if (ty == "screech" && t >= f.fin[i].Key) Fire(300 + i, () => { Sfx.Play("scream", 1f, 1.35f); sShakeT = 0.6f; });
                if (ty == "laugh" && t >= f.fin[i].Key) Fire(300 + i, () => { Sfx.Play("scream", 0.3f, 2.3f); });
                armsKnock = Mathf.Max(armsKnock, k);
            }

            // ---- the kill moments (what it does TO you)
            float lastFx = -1f; for (int i = 0; i < f.fx.Count; i++) lastFx = Mathf.Max(lastFx, f.fx[i].Key);
            for (int i = 0; i < f.fx.Count; i++)
            {
                float te = f.fx[i].Key; string ty = f.fx[i].Value;
                bool last = Mathf.Approximately(te, lastFx);
                float side = (i % 2 == 0) ? -1f : 1f;
                if (t < te) continue;
                int id = 500 + i;
                switch (ty)
                {
                    case "blood": Fire(id, () => Hurt(last ? 0.5f : 0.14f, "blood", side, last)); break;
                    case "claw": Fire(id, () => Hurt(last ? 0.5f : 0.12f, "claw", side, last)); break;
                    case "stick": Fire(id, () => Hurt(last ? 0.5f : 0.16f, "stick", side, last)); break;
                    case "stomp": Fire(id, () => { Hurt(last ? 0.5f : 0.25f, "blood", 0f, last); sJoltV += new Vector3(25f, 0, 0) * 25f; Sfx.Play("stomp", 1f, 0.5f); sHitStop = 0.1f; }); break;
                    case "trap_open": case "maw_open": Fire(id, () => { if (sMaw != null) sMaw.want = 1f; Sfx.Play("creak", 1f, 0.6f); }); break;
                    case "trap_snap": case "maw_snap":
                        Fire(id, () => { if (sMaw != null) sMaw.want = 0f; Sfx.Play("slam", 1f, 0.6f); Sfx.Play("knock", 1f, 0.4f); Hurt(last ? 0.5f : 0.25f, "blood", 0f, last); }); break;
                    case "jaw_open": Fire(id, () => { if (scare != null) { var rg = scare.GetComponentInChildren<OmegaRig>(); if (rg != null) rg.jawForce = 1.9f; } Sfx.Play("creak", 0.6f, 1.2f); }); break;
                    case "jaw_snap":
                        Fire(id, () => { if (scare != null) { var rg = scare.GetComponentInChildren<OmegaRig>(); if (rg != null) rg.jawForce = 0f; } Sfx.Play("slam", 1f, 1.4f); Hurt(last ? 0.5f : 0.18f, "blood", side, last); }); break;
                    case "armbite": Fire(id, () => { sYank = 1f; sYankSide = side; Hurt(0.15f, "blood", side); Sfx.Play("slam", 0.8f, 1.6f); }); break;
                    case "facegrab": Fire(id, () => { sGrabDark = 0.9f; Hurt(0.1f, "blood", 0f); sJoltV += new Vector3(18f, 0, 0) * 25f; Sfx.Play("slam", 0.7f, 0.8f); }); break;
                    case "headbutt": Fire(id, () => { Hurt(last ? 0.5f : 0.25f, "blood", 0f, last); sJoltV += new Vector3(-30f, 0, (Random.value - 0.5f) * 30f) * 25f; sGrabDark = Mathf.Max(sGrabDark, 0.55f); sHitStop = 0.1f; Sfx.Play("knock", 1f, 0.5f); }); break;
                    case "headgrab": Fire(id, () => { if (sGrip != null) sGrip.gameObject.SetActive(true); Sfx.Play("slam", 0.7f, 0.6f); Sfx.Play("creak", 0.8f, 0.4f); sJoltV += new Vector3(-20f, 0, 0) * 25f; }); break;
                    case "neck":
                        Fire(id, () => { Sfx.Play("knock", 1f, 0.3f); Sfx.Play("knock", 0.9f, 0.45f); Sfx.Play("slam", 0.8f, 1.8f); sDeadBeat = true; sFlash = 0.35f; sHitStop = 0.09f; AudioListener.volume = 0f; }); break;
                    case "choke": Fire(id, () => { Sfx.Play("creak", 0.9f, 0.5f); }); break;
                    case "pack": Fire(id, () => { Sfx.Play("scream", 0.6f, 1.8f); }); break;
                }
            }
            // Snickee: the neck - the view wrenches round, then nothing
            float neckT = -1f; foreach (var e in f.fx) if (e.Value == "neck") neckT = e.Key;
            if (neckT > 0f && t >= neckT) { sRoll = Mathf.Lerp(0f, 150f, Sm((t - neckT) / 0.1f)); sGrabDark = Mathf.Max(sGrabDark, Sm((t - neckT - 0.22f) / 0.1f)); }
            // Omega hauls you up off the floor by your head, to his screen
            float grabT = -1f; foreach (var e in f.fx) if (e.Value == "headgrab") grabT = e.Key;
            sHaul = grabT > 0f && t >= grabT ? Sm((t - grabT) / 0.4f) * (neckT > 0f && t > neckT + 0.15f ? 1f - Sm((t - neckT - 0.15f) / 0.3f) : 1f) : 0f;
            // X: lifted off the floor by the throat, vision closing in
            float chokeT = -1f; foreach (var e in f.fx) if (e.Value == "choke") chokeT = e.Key;
            float choke = chokeT > 0f && t >= chokeT && t < tk + 0.05f ? Sm((t - chokeT) / 0.2f) : 0f;
            sLift = Mathf.MoveTowards(sLift, choke * 0.5f, dt * 3f);
            if (choke > 0f) { sGrabDark = Mathf.Max(sGrabDark, 0.45f * choke); jp -= 10f * choke; jr += Mathf.Sin(t * 40f) * 3f * choke; }
            if (sShakeT > 0f) { jy += Mathf.Sin(t * 70f) * 6f; jr += Mathf.Sin(t * 53f) * 5f; }
            if (f.dark) sDark = Mathf.Lerp(0f, 0.72f, Sm((t - tk) / 1.2f));

            // ---- your eyes: standing (or lifted by the throat), then thrown onto your back
            float fall = Sm((t - tk - 0.05f) / 0.45f);
            fall = fall * fall;
            float bounce = t > tk + 0.5f ? Mathf.Sin(Mathf.Min(1f, (t - tk - 0.5f) / 0.25f) * Mathf.PI) * 0.06f : 0f;
            Vector3 eyeStand = sP0 + Vector3.up * (sEyeH + sLift);
            Vector3 eyeFloor = sP0 - sF * 0.55f + Vector3.up * (0.26f + bounce);
            Vector3 eye = Vector3.Lerp(eyeStand, eyeFloor, fall);
            if (sHaul > 0f && sHead != null)
            {
                Vector3 hd = sHead.position, toE = eye - hd; toE.y = 0f; if (toE.sqrMagnitude < 0.001f) toE = -sF; toE.Normalize();
                eye = Vector3.Lerp(eye, hd + toE * 0.75f - Vector3.up * 0.1f + new Vector3(Mathf.Sin(t * 40f), Mathf.Sin(t * 33f), 0) * 0.01f, sHaul * 0.9f);   // dangling, kicking
            }
            player.cam.transform.position = eye;

            // ---- the MX
            bool pup = sKind == "pup";
            float dist;
            if (t < tk + 0.2f) dist = Mathf.Lerp(pup ? 1.8f : 2.4f, pup ? 0.75f : (choke > 0f ? 0.7f : 0.95f), Sm(t / 0.25f)) + pushBack - leanIn;
            else dist = Mathf.Lerp(0.95f, pup ? 0.7f : 0.85f, Sm((t - tk - 0.2f) / 0.6f)) - Sm((t - (lastFx > 0f ? lastFx : L - 0.4f) + 0.35f) / 0.35f) * (pup ? 0.15f : 0.3f);
            Vector3 eyeFlat = new Vector3(eye.x, sP0.y, eye.z);
            Vector3 want = eyeFlat + sF * dist;
            Vector3 pos = scare.transform.position;
            Vector3 headNow = sHead != null ? sHead.position : pos;
            Vector3 corr = want - new Vector3(headNow.x, sP0.y, headNow.z);
            Vector3 goal = new Vector3(pos.x + corr.x, sP0.y, pos.z + corr.z);
            if (f.drop) goal.y = sP0.y + 3.6f * (1f - Sm(t / 0.32f));
            if (pup) goal.y = sP0.y + (t < tk ? 0f : Mathf.Sin(Sm((t - tk) / 0.45f) * Mathf.PI) * 0.5f);
            scare.transform.position = sFirst ? goal : Vector3.Lerp(pos, goal, 1f - Mathf.Exp(-dt * 18f));
            Vector3 toEye = eye - scare.transform.position; toEye.y = 0f;
            if (toEye.sqrMagnitude > 0.001f) scare.transform.rotation = Quaternion.LookRotation(toEye.normalized);

            // ---- its mouth / its stick
            MawTick(sMaw, eye, dt, t);
            if (sMouthLight != null && sHead != null)
            {
                var rg = scare.GetComponentInChildren<OmegaRig>();
                float jo = rg != null && rg.jawForce > 1f ? 1f : 0f;
                sMouthLight.intensity = Mathf.MoveTowards(sMouthLight.intensity, 4f * jo, dt * 20f);
                sMouthLight.transform.position = sHead.position + (eye - sHead.position).normalized * 0.35f - Vector3.up * 0.1f;
            }
            if (sStick != null && sHand != null)
            {
                Vector3 dir = sForearm != null ? (sHand.position - sForearm.position).normalized : scare.transform.forward;
                float len = 1.15f * Mathf.Max(0.8f, scare.transform.lossyScale.y);
                sStick.position = sHand.position + dir * len * 0.45f;
                sStick.rotation = Quaternion.FromToRotation(Vector3.up, dir);
                var ls = scare.transform.lossyScale.x;
                sStick.localScale = new Vector3(0.045f, len * 0.5f, 0.045f) / Mathf.Max(0.001f, ls);
            }

            // ---- the pack: pups leap in from every side and drag you down
            Vector3 packAim = Vector3.zero; float packW = 0f;
            float packT0 = -1f; foreach (var e in f.fx) if (e.Value == "pack") packT0 = e.Key;
            for (int i = 0; i < sPack.Count; i++)
            {
                var p = sPack[i]; if (p == null) continue;
                float lt = packT0 + 0.16f * i;
                var dir = Quaternion.AngleAxis(sPackAng[i], Vector3.up) * sF;
                Vector3 start = sP0 + dir * 2.6f;
                Vector3 onYou = t < tk ? eyeStand + dir * 0.5f - Vector3.up * (0.55f + 0.1f * i) : eyeFloor + dir * 0.45f + Vector3.up * 0.02f;
                float u = packT0 < 0f ? 0f : Sm((t - lt) / 0.3f);
                Vector3 pp = Vector3.Lerp(start, onYou, u) + Vector3.up * Mathf.Sin(u * Mathf.PI) * 0.6f;
                if (u >= 1f) pp += new Vector3(Mathf.Sin(t * 47f + i) * 0.03f, Mathf.Sin(t * 39f + i * 2f) * 0.02f, 0);   // worrying at you
                p.position = pp;
                Vector3 look = eye - pp; float pitch = Mathf.Clamp(-Mathf.Atan2(look.y, new Vector2(look.x, look.z).magnitude) * Mathf.Rad2Deg, -30f, 30f); look.y = 0f;
                if (look.sqrMagnitude > 0.001f) p.rotation = Quaternion.LookRotation(look.normalized) * Quaternion.Euler(pitch + Mathf.Sin(t * 30f + i) * 12f * u, 0, Mathf.Sin(t * 41f + i) * 15f * u);
                if (packT0 >= 0f && t >= lt + 0.28f) Fire(700 + i, () => Hurt(0.1f, i % 2 == 0 ? "claw" : "blood", Vector3.Dot(dir, sRight) > 0 ? 1f : -1f));
                float wAim = Mathf.Clamp01(1f - Mathf.Abs(t - (lt + 0.15f)) / 0.22f) * 0.8f;   // your head whips to each one as it hits you
                if (wAim > packW) { packW = wAim; packAim = (pp - eye).normalized; }
            }

            // ---- what you look at: its face; jolted by every hit; rolled while you lie there
            Vector3 face = sHead != null ? sHead.position : scare.transform.position + Vector3.up * 0.75f;
            Vector3 aimWant = (face - eye).normalized;
            if (packW > 0f) aimWant = Vector3.Slerp(aimWant, packAim, packW * 0.75f);
            if (sYank > 0f) aimWant = Vector3.Slerp(aimWant, (sRight * sYankSide - Vector3.up * 0.6f + sF * 0.4f).normalized, sYank * 0.45f);   // it's got your arm
            sAim = sFirst ? aimWant : Vector3.Slerp(sAim, aimWant, 1f - Mathf.Exp(-dt * 11f));
            if (sLight != null) sLight.transform.position = Vector3.Lerp(eye, face, 0.55f) + Vector3.up * 0.35f;
            float lieRoll = 14f * fall;
            player.cam.transform.rotation = Quaternion.LookRotation(sAim, Vector3.up) * Quaternion.Euler(jp + sJolt.x, jy + sJolt.y, jr + sJolt.z + lieRoll + sRoll);
            sFirst = false;

            if (sGrip != null && sGrip.gameObject.activeSelf) sGrip.localPosition = new Vector3(Mathf.Sin(t * 45f) * 0.006f, Mathf.Sin(t * 38f) * 0.006f, 0) + Vector3.forward * (-0.05f * (1f - Sm((t - grabT) / 0.25f)));
            // ---- your arms
            float raise = Sm((t - 0.12f) / 0.2f);
            float flail = Sm((t - tk) / 0.15f) * (1f - Sm((t - tk - 0.45f) / 0.25f));
            float floorPush = Sm((t - tk - 0.55f) / 0.3f);
            float flungOut = Sm((t - ((lastFx > 0f ? lastFx : L - 0.4f) - 0.05f)) / 0.2f);
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1f : 1f;
                var a = i == 0 ? sL : sR;
                if (a == null) continue;
                float jab = 0f;
                foreach (var pu in sPunches) if ((pu.y < 0f) == (i == 0)) jab = Mathf.Max(jab, Jab(t, pu.x));
                float tremble = Mathf.Sin(t * (66f + i * 11f)) * 0.012f * (floorPush + 0.4f * raise + choke);
                Vector3 down = new Vector3(side * 0.3f, -0.75f, 0.3f);
                Vector3 guard = new Vector3(side * 0.15f, -0.17f, 0.33f);
                Vector3 punch = new Vector3(side * 0.04f, -0.03f, 0.66f);
                Vector3 wide = new Vector3(side * 0.42f, 0.12f, 0.28f);
                Vector3 push = new Vector3(side * 0.17f, -0.06f, 0.46f);
                Vector3 clutch = new Vector3(side * 0.08f, -0.02f, 0.3f);     // clawing at the hand on your throat
                Vector3 flung = new Vector3(side * 0.85f, -0.6f, 0.2f);
                Vector3 p = Vector3.Lerp(down, guard, raise);
                p = Vector3.Lerp(p, punch, jab);
                p = Vector3.Lerp(p, clutch, Mathf.Max(choke, sHaul));
                p = Vector3.Lerp(p, wide, flail);
                p = Vector3.Lerp(p, push, floorPush);
                p += new Vector3(side * 0.09f, -0.07f, -0.06f) * armsKnock;
                if (sYank > 0f && Mathf.Sign(side) == Mathf.Sign(sYankSide)) p += new Vector3(side * 0.3f, -0.25f, 0.15f) * sYank + new Vector3(Mathf.Sin(t * 50f), Mathf.Sin(t * 43f), 0) * 0.03f * sYank;   // bitten and shaken
                p = Vector3.Lerp(p, flung, flungOut);
                a.localPosition = p + new Vector3(tremble, tremble * 0.5f, 0);
                a.localRotation = Quaternion.Euler(-28f * raise * (1f - jab) - 4f * jab + 40f * flungOut, side * (-8f + 6f * jab - 25f * flungOut), side * (-10f + 50f * flail + 60f * flungOut));
            }
        }

        void StruggleEnd()
        {
            KillCleanup();
            if (sArms != null) { Destroy(sArms.gameObject); sArms = null; sL = sR = null; }
            if (sLight != null) { Destroy(sLight.gameObject); sLight = null; }
            foreach (var p in sPack) if (p != null) Destroy(p.gameObject);
            sPack.Clear();
            sMaw = null; sStick = null;
            if (player != null && player.cam != null) { player.cam.transform.localPosition = sCamLocal0; player.cam.fieldOfView = sFov0; }
            AudioListener.volume = sVol0;
            sHitStop = 0f;
            Time.timeScale = 1f;
            if (sGrip != null) { Destroy(sGrip.gameObject); sGrip = null; }
            sFlash = 0f; sDark = 0f; sGrabDark = 0f;
            sSplats.Clear();
        }
    }
}
