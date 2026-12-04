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
        public const float BACK = 0.12f;        // the camera sits at the neck: the body moves back this far

        Player p;
        Transform model;
        Transform hips, spine, chest;
        Transform thighL, shinL, footL, thighR, shinR, footR;
        Transform armL, armR, foreL, foreR, handL, handR;
        Quaternion homeHips, homeSpine, homeChest;
        Quaternion homeThighL, homeShinL, homeFootL, homeThighR, homeShinR, homeFootR;
        Vector3 hipsHome;
        bool ok = true, visible = true;
        Light fill;                             // lights the suit and nothing else (SESSION K1c)
        float phase, speed, crouch, sway;

        public float demoSpeed = -1f;           // the tour pins a speed so it can photograph the walk
        // the hand the tool rides: whichever of the rig's hands is on the model's +x side, so the
        // module reads on the viewer's right whatever handedness the FBX came out with
        public Transform HandR { get { return mirrorX ? handL : handR; } }
        bool mirrorX;

        // the held pose, in the body's own space, taken from the classic view-model stance:
        // shoulder, elbow and wrist of the right arm (the left is mirrored in X)
        static readonly Vector3 S_R = new Vector3(0.187f, 1.332f, 0.030f);
        static readonly Vector3 E_R = new Vector3(0.262f, 1.085f, 0.115f);   // elbow down and out, tucked in
        static readonly Vector3 W_R = new Vector3(0.238f, 1.000f, 0.155f);   // hand at belt height, close in
        static readonly Vector3 T_R = new Vector3(0.232f, 1.022f, 0.255f);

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

        // the arms hold the tool exactly as the overlay pair used to: shoulder to elbow to wrist,
        // aimed in world space, so the hands land where the camera expects them
        public void ArmPose(float drop, float swayT, float bobT, float move, bool sprint, bool sneak, float emote)
        {
            float sx = Mathf.Sin(swayT * 0.9f) * 1.2f + Mathf.Sin(bobT) * 1.4f * move;
            float sy = Mathf.Sin(swayT * 1.35f) * 1.6f;
            float sz = Mathf.Sin(swayT * 0.8f) * 1.0f;
            Arms(sx, sy, sz, drop, sprint ? 1f : 0f, sneak ? 1f : 0f, emote);
        }

        void Arms(float sx, float sy, float sz, float drop, float sprint, float sneak, float emote)
        {
            if (armR == null) return;
            float sr = mirrorX ? -1f : 1f;
            PoseArm(armR, foreR, handR, Side(S_R, sr), Side(E_R, sr), Side(W_R, sr), Side(T_R, sr));
            PoseArm(armL, foreL, handL, Side(S_R, -sr), Side(E_R, -sr), Side(W_R, -sr), Side(T_R, -sr));
            if (drop > 0f)
            {
                float d = Mathf.SmoothStep(0f, 1f, drop);
                Spin(armR, 52f * d, 0f, -14f * d);
                Spin(armL, 52f * d, 0f, 14f * d);
            }
            float up = -8f * sprint - 16f * emote + 10f * sneak;
            Spin(armR, up + sx, sy, sz);
            Spin(armL, up - sx, -sy, -sz);
        }

        void PoseArm(Transform up, Transform fore, Transform hand, Vector3 s, Vector3 e, Vector3 w, Vector3 t)
        {
            if (up == null) return;
            Aim(up, model.TransformPoint(e) - up.position);
            if (fore != null) Aim(fore, model.TransformPoint(w) - fore.position);
            if (hand != null) Aim(hand, model.TransformPoint(t) - hand.position);
        }

        void Aim(Transform b, Vector3 dir)
        {
            if (dir.sqrMagnitude < 0.000001f) return;
            b.rotation = Quaternion.FromToRotation(b.up, dir.normalized) * b.rotation;
        }

        // a rotation about the body's own axes, applied on top of the pose
        void Spin(Transform b, float aboutRight, float aboutUp, float aboutFwd)
        {
            if (b == null) return;
            if (Mathf.Abs(aboutRight) > 0.001f) b.localRotation *= Quaternion.AngleAxis(aboutRight, b.parent.InverseTransformDirection(-model.right));
            if (Mathf.Abs(aboutUp) > 0.001f) b.localRotation *= Quaternion.AngleAxis(aboutUp, b.parent.InverseTransformDirection(model.up));
            if (Mathf.Abs(aboutFwd) > 0.001f) b.localRotation *= Quaternion.AngleAxis(aboutFwd, b.parent.InverseTransformDirection(model.forward));
        }

        static Vector3 Side(Vector3 v, float s) { return new Vector3(v.x * s, v.y, v.z); }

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
            model.localRotation = Quaternion.identity;
            model.localScale = Vector3.one;      // authored at 1.75 m: no runtime scaling
            foreach (var t in inst.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = LAYER;

            var mat = BodyMat();
            foreach (var r in inst.GetComponentsInChildren<Renderer>(true))
            {
                r.sharedMaterial = mat;
                r.shadowCastingMode = ShadowCastingMode.On;
                r.receiveShadows = true;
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
                    case "UpperArm_L": armL = t; break;
                    case "UpperArm_R": armR = t; break;
                    case "ForeArm_L": foreL = t; break;
                    case "ForeArm_R": foreR = t; break;
                    case "Hand_L": handL = t; break;
                    case "Hand_R": handR = t; break;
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
            if (armR != null && armL != null)
                mirrorX = model.InverseTransformPoint(armR.position).x < model.InverseTransformPoint(armL.position).x;
            // the overlay FP pair draws the hands now, so the body's own arms collapse into the
            // shoulders: otherwise two pairs of hands would reach for the same tool
            foreach (var b in new[] { armL, armR })
                if (b != null) b.localScale = Vector3.one * 0.001f;
        }

        static Material BodyMat()
        {
            var sh = Shader.Find("Universal Render Pipeline/Lit");
            if (sh == null) sh = Shader.Find("Standard");
            var m = new Material(sh);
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
            m.SetFloat("_Cull", 2f);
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
            model.localPosition = new Vector3(0f, 0f, -back);
            model.localRotation = Quaternion.identity;
            Arms(0f, 0f, 0f, 0f, 0f, 0f, 0f);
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
            model.localRotation = Quaternion.Euler(8f * g + 14f * h, 0f, 11f * hitDir * h);

            float drop = 0.44f * h - 0.05f * g;
            hips.localPosition = hipsHome + hips.parent.InverseTransformDirection(Vector3.down) * drop;

            float th = 5f * g + 66f * h;
            float kn = 8f * g + 124f * h;
            Legs(th + 14f * h * hitDir, kn, thighR, shinR, footR, homeThighR, homeShinR, homeFootR);
            Legs(th - 14f * h * hitDir, kn * 0.92f, thighL, shinL, footL, homeThighL, homeShinL, homeFootL);

            if (chest != null) chest.localRotation = Swing(chest, homeChest, 22f * g - 30f * h);
            if (spine != null) spine.localRotation = Swing(spine, homeSpine, 12f * g - 16f * h);

            // the full arms are hauled up and out by the grab, thrown wide by the hit
            Arms(0f, 0f, 0f, 0f, 0f, 0f, 0f);
            float upK = 55f * g + 30f * h, outK = 14f * g + 22f * h;
            Spin(armR, -upK, outK, 0f);
            Spin(armL, -upK, -outK, 0f);
            if (foreR != null) foreR.localRotation *= Quaternion.AngleAxis(-40f * g - 25f * h, foreR.parent.InverseTransformDirection(-model.right));
            if (foreL != null) foreL.localRotation *= Quaternion.AngleAxis(-40f * g - 25f * h, foreL.parent.InverseTransformDirection(-model.right));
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
