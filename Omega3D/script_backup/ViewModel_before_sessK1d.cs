// MX Mortem - the technician's first-person arms and the 3-module utility pack (SESSION G).
// The arms are the rigged Technician_FPArms model, rendered by their own overlay camera on the
// "ViewModel" layer so they never clip into a wall. The selected module is mounted on the right
// hand; 1/2/3 swap it with a 0.35 s drop-and-rise, and only the selected tool works.
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace MXMortem
{
    [DefaultExecutionOrder(9995)]
    public class ViewModel : MonoBehaviour
    {
        public const int LAYER = 8;                  // "ViewModel": only the overlay camera sees it
        public enum Tool { Magnet = 1, Grapple = 2, Laser = 3 }
        public static ViewModel I;

        public Tool tool = Tool.Magnet;
        public float SwapT { get { return swapT; } }
        public Transform Root { get { return root; } }
        public Transform HandMount { get { return mount; } }

        Player player;
        Camera ovCam;
        Light armLight;
        Transform root, mount, handR, handL;
        GameObject armsGo;
        bool bodyArms;          // the technician's own arms are the first-person arms
        readonly GameObject[] mods = new GameObject[4];
        Transform palm, lens, muzzleT;
        Renderer palmGlow, lensGlow;
        Light lensLight;
        LineRenderer arc;
        readonly Renderer[] cells = new Renderer[4];
        Transform hook;                              // the grapple hook head, world space
        GameObject hookGo;
        LineRenderer cable;

        Vector3 rootHome = new Vector3(0f, 0.045f, 0.235f);   // hands in the bottom corners, crosshair clear
        float swayT, bobT, swapT = -1f, applyAt;
        Tool pending;
        bool showArms = true;
        float hookT = -1f, demoT, reach;
        Vector3 hookTarget;

        // ------------------------------------------------------------------ create
        public static ViewModel Create(Transform camT, Player p)
        {
            var go = new GameObject("ViewModel");
            go.transform.SetParent(camT, false);
            go.layer = LAYER;
            var vm = go.AddComponent<ViewModel>();
            vm.player = p;
            vm.Build(go.transform, camT);
            I = vm;
            return vm;
        }

        public static bool Sel(Tool t) { return I == null || I.tool == t; }

        public static string Name(Tool t)
        {
            return t == Tool.Magnet ? "MAGNETIC HAND" : t == Tool.Grapple ? "GRAPPLE HOOK" : "LASER CUTTER";
        }

        // short number hint for prompts: the text unchanged when that tool is already in hand
        public static string Need(Tool t, string s)
        {
            return Sel(t) ? s : "Press " + (int)t + " - " + s;
        }

        // an objective that names a tool also says which number fits it
        public static string Hint(string s)
        {
            if (I == null || string.IsNullOrEmpty(s)) return s;
            string t = s.ToLowerInvariant();
            Tool want;
            if (t.Contains("hook") || t.Contains("grapple") || t.Contains("swing")) want = Tool.Grapple;
            else if (t.Contains("laser") || t.Contains("stun")) want = Tool.Laser;
            else if (t.Contains("magnet") || t.Contains("socket") || t.Contains("charge") || t.Contains("crate") || t.Contains("panel")) want = Tool.Magnet;
            else return s;
            return Sel(want) ? s : s + "   [press " + (int)want + "]";
        }

        void Build(Transform parent, Transform camT)
        {
            // the arm mesh is drawn only by the overlay camera; the world camera skips this layer
            if (player.cam != null) player.cam.cullingMask &= ~(1 << LAYER);
            var camGo = new GameObject("VMCamera");
            camGo.transform.SetParent(camT, false);
            ovCam = camGo.AddComponent<Camera>();
            ovCam.cullingMask = 1 << LAYER;
            ovCam.clearFlags = CameraClearFlags.Depth;
            ovCam.nearClipPlane = 0.01f;
            ovCam.farClipPlane = 4f;
            ovCam.fieldOfView = player.cam != null ? player.cam.fieldOfView : 72f;
            ovCam.allowHDR = false;
            ovCam.allowMSAA = false;
            var od = ovCam.GetUniversalAdditionalCameraData();
            od.renderType = CameraRenderType.Overlay;
            od.renderPostProcessing = false;
            od.antialiasing = AntialiasingMode.None;
            if (player.cam != null)
            {
                var bd = player.cam.GetUniversalAdditionalCameraData();
                bd.cameraStack.Add(ovCam);
            }

            root = new GameObject("VM_Root").transform;
            root.SetParent(parent, false);
            root.localPosition = rootHome;
            root.localRotation = Quaternion.identity;

            // one body: when the technician's body is in the scene its own arms are the arms on screen,
            // so there is no second pair floating in front of the chest
            // SESSION K1c: the arms now come from the overlay pair so they turn with the camera on
            // every pitch; the body's own arm bones are hidden from the upper arm down
            bodyArms = false;
            armsGo = new GameObject("VM_Arms");
            armsGo.transform.SetParent(root, false);
            if (!bodyArms)
            {
                var prefab = Resources.Load<GameObject>("Technician/Technician_FPArms");
                if (prefab != null) BuildArms(prefab);
                else BuildFallbackArms();
                MX.SetLayer(armsGo, LAYER);
                foreach (var t in armsGo.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = LAYER;
            }

            // a small warm light on the arms only, so they read in a dark room
            var lg = new GameObject("VM_Light");
            lg.transform.SetParent(root, false);
            lg.transform.localPosition = new Vector3(0.08f, 0.34f, 0.25f);
            armLight = lg.AddComponent<Light>();
            armLight.type = LightType.Point;
            armLight.range = 1.0f;
            armLight.intensity = 0.18f;
            armLight.color = new Color(1f, 0.95f, 0.88f);
            armLight.shadows = LightShadows.None;
            armLight.cullingMask = 1 << LAYER;

            BuildModules();
            BuildHook();
            foreach (var t in root.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = LAYER;
            ApplyTool();      // the module that is in hand from the start
        }

        void BuildArms(GameObject prefab)
        {
            var go = Instantiate(prefab, armsGo.transform, false);
            go.name = "FPArms";
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one;
            var mat = TechMat("Technician/tex/tech_base", 0.30f);
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                if (mat != null) r.sharedMaterial = mat;
            foreach (var t in go.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "Hand_R") handR = t;
                else if (t.name == "Hand_L") handL = t;
            }
            if (handR == null) handR = FindDeep(go.transform, "hand_r") ?? FindDeep(go.transform, "RightHand");
            // the FBX comes out mirrored: take whichever hand is on the viewer's right
            if (handR != null && handL != null && handR.position.x < handL.position.x) { var t = handR; handR = handL; handL = t; }
            // the flashlight would blow the arms out - they get their own small light
            if (player.flash != null) player.flash.cullingMask &= ~(1 << LAYER);
            if (player.spill != null) player.spill.cullingMask &= ~(1 << LAYER);
        }

        // the hand point in the arms' own space, used when the FBX brings no bones
        Vector3 HandFromBounds(Transform arms)
        {
            var b = new Bounds(); bool first = true;
            foreach (var r in arms.GetComponentsInChildren<Renderer>())
            { if (first) { b = r.bounds; first = false; } else b.Encapsulate(r.bounds); }
            Vector3 c = arms.InverseTransformPoint(b.center);
            Vector3 e = b.extents / Mathf.Max(0.0001f, arms.lossyScale.x);
            return new Vector3(c.x + e.x * 0.40f, c.y - e.y * 0.55f, c.z + e.z * 0.72f);
        }

        static Transform FindDeep(Transform t, string name)
        {
            foreach (var c in t.GetComponentsInChildren<Transform>(true))
                if (c.name.ToLowerInvariant().Replace(" ", "").Contains(name)) return c;
            return null;
        }

        void BuildFallbackArms()
        {
            // if the FBX is missing the game still plays: two blocky forearms
            var m = MX.Mat(new Color(0.32f, 0.30f, 0.28f), 0.35f);
            var a = MX.Prim(PrimitiveType.Cube, armsGo.transform, new Vector3(0.13f, -0.24f, 0.24f), new Vector3(0.09f, 0.09f, 0.40f), m);
            a.transform.localRotation = Quaternion.Euler(-18f, 6f, 0f);
            var b = MX.Prim(PrimitiveType.Cube, armsGo.transform, new Vector3(-0.13f, -0.24f, 0.24f), new Vector3(0.09f, 0.09f, 0.40f), m);
            b.transform.localRotation = Quaternion.Euler(-18f, -6f, 0f);
            handR = a.transform;
        }

        void BuildModules()
        {
            mount = new GameObject("VM_Mount").transform;
            if (bodyArms)
            {
                // the mount is flown to the body's real hand every frame; it stays on the overlay layer
                mount.SetParent(root, false);
            }
            else if (handR != null)
            {
                mount.SetParent(handR, false);
                // the pack's own cuff is its origin: sit that on the forearm so its hand reaches the real hand
                mount.position = handR.position - root.forward * 0.15f + root.up * 0.01f;
            }
            else
            {
                mount.SetParent(armsGo.transform, false);
                mount.localPosition = HandFromBounds(armsGo.transform);
            }
            // keep the module pointing where the arms point, whatever the hand bone's own axes are
            mount.rotation = root.rotation;
            muzzleT = new GameObject("VM_Muzzle").transform;
            muzzleT.SetParent(mount, false);
            muzzleT.localPosition = new Vector3(0f, 0.03f, 0.26f);

            mods[1] = AddModule("Tool_Magnet");
            mods[2] = AddModule("Tool_Grapple");
            mods[3] = AddModule("Tool_Laser");

            // magnet palm: a soft blue glow with little arcs while it is working
            palm = new GameObject("Palm").transform;
            palm.SetParent(mods[1].transform, false);
            palm.localPosition = new Vector3(0f, 0f, 0.245f);
            palmGlow = MX.Prim(PrimitiveType.Sphere, palm, Vector3.zero, Vector3.one * 0.045f,
                               MX.Mat(new Color(0.35f, 0.75f, 1f), 0.5f, 1.3f)).GetComponent<Renderer>();
            palmGlow.enabled = false;
            var arcGo = new GameObject("Arc");
            arcGo.transform.SetParent(palm, false);
            arc = arcGo.AddComponent<LineRenderer>();
            arc.positionCount = 9;
            arc.startWidth = 0.012f; arc.endWidth = 0.005f;
            arc.material = MX.Mat(new Color(0.55f, 0.85f, 1f), 0.5f, 5f);
            arc.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            arc.enabled = false;

            // laser: red lens + the 4-cell battery meter on the module's side
            lens = new GameObject("Lens").transform;
            lens.SetParent(mods[3].transform, false);
            lens.localPosition = new Vector3(0f, 0.035f, 0.235f);
            lensGlow = MX.Prim(PrimitiveType.Sphere, lens, Vector3.zero, Vector3.one * 0.035f,
                               MX.Mat(new Color(1f, 0.18f, 0.12f), 0.5f, 5f)).GetComponent<Renderer>();
            var lgo = new GameObject("LensLight");
            lgo.transform.SetParent(lens, false);
            lensLight = lgo.AddComponent<Light>();
            lensLight.type = LightType.Point; lensLight.range = 0.5f; lensLight.intensity = 1.4f;
            lensLight.color = new Color(1f, 0.25f, 0.15f); lensLight.shadows = LightShadows.None;
            lensLight.cullingMask = 1 << LAYER;
            for (int i = 0; i < 4; i++)
            {
                var c = MX.Prim(PrimitiveType.Cube, mods[3].transform, new Vector3(0.071f, 0.02f, 0.05f + i * 0.055f),
                                new Vector3(0.012f, 0.012f, 0.032f), MX.Mat(new Color(1f, 0.25f, 0.15f), 0.5f, 3f));
                cells[i] = c.GetComponent<Renderer>();
            }
        }

        GameObject AddModule(string res)
        {
            var go = new GameObject(res);
            go.transform.SetParent(mount, false);
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one;
            var prefab = Resources.Load<GameObject>("Technician/" + res);
            if (prefab != null)
            {
                var m = Instantiate(prefab, go.transform, false);
                m.transform.localPosition = Vector3.zero;
                m.transform.localRotation = Quaternion.identity;
                // authored at true metre size: the wrist cuff already sits at the mount
                AimModule(m);             // point the working end forward, whatever axes the FBX used
                var mat = TechMat("Technician/tex/tool_base", 0.35f);
                foreach (var r in m.GetComponentsInChildren<Renderer>(true))
                    if (mat != null) r.sharedMaterial = mat;
            }
            else
            {
                MX.Prim(PrimitiveType.Cube, go.transform, new Vector3(0, 0, 0.15f), new Vector3(0.08f, 0.06f, 0.30f),
                        MX.Mat(new Color(0.3f, 0.3f, 0.32f), 0.4f));
            }
            go.SetActive(false);
            return go;
        }

        // the module's pivot is its wrist cuff, so the bounds centre lies toward the working end:
        // turn that direction onto the mount's forward axis
        static void AimModule(GameObject m)
        {
            // bounds of every mesh expressed in the module's own space
            var b = new Bounds(); bool first = true;
            foreach (var mf in m.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.sharedMesh == null) continue;
                var lb = mf.sharedMesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    var c = lb.center + new Vector3((i & 1) == 0 ? -lb.extents.x : lb.extents.x,
                                                    (i & 2) == 0 ? -lb.extents.y : lb.extents.y,
                                                    (i & 4) == 0 ? -lb.extents.z : lb.extents.z);
                    Vector3 p = m.transform.InverseTransformPoint(mf.transform.TransformPoint(c));
                    if (first) { b = new Bounds(p, Vector3.zero); first = false; } else b.Encapsulate(p);
                }
            }
            if (first) return;
            Vector3 s = b.size;
            int ax = s.x > s.y ? (s.x > s.z ? 0 : 2) : (s.y > s.z ? 1 : 2);
            Vector3 axis = Vector3.zero; axis[ax] = 1f;
            if (b.center[ax] < 0f) axis = -axis;      // the working end is the side the mass sits on
            m.transform.localRotation = Quaternion.FromToRotation(axis, Vector3.forward);
        }

        static Material TechMat(string res, float smooth)
        {
            var tex = Resources.Load<Texture2D>(res);
            var sh = Shader.Find("Universal Render Pipeline/Lit");
            if (sh == null) sh = Shader.Find("Standard");
            var m = new Material(sh);
            if (tex != null)
            {
                m.SetTexture("_BaseMap", tex);
                m.SetTexture("_MainTex", tex);
            }
            m.SetColor("_BaseColor", tex != null ? Color.white : new Color(0.55f, 0.53f, 0.5f));
            m.SetFloat("_Smoothness", smooth);
            m.SetFloat("_Metallic", 0.15f);
            return m;
        }

        void BuildHook()
        {
            // the hook head that flies along the cable: three little claws on a shaft
            hookGo = new GameObject("VM_Hook");
            hookGo.transform.SetParent(Game.I != null ? Game.I.transform : null, false);
            var m = MX.Mat(new Color(0.22f, 0.22f, 0.24f), 0.45f, 0f, 0.6f);
            MX.Prim(PrimitiveType.Cylinder, hookGo.transform, Vector3.zero, new Vector3(0.035f, 0.06f, 0.035f), m);
            for (int i = 0; i < 3; i++)
            {
                var c = MX.Prim(PrimitiveType.Cube, hookGo.transform, new Vector3(0f, 0.05f, 0f), new Vector3(0.022f, 0.022f, 0.11f), m);
                c.transform.localRotation = Quaternion.Euler(35f, i * 120f, 0f);
                c.transform.localPosition = Quaternion.Euler(0f, i * 120f, 0f) * new Vector3(0f, 0.045f, 0.04f);
            }
            hook = hookGo.transform;
            // the cable itself, drawn while a demo shot needs it (a real grapple uses the player's rope)
            var cableGo = new GameObject("VM_Cable");
            cableGo.transform.SetParent(Game.I != null ? Game.I.transform : null, false);
            cable = cableGo.AddComponent<LineRenderer>();
            cable.positionCount = 2;
            cable.startWidth = 0.035f; cable.endWidth = 0.035f;
            cable.material = MX.Mat(new Color(0.2f, 0.2f, 0.22f), 0.35f);
            cable.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            cable.enabled = false;
            hookGo.SetActive(false);
        }

        // ------------------------------------------------------------------ per frame
        // called from Player.Tick before the tools are read, so a key press takes effect this frame
        public void PreTick(float dt, bool control)
        {
            if (player == null) return;
            bool canSwitch = control && !player.hidden && (Game.I == null || Game.I.ui == "");
            if (canSwitch)
            {
                if (Inp.Down(K.N1)) Select(Tool.Magnet);
                if (Inp.Down(K.N2)) Select(Tool.Grapple);
                if (Inp.Down(K.N3)) Select(Tool.Laser);
            }
            TickSwap(dt);
            TickPose(dt);
        }

        public void Select(Tool t)
        {
            if (t == tool || swapT >= 0f) return;
            pending = t;
            swapT = 0f;
            Sfx.Play("buzz", 0.16f, 2.4f);
        }

        // sets the tool straight away, no animation (the playtest and the tour use this)
        public void SelectNow(Tool t)
        {
            swapT = -1f;
            tool = t;
            ApplyTool();
        }

        void TickSwap(float dt)
        {
            if (swapT < 0f) return;
            swapT += dt;
            if (tool != pending && swapT >= 0.16f) { tool = pending; ApplyTool(); }
            if (swapT >= 0.35f) swapT = -1f;
        }

        void ApplyTool()
        {
            for (int i = 1; i <= 3; i++)
                if (mods[i] != null) mods[i].SetActive(i == (int)tool);
        }

        void TickPose(float dt)
        {
            if (root == null) return;
            float speed = player.cc != null ? new Vector2(player.cc.velocity.x, player.cc.velocity.z).magnitude : 0f;
            float move = Mathf.Clamp01(speed / 3.6f);
            swayT += dt;
            bobT += dt * (player.sprinting ? 11f : 8.2f) * Mathf.Max(0.25f, move);
            // idle sway, walk bob, sprint pose, crouch lower
            Vector3 pos = rootHome;
            pos.x += Mathf.Sin(swayT * 0.9f) * 0.006f;
            pos.y += Mathf.Sin(swayT * 1.35f) * 0.005f;
            pos.y += Mathf.Sin(bobT) * 0.010f * move;
            pos.x += Mathf.Cos(bobT * 0.5f) * 0.012f * move;
            Quaternion rot = Quaternion.Euler(Mathf.Sin(swayT * 0.7f) * 0.8f, Mathf.Sin(swayT * 0.55f) * 1.2f, Mathf.Sin(swayT * 0.8f) * 0.9f);
            if (player.sprinting) { pos.y += 0.03f; pos.z += 0.02f; rot *= Quaternion.Euler(-9f, 0f, 4f); }
            if (player.sneaking) { pos.y -= 0.055f; rot *= Quaternion.Euler(6f, 0f, 0f); }
            if (player.emoteK > 0f) { pos.y += 0.035f * player.emoteK; rot *= Quaternion.Euler(-10f * player.emoteK, 0f, 0f); }
            // reach forward: holding the magnet on a target (or E) pushes both hands out in front
            bool reaching = player.magnet || Inp.Held(K.E);
            reach = Mathf.MoveTowards(reach, reaching ? 1f : 0f, dt * 5f);
            if (reach > 0.001f)
            {
                pos.z += 0.085f * reach;
                pos.y += 0.030f * reach;
                rot *= Quaternion.Euler(-7f * reach, 0f, 0f);
            }
            // the swap: the arm drops out of view, the module changes, the arm comes back
            if (swapT >= 0f)
            {
                float k = swapT < 0.16f ? swapT / 0.16f : 1f - Mathf.Clamp01((swapT - 0.16f) / 0.19f);
                pos.y -= 0.16f * Mathf.SmoothStep(0f, 1f, k);
                pos.z -= 0.10f * k;
                rot *= Quaternion.Euler(48f * k, 0f, -20f * k);
            }
            root.localPosition = pos;
            root.localRotation = rot;
            if (bodyArms && PlayerBody.I != null)
            {
                float drop = 0f;
                if (swapT >= 0f)
                    drop = swapT < 0.16f ? Mathf.Clamp01(swapT / 0.16f) : 1f - Mathf.Clamp01((swapT - 0.16f) / 0.19f);
                PlayerBody.I.ArmPose(drop, swayT, bobT, move, player.sprinting, player.sneaking, player.emoteK);
            }
        }

        static readonly Camera[] camBuf = new Camera[48];
        float sweepT;

        // layer "ViewModel" belongs to the overlay camera alone: no other camera in the game,
        // including the security feed, the tour or any camera made later, may render it
        void SweepCameras()
        {
            if (Time.unscaledTime < sweepT) return;
            sweepT = Time.unscaledTime + 0.2f;
            int n = Camera.GetAllCameras(camBuf);
            for (int i = 0; i < n && i < camBuf.Length; i++)
            {
                var c = camBuf[i];
                if (c == null || c == ovCam) continue;
                if ((c.cullingMask & (1 << LAYER)) != 0) c.cullingMask &= ~(1 << LAYER);
            }
        }

        void LateUpdate()
        {
            SweepCameras();
            if (player == null) return;
            bool on = showArms && !player.hidden;
            if (root.gameObject.activeSelf != on) root.gameObject.SetActive(on);
            if (ovCam != null && ovCam.enabled != on) ovCam.enabled = on;
            if (ovCam != null && player.cam != null) ovCam.fieldOfView = player.cam.fieldOfView;
            if (bodyArms && mount != null && PlayerBody.I != null && PlayerBody.I.HandR != null)
            {
                var hand = PlayerBody.I.HandR;
                mount.position = hand.position - hand.up * 0.02f;
                mount.rotation = Quaternion.LookRotation(hand.up, Vector3.up);
                if (armLight != null) armLight.transform.position = hand.position + Vector3.up * 0.32f + Vector3.forward * 0.05f;
            }
            if (!on || Game.I == null || Game.I.state != "play") { if (arc != null) arc.enabled = false; return; }

            // magnet: the palm glows and small arcs crawl over it while it pulls or carries charge
            bool mag = tool == Tool.Magnet && (player.magnet || player.handsCharge > 0f);
            if (palmGlow != null) palmGlow.enabled = mag;
            if (arc != null)
            {
                arc.enabled = mag;
                if (mag)
                {
                    var rnd = new Vector3[9];
                    for (int i = 0; i < 9; i++)
                    {
                        float k = i / 8f;
                        Vector3 jitter = new Vector3(Random.Range(-0.04f, 0.04f), Random.Range(-0.04f, 0.04f), Random.Range(0f, 0.06f));
                        rnd[i] = palm.position + jitter * Mathf.Sin(k * Mathf.PI);
                    }
                    arc.SetPositions(rnd);
                }
            }

            // laser: lens glow + the 4 cells, one goes dark per shot
            if (lensGlow != null) lensGlow.enabled = tool == Tool.Laser;
            if (lensLight != null) lensLight.enabled = tool == Tool.Laser;
            for (int i = 0; i < 4; i++)
            {
                if (cells[i] == null) continue;
                bool lit = i < player.laserShots;
                cells[i].sharedMaterial = lit ? MX.Mat(new Color(1f, 0.25f, 0.15f), 0.5f, 3f) : MX.Mat(new Color(0.18f, 0.05f, 0.04f), 0.4f);
            }

            // grapple: the hook head flies out along the cable and is reeled back in
            if (demoT > 0f) demoT -= Time.deltaTime;
            bool flying = player.grappling || demoT > 0f;
            if (hookGo == null) return;
            if (flying)
            {
                if (!hookGo.activeSelf) { hookGo.SetActive(true); hookT = 0f; hookTarget = player.grappling ? player.GrappleAnchor : hookTarget; }
                if (player.grappling) hookTarget = player.GrappleAnchor;
                hookT += Time.deltaTime;
                Vector3 from = muzzleT != null ? muzzleT.position : root.position;
                float k = Mathf.Clamp01(hookT / 0.18f);
                Vector3 want = Vector3.Lerp(from, hookTarget, k);
                hook.position = k >= 1f ? hookTarget : want;
                Vector3 d = hookTarget - from;
                if (d.sqrMagnitude > 0.001f) hook.rotation = Quaternion.LookRotation(d);
                if (cable != null)
                {
                    cable.enabled = !player.grappling;   // a real grapple already draws the player's rope
                    cable.SetPosition(0, from);
                    cable.SetPosition(1, hook.position);
                }
            }
            else if (hookGo.activeSelf)
            {
                if (cable != null) cable.enabled = false;
                Vector3 home = muzzleT != null ? muzzleT.position : root.position;
                hook.position = Vector3.Lerp(hook.position, home, Time.deltaTime * 12f);
                if ((hook.position - home).magnitude < 0.15f) hookGo.SetActive(false);
            }
        }

        // the tour uses this to show the cable out with nothing actually grappling
        public void DemoHook(Vector3 target, float seconds)
        {
            hookTarget = target;
            demoT = seconds;
        }

        // ------------------------------------------------------------------ for the HUD
        public float Meter()
        {
            if (tool == Tool.Magnet) return player != null ? player.magnetStr / 100f : 1f;
            if (tool == Tool.Laser) return player != null ? player.laserShots / (float)Player.LASER_MAX : 1f;
            return player != null ? 1f - Mathf.Clamp01(player.grappleCd / 0.35f) : 1f;
        }

        public Color MeterColor()
        {
            if (tool == Tool.Magnet) return player != null && player.magnetTired ? new Color(1f, 0.35f, 0.2f) : new Color(0.4f, 0.65f, 1f);
            if (tool == Tool.Laser) return new Color(1f, 0.32f, 0.24f);
            return new Color(1f, 0.8f, 0.3f);
        }

        public void SetVisible(bool on)
        {
            showArms = on;
            if (!on && hookGo != null) hookGo.SetActive(false);
        }
    }
}
