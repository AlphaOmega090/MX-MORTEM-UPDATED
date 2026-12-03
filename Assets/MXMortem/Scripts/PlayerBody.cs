// MX Mortem - the technician's own body (SESSION G2, whole-body in G3).
// Technician_Body is the full rig minus the head alone: torso, both arms joined at the shoulders,
// legs and boots. It stands in the world on the normal layer, yawed with the player but never
// pitched, so looking down shows one complete body - and its own arms are the first-person arms. The legs are driven procedurally from the real walking speed, and the
// whole thing is hidden wherever the arms are hidden (cutscenes, the killscreen).
using UnityEngine;
using UnityEngine.Rendering;

namespace MXMortem
{
    [DefaultExecutionOrder(9990)]   // pose the arms before the view model reads the hand
    public class PlayerBody : MonoBehaviour
    {
        public static PlayerBody I;
        public const float BACK = 0.12f;
        // Technician_Body was exported Z-up (head along +Z): stand it up so the head points along +Y
        static readonly Quaternion UPRIGHT = Quaternion.Euler(-90f, 0f, 0f);        // the camera sits at the neck: the body moves back this far

        Player p;
        Transform model;
        Transform hips, spine, chest;
        Transform thighL, shinL, footL, thighR, shinR, footR;
        Quaternion homeHips, homeSpine, homeChest;
        Quaternion homeThighL, homeShinL, homeFootL, homeThighR, homeShinR, homeFootR;
        Vector3 hipsHome;
        bool ok = true, visible = true;
        Light fill;                             // lights the suit and nothing else (SESSION K1c)
        float phase, speed, crouch, sway;
        Transform harness; LineRenderer cableL, cableR;

        public float demoSpeed = -1f;           // the tour pins a speed so it can photograph the walk
        // the hand the tool rides: whichever of the rig's hands is on the model's +x side, so the
        // module reads on the viewer's right whatever handedness the FBX came out with

        // jumpscares drive these: a grab pulls the chest and arms toward the attacker,
        // a heavy hit knocks the legs out from under the body
        bool scareOn;
        float grab, hitK, hitDir;

        public static PlayerBody Create(Transform parent, Player pl)
        {
            var go = new GameObject("PlayerBody");
            go.transform.SetParent(parent, false);
            go.layer = 0;
            var pb = go.AddComponent<PlayerBody>();
            pb.p = pl;
            pb.Build(go.transform);
            I = pb;
            return pb;
        }

        public void SetVisible(bool on)
        {
            visible = on;
            ApplyVisible();
        }

        void ApplyVisible()
        {
            bool want = visible || scareOn;
            if (model != null && model.gameObject.activeSelf != want) model.gameObject.SetActive(want);
            if (fill != null) fill.enabled = want;
        }

        // a jumpscare is playing: the body is on show whatever the cutscene hid, and it is posed
        // by the scare instead of by where the player is walking
        public void ScareOn(bool on)
        {
            scareOn = on;
            if (!on) { grab = 0f; hitK = 0f; }
            ApplyVisible();
        }

        public void Grab(float k) { grab = Mathf.Clamp01(k); }

        public void HeavyHit(float dir)
        {
            hitK = 1f;
            hitDir = Mathf.Sign(dir == 0f ? 1f : dir);
            grab = 0f;
        }

        // the suit has its own layer: the flashlight and its spill skip it, so standing in your own
        // beam no longer washes the body out to a flat white
        public const int LAYER = 9;

        void Build(Transform root)
        {
            var prefab = Resources.Load<GameObject>("Technician/Technician_Body");
            if (prefab == null)
            {
                ok = false;
                Debug.LogWarning("PlayerBody: Technician/Technician_Body missing");
                return;
            }
            var inst = Instantiate(prefab, root, false);
            inst.name = "Body";
            model = inst.transform;
            model.localPosition = new Vector3(0f, 0f, -BACK);
            model.localRotation = UPRIGHT;
            model.localScale = Vector3.one;      // authored at 1.75 m: no runtime scaling
            foreach (var t in inst.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = LAYER;

            var mat = BodyMat();
            foreach (var r in inst.GetComponentsInChildren<Renderer>(true))
            {
                r.sharedMaterial = mat;
                r.shadowCastingMode = ShadowCastingMode.Off;   // the body's shadow read as a black hole in the floor when looking down
                r.receiveShadows = false;   // the camera sits inside the torso: self-shadow turned its inside black
                var sm = r as SkinnedMeshRenderer;
                if (sm != null) sm.updateWhenOffscreen = true;
            }
            // no colliders at all: the body must never stop a use ray, the hook or the laser

            foreach (var t in inst.GetComponentsInChildren<Transform>(true))
            {
                switch (t.name)
                {
                    case "Hips": hips = t; break;
                    case "Spine": spine = t; break;
                    case "Chest": chest = t; break;
                    case "Thigh_L": thighL = t; break;
                    case "Shin_L": shinL = t; break;
                    case "Foot_L": footL = t; break;
                    case "Thigh_R": thighR = t; break;
                    case "Shin_R": shinR = t; break;
                    case "Foot_R": footR = t; break;
                }
            }
            // the flashlight and its spill are kept off the body layer, so with the corridor lamps
            // out the suit read as a black silhouette. One small warm light of its own, masked to
            // the body layer alone, keeps the suit readable and lights nothing else in the room.
            var fg = new GameObject("BodyFill");
            fg.transform.SetParent(root, false);
            fg.transform.localPosition = new Vector3(0f, 1.05f, 0.55f);
            fill = fg.AddComponent<Light>();
            fill.type = LightType.Point;
            fill.range = 2.8f;
            fill.intensity = 2.8f;
            fill.color = new Color(1f, 0.94f, 0.86f);
            fill.shadows = LightShadows.None;
            fill.cullingMask = 1 << LAYER;

            ok = hips != null && thighL != null && thighR != null && shinL != null && shinR != null;
            if (!ok) { Debug.LogWarning("PlayerBody: leg bones not found"); return; }
            homeHips = hips.localRotation;
            homeSpine = spine != null ? spine.localRotation : Quaternion.identity;
            homeChest = chest != null ? chest.localRotation : Quaternion.identity;
            homeThighL = thighL.localRotation; homeShinL = shinL.localRotation;
            homeFootL = footL != null ? footL.localRotation : Quaternion.identity;
            homeThighR = thighR.localRotation; homeShinR = shinR.localRotation;
            homeFootR = footR != null ? footR.localRotation : Quaternion.identity;
            hipsHome = hips.localPosition;

            // utility rig: a chest harness the tool cables run from to each glove
            if (chest != null)
            {
                harness = new GameObject("UtilityRig").transform;
                harness.SetParent(root, false);
                harness.gameObject.layer = LAYER;
                var dk = new Material(Shader.Find("Universal Render Pipeline/Lit")); dk.SetColor("_BaseColor", new Color(0.09f, 0.09f, 0.11f)); dk.SetFloat("_Smoothness", 0.5f);
                var cy = new Material(Shader.Find("Universal Render Pipeline/Lit")); cy.SetColor("_BaseColor", Color.black); cy.EnableKeyword("_EMISSION"); cy.SetColor("_EmissionColor", new Color(0.2f, 0.9f, 1f) * 2.5f);
                Transform P(PrimitiveType t, Vector3 pos, Vector3 sc, Material m) { var g = GameObject.CreatePrimitive(t); Destroy(g.GetComponent<Collider>()); g.layer = LAYER; g.transform.SetParent(harness, false); g.transform.localPosition = pos; g.transform.localScale = sc; var r = g.GetComponent<Renderer>(); r.sharedMaterial = m; r.shadowCastingMode = ShadowCastingMode.Off; return g.transform; }
                P(PrimitiveType.Cube, new Vector3(0, 1.28f, 0.12f - BACK), new Vector3(0.30f, 0.20f, 0.08f), dk);      // pack on the breastbone
                P(PrimitiveType.Cube, new Vector3(0, 1.28f, 0.165f - BACK), new Vector3(0.18f, 0.04f, 0.01f), cy);       // status light
                foreach (float sx in new[] { -0.17f, 0.17f }) P(PrimitiveType.Cube, new Vector3(sx, 1.36f, 0.08f - BACK), new Vector3(0.05f, 0.30f, 0.05f), dk);   // shoulder straps
                cableL = MakeCable(harness, dk); cableR = MakeCable(harness, dk);
            }
            // the overlay FP pair draws the hands now, so the body's own arms collapse into the
            // shoulders: otherwise two pairs of hands would reach for the same tool
            foreach (var t in inst.GetComponentsInChildren<Transform>(true))
                if (t.name == "UpperArm_L" || t.name == "UpperArm_R") t.localScale = Vector3.one * 0.001f;
        }

        static Material BodyMat()
        {
            var sh = Shader.Find("Universal Render Pipeline/Lit");
            if (sh == null) sh = Shader.Find("Standard");
            var m = new Material(sh);
            m.SetFloat("_Cull", 0f);   // QF12: draw both faces - no see-through holes in the body
            var tex = Resources.Load<Texture2D>("Technician/tex/tech_base");
            if (tex != null) { m.SetTexture("_BaseMap", tex); m.SetTexture("_MainTex", tex); }
            m.SetColor("_BaseColor", tex != null ? Color.white : new Color(0.32f, 0.31f, 0.30f));
            var nrm = Resources.Load<Texture2D>("Technician/tex/tech_normal");
            if (nrm != null)
            {
                m.SetTexture("_BumpMap", nrm);
                m.EnableKeyword("_NORMALMAP");
                m.SetFloat("_BumpScale", 1f);
            }
            m.SetFloat("_Metallic", 0.1f);
            m.SetFloat("_Smoothness", 0.32f);
            // opaque, back faces culled: a body read through an inverted transform looked transparent
            m.SetFloat("_Cull", 0f);   // both faces drawn: no holes when you look down or at the arms
            m.SetFloat("_Surface", 0f);
            m.SetOverrideTag("RenderType", "Opaque");
            m.renderQueue = 2000;
            return m;
        }


        void LateUpdate()
        {
            if (!ok || p == null) return;
            float dt = Mathf.Clamp(Time.deltaTime, 0.0001f, 0.05f);
            if (scareOn && (grab > 0.001f || hitK > 0.001f)) { ScarePose(dt); return; }
            if (!visible) return;

            float want = demoSpeed >= 0f ? demoSpeed
                       : (p.cc != null ? new Vector2(p.cc.velocity.x, p.cc.velocity.z).magnitude : 0f);
            speed = Mathf.Lerp(speed, want, dt * 12f);
            crouch = Mathf.Lerp(crouch, p.sneaking ? 1f : 0f, dt * 9f);
            sway += dt;

            // one full cycle every stride length, so the feet keep pace with the ground
            float stride = p.sprinting ? 2.9f : 1.75f;
            phase += speed * dt * (Mathf.PI * 2f / Mathf.Max(0.6f, stride));
            if (phase > Mathf.PI * 2f) phase -= Mathf.PI * 2f;

            float gait = Mathf.Clamp01(speed / 0.35f);                 // no swing when standing
            float amp = Mathf.Lerp(17f, 32f, Mathf.Clamp01(speed / 6f)) * gait;
            float s = Mathf.Sin(phase), c = Mathf.Cos(phase);
            float thR = s * amp, thL = -s * amp;
            float knR = Mathf.Max(0f, -c) * amp * 1.8f;
            float knL = Mathf.Max(0f, c) * amp * 1.8f;

            if (p.airborne)
            {
                // jump / fall: knees up, feet tucked
                thR = 26f; thL = 12f; knR = 46f; knL = 28f;
            }

            // crouch: a deep squat - the hips drop and the torso folds forward far enough that the
            // camera at 0.85 m sits at the collar, with the knees up and the boots on the floor
            float cr = crouch;
            thR = Mathf.Lerp(thR, 70f, cr);
            thL = Mathf.Lerp(thL, 64f, cr);
            knR = Mathf.Lerp(knR, 126f, cr);
            knL = Mathf.Lerp(knL, 120f, cr);

            Legs(thR, knR, thighR, shinR, footR, homeThighR, homeShinR, homeFootR);
            Legs(thL, knL, thighL, shinL, footL, homeThighL, homeShinL, homeFootL);

            float drop = cr * 0.50f + Mathf.Abs(Mathf.Sin(phase)) * 0.014f * gait;
            hips.localPosition = hipsHome + hips.parent.InverseTransformDirection(Vector3.down) * drop;

            // a little lean into the stride, and a breathing sway when idle
            float lean = Mathf.Clamp01(speed / 6f) * 7f + cr * 55f;
            if (chest != null) chest.localRotation = Swing(chest, homeChest, lean);
            if (spine != null)
            {
                spine.localRotation = Swing(spine, homeSpine, lean * 0.5f);
                spine.localRotation *= Quaternion.AngleAxis(Mathf.Sin(sway * 0.9f) * 1.1f,
                                          spine.InverseTransformDirection(model.up));
            }
            hips.localRotation = homeHips * Quaternion.AngleAxis(Mathf.Sin(phase) * 4f * gait,
                                      hips.InverseTransformDirection(model.up));

            // a crouched torso leans forward into the space the camera occupies, so it also shifts back
            float back = BACK + crouch * 0.34f;
            // looking down, slide the body back (and a touch lower) so the view clears the chest and
            // shows the legs and boots in front of you, the way first-person body games frame it
            float camPitch = p.cam != null ? Mathf.DeltaAngle(0f, p.cam.transform.localEulerAngles.x) : 0f;
            float down = Mathf.Clamp01((camPitch - 25f) / 55f);
            back += down * 0.06f;
            model.localPosition = new Vector3(0f, -down * 0.03f, -back);
            model.localRotation = UPRIGHT;
            Cables();
        }


        static LineRenderer MakeCable(Transform parent, Material m)
        {
            var go = new GameObject("rig_cable"); go.layer = LAYER; go.transform.SetParent(parent, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.useWorldSpace = true; lr.positionCount = 6; lr.startWidth = 0.022f; lr.endWidth = 0.018f;
            lr.sharedMaterial = m; lr.shadowCastingMode = ShadowCastingMode.Off;
            return lr;
        }

        // the cables sag from the harness to each glove, so the arms read as wired into the rig
        void Cables()
        {
            if (harness == null || cableL == null || ViewModel.I == null) return;
            bool on = visible && p != null && (p.hasMagnet || p.hasGrapple || p.hasLaserTool);
            cableL.enabled = cableR.enabled = on;
            harness.gameObject.SetActive(on);
            if (!on) return;
            Vector3 a = harness.parent.TransformPoint(new Vector3(0, 1.28f, 0.1f - BACK));
            Draw(cableL, a + harness.parent.right * -0.1f, ViewModel.I.HandLT);
            Draw(cableR, a + harness.parent.right * 0.1f, ViewModel.I.HandRT);
        }
        static void Draw(LineRenderer lr, Vector3 a, Transform hand)
        {
            if (hand == null) { lr.enabled = false; return; }
            Vector3 b = hand.position;
            for (int i = 0; i < 6; i++) { float t = i / 5f; lr.SetPosition(i, Vector3.Lerp(a, b, t) + Vector3.down * Mathf.Sin(t * Mathf.PI) * 0.12f); }
        }

        // bend this leg: thigh swings, knee folds against it, foot stays roughly level
        // grabbed: the attacker hauls the chest and arms forward and the feet drag;
        // hit: the knees fold and the legs go out from under it, the body dropping and rolling
        void ScarePose(float dt)
        {
            if (hitK > 0f) hitK = Mathf.Max(0f, hitK - dt * 1.05f);
            float g = grab;
            float h = hitK * hitK;

            model.localPosition = new Vector3(0.05f * hitDir * h, -0.04f * h, -BACK + 0.30f * g + 0.22f * h);
            model.localRotation = Quaternion.Euler(8f * g + 14f * h, 0f, 11f * hitDir * h) * UPRIGHT;

            float drop = 0.44f * h - 0.05f * g;
            hips.localPosition = hipsHome + hips.parent.InverseTransformDirection(Vector3.down) * drop;

            float th = 5f * g + 66f * h;
            float kn = 8f * g + 124f * h;
            Legs(th + 14f * h * hitDir, kn, thighR, shinR, footR, homeThighR, homeShinR, homeFootR);
            Legs(th - 14f * h * hitDir, kn * 0.92f, thighL, shinL, footL, homeThighL, homeShinL, homeFootL);

            if (chest != null) chest.localRotation = Swing(chest, homeChest, 22f * g - 30f * h);
            if (spine != null) spine.localRotation = Swing(spine, homeSpine, 12f * g - 16f * h);

            // the full arms are hauled up and out by the grab, thrown wide by the hit
        }

        // rotate a bone about the body's right axis (positive = leaning forward)
        Quaternion Swing(Transform t, Quaternion home, float deg)
        {
            return Quaternion.AngleAxis(deg, t.parent.InverseTransformDirection(model.right)) * home;
        }

        // the FBX bones carry their own roll, so a leg is swung about the body's right axis
        // (measured in each bone's parent space) rather than about the bone's local X
        void Legs(float thigh, float knee, Transform th, Transform sh, Transform ft,
                  Quaternion hTh, Quaternion hSh, Quaternion hFt)
        {
            Vector3 right = model.right;
            th.localRotation = Quaternion.AngleAxis(-thigh, th.parent.InverseTransformDirection(right)) * hTh;
            sh.localRotation = Quaternion.AngleAxis(knee, sh.parent.InverseTransformDirection(right)) * hSh;
            if (ft != null)
                ft.localRotation = Quaternion.AngleAxis(-thigh * 0.25f - knee * 0.55f,
                                                        ft.parent.InverseTransformDirection(right)) * hFt;
        }
    }
}
