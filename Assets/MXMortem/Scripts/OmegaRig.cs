// MX Mortem - Omega 090's real 3D model (made in Blender) with Mixamo animations played through Unity's Humanoid retargeting.
// Falls back to the old primitive placeholder if the model files are missing from Resources/Omega.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace MXMortem
{
    public class OmegaRig : MonoBehaviour
    {
        const float HEIGHT = 4.6f; // towers over the other MXs even when hunched over
        static readonly string[] CLIPS = { "Run", "Roar", "JumpAttack", "Climb", "Sneak" };
        // natural moves for the other MXs (Mixamo clips dropped into Resources/Omega/Anims as MX_<name>.fbx)
        static readonly string[] MXCLIPS = { "Walk", "Idle", "Jog", "Look", "Creep" };
        public bool isOmega = true;
        public string kind2 = "";
        public string who = "";   // which MX: lets Resources/Omega/Anims/MX_Walk_<who>.fbx override the shared clip   // "creep" = creeps instead of walking on patrol (Tick, Sudden, Hush)
        float lookT, stillT = 9f;

        public Animator anim;
        public Transform head;
        Renderer screenR;
        Material screenM;
        Texture2D calmTex, redTex, crackTex, atlas;
        public bool asleep;
        Transform jaw; Quaternion jawRest; float jawOpen;
        public float jawForce = -1f;
        public Vector3 hitRecoil;                // set by the death fight each frame            // the death fight drives the jaw: 0 = shut, 1.8 = gaping
        public bool HasJaw { get { return jaw != null; } }   // Aagar's opening mouth
        public bool reaching;        // Aagar: one arm stretched out, grabbing for you while he runs
        public Vector3 reachTarget;
        float reachW;
        public bool friendly;   // on display / not switched on yet: stands tall and still, smiling (like Huggy in the lobby)
        HumanPoseHandler hph;
        HumanPose restPose;
        bool posed, hasRest;
        Transform meshT;
        Vector3 meshHome;
        float footY;   // height of the lowest foot bone above his feet origin in the bind pose
        int face = -1, rest, jsI;
        readonly List<int> seq = new List<int>();
        float blinkT = 3f, glanceT = 2f, staticT = 6f, talkT, faceT;
        GameObject cracks;

        // Expressive horror poses: retargeted Humanoid muscles layered on top of whatever clip is playing.
        Expression expr; float exprW, exprPhase;
        HumanPose exprPose; float[] exprMuscles;

        PlayableGraph graph;
        AnimationMixerPlayable mix;
        readonly List<AnimationClipPlayable> ps = new List<AnimationClipPlayable>();
        readonly Dictionary<string, int> idx = new Dictionary<string, int>();
        float[] w;
        int cur = -1;
        float oneShotT;
        bool wasChase, red, scared;
        float headYaw, glitchT;
        string mode = "";

        // Builds Omega under parent (feet at the parent's origin, facing +Z). Returns the head bone, or null if the model isn't there.
        // kind: "omega" (Omega 090) or "aagar" (the beagle) - both share the same humanoid rig and animations
        public static Transform Build(Transform parent, float scale, string kind = "omega")
        {
            // the other MXs built from turnaround sheets: model + texture name, and height in metres
            string other = kind == "aagar" ? "Aagar" : kind == "kabob" ? "Kabob" : kind == "teacher" ? "Omega030" : kind == "snicker" ? "Snickee" : SheetName(kind);
            bool dog = other != null;
            float height = kind == "aagar" ? 3.4f : kind == "kabob" ? 2.75f : kind == "teacher" ? 3.75f : kind == "snicker" ? 3.75f : SheetHeight(kind, HEIGHT);   // Omega 030 7 ft   // Aagar 11 ft, Kabob 9 ft
            var prefab = Resources.Load<GameObject>(dog ? "Omega/" + other + "_Rigged" : "Omega/Omega090_Rigged");
            if (prefab == null) return null;
            bool still = parent != null && parent.name == "omega_cutout"; // the cardboard standee doesn't move

            var root = new GameObject("model_omega").transform;
            root.SetParent(parent, false);
            root.localScale = Vector3.one * scale;
            var inst = Instantiate(prefab, root, false);
            inst.name = "omega_mesh";

            var an = inst.GetComponent<Animator>();
            if (an == null) an = inst.AddComponent<Animator>();
            an.applyRootMotion = false;
            an.cullingMode = AnimatorCullingMode.AlwaysAnimate;

            // face +Z: point the feet forward
            if (an.isHuman)
            {
                var lf = an.GetBoneTransform(HumanBodyBones.LeftFoot);
                var lt = an.GetBoneTransform(HumanBodyBones.LeftToes);
                if (lf != null && lt != null)
                {
                    Vector3 f = root.InverseTransformDirection(lt.position - lf.position);
                    f.y = 0f;
                    if (f.sqrMagnitude > 1e-8f)
                        inst.transform.localRotation = Quaternion.Euler(0, Vector3.SignedAngle(f, Vector3.forward, Vector3.up), 0) * inst.transform.localRotation;
                }
            }

            // materials: textured body, glowing TV screen with the real face
            var rig = root.gameObject.AddComponent<OmegaRig>();
            rig.anim = an;
            rig.friendly = parent != null && parent.name.StartsWith("pod_"); // the show mascot on his pedestal
            rig.isOmega = !dog;
            rig.who = kind;
            rig.kind2 = kind == "tick" || kind == "sudden" || kind == "hush" ? "creep" : "";
            rig.calmTex = Resources.Load<Texture2D>("Omega/omega_screen");
            rig.redTex = Resources.Load<Texture2D>("Omega/omega_screen_red");
            rig.crackTex = Resources.Load<Texture2D>("Omega/omega_cracks");
            rig.atlas = Resources.Load<Texture2D>(kind == "teacher" ? "Omega/omega030_face_atlas" : "Omega/omega_face_atlas");   // Omega 030 has her own face sheet
            var bodyTex = Resources.Load<Texture2D>(dog ? "Omega/" + other + "_BaseColor" : "Omega/Omega090_BaseColor");
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            if (lit == null) lit = Shader.Find("Standard");
            var bodyM = new Material(lit);
            bodyM.SetColor("_BaseColor", Color.white);
            bodyM.color = Color.white;
            if (bodyTex != null) { bodyM.SetTexture("_BaseMap", bodyTex); bodyM.mainTexture = bodyTex; }
            bodyM.SetFloat("_Smoothness", kind == "teacher" ? 0.04f : 0.22f);   // Omega 030: matte, so her black hair stays black
            bodyM.SetFloat("_Glossiness", 0.22f);
            foreach (var r in inst.GetComponentsInChildren<Renderer>(true))
            {
                if (r.name.StartsWith("Screen"))
                {
                    rig.screenR = r;
                    var m = new Material(lit);
                    m.SetColor("_BaseColor", new Color(0.05f, 0.05f, 0.05f));
                    m.SetFloat("_Smoothness", 0.85f);
                    m.EnableKeyword("_EMISSION");
                    m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                    m.SetTexture("_EmissionMap", rig.atlas != null ? rig.atlas : rig.calmTex);
                    if (rig.atlas != null) m.SetTexture("_BaseMap", rig.atlas);
                    m.SetColor("_EmissionColor", Color.white * 1.6f);
                    rig.screenM = m;
                    r.sharedMaterial = m;
                }
                else
                {
                    var mats = new Material[r.sharedMaterials.Length];
                    for (int i = 0; i < mats.Length; i++) mats[i] = bodyM;
                    r.sharedMaterials = mats;
                    var sk = r as SkinnedMeshRenderer;
                    if (sk != null) sk.updateWhenOffscreen = true;
                }
            }

            // Omega 090: a slimmer waist and belly, like the turnaround sheet (the generated mesh came out pot-bellied)
            // (the slimmer waist and the cut-away underarm webbing are now baked into Omega090_Rigged.fbx itself)

            // size: exactly 8 ft (times scale), feet on the floor, hips centred
            var b = MeasureBounds(inst);
            if (b.size.y > 0.001f) inst.transform.localScale *= height * root.lossyScale.y / b.size.y;
            b = MeasureBounds(inst);
            var hips = an.isHuman ? an.GetBoneTransform(HumanBodyBones.Hips) : null;
            Vector3 c = hips != null ? hips.position : b.center;
            Vector3 off = root.InverseTransformVector(new Vector3(c.x, b.min.y, c.z) - root.position);
            inst.transform.localPosition -= off;

            // a soft glow from the screen
            rig.head = an.isHuman ? an.GetBoneTransform(HumanBodyBones.Head) : null;
            if (rig.screenR != null)
            {
                var gl = new GameObject("screen_glow").AddComponent<Light>();
                gl.transform.SetParent(rig.screenR.transform, false);
                gl.transform.position = rig.screenR.bounds.center + root.forward * 0.35f;
                gl.type = LightType.Point;
                gl.range = 3f;
                gl.intensity = 1.2f;
                gl.color = new Color(0.35f, 0.95f, 1f);
                gl.shadows = LightShadows.None;
            }

            if (an.isHuman && an.avatar != null)
            {
                rig.hph = new HumanPoseHandler(an.avatar, an.transform);
                rig.hph.GetHumanPose(ref rig.restPose);   // the bind pose: legs straight, feet on the floor
                rig.hasRest = true;
                rig.meshT = inst.transform;
                rig.meshHome = inst.transform.localPosition;
                rig.footY = height * root.lossyScale.y * 0.025f;   // ankle/toe joints sit just above the soles
            }
            foreach (var tr in inst.GetComponentsInChildren<Transform>(true)) if (tr.name == "Jaw") { rig.jaw = tr; rig.jawRest = tr.localRotation; }
            if (!still) rig.InitGraph();
            return rig.head != null ? rig.head : root;
        }

        // standing tall and still: arms hanging relaxed at his sides, elbows soft, head tilted down at the visitors with a friendly lean
        static readonly Dictionary<string, float> POSE = new Dictionary<string, float> {
            { "Left Arm Down-Up", -0.55f }, { "Right Arm Down-Up", -0.55f },
            { "Left Arm Front-Back", 0.12f }, { "Right Arm Front-Back", 0.12f },
            { "Left Forearm Stretch", 0.72f }, { "Right Forearm Stretch", 0.72f },
            { "Left Forearm Twist In-Out", 0.25f }, { "Right Forearm Twist In-Out", 0.25f },
            { "Left Shoulder Down-Up", -0.1f }, { "Right Shoulder Down-Up", -0.1f },
            { "Chest Front-Back", 0.04f }
            };

        void FriendlyPose()
        {
            if (hph == null) return;
            var hp = restPose;
            hp.muscles = (float[])restPose.muscles.Clone();
            for (int i = 0; i < HumanTrait.MuscleCount && i < hp.muscles.Length; i++)
            {
                float v;
                if (POSE.TryGetValue(HumanTrait.MuscleName[i], out v)) hp.muscles[i] = v;
            }
            hph.SetHumanPose(ref hp);
            // feet flat on the pedestal, not floating
            if (meshT != null)
            {
                float want = transform.position.y + footY;
                meshT.position += Vector3.up * (want - LowestFoot());
            }
        }

        // -------------------------------------------------------------------------------------------
        // EXPRESSIVE POSES. The clips give us the walk / attack cycle; these muscles give us the acting:
        // arms thrown overhead, a clawing reach, a crouch, a snapped head, fingers splayed wide.
        // Humanoid muscles are rig-independent, so the same pose reads on Omega, the sheet MXs and Aagar.
        class Expression
        {
            public string name;
            public float[] m;          // NaN = leave the animated value alone
            public float shake;        // size of the never-still horror twitch
            public float speed;
        }

        static Dictionary<string, int> muscleIndex;
        static Dictionary<string, Expression> expressions;

        static int MI(string name)
        {
            if (muscleIndex == null)
            {
                muscleIndex = new Dictionary<string, int>();
                for (int i = 0; i < HumanTrait.MuscleCount; i++) muscleIndex[HumanTrait.MuscleName[i]] = i;
            }
            int v;
            return muscleIndex.TryGetValue(name, out v) ? v : -1;
        }

        static Expression P(string name, float shake, float speed, params object[] kv)
        {
            var e = new Expression { name = name, shake = shake, speed = speed, m = new float[HumanTrait.MuscleCount] };
            for (int i = 0; i < e.m.Length; i++) e.m[i] = float.NaN;
            for (int i = 0; i + 1 < kv.Length; i += 2)
            {
                string k = kv[i] as string;
                if (k == null || !(kv[i + 1] is float)) continue;
                int mi = MI(k);
                if (mi >= 0) e.m[mi] = (float)kv[i + 1];
            }
            return e;
        }

        static void InitExpressions()
        {
            if (expressions != null) return;
            expressions = new Dictionary<string, Expression>();
            const string LA = "Left Arm Down-Up", RA = "Right Arm Down-Up";
            const string LF = "Left Arm Front-Back", RF = "Right Arm Front-Back";
            const string LS = "Left Forearm Stretch", RS = "Right Forearm Stretch";
            const string LH = "Left Hand Down-Up", RH = "Right Hand Down-Up";

            expressions["clear"] = P("clear", 0f, 1f);
            expressions["idle"] = P("idle", 0.12f, 1f,
                LA, -0.48f, RA, -0.48f, LF, 0.10f, RF, 0.10f, LS, 0.62f, RS, 0.62f,
                "Left Shoulder Down-Up", -0.1f, "Right Shoulder Down-Up", -0.1f, "Head Nod Down-Up", 0.08f);
            // the long still stare before he moves: arms bolt straight, only the eyes alive
            expressions["stare"] = P("stare", 0.045f, 1f,
                LA, -0.68f, RA, -0.68f, LF, 0.02f, RF, 0.02f, LS, 0.12f, RS, 0.12f,
                "Left Arm Twist In-Out", -0.15f, "Right Arm Twist In-Out", 0.15f,
                "Head Tilt Left-Right", 0.14f, "Spine Front-Back", -0.06f);
            expressions["lurch"] = P("lurch", 0.5f, 1.25f,
                LA, 0.12f, RA, -0.3f, LF, 0.85f, RF, -0.28f, LS, 0.28f, RS, 0.65f,
                "Chest Front-Back", 0.45f, "Spine Front-Back", 0.3f, "Head Nod Down-Up", -0.22f);
            // a single arm WHIPS up and out at the camera; the head follows a frame late
            expressions["whip"] = P("whip", 0.95f, 1.7f,
                RA, 0.9f, RF, 0.95f, RS, 0.08f, RH, 0.6f,
                LA, -0.25f, LF, -0.2f, LS, 0.4f,
                "Chest Twist Left-Right", 0.5f, "Head Turn Left-Right", -0.32f, "Head Nod Down-Up", -0.3f);
            expressions["raised"] = P("raised", 0.3f, 1f,
                LA, 1f, RA, 1f, LF, 0.12f, RF, 0.12f, LS, 0.22f, RS, 0.22f,
                LH, 0.45f, RH, 0.45f, "Head Nod Down-Up", 0.42f, "Chest Front-Back", -0.18f);
            expressions["reach"] = P("reach", 0.75f, 1.35f,
                LA, 0.42f, RA, 0.42f, LF, 1f, RF, 1f, LS, 0.04f, RS, 0.04f,
                LH, -0.4f, RH, -0.4f, "Chest Front-Back", 0.42f, "Head Nod Down-Up", 0.3f,
                "Left Index 1 Stretched", 0.8f, "Right Index 1 Stretched", 0.8f);
            expressions["claw"] = P("claw", 1f, 1.8f,
                LA, 0.72f, RA, 0.72f, LF, 0.75f, RF, 0.75f, LS, 0.72f, RS, 0.72f,
                LH, 0.8f, RH, 0.8f, "Spine Front-Back", 0.25f, "Head Nod Down-Up", -0.35f,
                "Left Index 1 Stretched", -0.9f, "Right Index 1 Stretched", -0.9f,
                "Left Middle 1 Stretched", -0.9f, "Right Middle 1 Stretched", -0.9f);
            expressions["crouch"] = P("crouch", 0.18f, 0.9f,
                "Left Upper Leg Front-Back", 0.9f, "Right Upper Leg Front-Back", 0.9f,
                "Left Lower Leg Stretch", 0.95f, "Right Lower Leg Stretch", 0.95f,
                "Left Foot Up-Down", -0.45f, "Right Foot Up-Down", -0.45f,
                "Spine Front-Back", 0.6f, "Chest Front-Back", 0.3f,
                LA, -0.25f, RA, -0.25f, LF, -0.4f, RF, -0.4f, LS, 0.9f, RS, 0.9f,
                "Head Nod Down-Up", 0.62f);
            expressions["scream"] = P("scream", 1f, 1.9f,
                LA, 0.78f, RA, 0.78f, LF, 0.62f, RF, 0.62f, LS, 0.7f, RS, 0.7f,
                LH, 0.7f, RH, 0.7f, "Head Nod Down-Up", -0.85f, "Neck Nod Down-Up", -0.3f,
                "Chest Front-Back", -0.35f, "Spine Front-Back", -0.12f);
            expressions["lunge"] = P("lunge", 0.9f, 1.6f,
                LA, 0.35f, RA, 0.35f, LF, 1f, RF, 1f, LS, 0.08f, RS, 0.08f,
                "Left Arm Twist In-Out", -0.45f, "Right Arm Twist In-Out", 0.45f,
                "Chest Front-Back", 0.62f, "Spine Front-Back", 0.45f, "Head Nod Down-Up", -0.28f);
            expressions["grab"] = P("grab", 0.65f, 1.5f,
                LA, 0.2f, RA, 0.2f, LF, 1f, RF, 1f, LS, 0.45f, RS, 0.45f,
                "Left Arm Twist In-Out", 0.65f, "Right Arm Twist In-Out", 0.65f,
                "Left Hand In-Out", -0.6f, "Right Hand In-Out", 0.6f,
                "Left Index 1 Stretched", -0.85f, "Right Index 1 Stretched", -0.85f,
                "Chest Front-Back", 0.35f);
            expressions["point"] = P("point", 0.22f, 1f,
                RA, 0.3f, RF, 1f, RS, 0.03f, RH, -0.25f,
                LA, 0.75f, LF, 0.1f, LS, 0.55f, "Chest Twist Left-Right", -0.35f,
                "Head Tilt Left-Right", 0.22f);
            expressions["hang"] = P("hang", 0.2f, 0.8f,
                LA, -0.85f, RA, -0.85f, LF, -0.1f, RF, -0.1f, LS, 0.15f, RS, 0.15f,
                "Head Nod Down-Up", 0.35f, "Spine Front-Back", -0.15f);
            expressions["climb"] = P("climb", 0.45f, 1.3f,
                LA, 1f, LF, 0.35f, LS, 0.18f, RA, 0.25f, RF, 0.1f, RS, 0.8f,
                "Left Upper Leg Front-Back", 0.6f, "Right Upper Leg Front-Back", 0.25f,
                "Chest Twist Left-Right", -0.25f);
            expressions["stomp"] = P("stomp", 0.4f, 1.2f,
                "Right Upper Leg Front-Back", 0.95f, "Right Lower Leg Stretch", 0.55f,
                "Left Arm Down-Up", 0.55f, "Right Arm Down-Up", -0.35f,
                "Left Arm Front-Back", -0.25f, "Right Arm Front-Back", 0.35f, "Chest Front-Back", 0.2f);
            expressions["crawl"] = P("crawl", 0.32f, 1.1f,
                "Spine Front-Back", 0.9f, "Chest Front-Back", 0.35f,
                "Left Upper Leg Front-Back", 0.45f, "Right Upper Leg Front-Back", 0.45f,
                "Left Lower Leg Stretch", 0.85f, "Right Lower Leg Stretch", 0.85f,
                LF, 0.65f, RF, 0.65f, LS, 0.3f, RS, 0.3f, "Head Nod Down-Up", 0.65f);
        }

        // Set an expressive pose by name; the crossfade is handled in ApplyExpression.
        public void Express(string name)
        {
            if (string.IsNullOrEmpty(name)) name = "clear";
            InitExpressions();
            Expression e;
            if (!expressions.TryGetValue(name, out e)) return;
            if (expr != e && (name == "whip" || name == "scream" || name == "lunge" || name == "point")) exprPhase = Random.Range(0f, 6f);
            expr = e;
        }
        public string ExpressName { get { return expr != null ? expr.name : ""; } }

        // Called at the top of LateUpdate: after the playable graph has posed the bones, before head
        // tracking / jaw / recoil add their own layer. The pose is an additive muscle overlay, so the
        // walk / attack clips keep playing underneath and the character never locks into a statue.
        void ApplyExpression()
        {
            float dt = Time.deltaTime;
            exprW = Mathf.MoveTowards(exprW, expr != null && expr.name != "clear" ? 1f : 0f, dt * (exprW < 0.5f ? 7f : 3.5f));
            if (exprW < 0.002f || hph == null || anim == null || !anim.enabled || !graph.IsValid() || posed)
            {
                if (exprW < 0.002f) { expr = null; exprW = 0f; }
                return;
            }
            if (exprMuscles == null || exprMuscles.Length != HumanTrait.MuscleCount)
            {
                exprMuscles = new float[HumanTrait.MuscleCount];
                exprPose.muscles = exprMuscles;
            }
            hph.GetHumanPose(ref exprPose);
            float t = Time.time * (expr != null ? expr.speed : 1f) + exprPhase;
            float sh = expr != null ? expr.shake * exprW : 0f;
            // a stepped Perlin component makes the small movements click like servos instead of breathing smoothly
            float step = (Mathf.PerlinNoise(Mathf.Floor(t * 7f) * 0.31f, exprPhase) - 0.5f) * 2f;
            for (int i = 0; i < exprMuscles.Length; i++)
            {
                float target = expr != null ? expr.m[i] : float.NaN;
                if (float.IsNaN(target)) continue;
                float j = sh * (0.62f * Mathf.Sin(t * (1.9f + (i % 7) * 0.37f) + i * 0.7f) + 0.38f * step);
                target = Mathf.Clamp(target + j, -1f, 1f);
                exprMuscles[i] = Mathf.Lerp(exprMuscles[i], target, exprW);
            }
            hph.SetHumanPose(ref exprPose);
        }

        float LowestFoot()
        {
            float y = float.MaxValue;
            foreach (var b in new[] { HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot, HumanBodyBones.LeftToes, HumanBodyBones.RightToes })
            {
                var t = anim != null ? anim.GetBoneTransform(b) : null;
                if (t != null) y = Mathf.Min(y, t.position.y);
            }
            return y == float.MaxValue ? transform.position.y : y;
        }

        // the MXs built from the design sheets (auto-rigged in Blender): model name and height in metres
        public static string SheetName(string kind)
        {
            switch (kind)
            {
                case "allas": return "Allas";
                case "exceller": return "Exceller";
                case "hush": return "Hush";
                case "tick": return "Tick";
                case "x": return "X";
                case "echo": return "Echo";
                case "sudden": return "Sudden";
            }
            return null;
        }
        public static float SheetHeight(string kind, float def)
        {
            switch (kind)
            {
                case "allas": return 3.4f;
                case "exceller": return 3.5f;
                case "hush": return 3.3f;
                case "tick": return 3.2f;
                case "x": return 3.6f;
                case "echo": return 3.2f;
                case "sudden": return 3.5f;
            }
            return def;
        }

        // static (unrigged) sheet models: the pup and the security bot. Feet on the floor, facing +Z.
        public static Transform BuildStatic(Transform parent, float scale, string kind)
        {
            string nm = kind == "pup" ? "Pup" : kind == "secbot" ? "Secbot" : null;
            if (nm == null) return null;
            var prefab = Resources.Load<GameObject>("Omega/" + nm + "_Rigged");
            if (prefab == null) return null;
            var root = new GameObject("model_" + kind).transform;
            root.SetParent(parent, false);
            root.localScale = Vector3.one * scale;
            var inst = Instantiate(prefab, root, false);
            inst.name = kind + "_mesh";
            if (kind == "pup") inst.transform.localRotation = Quaternion.Euler(0, -90f, 0) * inst.transform.localRotation;   // the dog was modelled side-on
            var tex = Resources.Load<Texture2D>("Omega/" + nm + "_BaseColor");
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            if (lit == null) lit = Shader.Find("Standard");
            var m = new Material(lit);
            m.SetColor("_BaseColor", Color.white); m.color = Color.white;
            if (tex != null) { m.SetTexture("_BaseMap", tex); m.mainTexture = tex; }
            m.SetFloat("_Smoothness", kind == "secbot" ? 0.45f : 0.2f);
            foreach (var r in inst.GetComponentsInChildren<Renderer>())
            {
                var mats = new Material[r.sharedMaterials.Length];
                for (int i = 0; i < mats.Length; i++) mats[i] = m;
                r.sharedMaterials = mats;
            }
            float height = kind == "pup" ? 1.0f : 2.4f;
            var b = MeasureBounds(inst);
            if (b.size.y > 0.001f) inst.transform.localScale *= height * root.lossyScale.y / b.size.y;
            b = MeasureBounds(inst);
            inst.transform.localPosition -= root.InverseTransformVector(new Vector3(b.center.x, b.min.y, b.center.z) - root.position);
            b = MeasureBounds(inst);
            var head = new GameObject("head").transform;
            head.SetParent(root, false);
            head.position = new Vector3(b.center.x, b.min.y + b.size.y * 0.8f, b.center.z);
            if (kind == "secbot")
            {
                // the sensor eye: glows cyan, and the enemy code flashes it red when the bot raises the alarm
                var core = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Destroy(core.GetComponent<Collider>());
                core.name = "core";
                core.transform.SetParent(root, false);
                core.transform.position = new Vector3(b.center.x, b.min.y + b.size.y * 0.79f, b.center.z + b.extents.z * 0.42f);
                core.transform.localScale = Vector3.one * 0.22f / Mathf.Max(0.001f, root.lossyScale.x);
                core.GetComponent<Renderer>().sharedMaterial = MX.Mat(new Color(0.25f, 1f, 0.9f), 0.5f, 2.5f);
            }
            return head;
        }

        static Bounds MeasureBounds(GameObject g)
        {
            var rs = g.GetComponentsInChildren<Renderer>(true);
            var b = new Bounds(g.transform.position, Vector3.zero);
            bool any = false;
            foreach (var r in rs)
            {
                if (r.name.StartsWith("Screen")) continue;
                if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
            }
            return b;
        }

        void InitGraph()
        {
            if (anim == null || !anim.isHuman) return;
            var clips = new List<AnimationClip>();
            foreach (var n in CLIPS)
                foreach (var c in Resources.LoadAll<AnimationClip>("Omega/Anims/Omega_" + n))
                    if (!c.name.StartsWith("__preview__")) { idx[n] = clips.Count; clips.Add(c); break; }
            foreach (var n in MXCLIPS)
                foreach (var c in Resources.LoadAll<AnimationClip>("Omega/Anims/MX_" + n + "_" + who))
                    if (!c.name.StartsWith("__preview__")) { idx["MX_" + n] = clips.Count; clips.Add(c); break; }
            // the near-all-fours sprint (Mixamo "Running Crawl"): Omega uses it when he hunts you down
            // all-fours sprint: our own hand-keyed MX_Crawl_<who>, else Sudden's jog
            foreach (var c in Resources.LoadAll<AnimationClip>("Omega/Anims/MX_Crawl_" + who))
                if (!c.name.StartsWith("__preview__")) { idx["Crawl"] = clips.Count; clips.Add(c); break; }
            if (!idx.ContainsKey("Crawl"))
            foreach (var c in Resources.LoadAll<AnimationClip>("Omega/Anims/MX_Jog_sudden"))
                if (!c.name.StartsWith("__preview__")) { idx["Crawl"] = clips.Count; clips.Add(c); break; }
            foreach (var n in new[] { "Roar", "Attack" })
                foreach (var c in Resources.LoadAll<AnimationClip>("Omega/Anims/MX_" + n + "_" + who))
                    if (!c.name.StartsWith("__preview__")) { idx[n] = clips.Count; clips.Add(c); break; }
            foreach (var n in MXCLIPS)
                if (!idx.ContainsKey("MX_" + n))
                foreach (var c in Resources.LoadAll<AnimationClip>("Omega/Anims/MX_" + n))
                    if (!c.name.StartsWith("__preview__")) { idx["MX_" + n] = clips.Count; clips.Add(c); break; }
            if (true)   // Omega too: his old Run clip leaps with tucked legs, so he walks and sprints like the rest
            {
                // Quaternius Universal Animation Library (UAL1 + UAL2 in Resources/Omega/Anims): calm moves for most MXs, zombie moves for the creepy ones
                bool creep = kind2 == "creep";
                // creature / animatronic feel, not zombies: a heavy deliberate walk, a lunging sprint when chasing,
                // a still idle (the head tracking and the hunch below do the rest)
                var map = new[] { "Walk", "Walk_Loop", "Idle", "Idle_Loop", "Jog", "Sprint_Loop", "Creep", "Crouch_Fwd_Loop" };
                var ual = new List<AnimationClip>();
                ual.AddRange(Resources.LoadAll<AnimationClip>("Omega/Anims/UAL1"));
                ual.AddRange(Resources.LoadAll<AnimationClip>("Omega/Anims/UAL2"));
                for (int m = 0; m < map.Length; m += 2)
                {
                    if (idx.ContainsKey("MX_" + map[m])) continue;   // a hand-picked MX_<name>.fbx wins
                    foreach (var c in ual)
                    {
                        if (c.name.StartsWith("__preview__")) continue;
                        string cn = c.name; int bar = cn.LastIndexOf('|'); if (bar >= 0) cn = cn.Substring(bar + 1);
                        if (cn == map[m + 1]) { idx["MX_" + map[m]] = clips.Count; clips.Add(c); break; }
                    }
                }
            }
            if (clips.Count == 0) return;
            graph = PlayableGraph.Create("omega_anim");
            graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
            var output = AnimationPlayableOutput.Create(graph, "anim", anim);
            mix = AnimationMixerPlayable.Create(graph, clips.Count);
            for (int i = 0; i < clips.Count; i++)
            {
                var p = AnimationClipPlayable.Create(graph, clips[i]);
                graph.Connect(p, 0, mix, i);
                ps.Add(p);
            }
            output.SetSourcePlayable(mix);
            w = new float[clips.Count];
            Loop("Sneak", 0.25f);
            if (cur >= 0) { w[cur] = 1f; mix.SetInputWeight(cur, 1f); }
            graph.Play();
        }

        void OnDestroy() { if (graph.IsValid()) graph.Destroy(); }

        public bool Has(string n) { return idx.ContainsKey(n); }

        static Mesh slimMesh;
        static float Sm(float a, float b, float x) { float t = Mathf.Clamp01((x - a) / (b - a)); return t * t * (3f - 2f * t); }

        // pull the belly, waist and hoodie hem in toward the spine (more at the front, where the belly sticks out),
        // fading out above the chest, below the knees and away from the arms and hanging cables
        static void Slim(SkinnedMeshRenderer sk, Animator an, Transform facing)
        {
            var hipsB = an.GetBoneTransform(HumanBodyBones.Hips);
            var chestB = an.GetBoneTransform(HumanBodyBones.Chest);
            if (chestB == null) chestB = an.GetBoneTransform(HumanBodyBones.Spine);
            if (hipsB == null || chestB == null || sk.sharedMesh == null) return;
            if (slimMesh == null)
            {
                var src = sk.sharedMesh;
                var m = Instantiate(src);
                m.name = src.name + "_slim";
                Vector3 H = sk.transform.InverseTransformPoint(hipsB.position), C = sk.transform.InverseTransformPoint(chestB.position);
                float L = (C - H).magnitude;
                if (L < 1e-5f) return;
                Vector3 up = (C - H) / L;
                Vector3 front = sk.transform.InverseTransformDirection(facing.forward);
                front -= up * Vector3.Dot(front, up);
                if (front.sqrMagnitude < 1e-8f) return;
                front.Normalize();
                var v = m.vertices;
                // 1) the webbing that sags between each arm and the hoodie (a scan artifact): find it on the
                //    original shape, beside the body, under the arm but not part of the sleeve, and cut those triangles
                Vector3 side = Vector3.Cross(up, front).normalized;
                var arms = new List<Vector3[]>();
                foreach (var pr in new[] { new[] { HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftHand }, new[] { HumanBodyBones.RightUpperArm, HumanBodyBones.RightHand } })
                {
                    var a0 = an.GetBoneTransform(pr[0]); var a1 = an.GetBoneTransform(pr[1]);
                    if (a0 != null && a1 != null) arms.Add(new[] { sk.transform.InverseTransformPoint(a0.position), sk.transform.InverseTransformPoint(a1.position) });
                }
                var web = new bool[v.Length];
                for (int i = 0; i < v.Length; i++)
                {
                    Vector3 d = v[i] - H;
                    float u = Vector3.Dot(d, up) / L;
                    if (u < 0.378f || u > 1.135f) continue;
                    if (Mathf.Abs(Vector3.Dot(d, side)) / L < 1.135f || Mathf.Abs(Vector3.Dot(d, front)) / L > 1.08f) continue;
                    float da = 1e9f;
                    foreach (var arm in arms)
                    {
                        Vector3 ax = arm[1] - arm[0];
                        float t = Mathf.Clamp01(Vector3.Dot(v[i] - arm[0], ax) / Mathf.Max(1e-8f, ax.sqrMagnitude));
                        da = Mathf.Min(da, (v[i] - (arm[0] + ax * t)).magnitude / L);
                    }
                    web[i] = da > 0.486f;
                }
                for (int sm = 0; sm < m.subMeshCount; sm++)
                {
                    var tri = m.GetTriangles(sm);
                    var keep = new List<int>(tri.Length);
                    for (int i = 0; i < tri.Length; i += 3)
                        if (!(web[tri[i]] && web[tri[i + 1]] && web[tri[i + 2]])) { keep.Add(tri[i]); keep.Add(tri[i + 1]); keep.Add(tri[i + 2]); }
                    m.SetTriangles(keep, sm);
                }
                // 2) slim the belly and waist
                for (int i = 0; i < v.Length; i++)
                {
                    Vector3 d = v[i] - H;
                    float h = Vector3.Dot(d, up), u = h / L;
                    Vector3 hv = d - up * h;
                    float r = hv.magnitude / L;
                    float w = Sm(-1.3f, -0.35f, u) * (1f - Sm(0.73f, 1.4f, u)) * (1f - Sm(1.35f, 1.68f, r));
                    if (w <= 0f) continue;
                    float f = Vector3.Dot(hv, front);
                    Vector3 sv = hv - front * f;
                    v[i] = H + up * h + sv * (1f - 0.22f * w) + front * f * (f > 0f ? 1f - 0.32f * w : 1f - 0.15f * w);
                }
                m.vertices = v;
                m.RecalculateBounds();
                slimMesh = m;
            }
            sk.sharedMesh = slimMesh;
        }

        public string CurName() { foreach (var kv in idx) if (kv.Value == cur) return kv.Key; return "?"; }
        public void Loop(string n, float speed)
        {
            if (!idx.ContainsKey(n) || oneShotT > 0f) return;
            cur = idx[n];
            ps[cur].SetSpeed(speed * (exact ? 1f : MXFeet.Mul(who, n)));   // our own clips are already exact; the old ones get tuned to the ground speed
        }

        // ---- our Blender clips know their own ground speed (Omega3D/mx_anims.blend -> Resources/Omega/mx_anim_speeds.json),
        // in hip-heights per second. Playing at spd / natural speed means a planted foot never slides.
        static Dictionary<string, float> natSpeed;
        bool exact; float rateLogT;
        float Rate(string slot, float spd, float fallback)
        {
            if (natSpeed == null)
            {
                natSpeed = new Dictionary<string, float>();
                var ta = Resources.Load<TextAsset>("Omega/mx_anim_speeds");
                var d = ta != null ? J.D(MiniJson.Parse(ta.text)) : null;
                if (d != null) foreach (var kv in d) natSpeed[kv.Key] = J.F(kv.Value);
            }
            string file = slot == "Crawl" ? (natSpeed.ContainsKey("MX_Crawl_" + who) ? "MX_Crawl_" + who : "MX_Jog_sudden") : slot + "_" + who;
            exact = natSpeed.TryGetValue(file, out float norm) && norm > 0.01f && anim != null;
            if (!exact) return fallback;
            float nat = norm * anim.humanScale * anim.transform.lossyScale.y;   // this MX's natural speed in m/s, at its size
            float r = spd / Mathf.Max(0.05f, nat);
            if (Game.I != null && Game.I.animTest && Time.time > rateLogT) { rateLogT = Time.time + 2f; Debug.Log("STRIDE " + who + " " + file + " spd=" + spd.ToString("0.00") + " nat=" + nat.ToString("0.00") + " rate=" + r.ToString("0.00") + (r < 0.35f || r > 2.4f ? " CLAMPED" : "")); }
            return Mathf.Clamp(r, 0.35f, 2.4f);
        }

        public void Once(string n, float speed, float maxTime = 99f)
        {
            if (!idx.ContainsKey(n)) return;
            cur = idx[n];
            var p = ps[cur];
            p.SetTime(0);
            p.SetSpeed(speed);
            oneShotT = Mathf.Min(maxTime, p.GetAnimationClip().length / Mathf.Max(0.01f, speed) - 0.1f);
        }

        // called every frame by Enemy.Animate
        public void Drive(float spd, string state, float dt)
        {
            bool chase = state == "chase";
            if (chase && !wasChase)
            {
                Once("Roar", 1.15f, 1.6f);         // a real roar when he spots you (the head start)
                Play(44, 44, 44, 44, 44, 14, 14, 43, 43, 43, 43, 43, 45, 45, 31, 45, 31, 45, 16); // "!", shock, an evil smirk, a laugh... then rage
                SetMood("enraged", 0f);
            }
            if (!chase && wasChase) SetMood("angry", Random.Range(3f, 5f)); // lost you: furious, then sad
            wasChase = chase;
            SetRed(chase);
            mode = state;
            if (Has("MX_Walk"))
            {
                // the other MXs: a real walk on patrol, a jog/run when chasing, a breathing idle that looks around now and then
                if (spd > 2.8f && who == "omega" && Game.I != null && Game.I.chaseMode && Has("Crawl")) Loop("Crawl", Rate("Crawl", spd, Mathf.Clamp(spd / 4.2f, 0.8f, 1.6f)));
                else if (spd > 2.8f) { if (Has("MX_Jog")) Loop("MX_Jog", Rate("MX_Jog", spd, Mathf.Clamp(spd / 4.5f, 0.7f, 1.6f))); else Loop("Run", Mathf.Clamp(spd / 4.2f, 0.7f, 1.6f)); }
                else if (spd > 0.15f || stillT < 0.35f) { if (spd > 0.15f) stillT = 0f; else stillT += dt; Loop("MX_Walk", Rate("MX_Walk", Mathf.Max(spd, 0.6f), Mathf.Clamp(spd / 1.6f, 0.6f, 1.25f))); }
                else
                {
                    stillT += dt;
                    lookT -= dt;
                    if (lookT < -4f) lookT = Random.Range(5f, 10f);
                    Loop(lookT < 0f && Has("MX_Look") ? "MX_Look" : (Has("MX_Idle") ? "MX_Idle" : "Roar"), lookT < 0f ? 1f : (Has("MX_Idle") ? 1f : 0.06f));
                }
                return;
            }
            if (spd > 0.15f) Loop("Run", Mathf.Clamp(spd / 4.2f, isOmega ? 0.5f : 0.75f, 1.7f));
            else Loop("Roar", 0.06f);  // stands up tall, barely moving, watching
        }

        public void SetRed(bool on)
        {
            if (red == on || screenM == null) return;
            red = on;
            if (atlas == null) screenM.SetTexture("_EmissionMap", on ? redTex : calmTex);
            screenM.SetColor("_EmissionColor", (on && atlas == null ? new Color(1f, 0.35f, 0.3f) : Color.white) * (on ? 2.2f : 1.6f));
            var gl = screenR.GetComponentInChildren<Light>();
            if (gl != null) gl.color = on ? new Color(1f, 0.15f, 0.12f) : new Color(0.35f, 0.95f, 1f);
        }

        // the death jumpscare: red glitching screen, cracked glass, lunging at you
        public void Scare()
        {
            scared = true;
            SetRed(true);
            if (Has("Attack")) Once("Attack", 1f);   // our own Blender attack (MX_Attack_<who>): lunge, struggle, overpower
            else Once("JumpAttack", 1.35f);
            if (screenR != null && crackTex != null && cracks == null)
            {
                cracks = Instantiate(screenR.gameObject, screenR.transform.parent);
                cracks.name = "Cracks";
                foreach (Transform ch in cracks.transform) Destroy(ch.gameObject);
                var mf = screenR.GetComponent<MeshFilter>();
                Vector3 n = mf != null && mf.sharedMesh != null && mf.sharedMesh.normals.Length > 0
                    ? screenR.transform.TransformDirection(mf.sharedMesh.normals[0]) : transform.forward;
                cracks.transform.position = screenR.transform.position + n.normalized * 0.006f;
                var sh = Shader.Find("Universal Render Pipeline/Unlit");
                if (sh == null) sh = Shader.Find("Unlit/Transparent Cutout");
                var m = new Material(sh);
                m.SetTexture("_BaseMap", crackTex);
                m.mainTexture = crackTex;
                m.SetColor("_BaseColor", new Color(1f, 0.85f, 0.85f));
                m.SetFloat("_AlphaClip", 1f);
                m.SetFloat("_Cutoff", 0.4f);
                m.EnableKeyword("_ALPHATEST_ON");
                cracks.GetComponent<Renderer>().sharedMaterial = m;
            }
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (oneShotT > 0f) oneShotT -= dt;
            bool wantPose = (asleep || friendly) && !scared && oneShotT <= 0f && hasRest;
            if (wantPose != posed)
            {
                posed = wantPose;
                if (anim != null) anim.enabled = !posed;   // no animation at all while he's inactive: he doesn't move
                if (meshT != null) meshT.localPosition = meshHome;
                if (posed) FriendlyPose();
            }
            if (w != null && mix.IsValid())   // the graph is gone after a script reload in Play mode
            {
                float sum = 0f;
                for (int i = 0; i < w.Length; i++) { w[i] = Mathf.MoveTowards(w[i], i == cur ? 1f : 0f, dt * 2.6f); sum += w[i]; }
                for (int i = 0; i < w.Length; i++) mix.SetInputWeight(i, sum > 0f ? w[i] / sum : 0f);
            }
            if (screenM != null && atlas != null) AnimateFace(dt);
            else if (screenM != null && (red || scared))
            {
                // no face atlas: just jitter the red screen
                glitchT -= dt;
                if (glitchT <= 0f)
                {
                    glitchT = Random.Range(0.03f, scared ? 0.08f : 0.25f);
                    bool jump = Random.value < (scared ? 0.6f : 0.25f);
                    screenM.SetTextureOffset("_BaseMap", jump ? new Vector2(Random.Range(-0.06f, 0.06f), Random.Range(-0.02f, 0.02f)) : Vector2.zero);
                }
            }
        }

        // ---- the TV face (Mr Puzzles / Vox style). Atlas frames, 6 x 5:
        // 0 calm  1 half blink  2 eyes shut  3 look left  4 look right  5 suspicious  6 talk  7 glow pulse
        // 8 happy  9 maniac grin  10 sad  11 crying  12 angry  13 angry shout  14 surprised  15 dazed
        // 16 ENRAGED  17 enraged roar  18 enraged glitch  19 berserk  20-22 static  23 off
        // 24 red grin  25 red glitch  26 roar glitch  27 angry glitch
        // 28 dizzy  29 love  30 tired  31 laughing  32 wink  33 skeptical  34 worried  35 scared
        // 36 annoyed  37 asleep Zz  38 NO SIGNAL  39 colour bars  40 confused  41 flustered  42 sobbing
        // 43 evil smirk  44 alert!  45 evil laugh (red)
        public bool stunned;
        string mood = "calm";
        bool wasStunned;
        float moodT;

        public void Talk(float t) { talkT = Mathf.Max(talkT, t); }

        void Play(params int[] frames) { seq.Clear(); seq.AddRange(frames); }

        int moodFace = -1;
        void SetMood(string m, float t, int faceIdx = -1) { mood = m; moodT = t; moodFace = faceIdx; }

        int Pick(params int[] f) { return f[Random.Range(0, f.Length)]; }

        void AnimateFace(float dt)
        {
            if (!stunned) wasStunned = false;
            if (moodT > 0f) { moodT -= dt; if (moodT <= 0f) { if (mood == "angry") SetMood("sad", Random.Range(4f, 7f)); else if (mood != "enraged") mood = "calm"; } }
            faceT -= dt;
            if (faceT > 0f) return;
            int f;
            bool talking = talkT > 0f;
            if (talking) talkT -= 0.11f;
            bool flap = talking && Time.time * 9f % 2f < 1f;

            if (scared)
            {
                faceT = Random.Range(0.03f, 0.07f);
                // the dedicated jumpscare face: the sharp-grin TV lunging at you, flashing red, glitching
                jsI++;
                f = jsI < 3 ? 64 : jsI < 5 ? 65 : (atlas != null && atlas.name == "omega_face_atlas"
                    ? (jsI < 7 ? 67 : jsI < 9 ? 68 : Pick(66, 69, 66, 69, 68, 67, 70, 71))   // Omega: the new ChatGPT scream faces
                    : Pick(66, 67, 68, 69, 66, 71, 70, 68, 67));
            }
            else if (seq.Count > 0)
            {
                faceT = 0.06f;
                f = seq[0];
                seq.RemoveAt(0);
            }
            else if (asleep)
            {
                faceT = 0.4f;
                f = Mathf.Sin(Time.time * 0.8f) > 0f ? 37 : 2;
                if (Random.value < 0.02f) Play(20, 2);
            }
            else if (friendly)
            {
                // the mascot smile, with a blink now and then and the odd wink or heart eyes
                faceT = Random.Range(1.8f, 4f);
                float r = Random.value;
                if (r < 0.08f) Play(32, 32, 32, 32, 32, 32, 32, 32);
                else if (r < 0.13f) Play(29, 29, 29, 29, 29, 29, 29, 29, 29, 29);
                faceT = Random.Range(0.5f, 1.6f);
                f = Gaze(true);
            }
            else if (stunned)
            {
                faceT = Random.Range(0.08f, 0.2f);
                if (!wasStunned) { wasStunned = true; Play(35, 35, 35, 35, 35, 35, 38, 38, 21); }
                float r = Random.value;
                f = r < 0.5f ? 28 : r < 0.75f ? 15 : Pick(20, 21, 22, 38);
            }
            else if (red)
            {
                wasStunned = false;
                faceT = Random.Range(0.06f, 0.16f);
                if (flap) f = Pick(17, 26);
                else { float r = Random.value; f = r < 0.55f ? 16 : r < 0.72f ? 17 : r < 0.84f ? 18 : r < 0.94f ? 26 : 19; }
            }
            else if (mood == "angry")
            {
                faceT = 0.11f;
                f = flap ? 13 : (Random.value < 0.06f ? 27 : (Random.value < 0.25f ? 36 : 12));
            }
            else if (mood == "sad")
            {
                faceT = 0.35f;
                f = flap ? (face == 10 ? 42 : 10) : Pick(10, 11, 11, 34, 42);
            }
            else if (mood == "happy")
            {
                faceT = 0.12f;
                f = flap ? (face == 8 ? 31 : 8) : 8;
            }
            else if (mood != "calm" && mood != "enraged" && moodFace >= 0)
            {
                // a short one-off mood: tired, wink, skeptical, annoyed, love, flustered, confused, evil smirk...
                faceT = 0.12f;
                f = flap ? 6 : moodFace;
            }
            else
            {
                faceT = 0.05f;
                blinkT -= 0.05f; glanceT -= 0.05f; staticT -= 0.05f;
                bool searching = mode == "search";
                if (glanceT <= 0f)
                {
                    glanceT = searching ? Random.Range(0.4f, 0.9f) : Random.Range(1.2f, 3.5f);
                    float r = Random.value;
                    rest = searching ? (r < 0.35f ? 3 : r < 0.7f ? 4 : 5)
                                     : (r < 0.5f ? 0 : r < 0.66f ? 3 : r < 0.82f ? 4 : r < 0.9f ? 5 : r < 0.96f ? 7 : 0);
                    // now and then a mood swing: a smug grin or a sad, broken moment
                    if (!searching && Random.value < 0.09f)
                    {
                        float q = Random.value;
                        if (q < 0.2f) SetMood("happy", Random.Range(2f, 4f));
                        else if (q < 0.32f) SetMood("sad", Random.Range(2f, 4f));
                        else SetMood("swing", Random.Range(1.5f, 3f), Pick(30, 30, 32, 33, 36, 43, 43, 41, 29, 40));
                    }
                    if (searching && Random.value < 0.25f) SetMood("swing", Random.Range(0.8f, 1.6f), Pick(33, 40, 5, 34));
                }
                if (blinkT <= 0f) { blinkT = searching ? Random.Range(0.25f, 0.6f) : Random.Range(0.5f, 1.8f); gazeF = Gaze(false); }
                if (staticT <= 0f)
                {
                    staticT = Random.Range(5f, 12f);
                    float q = Random.value;
                    if (q < 0.12f) Play(20, 38, 38, 38, 38, 38, 38, 38, 38, 21, 20);      // NO SIGNAL
                    else if (q < 0.22f) Play(21, 39, 39, 39, 39, 39, 39, 20);           // colour bars
                    else Play(20, 21, 22, 20);
                }
                f = talking ? (flap ? 6 : 0) : (rest == 0 ? gazeF : rest);
            }
            SetFace(f);
        }

        // the eyes move around the screen (Mr Puzzles style): mostly they follow the player, otherwise they wander
        int gazeF = 0;
        static readonly int[] GAZE = { 46, 47, 48, 49, 50, 51, 52, 53 };   // up, up-right, right, down-right, down, down-left, left, up-left
        int Gaze(bool smiling)
        {
            var g = Game.I;
            Transform cam = g != null && g.player != null && g.player.cam != null ? g.player.cam.transform : null;
            Transform hd = head != null ? head : transform;
            if (cam != null && Vector3.Distance(cam.position, hd.position) < 16f && Random.value < 0.75f)
            {
                // where is the player, seen from the screen?  (screen faces +Z of the model root)
                Vector3 to = cam.position - hd.position;
                float x = Vector3.Dot(to, transform.right), y = Vector3.Dot(to, transform.up), z = Mathf.Max(0.5f, Vector3.Dot(to, transform.forward));
                float ax = Mathf.Atan2(x, z) * Mathf.Rad2Deg, ay = Mathf.Atan2(y, z) * Mathf.Rad2Deg;
                if (smiling) return ax > 12f ? 62 : ax < -12f ? 63 : 8;
                if (Mathf.Abs(ax) < 12f && Mathf.Abs(ay) < 12f) return Random.value < 0.2f ? 61 : 0;   // right at you
                if (Mathf.Abs(ax) > 50f) return ax > 0 ? 54 : 55;
                float a = Mathf.Atan2(ax, ay) * Mathf.Rad2Deg;   // 0 = up, 90 = right
                int i = Mathf.RoundToInt(Mathf.Repeat(a, 360f) / 45f) % 8;
                return Mathf.Abs(ax) < 25f && Mathf.Abs(ay) < 25f ? new[] { 57, 57, 59, 59, 60, 60, 58, 58 }[i] : GAZE[i];
            }
            if (smiling) return Pick(8, 8, 62, 63);
            return Random.value < 0.06f ? 56 : Pick(46, 47, 48, 49, 50, 51, 52, 53, 54, 55, 57, 58, 59, 60);
        }

        void SetFace(int f)
        {
            if (f == face) return;
            face = f;
            const float inset = 0.002f;
            const int COLS = 8, ROWS = 9;
            var tiling = new Vector2(1f / COLS - inset * 2f, 1f / ROWS - inset * 2f);
            var off = new Vector2((f % COLS) / (float)COLS + inset, 1f - (f / COLS + 1) / (float)ROWS + inset);
            screenM.SetTextureScale("_BaseMap", tiling);
            screenM.SetTextureOffset("_BaseMap", off);
        }

        void LateUpdate()
        {
            ApplyExpression();   // act with the whole body first; head/jaw/recoil layer on top below
            // looks around when searching for you
            float target = mode == "search" ? Mathf.Sin(Time.time * 2f) * 50f : 0f;
            headYaw = Mathf.Lerp(headYaw, target, Time.deltaTime * 4f);
            if (head != null && graph.IsValid() && Mathf.Abs(headYaw) > 0.1f) head.rotation = Quaternion.AngleAxis(headYaw, transform.up) * head.rotation;
            DampHips();
            TrackPlayer();
            // the jaw drops open: wide for the jumpscare, a little when he roars or grabs at you
            if (jaw != null)
            {
                float want = jawForce >= 0f ? jawForce : (scared ? 1f : (reaching ? 0.3f + 0.15f * Mathf.Sin(Time.time * 7f) : (mode == "chase" ? 0.15f : 0f)));
                jawOpen = Mathf.MoveTowards(jawOpen, want, Time.deltaTime * (jawForce >= 0f ? (want < jawOpen ? 30f : 6f) : (scared ? 8f : 2.5f)));   // a forced bite SNAPS shut
                jaw.localRotation = jawRest;
                if (jawOpen > 0.001f) jaw.rotation = Quaternion.AngleAxis(32f * jawOpen + (scared ? Mathf.Sin(Time.time * 40f) * 2.5f : 0f), transform.right) * jaw.rotation;
            }
            // reach out for the player: bend the right arm, on top of the run animation, so the hand points at you
            reachW = Mathf.MoveTowards(reachW, reaching && !posed ? 1f : 0f, Time.deltaTime * 3f);
            if (reachW > 0.01f && anim != null && anim.isHuman && anim.enabled)
            {
                float grab = 0.92f + 0.08f * Mathf.Sin(Time.time * 9f);   // the fingers twitch as he grabs
                AimBone(HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, reachW * 0.95f);
                AimBone(HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand, reachW * grab);
            }
            Animatronic();
            // punches you land in the death fight snap its head and chest back (x = pitch back, y = turn, degrees)
            if (hitRecoil.sqrMagnitude > 0.01f && anim != null && anim.isHuman)
            {
                var ch = anim.GetBoneTransform(HumanBodyBones.Chest); var nk = anim.GetBoneTransform(HumanBodyBones.Neck); var hd = anim.GetBoneTransform(HumanBodyBones.Head);
                Vector3 back = -transform.right, up = transform.up;
                if (ch != null) ch.rotation = Quaternion.AngleAxis(hitRecoil.x * 0.25f, back) * Quaternion.AngleAxis(hitRecoil.y * 0.2f, up) * ch.rotation;
                if (nk != null) nk.rotation = Quaternion.AngleAxis(hitRecoil.x * 0.35f, back) * Quaternion.AngleAxis(hitRecoil.y * 0.35f, up) * nk.rotation;
                if (hd != null) hd.rotation = Quaternion.AngleAxis(hitRecoil.x * 0.4f, back) * Quaternion.AngleAxis(hitRecoil.y * 0.45f, up) * Quaternion.AngleAxis(hitRecoil.z, transform.forward) * hd.rotation;
            }
        }

        // ANIMATRONIC: the body doesn't move smoothly - it holds a pose, then snaps to the next one, like old servos
        // (FNAF style). Every few seconds a servo "catches": a longer freeze, then a hard jolt. The root still glides,
        // so they slide-stutter toward you. Runs last, after posture / head tracking, so the held pose includes them.
        public static bool animatronicOn = false;   // off: the user wants smooth movement
        Transform[] servo; Quaternion[] held; float servoT, catchT = 3f;
        void Animatronic()
        {
            if (!animatronicOn || posed || anim == null || !anim.isHuman || !anim.enabled || !graph.IsValid()) return;
            if (servo == null)
            {
                var l = new List<Transform>();
                for (int b = 0; b < (int)HumanBodyBones.LastBone; b++)
                {
                    var t = anim.GetBoneTransform((HumanBodyBones)b);
                    if (t != null && b != (int)HumanBodyBones.Hips) l.Add(t);
                }
                servo = l.ToArray(); held = new Quaternion[servo.Length];
                for (int i = 0; i < servo.Length; i++) held[i] = servo[i].localRotation;
            }
            servoT -= Time.deltaTime;
            catchT -= Time.deltaTime;
            if (servoT > 0f)
            {
                for (int i = 0; i < servo.Length; i++) servo[i].localRotation = held[i];   // hold the last pose
                return;
            }
            // take a new pose: chasing they jerk faster, idle they barely tick
            float fps = mode == "chase" ? 11f : (mode == "patrol" ? 8f : 5f);
            servoT = 1f / fps * Random.Range(0.8f, 1.25f);
            if (catchT <= 0f) { servoT += Random.Range(0.25f, 0.6f); catchT = Random.Range(2.5f, 6f); }   // the servo catches
            for (int i = 0; i < servo.Length; i++) held[i] = servo[i].localRotation;
        }

        // a hunched, long-armed creature posture on top of the human clips (Huggy Wuggy / animatronic look):
        // the spine bends forward, more when chasing, the head stays level, the arms hang a little lower and wider
        // the run clips bounce the hips up and down a lot: keep the stride but take most of the bounce out
        Transform hipsB; float hipsAvg; bool hipsInit;
        void DampHips()
        {
            if (anim == null || !anim.isHuman || !anim.enabled || !graph.IsValid() || posed) return;
            if (hipsB == null) hipsB = anim.GetBoneTransform(HumanBodyBones.Hips);
            if (hipsB == null) return;
            var lp = hipsB.localPosition;
            if (!hipsInit) { hipsAvg = lp.y; hipsInit = true; }
            hipsAvg = Mathf.Lerp(hipsAvg, lp.y, 1f - Mathf.Exp(-Time.deltaTime * 1.5f));
            lp.y = hipsAvg + (lp.y - hipsAvg) * 0.35f;
            hipsB.localPosition = lp;
        }
        float leanW;
        Transform spineB, chestB, lArmB, rArmB; bool postureLooked;
        void Posture()
        {
            if (isOmega || anim == null || !anim.isHuman || !anim.enabled || !graph.IsValid()) return;
            if (!postureLooked)
            {
                postureLooked = true;
                spineB = anim.GetBoneTransform(HumanBodyBones.Spine); chestB = anim.GetBoneTransform(HumanBodyBones.Chest);
                lArmB = anim.GetBoneTransform(HumanBodyBones.LeftUpperArm); rArmB = anim.GetBoneTransform(HumanBodyBones.RightUpperArm);
            }
            float want = mode == "chase" ? 1f : 0.45f;
            leanW = Mathf.MoveTowards(leanW, want, Time.deltaTime * 1.5f);
            float lean = 22f * leanW;
            var axis = transform.right;
            if (spineB != null) spineB.rotation = Quaternion.AngleAxis(lean * 0.5f, axis) * spineB.rotation;
            if (chestB != null) chestB.rotation = Quaternion.AngleAxis(lean * 0.5f, axis) * chestB.rotation;
            if (head != null) head.rotation = Quaternion.AngleAxis(-lean * 0.7f, axis) * head.rotation;   // eyes stay on you
            if (lArmB != null) lArmB.rotation = Quaternion.AngleAxis(8f, transform.forward) * lArmB.rotation;
            if (rArmB != null) rArmB.rotation = Quaternion.AngleAxis(-8f, transform.forward) * rArmB.rotation;
        }

        // the head (and neck) turn to follow you when you're near, on top of whatever walk or idle is playing.
        // The creepy ones (Tick, Sudden, Hush) also jolt their heads now and then.
        public float headSmooth = 0.3f;
        float lookYawV, lookPitchV, snapT; bool snapDone;
        float lookW, lookYaw, lookPitch, twitchT = 2f, twitchYaw, twitchPitch, twitchRoll;
        Transform neckB; bool neckLooked;
        void TrackPlayer()
        {
            if (head == null || anim == null || !anim.isHuman || !anim.enabled || !graph.IsValid()) { lookW = 0f; return; }
            if (!neckLooked) { neckLooked = true; neckB = anim.GetBoneTransform(HumanBodyBones.Neck); }
            var g = Game.I;
            Transform cam = g != null && g.player != null && g.player.cam != null ? g.player.cam.transform : null;
            float dt = Time.deltaTime, wantW = 0f, yaw = lookYaw, pitch = lookPitch;
            if (cam != null && !asleep && !posed && !friendly)
            {
                Vector3 d = transform.InverseTransformDirection(cam.position - head.position);
                float dist = d.magnitude;
                float y = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
                if (dist < 16f && Mathf.Abs(y) < 115f)
                {
                    float near = Mathf.InverseLerp(16f, 6f, dist);
                    wantW = mode == "chase" ? 1f : Mathf.Lerp(0.35f, 0.9f, near);
                    yaw = Mathf.Clamp(y, -50f, 50f);
                    pitch = Mathf.Clamp(-Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg, -20f, 25f);
                }
            }
            // the head follows like a damped spring (its own lag per MX); the moment it spots you it SNAPS round
            if (mode == "chase" && !snapDone) { snapT = 0.25f; snapDone = true; }
            if (mode != "chase") snapDone = false;
            snapT -= dt;
            float smooth = snapT > 0f ? 0.03f : headSmooth;
            lookW = Mathf.MoveTowards(lookW, wantW * 0.8f, dt * (snapT > 0f ? 6f : 1.2f));
            lookYaw = Mathf.SmoothDamp(lookYaw, yaw, ref lookYawV, smooth);
            lookPitch = Mathf.SmoothDamp(lookPitch, pitch, ref lookPitchV, smooth);
            // twitches
            if (false)
            {
                twitchT -= dt;
                if (twitchT < 0f)
                {
                    twitchT = Random.Range(0.8f, 3.5f);
                    twitchYaw = Random.Range(-18f, 18f); twitchPitch = Random.Range(-10f, 12f); twitchRoll = Random.Range(-28f, 28f);
                }
                float k = Mathf.Clamp01(dt * 7f);
                twitchYaw = Mathf.Lerp(twitchYaw, 0f, k); twitchPitch = Mathf.Lerp(twitchPitch, 0f, k); twitchRoll = Mathf.Lerp(twitchRoll, 0f, k);
            }
            else { twitchYaw = twitchPitch = twitchRoll = 0f; }
            float ty = lookYaw * lookW + twitchYaw, tp = lookPitch * lookW + twitchPitch;
            if (Mathf.Abs(ty) + Mathf.Abs(tp) + Mathf.Abs(twitchRoll) < 0.05f) return;
            var q = Quaternion.AngleAxis(ty, transform.up) * Quaternion.AngleAxis(tp, transform.right);
            var qr = Quaternion.AngleAxis(twitchRoll, transform.forward);
            if (neckB != null && neckB != head) neckB.rotation = Quaternion.Slerp(Quaternion.identity, q, 0.4f) * neckB.rotation;
            head.rotation = qr * Quaternion.Slerp(Quaternion.identity, q, neckB != null ? 0.6f : 1f) * head.rotation;
        }

        void AimBone(HumanBodyBones a, HumanBodyBones b, float w)
        {
            var ta = anim.GetBoneTransform(a); var tb = anim.GetBoneTransform(b);
            if (ta == null || tb == null) return;
            Vector3 cur = tb.position - ta.position, want = reachTarget - ta.position;
            if (cur.sqrMagnitude < 1e-6f || want.sqrMagnitude < 1e-6f) return;
            ta.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(cur, want), w) * ta.rotation;
        }
    }
}
