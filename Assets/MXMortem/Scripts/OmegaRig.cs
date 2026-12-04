// MX Mortem - loads the MX rigs with Unity Humanoid retargeting and compatible model fallbacks.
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

        Texture2D calmTex, redTex, crackTex, atlas, scareAtlas;
        public bool asleep;
        public bool frozen;   // QF9: the whole rig is held still (start of the game)
        Transform jaw; Quaternion jawRest; float jawOpen;
        public float jawForce = -1f;
        public Vector3 hitRecoil;                // set by the death fight each frame            // the death fight drives the jaw: 0 = shut, 1.8 = gaping
        public bool HasJaw { get { return jaw != null; } }   // Aagar's opening mouth
        public bool reaching;        // Right arm reaches for the player.
        public Vector3 reachTarget;
        public bool reachingLeft;
        public Vector3 reachTargetLeft;
        float reachW, reachLeftW;
        public bool friendly;   // on display / not switched on yet: stands tall and still, smiling (like Huggy in the lobby)
        HumanPoseHandler hph;
        HumanPose restPose;
        bool posed, hasRest, posedWithIdle;
        Transform meshT;
        Vector3 meshHome;
        float pendingModelHeight;


        float footY;   // height of the lowest foot bone above his feet origin in the bind pose
        int face = -1, rest, jsI;
        readonly List<int> seq = new List<int>();
        float blinkT = 3f, glanceT = 2f, staticT = 6f, talkT, faceT;
        GameObject cracks;

        // Expressive horror poses: retargeted Humanoid muscles layered on top of whatever clip is playing.
        Expression expr; float exprW, exprPhase;
        HumanPose exprPose; float[] exprMuscles;
        bool killPoseLayer;
        float killMotionScale = 1f;
        string killClip = "";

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
            string other = kind == "aagar" ? "Aagar" : kind == "kabob" ? "Kabob" : kind == "teacher" ? "Omega030" : kind == "snicker" ? "Snickee" : kind == "vellum" ? "Vellum" : SheetName(kind);
            bool dog = other != null;
            float height = kind == "aagar" ? 3.4f : kind == "kabob" ? 3.8f : kind == "teacher" ? 3.3f : kind == "snicker" ? 3.75f : SheetHeight(kind, HEIGHT);   // Omega 030 7 ft   // Aagar 11 ft, Kabob ~12.5 ft
            string modelName = kind == "omega" ? "Omega090" : (other ?? "Omega090");
            string prefabPath = "Omega/FinalModels/" + modelName + "_Gameplay_Rigged";
            string loadedModelPath;
            GameObject prefab;
            if (kind == "omega")
                prefab = LoadHumanoidPrefab(prefabPath, out loadedModelPath, "Omega/Omega090_Rigged", "Omega/Omega090_New_Rigged");
            else if (kind == "teacher")
                prefab = LoadHumanoidPrefab(prefabPath, out loadedModelPath, "Omega/Omega030_User_Final_Rigged", "Omega/Omega030_Final_Rigged", "Omega/Omega030_V3_Rigged", "Omega/Omega030_Rigged");
            else if (dog)
                prefab = LoadHumanoidPrefab(prefabPath, out loadedModelPath, "Omega/" + other + "_Final_Rigged", "Omega/" + other + "_Rigged");
            else
                prefab = LoadHumanoidPrefab(prefabPath, out loadedModelPath, "Omega/Omega090_Rigged");
            // If no imported FBX passes Humanoid validation, still show the authored mesh
            // in its imported pose. This avoids replacing missing characters with primitives.
            if (prefab == null)
            {
                string[] rawPaths = { prefabPath, "Omega/" + modelName + "_Final_Rigged", "Omega/" + modelName + "_Rigged" };
                foreach (var rawPath in rawPaths)
                {
                    prefab = Resources.Load<GameObject>(rawPath);
                    if (prefab == null) continue;
                    loadedModelPath = rawPath;
                    break;
                }
            }
            // Omega 090 and Omega 030: their rigged FBX arrives with every skin torn (the raw
            // prefab measures 2 cm, and posing it draws hundreds of metres of cloth), which left
            // Omega 030's podium empty and draped a blue sheet across the hall. Their FINAL models
            // are intact, so the show uses those instead of a broken rig.
            bool fromFinal = false;
            // (only when the rigged FINAL model didn't load: the static sculpt can't animate)
            if ((kind == "omega" || kind == "teacher") && loadedModelPath != prefabPath)
            {
                var finalPrefab = Resources.Load<GameObject>("FinalMXModels/FINAL_" + (kind == "omega" ? "090" : "Omega_030") + "_MODEL");
                if (finalPrefab != null)
                {
                    prefab = finalPrefab;
                    loadedModelPath = "FinalMXModels/FINAL_" + (kind == "omega" ? "090" : "Omega_030") + "_MODEL";
                    fromFinal = true;
                }
                else Debug.LogWarning("RIG " + kind + ": FINAL model missing, falling back to the torn rig");
            }
            if (prefab == null) return null;
            bool still = parent != null && parent.name == "omega_cutout"; // the cardboard standee doesn't move

            var root = new GameObject(kind == "vellum" ? "FINAL Vellum MODEL" : "model_omega").transform;
            root.SetParent(parent, false);
            root.localScale = Vector3.one * scale;
            var modelHolder = new GameObject("model_fit").transform;
            modelHolder.SetParent(root, false);
            var inst = Instantiate(prefab, modelHolder, false);
            NormalizeImportedModel(inst);
            inst.name = kind == "vellum" ? "Vellum_Final_Rigged" : "omega_mesh";

            var an = inst.GetComponentInChildren<Animator>(true);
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
                        modelHolder.localRotation = Quaternion.Euler(0, Vector3.SignedAngle(f, Vector3.forward, Vector3.up), 0) * modelHolder.localRotation;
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
            rig.atlas = Resources.Load<Texture2D>(kind == "teacher" ? "Omega/omega030_face_atlas" : kind == "omega" ? "Omega/omega_face_expression_grid" : "Omega/omega_face_atlas");   // Omega 030 has her own face sheet; Omega 090 uses the supplied 4x4 expression grid
            if (kind == "omega") rig.scareAtlas = Resources.Load<Texture2D>("Omega/omega_jumpscare_faces");
            string bodyTexturePath = kind == "omega" ? "Omega/Omega090_BaseColor" : kind == "teacher" ? "Omega/Omega030_User_BaseColor" : dog ? "Omega/" + other + "_Final_BaseColor" : "Omega/Omega090_BaseColor";
            loadedModelPath = loadedModelPath ?? "";   // a prefab loaded straight from Resources reports no path
            if (loadedModelPath != prefabPath)
            {
                if (loadedModelPath != null && loadedModelPath.StartsWith("Omega/Smooth/"))
                    bodyTexturePath = "Omega/Smooth/" + (kind == "omega" ? "Omega090" : other) + "_BaseColor";
                else if (kind == "omega") bodyTexturePath = loadedModelPath.Contains("Omega090_New") ? "Omega/Omega090_New_BaseColor" : "Omega/Omega090_BaseColor";
                else if (kind == "teacher") bodyTexturePath = loadedModelPath.Contains("Omega030_V3") ? "Omega/Omega030_V3_BaseColor" : loadedModelPath.EndsWith("Omega030_Rigged") ? "Omega/Omega030_BaseColor" : loadedModelPath.EndsWith("Omega030_User_Final_Rigged") ? "Omega/Omega030_User_BaseColor" : "Omega/Omega030_Final_BaseColor";
                else if (dog) bodyTexturePath = "Omega/" + other + "_BaseColor";
            }
            if (loadedModelPath != null && loadedModelPath.StartsWith("Omega/FinalModels/"))
                bodyTexturePath = kind == "teacher" ? "Omega/Omega030_User_BaseColor" : kind == "omega" ? "Omega/Omega090_Final_BaseColor" : "Omega/" + other + "_Final_BaseColor";
            var bodyTex = Resources.Load<Texture2D>(bodyTexturePath);
            // the re-rigged FINAL models carry their own texture (Omega3D/rig: exported beside the FBX)
            if (loadedModelPath != null && loadedModelPath == prefabPath)
            {
                var own = Resources.Load<Texture2D>("Omega/FinalModels/" + modelName + "_Gameplay_BaseColor");
                if (own != null) bodyTex = own;
            }
            // Keep 030 textured if an older project copy only contains one of her
            // alternate exported atlases.
            if (bodyTex == null && kind == "teacher")
                bodyTex = Resources.Load<Texture2D>("Omega/Omega030_V3_BaseColor") ?? Resources.Load<Texture2D>("Omega/Omega030_BaseColor");
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            if (lit == null) lit = Shader.Find("Standard");
            var bodyM = new Material(lit);
            bodyM.SetColor("_BaseColor", kind == "snicker" ? new Color(0.84f, 0.84f, 0.84f) : kind == "exceller" ? new Color(0.92f, 0.92f, 0.92f) : Color.white);
            bodyM.color = bodyM.GetColor("_BaseColor");
            if (bodyTex != null) { bodyM.SetTexture("_BaseMap", bodyTex); bodyM.mainTexture = bodyTex; }
            float smooth = (kind == "teacher" || kind == "snicker" || kind == "exceller") ? 0.05f : 0.22f;
            bodyM.SetFloat("_Smoothness", smooth);   // matte cloth/fur prevents blown-out highlights and keeps dark hair dark
            bodyM.SetFloat("_Glossiness", smooth);
            // the FINAL models are double-sided (thin sleeves, hoods, skirts, hair): draw both sides or they show holes
            if (bodyM.HasProperty("_Cull")) { bodyM.SetFloat("_Cull", 0f); bodyM.doubleSidedGI = true; }
            foreach (var r in inst.GetComponentsInChildren<Renderer>(true))
            {
                if (fromFinal) continue;   // the FINAL model brings its own materials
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

            // The FINAL art is one static mesh with the face painted into its texture and no rig to
            // hang a screen on, so the animated face is a quad laid over the front of the tube.
            if (kind == "omega") rig.faceAnim = Resources.Load<Texture2D>("Omega/omega090_face_atlas_anim");
            if (fromFinal && kind == "omega") BuildFinalScreen(rig, inst);

            // Omega 090: a slimmer waist and belly, like the turnaround sheet (the generated mesh came out pot-bellied)
            // (the slimmer waist and the cut-away underarm webbing are now baked into Omega090_Rigged.fbx itself)

            // size: exactly 8 ft (times scale), feet on the floor, hips centred.
            // Measure the posed skin through the renderers, not the bind-pose mesh bounds: a rig
            // whose bones did not take the pose reports a small mesh while drawing hundreds of
            // metres of cloth (that stray skin was the "blue wall" crossing the hall).
            HideTornRenderers(inst, kind);
            var bind = MeasureBounds(inst);
            var posed = DeformedBounds(inst);
            // Only trust the posed bounds when they disagree wildly with the bind pose; every rig
            // that builds correctly keeps the size it always had.
            bool posedWins = posed.size.y > 0.001f && (posed.size.y > bind.size.y * 3f || posed.size.y < bind.size.y * 0.34f);
            var b = posedWins ? posed : bind;
            if (b.size.y > 0.001f) modelHolder.localScale *= height * root.lossyScale.y / b.size.y;
            b = posedWins ? DeformedBounds(inst) : MeasureBounds(inst);
            var hips = an.isHuman ? an.GetBoneTransform(HumanBodyBones.Hips) : null;
            bool hipsValid = hips != null && Vector2.Distance(new Vector2(hips.position.x, hips.position.z), new Vector2(b.center.x, b.center.z)) < 0.35f * Mathf.Max(0.1f, b.size.y);
            Vector3 c = hipsValid ? hips.position : b.center;
            Vector3 off = root.InverseTransformVector(new Vector3(c.x, b.min.y, c.z) - root.position);
            modelHolder.localPosition -= off;

            // a soft glow from the screen
            rig.head = an.isHuman ? an.GetBoneTransform(HumanBodyBones.Head) : null;
            if (!fromFinal && kind == "omega") BuildAnchorScreen(rig, inst, root, height * Mathf.Abs(root.lossyScale.y));   // after the model is scaled to his height
            // The updated Omega090 FBX combines its TV shell into the main skinned mesh and no longer
            // exports the separate renderer named "Screen" used by the older model. Add a small
            // emissive face panel to the humanoid head so the existing expression atlas still animates.
            if (kind == "omega" && rig.screenR == null && rig.head != null)
            {
                float modelH = Mathf.Max(0.1f, MeasureBounds(inst).size.y);
                float faceW = modelH * 0.19f, faceH = modelH * 0.145f;
                var face = GameObject.CreatePrimitive(PrimitiveType.Quad);
                face.name = "Screen_Expression_Panel";
                Object.Destroy(face.GetComponent<Collider>());
                face.transform.SetParent(rig.head, false);
                face.transform.localPosition = new Vector3(0f, faceH * 0.06f, faceH * 0.58f);
                face.transform.localRotation = Quaternion.identity;
                Vector3 headScale = rig.head.lossyScale;
                face.transform.localScale = new Vector3(faceW / Mathf.Max(0.001f, headScale.x), faceH / Mathf.Max(0.001f, headScale.y), 1f);
                rig.screenR = face.GetComponent<Renderer>();
                rig.screenR.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                var faceShader = Shader.Find("Universal Render Pipeline/Unlit");
                if (faceShader == null) faceShader = Shader.Find("Unlit/Texture");
                rig.screenM = new Material(faceShader);
                rig.screenM.name = "Omega090_Expression_Screen";
                rig.screenM.SetTexture("_BaseMap", rig.atlas);
                rig.screenM.mainTexture = rig.atlas;
                if (rig.screenM.HasProperty("_BaseColor")) rig.screenM.SetColor("_BaseColor", Color.white);
                rig.screenR.sharedMaterial = rig.screenM;
            }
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
                rig.meshT = modelHolder;
                rig.meshHome = modelHolder.localPosition;
                rig.footY = height * root.lossyScale.y * 0.025f;   // ankle/toe joints sit just above the soles
                rig.pendingModelHeight = height * root.lossyScale.y;

            }
            foreach (var tr in inst.GetComponentsInChildren<Transform>(true)) if (tr.name == "Jaw") { rig.jaw = tr; rig.jawRest = tr.localRotation; }
            if (!still) rig.InitGraph();
            rig.StartCoroutine(rig.FitModelAfterPose());
            return rig.head != null ? rig.head : root;
        }

internal static void RebindSkinsToHumanoid(GameObject instance, Animator animator)
        {
            if (instance == null || animator == null || !animator.isHuman || animator.avatar == null) return;
            var humanoidBones = new Dictionary<string, Transform>();
            foreach (HumanBodyBones bodyBone in System.Enum.GetValues(typeof(HumanBodyBones)))
            {
                if (bodyBone == HumanBodyBones.LastBone) continue;
                var mapped = animator.GetBoneTransform(bodyBone);
                if (mapped != null) humanoidBones[mapped.name] = mapped;
            }
            foreach (var skin in instance.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var bones = skin.bones;
                bool changed = false;
                for (int i = 0; i < bones.Length; i++)
                {
                    if (bones[i] != null && humanoidBones.TryGetValue(bones[i].name, out var mapped) && mapped != bones[i])
                    {
                        bones[i] = mapped;
                        changed = true;
                    }
                }
                if (changed) skin.bones = bones;
                if (skin.rootBone != null && humanoidBones.TryGetValue(skin.rootBone.name, out var root) && skin.rootBone != root)
                    skin.rootBone = root;
            }
        }

        public static void NormalizeImportedModel(GameObject instance)
        {
            if (instance == null) return;
            foreach (var tr in instance.GetComponentsInChildren<Transform>(true))
            {
                var s = tr.localScale;
                if (s.x > 50f && s.x < 150f && s.y > 50f && s.y < 150f && s.z > 50f && s.z < 150f &&
                    Mathf.Abs(s.x - s.y) < 0.01f && Mathf.Abs(s.y - s.z) < 0.01f)
                    tr.localScale = s * 0.01f;
            }
        }


        internal static GameObject LoadHumanoidPrefab(string primaryPath, params string[] fallbackPaths)
        {
            return LoadHumanoidPrefab(primaryPath, out _, fallbackPaths);
        }

        static readonly HumanBodyBones[] REQUIRED_HUMANOID_BONES =
        {
            HumanBodyBones.Hips, HumanBodyBones.Spine, HumanBodyBones.Head,
            HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand,
            HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand,
            HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot,
            HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot
        };
        static readonly HumanBodyBones[] REQUIRED_SKINNED_LIMB_BONES =
        {
            HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm,
            HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm,
            HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg,
            HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg
        };

        static bool HasCompleteHumanoid(GameObject prefab, Animator animator)
        {
            if (prefab == null || animator == null || !animator.isHuman || animator.avatar == null || !animator.avatar.isValid)
                return false;

            foreach (var bone in REQUIRED_HUMANOID_BONES)
                if (animator.GetBoneTransform(bone) == null) return false;

            var skins = prefab.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            if (skins.Length == 0) return false;

            // Build a set of all bone names in every skin on this prefab.
            // Some FBX exports bind the SkinnedMeshRenderer to a "Candidate" rig whose
            // Transform instances differ from the ones the Humanoid avatar maps, so a
            // direct reference comparison (skinBone == target) incorrectly rejects valid
            // models. Comparing by name is reliable because Unity enforces unique bone
            // names within a single FBX armature.
            var skinBoneNames = new HashSet<string>();
            foreach (var skin in skins)
            {
                if (skin.bones == null) continue;
                foreach (var b in skin.bones)
                    if (b != null) skinBoneNames.Add(b.name);
            }

            foreach (var bodyBone in REQUIRED_SKINNED_LIMB_BONES)
            {
                var target = animator.GetBoneTransform(bodyBone);
                if (target == null || !skinBoneNames.Contains(target.name)) return false;
            }
            return true;
        }

        internal static GameObject LoadHumanoidPrefab(string primaryPath, out string selectedPath, params string[] fallbackPaths)
        {
            selectedPath = null;
            var candidates = new List<string> { primaryPath };
            if (fallbackPaths != null) candidates.AddRange(fallbackPaths);
            foreach (string path in candidates)
            {
                var prefab = Resources.Load<GameObject>(path);
                if (prefab == null) continue;
                var candidateAnimator = prefab.GetComponentInChildren<Animator>(true);
                if (!HasCompleteHumanoid(prefab, candidateAnimator))
                {
                    Debug.LogWarning("Skipping MX model at Resources/" + path + ": its Humanoid Avatar or skinned limbs are incomplete.");
                    continue;
                }
                selectedPath = path;
                if (path != primaryPath)
                    Debug.LogWarning("Using MX model fallback at Resources/" + path + " because " + primaryPath + " has no valid Humanoid Avatar.");
                return prefab;
            }
            return null;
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

        public static void SetInactivePose(Animator animator, string kind = "")
        {
            if (animator == null || !animator.isHuman || animator.avatar == null) return;
            // Disable before writing the pose; disabling afterward can restore the imported bind pose.
            animator.enabled = false;
            var handler = new HumanPoseHandler(animator.avatar, animator.transform);
            var pose = new HumanPose();
            handler.GetHumanPose(ref pose);
            if (pose.muscles != null)
            {
                pose.muscles = (float[])pose.muscles.Clone();
                for (int i = 0; i < HumanTrait.MuscleCount && i < pose.muscles.Length; i++)
                {
                    float value;
                    if (POSE.TryGetValue(HumanTrait.MuscleName[i], out value)) pose.muscles[i] = value;
                }
                handler.SetHumanPose(ref pose);
            }
            handler.Dispose();
            float upperOut = kind == "teacher" ? 0.48f : 0.36f;
            float lowerOut = kind == "teacher" ? 0.26f : 0.16f;
            RelaxArm(animator, HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand, -1f, upperOut, lowerOut);
            RelaxArm(animator, HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand, 1f, upperOut, lowerOut);

            // Keep this operation idempotent: it is also used to settle imported FBXs
            // after their first disabled-Animator frame. Direct bone rotations here
            // compound every time the pose is applied and twist the arms out of place.
        }

        // Gallery statues keep the pose they are handed: the animator is off, so these bone
        // rotations are the last word. Each MX gets one small signature gesture, so the hall of
        // mascots reads as a line of characters instead of one repeated stand.
        public static void StatueGesture(GameObject inst, string kind)
        {
            if (inst == null) return;
            Animator an = null;
            foreach (var a in inst.GetComponentsInChildren<Animator>(true))
                if (a != null && a.isHuman && a.avatar != null) { an = a; break; }
            if (an == null) return;
            var t = an.transform;
            switch (kind)
            {
                case "aagar":   // one paw up, waving at the door
                    AimArm(an, true, t.up * 0.62f + t.right * 0.72f - t.forward * 0.15f, t.up * 0.95f + t.right * 0.18f - t.forward * 0.12f);
                    TiltHead(an, -7f);
                    break;
                case "kabob":   // arms open wide, welcoming the visitors in
                    AimArm(an, false, t.up * 0.15f - t.right * 0.9f + t.forward * 0.1f, t.up * 0.5f - t.right * 0.75f + t.forward * 0.3f);
                    AimArm(an, true, t.up * 0.15f + t.right * 0.9f + t.forward * 0.1f, t.up * 0.5f + t.right * 0.75f + t.forward * 0.3f);
                    break;
                case "hush":    // a finger to the lips, hands lifted to the chest
                    AimArm(an, false, t.up * -0.1f - t.right * 0.35f + t.forward * 0.6f, t.up * 0.85f + t.right * 0.35f + t.forward * 0.3f);
                    AimArm(an, true, t.up * -0.1f + t.right * 0.35f + t.forward * 0.6f, t.up * 0.85f - t.right * 0.35f + t.forward * 0.3f);
                    TiltHead(an, 6f);
                    break;
                case "tick":    // one arm flung out, head cocked
                    AimArm(an, true, t.up * 0.1f + t.right * 0.95f, t.up * 0.55f + t.right * 0.8f);
                    AimArm(an, false, t.up * -0.85f - t.right * 0.3f, t.up * -0.9f - t.right * 0.2f + t.forward * 0.2f);
                    TiltHead(an, -9f);
                    break;
                case "snicker": // theme-park greeter: big overhead wave, other hand on the hip
                    AimArm(an, true, t.up * 0.7f + t.right * 0.55f, t.up * 0.95f + t.right * 0.1f);
                    AimArm(an, false, -t.up * 0.7f - t.right * 0.55f, -t.up * 0.15f + t.right * 0.5f + t.forward * 0.6f);
                    TiltHead(an, -8f);
                    break;
                case "teacher": // the tour guide: one arm pointing out to the attractions, the other tucked at the chest
                    AimArm(an, true, t.up * 0.05f + t.right * 0.55f + t.forward * 0.8f, t.up * 0.1f + t.right * 0.45f + t.forward * 0.88f);
                    AimArm(an, false, -t.up * 0.55f - t.right * 0.3f + t.forward * 0.3f, t.up * 0.55f + t.right * 0.3f + t.forward * 0.75f);
                    break;
                case "exceller": // a ta-da cheer: both arms thrown up in a V
                    AimArm(an, false, t.up * 0.55f - t.right * 0.8f, t.up * 0.85f - t.right * 0.5f);
                    AimArm(an, true, t.up * 0.55f + t.right * 0.8f, t.up * 0.85f + t.right * 0.5f);
                    TiltHead(an, 5f);
                    break;
                case "omega":   // the park mascot: one arm pointing at the sky, the other sweeping out to welcome you in
                    AimArm(an, true, t.up * 0.75f + t.right * 0.45f, t.up * 0.98f + t.right * 0.1f);
                    AimArm(an, false, -t.up * 0.1f - t.right * 0.85f + t.forward * 0.35f, t.up * 0.05f - t.right * 0.8f + t.forward * 0.55f);
                    break;
                case "pup":     // small and hopeful, both hands held out
                    AimArm(an, false, t.up * -0.1f - t.right * 0.3f + t.forward * 0.9f, t.up * 0.3f - t.right * 0.2f + t.forward * 0.9f);
                    AimArm(an, true, t.up * -0.1f + t.right * 0.3f + t.forward * 0.9f, t.up * 0.3f + t.right * 0.2f + t.forward * 0.9f);
                    break;
            }
        }

        // Turns one arm so the upper arm and forearm point the given way (directions are world
        // space, so they follow whichever way the exhibit faces).
        static void AimArm(Animator animator, bool right, Vector3 upperDir, Vector3 foreDir)
        {
            var upper = animator.GetBoneTransform(right ? HumanBodyBones.RightUpperArm : HumanBodyBones.LeftUpperArm);
            var lower = animator.GetBoneTransform(right ? HumanBodyBones.RightLowerArm : HumanBodyBones.LeftLowerArm);
            var hand = animator.GetBoneTransform(right ? HumanBodyBones.RightHand : HumanBodyBones.LeftHand);
            if (upper == null || lower == null || hand == null) return;
            Vector3 from = lower.position - upper.position;
            if (from.sqrMagnitude < 0.0001f || upperDir.sqrMagnitude < 0.0001f) return;
            upper.rotation = Quaternion.FromToRotation(from, upperDir.normalized * from.magnitude) * upper.rotation;
            from = hand.position - lower.position;
            if (from.sqrMagnitude < 0.0001f || foreDir.sqrMagnitude < 0.0001f) return;
            lower.rotation = Quaternion.FromToRotation(from, foreDir.normalized * from.magnitude) * lower.rotation;
        }

        static void TiltHead(Animator animator, float deg)
        {
            var head = animator.GetBoneTransform(HumanBodyBones.Head);
            if (head == null) return;
            head.rotation = Quaternion.AngleAxis(deg, animator.transform.forward) * head.rotation;
        }

        static void RelaxArm(Animator animator, HumanBodyBones upperBone, HumanBodyBones lowerBone, HumanBodyBones handBone, float side, float upperOut = 0.36f, float lowerOut = 0.16f)
        {
            var upper = animator.GetBoneTransform(upperBone);
            var lower = animator.GetBoneTransform(lowerBone);
            var hand = animator.GetBoneTransform(handBone);
            if (upper == null || lower == null || hand == null) return;

            Vector3 shoulder = upper.position;
            Vector3 elbow = lower.position;
            Vector3 wrist = hand.position;
            Vector3 upperFrom = elbow - shoulder;
            Vector3 forearmFrom = wrist - elbow;
            if (upperFrom.sqrMagnitude < 0.0001f || forearmFrom.sqrMagnitude < 0.0001f) return;

            Vector3 upperTo = (-animator.transform.up * 0.92f + animator.transform.right * side * upperOut).normalized * upperFrom.magnitude;
            upper.rotation = Quaternion.FromToRotation(upperFrom, upperTo) * upper.rotation;

            elbow = lower.position;
            wrist = hand.position;
            forearmFrom = wrist - elbow;
            Vector3 forearmTo = (-animator.transform.up * 0.94f + animator.transform.forward * 0.20f + animator.transform.right * side * lowerOut).normalized * forearmFrom.magnitude;
            lower.rotation = Quaternion.FromToRotation(forearmFrom, forearmTo) * lower.rotation;
        }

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
            // Imported final rigs keep their shoulders close to the bind-pose T or fold arms across the chest.
            // Align the actual arm bones to a relaxed hang, with extra side clearance for Omega 030's skirt.
            if (anim != null && anim.isHuman)
            {
                float upperOut = who == "teacher" ? 0.48f : 0.36f;
                float lowerOut = who == "teacher" ? 0.26f : 0.16f;
                RelaxArm(anim, HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand, -1f, upperOut, lowerOut);
                RelaxArm(anim, HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand, 1f, upperOut, lowerOut);
            }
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
            expressions["vellum_bow"] = P("vellum_bow", 0.08f, 0.9f,
                LA, -0.5f, RA, -0.5f, LF, 0.18f, RF, 0.18f, LS, 0.55f, RS, 0.55f,
                "Spine Front-Back", 0.58f, "Chest Front-Back", 0.42f, "Head Nod Down-Up", 0.78f);
            expressions["vellum_wave"] = P("vellum_wave", 0.12f, 1f,
                LA, -0.5f, RA, 0.9f, LF, 0.12f, RF, 0.68f, LS, 0.22f, RS, 0.12f,
                "Right Hand Down-Up", 0.62f, "Right Hand Twist In-Out", 0.4f, "Head Tilt Left-Right", 0.12f);
            expressions["vellum_cross"] = P("vellum_cross", 0.08f, 0.9f,
                LA, -0.12f, RA, -0.12f, LF, 0.72f, RF, 0.72f, LS, 0.72f, RS, 0.72f,
                "Left Arm Twist In-Out", 0.45f, "Right Arm Twist In-Out", -0.45f,
                "Chest Front-Back", 0.12f, "Head Tilt Left-Right", -0.1f);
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
                LA, -0.62f, RA, -0.62f, LF, 1f, RF, 1f, LS, 0.12f, RS, 0.12f,
                LH, -0.25f, RH, -0.25f, "Left Arm Twist In-Out", -0.12f, "Right Arm Twist In-Out", 0.12f,
                "Chest Front-Back", 0.35f, "Head Nod Down-Up", 0.3f,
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
            // Omega's heavy hoodie distorts when both shoulders flare wide; keep the scream folded
            // forward with elbows low so the face stays aggressive without stretching the hem.
            expressions["kill_scream"] = P("kill_scream", 0.65f, 1.6f,
                LA, -0.52f, RA, -0.52f, LF, 0.8f, RF, 0.8f, LS, 0.2f, RS, 0.2f,
                LH, 0.35f, RH, 0.35f, "Left Arm Twist In-Out", -0.1f, "Right Arm Twist In-Out", 0.1f,
                "Head Nod Down-Up", -0.85f, "Neck Nod Down-Up", -0.3f,
                "Chest Front-Back", -0.25f, "Spine Front-Back", -0.1f);
            expressions["lunge"] = P("lunge", 0.9f, 1.6f,
                LA, -0.5f, RA, -0.5f, LF, 1f, RF, 1f, LS, 0.16f, RS, 0.16f,
                "Left Arm Twist In-Out", -0.2f, "Right Arm Twist In-Out", 0.2f,
                "Chest Front-Back", 0.62f, "Spine Front-Back", 0.45f, "Head Nod Down-Up", -0.28f);
            expressions["grab"] = P("grab", 0.65f, 1.5f,
                LA, 0.2f, RA, 0.2f, LF, 1f, RF, 1f, LS, 0.45f, RS, 0.45f,
                "Left Arm Twist In-Out", 0.65f, "Right Arm Twist In-Out", 0.65f,
                "Left Hand In-Out", -0.6f, "Right Hand In-Out", 0.6f,
                "Left Index 1 Stretched", -0.85f, "Right Index 1 Stretched", -0.85f,
                "Chest Front-Back", 0.35f);
            expressions["point"] = P("point", 0.22f, 1f,
                RA, -0.5f, RF, 1f, RS, 0.12f, RH, -0.25f,
                LA, -0.58f, LF, 0.12f, LS, 0.5f, "Chest Twist Left-Right", -0.2f,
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
            if (name == "clear") { killPoseLayer = false; killMotionScale = 1f; killClip = ""; }
            InitExpressions();
            Expression e;
            if (!expressions.TryGetValue(name, out e)) return;
            if (expr != e && (name == "whip" || name == "scream" || name == "lunge" || name == "point")) exprPhase = Random.Range(0f, 6f);
            expr = e;
        }
        public void ExpressKill(string name, float motionScale = 1f)
        {
            killPoseLayer = true;
            killMotionScale = Mathf.Clamp(motionScale, 0.35f, 1.5f);
            Express(name);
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
            if (killPoseLayer) sh = Mathf.Min(sh, 0.14f); // preserve a little tremor without letting the arms thrash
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
            if (killPoseLayer)
            {
                ApplyKillFollowThrough(t, exprW * killMotionScale);
                if (who == "omega") LimitOmegaKillArmSpread();
            }
            hph.SetHumanPose(ref exprPose);
        }

        void LimitOmegaKillArmSpread()
        {
            // Keep the hoodie from being pulled into the armpits by extreme retargeted arm abduction.
            LimitKillMuscle("Left Arm In-Out", -0.42f, 0.42f);
            LimitKillMuscle("Right Arm In-Out", -0.42f, 0.42f);
        }

        void LimitKillMuscle(string name, float min, float max)
        {
            int i = MI(name);
            if (i >= 0 && i < exprMuscles.Length) exprMuscles[i] = Mathf.Clamp(exprMuscles[i], min, max);
        }

        void ApplyKillFollowThrough(float t, float weight)
        {
            // Distinct cadence for each MX; the authored kill clip remains the main action.
            float rate = 2.2f, phase = 0f, style = 1f, side = 1f;
            switch (who)
            {
                case "omega": rate = 1.7f; phase = 0.2f; style = 1.15f; side = 1f; break;
                case "teacher": rate = 3.2f; phase = 1.4f; style = 0.78f; side = -1f; break;
                case "kabob": rate = 2.1f; phase = 0.8f; style = 1.05f; side = 1f; break;
                case "exceller": rate = 2.8f; phase = 2.2f; style = 0.95f; side = -1f; break;
                case "snicker": rate = 4f; phase = 0.35f; style = 1.2f; side = 1f; break;
                case "x": rate = 5.4f; phase = 1f; style = 0.82f; side = -1f; break;
                case "echo": rate = 2.35f; phase = 2.5f; style = 0.88f; side = -1f; break;
                case "hush": rate = 1.45f; phase = 1.3f; style = 0.7f; side = 1f; break;
                case "tick": rate = 4.8f; phase = 2.9f; style = 0.92f; side = -1f; break;
                case "sudden": rate = 2.65f; phase = 0.1f; style = 1.15f; side = 1f; break;
                case "aagar": rate = 3.1f; phase = 1.8f; style = 1.12f; side = -1f; break;
            }
            float cycle = t * rate + phase;
            float wave = Mathf.Sin(cycle);
            float counter = Mathf.Sin(cycle * 0.72f + 1.1f);
            float impact = Mathf.Max(0f, Mathf.Sin(cycle * 1.65f + 0.35f));
            bool bite = killClip.Contains("bite");
            bool grab = killClip.Contains("grab") || killClip.Contains("pin");
            bool strike = killClip.Contains("punch") || killClip.Contains("impale") || killClip.Contains("stab") || killClip.Contains("charge") || killClip.Contains("leap");
            bool drop = killClip.Contains("throw") || killClip.Contains("drop") || killClip.Contains("smash");
            bool stomp = killClip.Contains("stomp") || killClip.Contains("punt");
            bool lift = killClip.Contains("lift") || killClip.Contains("squeeze");
            bool glitch = killClip.Contains("glitch");
            bool watch = killClip.Contains("watch") || killClip.Contains("glare");
            bool lunge = killClip.Contains("roar") || killClip.Contains("scream") || killClip.Contains("laserface") || killClip.Contains("neckbreak");
            float spine = wave * 0.065f, twist = counter * 0.06f * side;
            float left = Mathf.Sin(cycle - 0.9f) * 0.09f;
            float right = Mathf.Sin(cycle + 0.9f) * 0.09f;
            float dropY = 0f;
            if (grab) { spine += 0.42f + impact * 0.12f; dropY = -0.07f - impact * 0.035f; left += 0.18f + impact * 0.12f; right += 0.16f + impact * 0.1f; }
            else if (bite) { spine += 0.48f + impact * 0.14f; twist += 0.1f * side; dropY = -0.08f - impact * 0.04f; left += 0.14f; right += 0.14f; }
            else if (strike) { spine += 0.5f + impact * 0.16f; twist += impact * 0.16f * side; dropY = -0.075f - impact * 0.04f; left += 0.12f + impact * 0.12f; right += 0.12f + impact * 0.12f; }
            else if (drop) { spine += 0.36f + impact * 0.12f; dropY = -0.12f - impact * 0.06f; left += 0.2f; right += 0.16f; }
            else if (stomp) { spine += 0.32f + impact * 0.14f; dropY = -0.1f - impact * 0.12f; left += 0.22f + impact * 0.14f; right += 0.18f + impact * 0.1f; }
            else if (lift) { spine += 0.26f + impact * 0.08f; dropY = -0.04f + Mathf.Abs(wave) * 0.035f; left += impact * 0.14f; right += Mathf.Max(0f, -wave) * 0.14f; }
            else if (glitch)
            {
                float snap = Mathf.Sin(Mathf.Floor(cycle * 3f) * 2.17f + phase);
                spine += 0.3f + snap * 0.1f; dropY = -0.05f; twist += snap * 0.12f * side;
                left += snap * 0.1f; right -= snap * 0.09f;
            }
            else if (lunge)
            {
                spine += 0.38f + impact * 0.12f; dropY = -0.06f - impact * 0.035f;
                left += 0.14f + impact * 0.08f; right += 0.14f + impact * 0.08f;
            }
            else if (watch) { spine = 0.3f + Mathf.Max(0f, impact) * 0.08f; twist = counter * 0.035f * side; dropY = -0.045f; left += 0.1f; right += 0.1f; }
            float w = Mathf.Clamp(weight * style, 0f, 1.35f);
            float pelvisShift = wave * (watch ? 0.018f : 0.04f) + counter * 0.015f;
            exprPose.bodyPosition += transform.right * pelvisShift * w + transform.forward * spine * 0.22f * w + transform.up * (Mathf.Clamp(dropY, -0.045f, 0.025f) + Mathf.Sin(cycle * 0.5f) * 0.008f) * w;
            // Keep the lunge in the spine/chest muscles. Rotating the whole humanoid tips its legs off the floor.
            exprPose.bodyRotation = exprPose.bodyRotation * Quaternion.Euler(Mathf.Clamp(spine * 18f * w, -8f, 12f), twist * 70f * w, counter * 1.2f * side * w);
            OffsetKillMuscle("Spine Front-Back", spine * w);
            OffsetKillMuscle("Chest Front-Back", spine * 0.65f * w);
            OffsetKillMuscle("Chest Twist Left-Right", twist * w);
            OffsetKillMuscle("Left Upper Leg Front-Back", Mathf.Clamp(left * 0.2f, -0.06f, 0.06f) * w);
            OffsetKillMuscle("Right Upper Leg Front-Back", Mathf.Clamp(right * 0.2f, -0.06f, 0.06f) * w);
            float kneeFlex = (grab || bite || strike || drop || stomp || lift || watch || glitch || lunge) ? 0.06f + impact * 0.05f : 0.025f;
            OffsetKillMuscle("Left Lower Leg Stretch", kneeFlex * w);
            OffsetKillMuscle("Right Lower Leg Stretch", kneeFlex * w);
            OffsetKillMuscle("Left Foot Up-Down", Mathf.Max(0f, left) * 0.5f * w);
            OffsetKillMuscle("Right Foot Up-Down", Mathf.Max(0f, right) * 0.5f * w);

            float leftArmUp = 0f, rightArmUp = 0f, leftArmFwd = 0f, rightArmFwd = 0f;
            if (strike)
            {
                if (side > 0f) { rightArmFwd = 0.55f + impact * 0.35f; leftArmUp = -0.12f; leftArmFwd = -0.18f; }
                else { leftArmFwd = 0.55f + impact * 0.35f; rightArmUp = -0.12f; rightArmFwd = -0.18f; }
            }
            else if (grab || bite)
            {
                leftArmUp = bite ? 0.12f : -0.08f; rightArmUp = leftArmUp;
                leftArmFwd = bite ? 0.42f : 0.58f; rightArmFwd = leftArmFwd;
            }
            else if (lift)
            {
                leftArmUp = 0.38f + Mathf.Abs(wave) * 0.18f; rightArmUp = leftArmUp;
                leftArmFwd = 0.2f; rightArmFwd = 0.2f;
            }
            else if (stomp || drop)
            {
                leftArmUp = 0.12f + impact * 0.16f; rightArmUp = leftArmUp;
                leftArmFwd = -0.12f; rightArmFwd = -0.12f;
            }
            OffsetKillMuscle("Left Arm Down-Up", leftArmUp * w);
            OffsetKillMuscle("Right Arm Down-Up", rightArmUp * w);
            OffsetKillMuscle("Left Arm Front-Back", leftArmFwd * w);
            OffsetKillMuscle("Right Arm Front-Back", rightArmFwd * w);
        }

        void OffsetKillMuscle(string name, float amount)
        {
            int i = MI(name);
            if (i >= 0) exprMuscles[i] = Mathf.Clamp(exprMuscles[i] + amount, -1f, 1f);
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
                case "snicker": return "Snickee";
                case "sudden": return "Sudden";
                case "vellum": return "Vellum";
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
                case "snicker": return 3.75f;
                case "sudden": return 3.5f;
                case "vellum": return 3.4f;
            }
            return def;
        }

        // static (unrigged) sheet models: the pup and the security bot. Feet on the floor, facing +Z.
        public static Transform BuildStatic(Transform parent, float scale, string kind)
        {
            string nm = kind == "pup" ? "Pup" : kind == "secbot" ? "Secbot" : null;
            if (nm == null) return null;
            string finalPath = "Omega/FinalModels/" + nm + "_Gameplay_Static";
            var prefab = Resources.Load<GameObject>(finalPath);
            bool useSmooth = false;
            bool useFinal = prefab != null;
            if (!useFinal) prefab = Resources.Load<GameObject>("Omega/" + nm + "_Static") ?? Resources.Load<GameObject>("Omega/" + nm + "_Final_Rigged");
            if (prefab == null) return null;
            var root = new GameObject("model_" + kind).transform;
            root.SetParent(parent, false);
            root.localScale = Vector3.one * scale;
            var inst = Instantiate(prefab, root, false);
            NormalizeImportedModel(inst);
            inst.name = kind + "_mesh";
            if (kind == "pup") inst.transform.localRotation = Quaternion.Euler(0, -90f, 0) * inst.transform.localRotation;   // the dog was modelled side-on
            if (!useFinal)
            {
                var tex = Resources.Load<Texture2D>(useSmooth ? "Omega/Smooth/" + nm + "_BaseColor" : "Omega/" + nm + "_Final_BaseColor");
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
            if (kind == "secbot" && !useFinal)
            {
                // Preserve the final model's authored eye; the legacy mesh needs a generated sensor core.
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

        // The bounds the camera actually sees: SkinnedMeshRenderer.bounds follows the deformed skin,
        // while sharedMesh.bounds stays at the bind pose.
        public static Bounds DeformedBounds(GameObject g)
        {
            var b = new Bounds(g.transform.position, Vector3.zero);
            bool any = false;
            foreach (var r in g.GetComponentsInChildren<Renderer>(true))
            {
                if (!r.enabled || r.name.StartsWith("Screen")) continue;
                if (!any) { b = r.bounds; any = true; }
                else b.Encapsulate(r.bounds);
            }
            return b;
        }

        // An imported rig can carry a stray, torn skin beside the real body: one renderer spans a
        // couple of hundred metres and paints a sheet across the level. Hide anything far larger
        // than the smallest renderer in the same model; the real body stays untouched.
        public static void HideTornRenderers(GameObject g, string kind)
        {
            var all = g.GetComponentsInChildren<Renderer>(true);
            var rl = new List<Renderer>();
            foreach (var r0 in all) if (!r0.name.StartsWith("Screen")) rl.Add(r0);   // a face screen is small on purpose
            var rs = rl.ToArray();
            if (rs.Length < 2) return;
            var dims = new float[rs.Length];
            for (int i = 0; i < rs.Length; i++)
            {
                var s = rs[i].bounds.size;
                dims[i] = Mathf.Max(s.x, Mathf.Max(s.y, s.z));
            }
            var sorted = (float[])dims.Clone();
            System.Array.Sort(sorted);
            float body = sorted[(sorted.Length - 1) / 2];   // the small half, so one huge skin cannot raise it
            if (body <= 0.001f) return;
            for (int i = 0; i < rs.Length; i++)
            {
                if (dims[i] <= body * 6f) continue;
                rs[i].enabled = false;
                Debug.LogWarning("RIG " + kind + ": hid a torn skin " + rs[i].name + " (" + rs[i].bounds.size.ToString("F1") + ", body " + body.ToString("F2") + ")");
            }
        }

public static Bounds MeasureBounds(GameObject g)
        {
            var rs = g.GetComponentsInChildren<Renderer>(true);
            var b = new Bounds(g.transform.position, Vector3.zero);
            bool any = false;
            foreach (var r in rs)
            {
                if (r.name.StartsWith("Screen") || !r.gameObject.activeInHierarchy) continue;
if (r.name.StartsWith("Screen")) continue;
                var smr = r as SkinnedMeshRenderer;
                if (smr != null)
                {
                    var lb = smr.sharedMesh != null ? smr.sharedMesh.bounds : smr.localBounds;
                    for (int x = -1; x <= 1; x += 2)
                    for (int y = -1; y <= 1; y += 2)
                    for (int z = -1; z <= 1; z += 2)
                    {
                        var corner = smr.transform.TransformPoint(lb.center + Vector3.Scale(lb.extents, new Vector3(x, y, z)));
                        if (!any) { b = new Bounds(corner, Vector3.zero); any = true; }
                        else b.Encapsulate(corner);
                    }
                }
                else
                {
                    if (!any) { b = r.bounds; any = true; }
                    else b.Encapsulate(r.bounds);
                }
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
            foreach (var c in Resources.LoadAll<AnimationClip>("Omega/Anims/Kill/" + who))
            {
                if (c.name.StartsWith("__preview__")) continue;
                string cn = c.name; int bar = cn.LastIndexOf('|'); if (bar >= 0) cn = cn.Substring(bar + 1);
                if (!idx.ContainsKey(cn)) { idx[cn] = clips.Count; clips.Add(c); }
            }
            foreach (var n in MXCLIPS)
                if (!idx.ContainsKey("MX_" + n))
                foreach (var c in Resources.LoadAll<AnimationClip>("Omega/Anims/MX_" + n))
                    if (!c.name.StartsWith("__preview__")) { idx["MX_" + n] = clips.Count; clips.Add(c); break; }
            // Omega too: his old Run clip leaps with tucked legs, so he walks and sprints like the rest
            {
                // Quaternius Universal Animation Library (UAL1 + UAL2 in Resources/Omega/Anims): calm moves for most MXs, zombie moves for the creepy ones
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

        public void PlayKill(string n, float speed, float dur)
        {
            killClip = n ?? "";
            if (!idx.ContainsKey(n)) return;
            cur = idx[n];
            var p = ps[cur];
            p.SetTime(0);
            p.SetSpeed(speed);
            oneShotT = Mathf.Max(0.1f, dur);
            if (w != null && mix.IsValid())
            {
                float sum = 0f;
                for (int i = 0; i < w.Length; i++) { w[i] = i == cur ? 1f : w[i] * 0.15f; sum += w[i]; }
                for (int i = 0; i < w.Length; i++) mix.SetInputWeight(i, sum > 0f ? w[i] / sum : 0f);
            }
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
            if (frozen) return;   // QF9: nothing moves on a frozen MX - no blink, no jaw, no idle sway
            float dt = Time.deltaTime;
            if (oneShotT > 0f) oneShotT -= dt;
            bool wantPose = (asleep || friendly) && !scared && oneShotT <= 0f && hasRest;
            if (wantPose)
            {
                if (!posed)
                {
                    posed = true;
                    // These imported humanoid idle clips report retargeting warnings and
                    // leave several custom rigs with scattered or missing-looking limbs.
                    // Hold a relaxed pose on each rig instead of applying another skeleton's
                    // idle frame.
                    posedWithIdle = false;
                    if (graph.IsValid()) graph.Stop();
                    if (anim != null) anim.enabled = false;
                    if (meshT != null) meshT.localPosition = meshHome;
                }
            }
            else if (posed)
            {
                posed = false;
                if (anim != null && !anim.enabled) anim.enabled = true;
                if (graph.IsValid() && !graph.IsPlaying()) graph.Play();
                if (meshT != null) meshT.localPosition = meshHome;
            }
            if (w != null && mix.IsValid())   // the graph is gone after a script reload in Play mode
            {
                float sum = 0f;
                for (int i = 0; i < w.Length; i++) { w[i] = Mathf.MoveTowards(w[i], i == cur ? 1f : 0f, dt * 2.6f); sum += w[i]; }
                for (int i = 0; i < w.Length; i++) mix.SetInputWeight(i, sum > 0f ? w[i] / sum : 0f);
            }
            if (screenM != null && faceAnim != null) AnimateFaceAnim(dt);
            else if (screenM != null && atlas != null) AnimateFace(dt);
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

        // The FINAL 090 model is a single static mesh: the TV face is baked into its texture and
        // there are no bones to hang a screen on. The expression atlas therefore gets its own quad
        // over the front of the tube, sized from the head geometry itself (the art is authored
        // Z-up, so the head is the top of the model at the lowest Z).
        static void BuildFinalScreen(OmegaRig rig, GameObject inst)
        {
            var mf = inst.GetComponentInChildren<MeshFilter>(true);
            if (mf == null || mf.sharedMesh == null || rig.atlas == null) return;
            var vs = mf.sharedMesh.vertices;
            Bounds mb = mf.sharedMesh.bounds;
            // the TV box under the antenna: the top tenth to the top quarter of the model. Using a
            // taller band would catch the shoulders and the outstretched arms (they are far wider).
            float top = mb.min.z;
            float bandTop = top + mb.size.z * 0.10f, bandBottom = top + mb.size.z * 0.25f;
            float xMin = float.MaxValue, xMax = float.MinValue, yMax = float.MinValue, zMin = float.MaxValue, zMax = float.MinValue;
            foreach (var v in vs)
            {
                if (v.z < bandTop || v.z > bandBottom) continue;
                if (v.x < xMin) xMin = v.x;
                if (v.x > xMax) xMax = v.x;
                if (v.y > yMax) yMax = v.y;
                if (v.z < zMin) zMin = v.z;
                if (v.z > zMax) zMax = v.z;
            }
            if (xMax <= xMin || zMax <= zMin) return;
            var quad = new GameObject("Screen_Expression_Panel", typeof(MeshFilter), typeof(MeshRenderer));
            quad.GetComponent<MeshFilter>().sharedMesh = CurvedScreenMesh();
            quad.transform.SetParent(mf.transform, false);
            // the art faces mesh +Y, so the panel sits just proud of the tube face and looks out of it
            quad.transform.localPosition = new Vector3((xMin + xMax) * 0.5f, yMax + mb.size.y * 0.004f, (zMin + zMax) * 0.5f);
            quad.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            quad.transform.localScale = new Vector3((xMax - xMin) * 0.62f, (zMax - zMin) * 0.56f, 1f);
            var sh = Shader.Find("Universal Render Pipeline/Unlit");
            if (sh == null) sh = Shader.Find("Unlit/Texture");
            var m = new Material(sh);
            m.name = "Omega090_Expression_Screen";
            m.SetTexture("_BaseMap", rig.atlas);
            m.mainTexture = rig.atlas;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", Color.white);
            if (m.HasProperty("_Cull")) m.SetInt("_Cull", 0);   // a tube face reads from both sides
            var r = quad.GetComponent<Renderer>();
            r.sharedMaterial = m;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            rig.screenR = r;
            rig.screenM = m;
            rig.face = -1;      // make the first SetFace write the atlas window
            rig.SetFace(2);     // start on the relaxed smile; the animation takes over from there

            // The TV casing is repainted purple/black with magenta, red and cyan glitch blocks in the
            // texture itself; the tube face stays as it was, because the panel covers it.
            var headTex = Resources.Load<Texture2D>("Omega/Omega090_TVHead_BaseColor");
            if (headTex != null)
                foreach (var rend in inst.GetComponentsInChildren<Renderer>(true))
                {
                    if (rend == rig.screenR) continue;
                    var mat = rend.material;
                    // the glTF importer's shader graph names its slot "baseColorTexture", so match by name
                    foreach (var prop in mat.GetTexturePropertyNames())
                        if (prop.IndexOf("basemap", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                            prop.IndexOf("maintex", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                            prop.IndexOf("basecolor", System.StringComparison.OrdinalIgnoreCase) >= 0)
                            mat.SetTexture(prop, headTex);
                }
        }

        // ---------------------------------------------------------------- Omega 090's animated TV face
        // Every frame of Adhi's three 09'** sheets (expressions, faces, mouth animation), cut into one atlas
        // (Resources/Omega/omega090_face_atlas_anim.png, 17 x 20 cells, 339 faces) and played as flipbooks.
        public Texture2D faceAnim;
        public int FaceCell { get { return faCell; } }
        public Renderer ScreenRenderer { get { return screenR; } }
        public string FaceState { get { return faLast; } }
        const int FA_COLS = 17, FA_ROWS = 20;
        static int[] R(int a, int b) { var r = new int[b - a + 1]; for (int i = 0; i < r.Length; i++) r[i] = a + i; return r; }
        static int[] Cat(params int[][] p) { var l = new List<int>(); foreach (var x in p) l.AddRange(x); return l.ToArray(); }
        // updated 090 sheet: six faces per mood, plus extras (6 box eyes, 7 tilted, 14 teeth grin, 15 static)
        static readonly int[] FA_HAPPY = R(0, 5), FA_SAD = R(8, 13), FA_ANGRY = R(16, 21), FA_ANGRY_RED = { 21, 22, 23 },
            FA_SCARED = R(24, 29), FA_CONFUSED = R(32, 37), FA_SURPRISED = R(40, 47), FA_EXCITED = R(48, 53), FA_PLAYFUL = Cat(R(56, 61), new[] { 7 }),
            FA_NEUTRAL = Cat(R(64, 69), new[] { 6 }), FA_CREEPY = Cat(R(72, 77), new[] { 14 }), FA_GLITCH = Cat(R(80, 85), new[] { 15 }), FA_TRANSFORMED = R(88, 93),
            F_NORMAL = R(96, 111), F_CALM = R(112, 127), F_PLAYFUL = R(128, 143), F_EXCITED = R(144, 151), F_LAUGH = R(152, 159),
            F_CONFUSED = R(160, 167), F_WINK = R(168, 175), F_SCARED = R(176, 183), F_SHOCKED = R(184, 191), F_ANGRY = R(192, 199),
            F_SAD = R(200, 207), F_EVIL = R(208, 215), F_EVILGLITCH = R(216, 223), F_STATIC = R(224, 228),
            M_SLIDE = R(239, 248), M_CLOSE = R(249, 257), M_OPEN = R(258, 267), M_SMILE = R(268, 275),
            M_HORROR = Cat(R(276, 286), R(293, 303)), M_CLOSEUP = R(287, 292), M_TALK = R(304, 314), M_LAUGH = R(315, 321),
            M_GLITCH = R(322, 333), M_EXTRA = R(334, 338);
        readonly List<int> fq = new List<int>();
        readonly List<float> fd = new List<float>();
        float fqT, faBlinkT = 2.5f, faMoodT = 4f, faGlitchT = 9f;
        string faLast = "";
        int faCell = -1;

        void FaQ(int[] cells, float fps, bool pingpong = false, float holdLast = 0f, int times = 1)
        {
            for (int k = 0; k < times; k++)
            {
                for (int i = 0; i < cells.Length; i++) { fq.Add(cells[i]); fd.Add(1f / fps); }
                if (pingpong) for (int i = cells.Length - 2; i > 0; i--) { fq.Add(cells[i]); fd.Add(1f / fps); }
            }
            if (holdLast > 0f && fq.Count > 0) fd[fd.Count - 1] += holdLast;
        }
        void FaHold(int cell, float t) { fq.Add(cell); fd.Add(t); }
        int[] Rev(int[] a) { var r = (int[])a.Clone(); System.Array.Reverse(r); return r; }
        int Any(int[] a) { return a[Random.Range(0, a.Length)]; }

        void AnimateFaceAnim(float dt)
        {
            // what he is doing right now decides which film plays
            string st = scared ? "kill" : stunned ? "stunned" : asleep ? "sleep" : (red || mode == "chase") ? "hunt"
                      : talkT > 0f ? "talk" : friendly ? "display" : mode == "search" ? "search" : "idle";
            if (talkT > 0f) talkT -= dt;
            if (st != faLast)
            {
                // transitions are the good part: the slow grin-into-fangs when he spots you, and back again
                fq.Clear(); fd.Clear(); fqT = 0f;
                if (st == "hunt" && faLast != "kill") FaQ(M_HORROR, 24f, false, 0.25f);
                else if (faLast == "hunt" && st != "kill") FaQ(Rev(M_HORROR), 34f);
                else if (st == "kill") FaQ(M_CLOSEUP, 30f);
                else if (st == "stunned") FaQ(F_STATIC, 20f);
                faLast = st;
            }
            fqT -= dt;
            if (fqT > 0f) return;
            if (fq.Count == 0)
            {
                switch (st)
                {
                    case "kill":   // flickering horror: transformed, red-eyed, glitching close-ups
                        { float r = Random.value; if (r < 0.4f) FaQ(FA_TRANSFORMED, 22f); else if (r < 0.7f) FaQ(F_EVIL, 20f); else if (r < 0.85f) FaQ(M_CLOSEUP, 24f, true); else FaQ(F_EVILGLITCH, 26f); }
                        break;
                    case "stunned":
                        { float r = Random.value; FaQ(r < 0.35f ? FA_GLITCH : r < 0.55f ? FA_SCARED : r < 0.8f ? M_GLITCH : F_STATIC, 16f); }
                        break;
                    case "sleep":
                        FaQ(F_CALM, 3f, true);
                        break;
                    case "hunt":   // the evil grin, red eyes now and then, a glitch flicker
                        {
                            float r = Random.value;
                            if (r < 0.3f) FaQ(F_EVIL, 9f, true);
                            else if (r < 0.55f) FaQ(Cat(FA_ANGRY, FA_ANGRY_RED), 8f, true);
                            else if (r < 0.85f) FaQ(FA_TRANSFORMED, 10f, true);
                            else FaQ(F_EVILGLITCH, 18f);
                        }
                        break;
                    case "talk":
                        FaQ(M_TALK, 14f, true);
                        break;
                    case "display":
                        { float r = Random.value; if (r < 0.6f) FaQ(F_NORMAL, 5f, true, 1.5f); else if (r < 0.8f) { FaQ(M_SMILE, 14f, false, 1.2f); FaQ(Rev(M_SMILE), 14f); } else FaQ(F_WINK, 10f, false, 0.6f); }
                        break;
                    case "search":
                        { float r = Random.value; if (r < 0.35f) FaQ(F_CONFUSED, 7f, true, 0.4f); else if (r < 0.75f) FaQ(FA_CONFUSED, 7f, true, 0.5f); else if (r < 0.88f) FaQ(FA_CREEPY, 6f, true, 0.5f); else FaQ(F_SHOCKED, 12f, false, 0.4f); }
                        break;
                    default:   // idle / patrol: a calm face that breathes, blinks, and swings into moods
                        {
                            faMoodT -= 1f; faGlitchT -= 1f;
                            if (faGlitchT <= 0f) { faGlitchT = Random.Range(7f, 14f); var gl = new[] { M_GLITCH, FA_GLITCH, F_STATIC }; FaQ(gl[Random.Range(0, gl.Length)], 22f); break; }
                            if (faMoodT <= 0f)
                            {
                                faMoodT = Random.Range(3f, 7f);
                                float q = Random.value;
                                if (q < 0.22f) FaQ(FA_CREEPY, 4f, true, 1.2f);                                          // the unsettling stare
                                else if (q < 0.3f) FaQ(FA_PLAYFUL, 8f, true, 0.6f);
                                else if (q < 0.36f) FaQ(FA_EXCITED, 8f, true, 0.5f);
                                else if (q < 0.45f) { FaQ(M_SMILE, 12f, false, 1.4f); FaQ(Rev(M_SMILE), 12f); }        // a slow smile
                                else if (q < 0.57f) FaQ(F_PLAYFUL, 9f, true, 0.5f);
                                else if (q < 0.67f) FaQ(M_LAUGH, 12f, true, 0f, 2);
                                else if (q < 0.75f) FaQ(F_WINK, 10f, false, 0.6f);
                                else if (q < 0.85f) FaQ(FA_HAPPY, 8f, true, 0.6f);
                                else if (q < 0.93f) { FaQ(M_SLIDE, 16f); FaQ(M_CLOSE, 16f); }                           // mouth sweeps across the screen
                                else FaQ(Random.value < 0.5f ? F_SAD : FA_SAD, 5f, true, 0.8f);
                                break;
                            }
                            faBlinkT -= 1f;
                            if (faBlinkT <= 0f) { faBlinkT = Random.Range(2f, 5f); FaHold(114, 0.09f); FaHold(116, 0.07f); }
                            FaQ(Random.value < 0.5f ? F_NORMAL : FA_NEUTRAL, 6f, true, Random.Range(0.6f, 1.6f));
                        }
                        break;
                }
            }
            int c = fq[0]; float d = fd[0]; fq.RemoveAt(0); fd.RemoveAt(0);
            fqT = d;
            SetCell(c);
        }

        void SetCell(int c)
        {
            if (c == faCell || screenM == null) return;
            faCell = c;
            const float inset = 0.0015f;
            var tiling = new Vector2(1f / FA_COLS - inset * 2f, 1f / FA_ROWS - inset * 2f);
            var off = new Vector2((c % FA_COLS) / (float)FA_COLS + inset, 1f - (c / FA_COLS + 1) / (float)FA_ROWS + inset);
            screenM.SetTexture("_BaseMap", faceAnim);
            screenM.SetTexture("_EmissionMap", faceAnim);
            screenM.SetTextureScale("_BaseMap", tiling); screenM.SetTextureOffset("_BaseMap", off);
            screenM.SetTextureScale("_EmissionMap", tiling); screenM.SetTextureOffset("_EmissionMap", off);
        }

        // The re-rigged FINAL 090 carries a "ScreenAnchor_a<aspect>" marker on its head bone, at the front of the TV.
        // The face panel hangs there, so it turns and bobs with his head.
        // a 1x1 panel facing -Z like Unity's Quad, its edges curved back by 1 unit (scaled by localScale.z)
        static Mesh curvedScreen;
        static Mesh CurvedScreenMesh()
        {
            if (curvedScreen != null) return curvedScreen;
            const int nx = 16, ny = 12;
            var v = new Vector3[(nx + 1) * (ny + 1)]; var uv = new Vector2[v.Length]; var tri = new int[nx * ny * 6];
            for (int j = 0, k = 0; j <= ny; j++)
                for (int i = 0; i <= nx; i++, k++)
                {
                    float u = i / (float)nx, w = j / (float)ny, x = u * 2f - 1f, y = w * 2f - 1f;
                    v[k] = new Vector3(u - 0.5f, w - 0.5f, 0.5f * (x * x + y * y));
                    uv[k] = new Vector2(u, w);
                }
            for (int j = 0, t = 0; j < ny; j++)
                for (int i = 0; i < nx; i++)
                {
                    int a = j * (nx + 1) + i;
                    tri[t++] = a; tri[t++] = a + nx + 1; tri[t++] = a + 1;
                    tri[t++] = a + 1; tri[t++] = a + nx + 1; tri[t++] = a + nx + 2;
                }
            curvedScreen = new Mesh { name = "CurvedScreen", vertices = v, uv = uv, triangles = tri };
            curvedScreen.RecalculateNormals(); curvedScreen.RecalculateBounds();
            return curvedScreen;
        }

        static void BuildAnchorScreen(OmegaRig rig, GameObject inst, Transform root, float worldHeight)
        {
            // The authored TV glass is recessed behind the front bezel; only its lower band
            // clears the casing, which cuts the expression off at the mouth. When the model
            // carries a front ScreenAnchor, hang the face there and keep the glass hidden.
            Transform anchor = null;
            foreach (var t in inst.GetComponentsInChildren<Transform>(true)) if (t.name.StartsWith("ScreenAnchor")) { anchor = t; break; }
            foreach (var sr in inst.GetComponentsInChildren<Renderer>(true))
            {
                if (!sr.name.StartsWith("Screen_TV")) continue;
                if (anchor == null)
                {
                    // no front anchor: keep the authored glass path intact
                    var lit = Shader.Find("Universal Render Pipeline/Lit");
                    var gm = new Material(lit != null ? lit : Shader.Find("Standard")) { name = "Omega090_TV_Glass" };
                    var ft = rig.faceAnim != null ? rig.faceAnim : rig.atlas;
                    gm.SetTexture("_BaseMap", ft); gm.mainTexture = ft;
                    gm.SetColor("_BaseColor", new Color(0.18f, 0.18f, 0.2f));   // dark glass where the face isn't lit
                    gm.SetFloat("_Smoothness", 0.88f); gm.SetFloat("_Glossiness", 0.88f); gm.SetFloat("_Metallic", 0f);
                    gm.EnableKeyword("_EMISSION");
                    gm.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                    gm.SetTexture("_EmissionMap", ft); gm.SetColor("_EmissionColor", Color.white * 1.35f);
                    if (gm.HasProperty("_Cull")) gm.SetFloat("_Cull", 0f);
                    sr.sharedMaterials = new[] { gm };
                    sr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    rig.screenR = sr; rig.screenM = gm; rig.face = -1;
                    Debug.Log("RIG omega screen: the face plays on the TV glass itself (" + sr.name + ")");
                    return;
                }
                var glassName = sr.name;
                sr.name = "TV_Glass_Hidden";
                sr.enabled = false;
                Debug.Log("RIG omega screen: hiding recessed " + glassName + "; using the front anchor panel");
            }
            if (anchor == null) { Debug.LogWarning("RIG omega: no ScreenAnchor on the rigged model"); return; }
            // exported free-standing at the TV's front (bone-parented markers don't survive FBX); the model is still in
            // its bind pose here, so hang it on the head bone now and it will turn with his head from then on
            if (rig.head != null) anchor.SetParent(rig.head, true);
            // the marker's name carries the screen's shape: _a<width/height> and _w<width as a fraction of his height>
            // (an FBX empty's scale doesn't survive the trip from Blender reliably, so the size is never read from it)
            float aspect = 1.6f, wFrac = 0.15f;
            foreach (var part in anchor.name.Split('_'))
            {
                if (part.Length > 1 && part[0] == 'a') float.TryParse(part.Substring(1), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out aspect);
                if (part.Length > 1 && part[0] == 'w') float.TryParse(part.Substring(1), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out wFrac);
            }
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = "Screen_Expression_Panel";
            Object.Destroy(quad.GetComponent<Collider>());
            quad.transform.SetParent(anchor, false);
            float wWorld = wFrac * worldHeight;
            quad.transform.rotation = Quaternion.LookRotation(-root.forward, root.up);
            var ps = anchor.lossyScale;
            // world size wanted / the anchor's own world scale (whatever the FBX import gave it)
            quad.transform.localScale = Vector3.one;
            var q = quad.transform.lossyScale;
            quad.transform.localScale = new Vector3(wWorld / Mathf.Max(1e-5f, Mathf.Abs(q.x)), wWorld / aspect / Mathf.Max(1e-5f, Mathf.Abs(q.y)), 1f);
            Debug.Log("RIG omega screen: " + anchor.name + " width " + wWorld.ToString("0.00") + " m  anchor(local to root)=" + root.InverseTransformPoint(anchor.position).ToString("F2") + " height=" + worldHeight.ToString("0.00") + " headBone=" + (rig.head != null ? root.InverseTransformPoint(rig.head.position).ToString("F2") : "none"));
            quad.transform.position = anchor.position + root.forward * 0.004f * wWorld;
            // the TV glass bows out ~4 mm (model scale) at its middle: bend the panel the same way so its edges sit on the glass
            var qs = quad.transform.localScale; float bow = 0.006f / 1.054f * worldHeight;
            quad.transform.localScale = new Vector3(qs.x, qs.y, bow / Mathf.Max(1e-5f, Mathf.Abs(q.z)));
            var sh = Shader.Find("Universal Render Pipeline/Lit");
            if (sh == null) sh = Shader.Find("Standard");
            if (sh == null) sh = Shader.Find("Unlit/Texture");
            var m = new Material(sh);
            m.name = "Omega090_Expression_Screen";
            var tex = rig.faceAnim != null ? rig.faceAnim : rig.atlas;
            m.SetTexture("_BaseMap", tex); m.mainTexture = tex;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", Color.white);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0f);
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", 0f);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0f);
            if (m.HasProperty("_Cull")) m.SetInt("_Cull", 0);
            if (m.HasProperty("_EmissionMap")) m.SetTexture("_EmissionMap", tex);
            if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", Color.white * 1.35f);
            m.EnableKeyword("_EMISSION");
            var r = quad.GetComponent<Renderer>();
            r.sharedMaterial = m;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            rig.screenR = r; rig.screenM = m;
            rig.face = -1;
        }

        void SetFace(int f)
        {
            if (f == face) return;
            face = f;
            const float inset = 0.002f;
            bool omegaGrid = atlas != null && atlas.name == "omega_face_expression_grid";
            bool useScareAtlas = omegaGrid && scared && f >= 64 && scareAtlas != null;
            Texture2D activeAtlas = useScareAtlas ? scareAtlas : atlas;
            if (useScareAtlas) f = (f - 64) % 4;
            else if (omegaGrid) f = MapOmegaGridFace(f);
            int COLS = omegaGrid ? 4 : 8, ROWS = useScareAtlas ? 1 : omegaGrid ? 4 : 9;
            var tiling = new Vector2(1f / COLS - inset * 2f, 1f / ROWS - inset * 2f);
            var off = new Vector2((f % COLS) / (float)COLS + inset, 1f - (f / COLS + 1) / (float)ROWS + inset);
            screenM.SetTexture("_BaseMap", activeAtlas);
            screenM.SetTexture("_EmissionMap", activeAtlas);
            screenM.SetTextureScale("_BaseMap", tiling);
            screenM.SetTextureOffset("_BaseMap", off);
            screenM.SetTextureScale("_EmissionMap", tiling);
            screenM.SetTextureOffset("_EmissionMap", off);
        }

        static int MapOmegaGridFace(int f)
        {
            if (f >= 64) return (f & 1) == 0 ? 14 : 15; // corrupted grin / open fanged mouth
            if (f >= 46 && f <= 63) return (f & 1) == 0 ? 2 : 3; // eye direction and glance variations
            if (f >= 16 && f <= 19) return (f & 1) == 0 ? 14 : 15;
            switch (f)
            {
                case 6: case 31: return 6;      // talking / open smile
                case 7: case 43: return 3;      // wink / playful glance
                case 8: case 29: case 30: return 4; // happy
                case 10: case 34: return 8;     // sad
                case 11: case 35: case 41: case 42: return 9; // crying
                case 12: case 13: case 26: case 27: return 11; // angry
                case 15: case 20: case 21: case 22: case 28: case 38: return 12; // startled / glitch
                case 17: case 19: case 36: return 15; // sharp-toothed scare
                case 32: return 5;              // laughing
                case 33: case 39: case 40: return 10; // uncertain
                case 37: return 1;              // blink
                default: return 2;              // relaxed smile
            }
        }

        System.Collections.IEnumerator FitModelAfterPose()
        {
            yield return new WaitForEndOfFrame();
            yield return new WaitForEndOfFrame();
            if (meshT == null) yield break;

            // Build() sets the authored height from the imported bind-pose bounds. Do not
            // rescale from animated renderer bounds here: a first-frame pose can stretch
            // hats, clothing, and skin bounds, which used to shrink or distort the whole MX.
            float low = LowestFoot();
            if (low == float.MaxValue) low = MeasureBounds(meshT.gameObject).min.y;
            if (low != float.MaxValue)
                meshT.position += Vector3.up * (transform.position.y + footY - low);
            meshHome = meshT.localPosition;
        }

        void LateUpdate()
        {

            ApplyExpression();   // act with the whole body first; head/jaw/recoil layer on top below
            // looks around when searching for you
            float target = mode == "search" ? Mathf.Sin(Time.time * 2f) * (isOmega ? 30f : 50f) : 0f;   // 090's TV head has cables down his chest: smaller turns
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
            // Reach with the arm or arms assigned by this MX kill beat.
            reachW = Mathf.MoveTowards(reachW, reaching && !posed ? 1f : 0f, Time.deltaTime * 4f);
            reachLeftW = Mathf.MoveTowards(reachLeftW, reachingLeft && !posed ? 1f : 0f, Time.deltaTime * 4f);
            if (anim != null && anim.isHuman && anim.enabled)
            {
                float grab = 0.96f + 0.04f * Mathf.Sin(Time.time * 9f);
                if (reachW > 0.01f) AimArm(HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand, reachTarget, reachW * grab);
                if (reachLeftW > 0.01f) AimArm(HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand, reachTargetLeft, reachLeftW * grab);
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
            // Apply the inactive pose after Unity's Animator/PlayableGraph evaluation. Applying it in
            // Update lets the newly imported rig's bind-pose animation overwrite it later that frame.
            if (posed && hasRest && !posedWithIdle) FriendlyPose();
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
        // The head and neck follow the player with a damped spring.
        public float headSmooth = 0.3f;
        float lookYawV, lookPitchV, snapT; bool snapDone;
        float lookW, lookYaw, lookPitch;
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
                    yaw = Mathf.Clamp(y, isOmega ? -30f : -50f, isOmega ? 30f : 50f);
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
            float ty = lookYaw * lookW, tp = lookPitch * lookW;
            if (Mathf.Abs(ty) + Mathf.Abs(tp) < 0.05f) return;
            var q = Quaternion.AngleAxis(ty, transform.up) * Quaternion.AngleAxis(tp, transform.right);
            if (neckB != null && neckB != head) neckB.rotation = Quaternion.Slerp(Quaternion.identity, q, 0.4f) * neckB.rotation;
            head.rotation = Quaternion.Slerp(Quaternion.identity, q, neckB != null ? 0.6f : 1f) * head.rotation;
        }

        void AimArm(HumanBodyBones upperBone, HumanBodyBones lowerBone, HumanBodyBones handBone, Vector3 target, float weight)
        {
            var upper = anim.GetBoneTransform(upperBone);
            var lower = anim.GetBoneTransform(lowerBone);
            var hand = anim.GetBoneTransform(handBone);
            if (upper == null || lower == null || hand == null) return;

            Vector3 shoulder = upper.position;
            Vector3 elbow = lower.position;
            Vector3 wrist = hand.position;
            float upperLength = Vector3.Distance(shoulder, elbow);
            float lowerLength = Vector3.Distance(elbow, wrist);
            Vector3 toTarget = target - shoulder;
            float rawDistance = toTarget.magnitude;
            if (upperLength < 0.001f || lowerLength < 0.001f || rawDistance < 0.001f) return;

            Vector3 direction = toTarget / rawDistance;
            float distance = Mathf.Clamp(rawDistance, Mathf.Abs(upperLength - lowerLength) + 0.005f, upperLength + lowerLength - 0.005f);
            Vector3 bend = elbow - shoulder;
            bend = Vector3.ProjectOnPlane(bend, direction);
            if (bend.sqrMagnitude < 0.0001f) bend = Vector3.ProjectOnPlane(transform.right, direction);
            if (bend.sqrMagnitude < 0.0001f) bend = Vector3.ProjectOnPlane(transform.up, direction);
            bend.Normalize();

            float along = (upperLength * upperLength - lowerLength * lowerLength + distance * distance) / (2f * distance);
            float height = Mathf.Sqrt(Mathf.Max(0f, upperLength * upperLength - along * along));
            Vector3 desiredElbow = shoulder + direction * along + bend * height;
            Vector3 upperFrom = lower.position - upper.position;
            Vector3 upperTo = desiredElbow - shoulder;
            if (upperFrom.sqrMagnitude > 0.0001f && upperTo.sqrMagnitude > 0.0001f)
                upper.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(upperFrom, upperTo), Mathf.Clamp01(weight)) * upper.rotation;

            Vector3 lowerFrom = hand.position - lower.position;
            Vector3 lowerTo = target - lower.position;
            if (lowerFrom.sqrMagnitude > 0.0001f && lowerTo.sqrMagnitude > 0.0001f)
                lower.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(lowerFrom, lowerTo), Mathf.Clamp01(weight)) * lower.rotation;
        }
    }

    // Imported humanoid FBXs can evaluate their bind pose once on the first frame even
    // after their Animator is disabled. Re-apply the statue pose after that evaluation.
    public sealed class MXInactivePoseSettle : MonoBehaviour
    {
        public string kind = "";
        Animator animator;
        int frames = 3;
        bool applied;

        void Awake() { animator = GetComponent<Animator>(); }

        void LateUpdate()
        {
            if (!applied && animator != null) { OmegaRig.SetInactivePose(animator, kind); applied = true; }
            if (--frames <= 0) Destroy(this);
        }
    }
}
