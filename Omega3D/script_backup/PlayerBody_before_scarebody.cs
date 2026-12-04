// MX Mortem - the technician's own body (SESSION G2).
// Technician_Body is the full rig minus the head and the lower arms: it stands in the world on
// the normal layer, yawed with the player but never pitched, so looking down shows the chest,
// belt, legs and boots. The legs are driven procedurally from the real walking speed, and the
// whole thing is hidden wherever the arms are hidden (cutscenes, the killscreen).
using UnityEngine;
using UnityEngine.Rendering;

namespace MXMortem
{
    public class PlayerBody : MonoBehaviour
    {
        public static PlayerBody I;
        public const float BACK = 0.12f;        // the camera sits at the neck: the body moves back this far

        Player p;
        Transform model;
        Transform hips, spine, chest;
        Transform thighL, shinL, footL, thighR, shinR, footR;
        Quaternion homeHips, homeSpine, homeChest;
        Quaternion homeThighL, homeShinL, homeFootL, homeThighR, homeShinR, homeFootR;
        Vector3 hipsHome;
        bool ok = true, visible = true;
        float phase, speed, crouch, stagger, staggerDir, sway;

        public float demoSpeed = -1f;           // the tour pins a speed so it can photograph the walk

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
            if (model != null && model.gameObject.activeSelf != on) model.gameObject.SetActive(on);
        }

        // a jumpscare or a hit knocks the body back and sideways
        public void Stagger(float side)
        {
            stagger = 1f;
            staggerDir = Mathf.Sign(side);
        }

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
            foreach (var t in inst.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 0;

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
                }
            }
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
            return m;
        }


        void LateUpdate()
        {
            if (!ok || p == null) return;
            if (!visible) return;
            float dt = Mathf.Clamp(Time.deltaTime, 0.0001f, 0.05f);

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

            // knockback from a scare: body shoved back and rolled, easing home
            if (stagger > 0f) stagger = Mathf.Max(0f, stagger - dt * 2.2f);
            float k = stagger * stagger;             // fast out, slow back
            // a crouched torso leans forward into the space the camera occupies, so it also shifts back
            float back = BACK + crouch * 0.30f;
            model.localPosition = new Vector3(0.055f * staggerDir * k, -0.05f * k, -back - 0.16f * k);
            model.localRotation = Quaternion.Euler(-9f * k, 0f, 7f * staggerDir * k);
        }

        // bend this leg: thigh swings, knee folds against it, foot stays roughly level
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
