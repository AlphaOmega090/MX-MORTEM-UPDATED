using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace MXMortem
{
    public partial class Game
    {
        class KillBeat
        {
            public float at;
            public float dur = 1f;
            public float clipSpeed = 1f;
            public float shake;
            public float fov;
            public string clip = "";
            public string action = "idle";
            public string attach = "";
            public string camera = "head";
            public string vfx = "";
            public string audio = "";
            public string line = "";
            public Color tint = Color.clear;
            public int next = -1;
        }

        class KillConfig
        {
            public string kind = "";
            public float length;
            public int start;
            public readonly List<KillBeat> beats = new List<KillBeat>();
        }

        class KillRendererState { public Renderer item; public bool enabled; }
        class KillLightState { public Light item; public bool enabled; }
        class KillCameraState { public Camera item; public bool enabled; }

        static Dictionary<string, KillConfig> killConfigs;
        static bool killTried;
        KillConfig killCfg;
        OmegaRig killRig;
        bool killActive, killDone;
        bool killCameraSettingsSaved, killPostFx0;
        AntialiasingMode killAa0;
        Rect killCameraRect0;
        readonly List<KillRendererState> killHiddenRenderers = new List<KillRendererState>();
        readonly List<KillLightState> killHiddenLights = new List<KillLightState>();
        readonly List<KillCameraState> killDisabledCameras = new List<KillCameraState>();
        readonly List<Camera> killCameraStack0 = new List<Camera>();
        bool killCameraStackSaved;
        int killBeat;
        float killT;
        float killSkip;
        float killWhite;
        float killFov0;
        float killVol0;
        float killEyeH;
        Vector3 killFwd;
        Vector3 killPos0;
        Quaternion killRot0;
        Transform killCamParent;
        Vector3 killCamLP;
        Quaternion killCamLR;
        Vector3 killScarePos0;
        float killContactDistance;
        string killContact = "none";
        string killAttach = "";
        Transform killArmL;
        Transform killArmR;
        Light killKeyLight;
        readonly HashSet<int> killFired = new HashSet<int>();

        static KillConfig KillConfigOf(string kind)
        {
            if (killConfigs == null)
            {
                killConfigs = new Dictionary<string, KillConfig>();
                var ta = Resources.Load<TextAsset>("Omega/kill_configs");
                if (ta != null)
                {
                    var d = J.D(MiniJson.Parse(ta.text));
                    if (d != null) foreach (var kv in d)
                    {
                        var s = J.D(kv.Value);
                        if (s == null) continue;
                        var c = new KillConfig();
                        c.kind = kv.Key;
                        c.length = J.GF(s, "length", 4f);
                        c.start = J.GI(s, "start", 0);
                        foreach (var b in J.L(J.Get(s, "beats")))
                        {
                            var o = J.D(b);
                            if (o == null) continue;
                            var kb = new KillBeat();
                            kb.at = J.GF(o, "at", 0f);
                            kb.dur = Mathf.Max(0.1f, J.GF(o, "dur", 1f));
                            kb.clipSpeed = J.GF(o, "clipSpeed", 1f);
                            kb.shake = J.GF(o, "shake", 0f);
                            kb.fov = J.GF(o, "fov", 0f);
                            kb.clip = J.GS(o, "clip");
                            kb.action = J.GS(o, "action", "idle");
                            kb.attach = J.GS(o, "attach");
                            kb.camera = J.GS(o, "camera", "head");
                            kb.vfx = J.GS(o, "vfx");
                            kb.audio = J.GS(o, "audio");
                            kb.line = J.GS(o, "line");
                            kb.next = J.GI(o, "next", -1);
                            if (J.Has(o, "tint")) kb.tint = J.C(o["tint"]);
                            c.beats.Add(kb);
                        }
                        killConfigs[kv.Key] = c;
                    }
                }
            }
            return killConfigs.TryGetValue(kind, out var c2) ? c2 : null;
        }

        bool KillBegin(string kind)
        {
            if (kind == "pup") return false;
            var cfg = KillConfigOf(kind);
            if (cfg == null || cfg.beats.Count == 0) return false;
            if (scare == null || player == null || player.cam == null) return false;
            killCfg = cfg;
            killActive = true;
            killDone = false;
            killBeat = Mathf.Clamp(cfg.start, 0, cfg.beats.Count - 1);
            killT = 0f;
            killSkip = 0f;
            killWhite = 0f;
            killFired.Clear();
            killRig = scare.GetComponentInChildren<OmegaRig>();
            // The camera-close jumpscare copy replaces every live copy of this attacker.
            foreach (var candidate in enemies)
            {
                if (candidate == null || candidate.kind != kind || !candidate.gameObject.activeInHierarchy) continue;
                foreach (var sourceRenderer in candidate.GetComponentsInChildren<Renderer>(true))
                {
                    killHiddenRenderers.Add(new KillRendererState { item = sourceRenderer, enabled = sourceRenderer.enabled });
                    sourceRenderer.enabled = false;
                }
                foreach (var sourceLight in candidate.GetComponentsInChildren<Light>(true))
                {
                    killHiddenLights.Add(new KillLightState { item = sourceLight, enabled = sourceLight.enabled });
                    sourceLight.enabled = false;
                }
            }
            if (killKeyLight != null) Destroy(killKeyLight.gameObject);
            // Use one stable cutscene key light; stacked MX lights create doubled highlights.
            foreach (var extraLight in scare.GetComponentsInChildren<Light>(true)) extraLight.enabled = false;
            killKeyLight = new GameObject("KillCutsceneKeyLight").AddComponent<Light>();
            killKeyLight.type = LightType.Point;
            killKeyLight.transform.SetParent(player.cam.transform, false);
            killKeyLight.transform.localPosition = new Vector3(0f, 0.05f, 0.65f);
            killKeyLight.range = 7.5f;
            killKeyLight.intensity = 2.1f;
            killKeyLight.shadows = LightShadows.None;
            killKeyLight.color = kind == "x" ? new Color(0.62f, 0.48f, 1f) :
                kind == "hush" || kind == "echo" ? new Color(0.55f, 0.86f, 1f) :
                kind == "allas" ? new Color(0.54f, 1f, 0.68f) : Color.white;
            killFov0 = Mathf.Clamp(player.cam.fieldOfView, 50f, 72f);
            player.cam.fieldOfView = killFov0;
            var cameraData = player.cam.GetUniversalAdditionalCameraData();
            killPostFx0 = cameraData.renderPostProcessing;
            killAa0 = cameraData.antialiasing;
            killCameraRect0 = player.cam.rect;
            player.cam.rect = new Rect(0f, 0f, 1f, 1f);
            killDisabledCameras.Clear();
            foreach (var otherCamera in Camera.allCameras)
            {
                if (otherCamera == null || otherCamera == player.cam) continue;
                killDisabledCameras.Add(new KillCameraState { item = otherCamera, enabled = otherCamera.enabled });
                otherCamera.enabled = false;
            }
            killCameraStack0.Clear();
            killCameraStackSaved = cameraData.renderType == CameraRenderType.Base;
            if (killCameraStackSaved)
            {
                killCameraStack0.AddRange(cameraData.cameraStack);
                cameraData.cameraStack.Clear();
            }
            killCameraSettingsSaved = true;
            cameraData.renderPostProcessing = false;
            cameraData.antialiasing = AntialiasingMode.None;
            killVol0 = AudioListener.volume;
            killPos0 = player.transform.position;
            killEyeH = Mathf.Max(0.9f, player.cam.transform.position.y - killPos0.y);
            killFwd = player.cam.transform.forward;
            killFwd.y = 0f;
            if (killFwd.sqrMagnitude < 0.01f) killFwd = player.transform.forward;
            killFwd.Normalize();
            killRot0 = player.cam.transform.rotation;
            var cam = player.cam.transform;
            killCamParent = cam.parent;
            killCamLP = cam.localPosition;
            killCamLR = cam.localRotation;
            scare.transform.SetParent(chRoot != null ? chRoot : null, true);
            scare.transform.position = killPos0 + killFwd * 2.1f;
            scare.transform.rotation = Quaternion.LookRotation(-killFwd, Vector3.up);
            killScarePos0 = scare.transform.position;
            killContactDistance = 0f;
            Vector3 firstAim = killRig != null && killRig.head != null ? killRig.head.position : scare.transform.position + Vector3.up * 1.4f;
            cam.position = killPos0 + Vector3.up * killEyeH;
            cam.rotation = Quaternion.LookRotation(firstAim - cam.position, Vector3.up);
            player.ViewModel(false);
            sFight = FightOf(kind);
            sIntro = true;
            sIntroLen = Mathf.Max(0f, cfg.length - (sFight != null ? sFight.len : 3.8f));
            sFlash = 0f;
            sDark = 0f;
            sAreaTint = Color.clear;
            sub = "";
            BuildKillArms();
            Debug.Log("KILLCUT begin " + kind + " len=" + cfg.length + " beats=" + cfg.beats.Count);
            EnterKillBeat(killBeat);
            return true;
        }

        void BuildKillArms()
        {
            var cam = player.cam.transform;
            var root = new GameObject("KillArms").transform;
            root.SetParent(cam, false);
            MX.SetLayer(root.gameObject, 2);
            var sleeve = MX.Mat(new Color(0.09f, 0.1f, 0.13f), 0.15f);
            var glove = MX.Mat(new Color(0.12f, 0.3f, 0.75f), 0.45f);
            var dark = MX.Mat(new Color(0.12f, 0.12f, 0.14f), 0.3f);
            killArmL = KillArm(root, sleeve, glove, dark, -1f, "L");
            killArmR = KillArm(root, sleeve, glove, dark, 1f, "R");
        }

        Transform KillArm(Transform root, Material sleeve, Material glove, Material dark, float side, string n)
        {
            var a = new GameObject("KillArm" + n).transform;
            a.SetParent(root, false);
            a.localScale = Vector3.one * 0.72f;
            MX.Prim(PrimitiveType.Capsule, a, new Vector3(0, 0, -0.27f), new Vector3(0.11f, 0.25f, 0.11f), sleeve).transform.localRotation = Quaternion.Euler(90f, 0, 0);
            MX.Prim(PrimitiveType.Cylinder, a, new Vector3(0, 0, -0.05f), new Vector3(0.12f, 0.03f, 0.12f), glove).transform.localRotation = Quaternion.Euler(90f, 0, 0);
            MX.Prim(PrimitiveType.Cube, a, new Vector3(0, 0, 0.04f), new Vector3(0.12f, 0.1f, 0.11f), glove);
            MX.Prim(PrimitiveType.Cube, a, new Vector3(side * -0.055f, -0.01f, 0.075f), new Vector3(0.03f, 0.03f, 0.05f), dark);
            return a;
        }

        void KillReleaseGrip()
        {
            if (killRig != null) { killRig.reaching = false; killRig.reachingLeft = false; }
            killContact = "none";
            killAttach = "";
        }

        void KillSetContact(KillBeat b)
        {
            string clip = b.clip ?? "";
            killContact = KillContactFor(killCfg.kind, clip);
            killAttach = b.attach ?? "";
            if (killRig != null)
            {
                killRig.reaching = killContact == "grab" || killContact == "strike";
                killRig.reachingLeft = killContact == "grab";
                killRig.reachTarget = KillContactPoint(false);
                killRig.reachTargetLeft = KillContactPoint(true);
            }
        }

        Vector3 KillContactPoint(bool leftHand)
        {
            var cam = player.cam.transform;
            Vector3 target = cam.position + cam.forward * 0.18f + cam.right * (leftHand ? -0.16f : 0.16f);
            if (killAttach == "torso") target -= cam.up * 0.35f;
            else if (killAttach == "leg") target -= cam.up * 0.8f;
            else if (killAttach == "ankle") target -= cam.up * 1.05f;
            else if (killAttach == "neck") target -= cam.up * 0.08f;
            return target;
        }

        void KillActorContact(KillBeat b, float dt)
        {
            // Approach values describe closeness, not travel from the 2.1m starting point.
            // Keep the full rig beyond the near clip plane so it cannot split across the camera.
            float approach = Mathf.Clamp(KillApproachFor(killCfg.kind, b.clip ?? ""), 0f, 1.2f);
            float wantedGap = Mathf.Clamp(1.65f - approach * 0.3f, 1.25f, 1.65f);
            float wanted = Mathf.Max(0f, 2.1f - wantedGap);
            killContactDistance = Mathf.MoveTowards(killContactDistance, wanted, dt * 2.4f);
            if (scare != null) scare.transform.position = killScarePos0 - killFwd * killContactDistance;
            if (killRig != null)
            {
                if (killRig.reaching) killRig.reachTarget = KillContactPoint(false);
                if (killRig.reachingLeft) killRig.reachTargetLeft = KillContactPoint(true);
            }
        }

        static float KEase(float k) { k = Mathf.Clamp01(k); return k * k * (3f - 2f * k); }


        static string KillPoseFor(string kind, KillBeat b)
        {
            string clip = b.clip ?? "";
            string pose = kind == "omega" ? OmegaKillProfile.PoseFor(clip) :
                kind == "teacher" ? TeacherKillProfile.PoseFor(clip) :
                kind == "kabob" ? KabobKillProfile.PoseFor(clip) :
                kind == "exceller" ? ExcellerKillProfile.PoseFor(clip) :
                kind == "snicker" ? SnickerKillProfile.PoseFor(clip) :
                kind == "x" ? XKillProfile.PoseFor(clip) :
                kind == "echo" ? EchoKillProfile.PoseFor(clip) :
                kind == "hush" ? HushKillProfile.PoseFor(clip) :
                kind == "tick" ? TickKillProfile.PoseFor(clip) :
                kind == "sudden" ? SuddenKillProfile.PoseFor(clip) :
                kind == "aagar" ? AagarKillProfile.PoseFor(clip) : null;
            if (!string.IsNullOrEmpty(pose)) return pose == "stare" ? "lunge" : pose;

            return b.action == "scream" ? "scream" : b.action == "punch" ? "lunge" :
                b.action == "push" ? "grab" : b.action == "stagger" ? "whip" :
                b.action == "crawl" ? "crawl" : b.action == "fall" ? "crouch" :
                b.action == "limp" ? "hang" : "stare";
        }

        static float KillMotionFor(string kind, string clip)
        {
            return kind == "omega" ? OmegaKillProfile.MotionFor(clip) :
                kind == "teacher" ? TeacherKillProfile.MotionFor(clip) :
                kind == "kabob" ? KabobKillProfile.MotionFor(clip) :
                kind == "exceller" ? ExcellerKillProfile.MotionFor(clip) :
                kind == "snicker" ? SnickerKillProfile.MotionFor(clip) :
                kind == "x" ? XKillProfile.MotionFor(clip) :
                kind == "echo" ? EchoKillProfile.MotionFor(clip) :
                kind == "hush" ? HushKillProfile.MotionFor(clip) :
                kind == "tick" ? TickKillProfile.MotionFor(clip) :
                kind == "sudden" ? SuddenKillProfile.MotionFor(clip) :
                kind == "aagar" ? AagarKillProfile.MotionFor(clip) : 1f;
        }

        static string KillContactFor(string kind, string clip)
        {
            return kind == "omega" ? OmegaKillProfile.ContactFor(clip) :
                kind == "teacher" ? TeacherKillProfile.ContactFor(clip) :
                kind == "kabob" ? KabobKillProfile.ContactFor(clip) :
                kind == "exceller" ? ExcellerKillProfile.ContactFor(clip) :
                kind == "snicker" ? SnickerKillProfile.ContactFor(clip) :
                kind == "x" ? XKillProfile.ContactFor(clip) :
                kind == "echo" ? EchoKillProfile.ContactFor(clip) :
                kind == "hush" ? HushKillProfile.ContactFor(clip) :
                kind == "tick" ? TickKillProfile.ContactFor(clip) :
                kind == "sudden" ? SuddenKillProfile.ContactFor(clip) :
                kind == "aagar" ? AagarKillProfile.ContactFor(clip) : "none";
        }

        static float KillApproachFor(string kind, string clip)
        {
            return kind == "omega" ? OmegaKillProfile.ApproachFor(clip) :
                kind == "teacher" ? TeacherKillProfile.ApproachFor(clip) :
                kind == "kabob" ? KabobKillProfile.ApproachFor(clip) :
                kind == "exceller" ? ExcellerKillProfile.ApproachFor(clip) :
                kind == "snicker" ? SnickerKillProfile.ApproachFor(clip) :
                kind == "x" ? XKillProfile.ApproachFor(clip) :
                kind == "echo" ? EchoKillProfile.ApproachFor(clip) :
                kind == "hush" ? HushKillProfile.ApproachFor(clip) :
                kind == "tick" ? TickKillProfile.ApproachFor(clip) :
                kind == "sudden" ? SuddenKillProfile.ApproachFor(clip) :
                kind == "aagar" ? AagarKillProfile.ApproachFor(clip) : 0f;
        }

        void EnterKillBeat(int i)
        {
            if (killCfg == null || i < 0 || i >= killCfg.beats.Count) return;
            var b = killCfg.beats[i];
            killT = 0f;
            if (!string.IsNullOrEmpty(b.clip) && killRig != null)
            {
                if (killRig.Has(b.clip)) killRig.PlayKill(b.clip, Mathf.Max(0.05f, b.clipSpeed), b.dur);
                else if (killRig.Has("Attack")) killRig.PlayKill("Attack", Mathf.Max(0.05f, b.clipSpeed), b.dur);
            }
            if (killRig != null) killRig.ExpressKill(KillPoseFor(killCfg.kind, b), KillMotionFor(killCfg.kind, b.clip ?? ""));
            KillSetContact(b);
            if (!string.IsNullOrEmpty(b.line)) sub = b.line;
            if (!killFired.Add(i)) return;
            if (!string.IsNullOrEmpty(b.audio)) Sfx.Play(b.audio, 1f, 1f);
            if (b.shake > 0f) shake = Mathf.Max(shake, b.shake);
            if (b.vfx == "flash") { killWhite = 1f; Sfx.Play("zap", 0.8f, 1.4f); }
            if (b.vfx == "glitch") { killWhite = 0.35f; Sfx.Play("zap", 0.5f, 0.7f); }
            sHitStop = b.shake > 0.8f ? 0.05f : 0f;
            Debug.Log("KILLCUT beat " + killCfg.kind + " i=" + i + " clip=" + b.clip + " cam=" + b.camera + " vfx=" + b.vfx);
        }

        void TickKill(float t)
        {
            if (!killActive || killCfg == null) return;
            if (killDone) { killWhite = Mathf.Max(0f, killWhite - Time.deltaTime * 3.2f); sDark = Mathf.Max(sDark, 0.95f); return; }
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            if (Inp.Held(K.H)) killSkip += Time.unscaledDeltaTime; else killSkip = 0f;
            if (killSkip > 0.6f) { KillEnd(); return; }
            var b = killCfg.beats[killBeat];
            killT += dt;
            float k = Mathf.Clamp01(killT / b.dur);
            killWhite = Mathf.Max(0f, killWhite - dt * 3.2f);
            KillCamera(b, k, dt);
            KillActorContact(b, dt);
            KillLimbs(b, k);
            if (b.tint.a > 0f) sAreaTint = b.tint;
            int nx = b.next >= 0 && b.next < killCfg.beats.Count ? b.next : killBeat + 1;
            bool last = nx >= killCfg.beats.Count;
            if (b.vfx == "echo") AudioListener.volume = killVol0 * (1f - 0.55f * k);
            if (b.vfx == "black") sDark = Mathf.Max(sDark, last ? KEase(k) : KEase(k) * 0.35f);
            else sDark = Mathf.Max(0f, sDark - dt * 2f);
            if (b.vfx == "glitch") { sDark = Mathf.Max(sDark, 0.12f * Mathf.Sin(Time.time * 28f) + 0.12f); if (UnityEngine.Random.value < dt * 8f) killWhite = Mathf.Max(killWhite, 0.2f); }
            if (!last) sDark = Mathf.Min(sDark, 0.45f);
            if (killT < b.dur) return;
            if (nx >= killCfg.beats.Count) { KillEnd(); return; }
            killBeat = nx;
            EnterKillBeat(nx);
        }

        void KillCamera(KillBeat b, float k, float dt)
        {
            var cam = player.cam.transform;
            float e = KEase(k);
            Vector3 eye = killPos0 + Vector3.up * killEyeH;
            Vector3 aim = killPos0 + killFwd * 2f + Vector3.up * 1.4f;
            if (killRig != null && killRig.head != null)
            {
                aim = killRig.head.position + killFwd * 0.05f;
                Vector3 f = aim - eye;
                f.y = 0f;
                if (f.sqrMagnitude > 0.01f) killFwd = f.normalized;
            }
            if (b.camera == "floor")
            {
                eye = killPos0 + Vector3.up * 1.1f - killFwd * 0.45f;
                aim = killRig != null && killRig.head != null ? killRig.head.position : killPos0 + killFwd * 1.2f + Vector3.up * 1.5f;
            }
            else if (b.camera == "lift")
            {
                eye += Vector3.up * Mathf.Lerp(0f, 1.8f, e);
                aim = (killRig != null && killRig.head != null ? killRig.head.position : killPos0 + Vector3.up * 1.6f) - killFwd * 0.2f;
            }
            else if (b.camera == "fall")
            {
                eye = Vector3.Lerp(killPos0 + Vector3.up * killEyeH, killPos0 + Vector3.up * 0.7f - killFwd * 0.2f, e);
                aim = killRig != null && killRig.head != null ? killRig.head.position : killPos0 + killFwd * 1.4f + Vector3.up * Mathf.Lerp(1.4f, 0.7f, e);
            }
            else if (b.camera == "mouth" && killRig != null && killRig.head != null)
            {
                float safeFaceDistance = killRig.anim != null ? Mathf.Clamp(killRig.anim.humanScale * 0.55f, 0.95f, 1.35f) : 1.05f;
                eye = Vector3.Lerp(eye, killRig.head.position - killFwd * safeFaceDistance + Vector3.up * 0.08f, 0.72f + e * 0.18f);
                aim = killRig.head.position - killFwd * 0.18f;
            }
            else if (b.camera == "slide")
            {
                eye = killPos0 + Vector3.up * 0.55f - killFwd * Mathf.Lerp(0f, 1.4f, e);
                aim = killRig != null && killRig.head != null ? killRig.head.position : killPos0 + killFwd * 0.8f + Vector3.up * 1.5f;
            }
            else if (b.camera == "look")
            {
                eye += Vector3.up * Mathf.Sin(e * Mathf.PI) * 0.2f;
                aim = killPos0 + Vector3.up * 2.8f;
            }
            cam.position = Vector3.Lerp(cam.position, eye, 1f - Mathf.Exp(-dt * 18f));
            Vector3 d = aim - cam.position;
            if (d.sqrMagnitude > 0.0001f)
            {
                Quaternion want = Quaternion.LookRotation(d, Vector3.up);
                cam.rotation = Quaternion.Slerp(cam.rotation, want, 1f - Mathf.Exp(-dt * 20f));
            }
            if (b.shake > 0f)
            {
                float n = Time.time * 12f;
                cam.rotation *= Quaternion.Euler(
                    (Mathf.PerlinNoise(n, 0.2f) - 0.5f) * b.shake * 1.4f,
                    (Mathf.PerlinNoise(0.4f, n) - 0.5f) * b.shake * 1.8f,
                    (Mathf.PerlinNoise(n, 7.3f) - 0.5f) * b.shake * 2.2f);
            }
            player.cam.fieldOfView = killFov0 + b.fov * e + (b.shake > 0f ? Mathf.Sin(Time.time * 14f) * b.shake * 0.2f : 0f);
        }

        void KillLimbs(KillBeat b, float k)
        {
            if (killArmL == null || killArmR == null) return;
            float e = KEase(k);
            Vector3 l = new Vector3(-0.32f, -0.38f, 0.55f);
            Vector3 r = new Vector3(0.32f, -0.38f, 0.55f);
            Quaternion lr = Quaternion.identity;
            Quaternion rr = Quaternion.identity;
            if (killContact == "grab")
            {
                float brace = Mathf.Sin(e * Mathf.PI);
                float struggle = Mathf.Sin(Time.time * 18f) * 0.025f;
                if (killAttach == "neck" || killAttach == "head")
                {
                    l = new Vector3(-0.34f, 0.2f + brace * 0.08f + struggle, 0.76f);
                    r = new Vector3(0.34f, 0.2f + brace * 0.08f - struggle, 0.76f);
                    lr = Quaternion.Euler(-38f, -18f, -28f);
                    rr = Quaternion.Euler(-38f, 18f, 28f);
                }
                else if (killAttach == "leg" || killAttach == "ankle")
                {
                    l = new Vector3(-0.4f, -0.52f + struggle, 0.72f);
                    r = new Vector3(0.4f, -0.52f - struggle, 0.72f);
                    lr = Quaternion.Euler(-12f, -22f, -38f);
                    rr = Quaternion.Euler(-12f, 22f, 38f);
                }
                else
                {
                    l = new Vector3(-0.3f, -0.12f + brace * 0.12f + struggle, 0.86f);
                    r = new Vector3(0.3f, -0.12f + brace * 0.12f - struggle, 0.86f);
                    lr = Quaternion.Euler(-32f, -10f, -24f);
                    rr = Quaternion.Euler(-32f, 10f, 24f);
                }
            }
            else if (killContact == "bite")
            {
                l = new Vector3(-0.4f, 0.06f, 0.72f);
                r = new Vector3(0.4f, 0.06f, 0.72f);
                lr = Quaternion.Euler(-28f, -8f, -28f);
                rr = Quaternion.Euler(-28f, 8f, 28f);
            }
            else if (killContact == "strike")
            {
                float hit = Mathf.Sin(e * Mathf.PI);
                l = new Vector3(-0.46f, -0.26f, 0.42f + hit * 0.18f);
                r = new Vector3(0.34f, -0.15f, 0.48f + hit * 0.34f);
                lr = Quaternion.Euler(-hit * 24f, -16f, -34f);
                rr = Quaternion.Euler(-hit * 34f, 12f, 26f);
            }
            else if (b.action == "punch")
            {
                float j = Mathf.Sin(e * Mathf.PI);
                r = new Vector3(0.24f, -0.28f + j * 0.18f, 0.55f + j * 0.65f);
                rr = Quaternion.Euler(-j * 24f, j * 12f, -j * 18f);
                l = new Vector3(-0.45f, -0.45f, 0.42f);
            }
            else if (b.action == "push")
            {
                float j = Mathf.Sin(e * Mathf.PI);
                l = new Vector3(-0.3f, -0.3f, 0.55f + j * 0.42f);
                r = new Vector3(0.3f, -0.3f, 0.55f + j * 0.42f);
                lr = Quaternion.Euler(-j * 20f, 0, -j * 14f);
                rr = Quaternion.Euler(-j * 20f, 0, j * 14f);
            }
            else if (b.action == "stagger")
            {
                l = new Vector3(-0.62f + e * 0.18f, -0.22f, 0.34f);
                r = new Vector3(0.62f - e * 0.18f, -0.22f, 0.34f);
                lr = Quaternion.Euler(0, -35f, -40f);
                rr = Quaternion.Euler(0, 35f, 40f);
            }
            else if (b.action == "crawl")
            {
                float a = Mathf.Sin(k * Mathf.PI * 4f) * 0.24f;
                l = new Vector3(-0.3f, -0.55f, 0.35f + a);
                r = new Vector3(0.3f, -0.55f, 0.35f - a);
                lr = Quaternion.Euler(38f, 0, -12f);
                rr = Quaternion.Euler(38f, 0, 12f);
            }
            else if (b.action == "fall" || b.action == "limp")
            {
                l = Vector3.Lerp(l, new Vector3(-0.72f, -0.58f, 0.12f), e);
                r = Vector3.Lerp(r, new Vector3(0.72f, -0.58f, 0.12f), e);
                lr = Quaternion.Euler(0, -18f, -62f);
                rr = Quaternion.Euler(0, 18f, 62f);
            }
            else if (b.action == "scream")
            {
                l = new Vector3(-0.42f, -0.12f, 0.4f);
                r = new Vector3(0.42f, -0.12f, 0.4f);
                lr = Quaternion.Euler(-18f, -12f, -28f);
                rr = Quaternion.Euler(-18f, 12f, 28f);
            }
            float s = 1f - Mathf.Exp(-Time.deltaTime * 14f);
            killArmL.localPosition = Vector3.Lerp(killArmL.localPosition, l, s);
            killArmR.localPosition = Vector3.Lerp(killArmR.localPosition, r, s);
            killArmL.localRotation = Quaternion.Slerp(killArmL.localRotation, lr, s);
            killArmR.localRotation = Quaternion.Slerp(killArmR.localRotation, rr, s);
        }

        void KillEnd()
        {
            if (!killActive) return;
            KillReleaseGrip();
            killDone = true;
            if (killArmL != null) Destroy(killArmL.parent.gameObject);
            killArmL = null;
            killArmR = null;
            var cam = player.cam.transform;
            if (killCamParent != null)
            {
                cam.SetParent(killCamParent, false);
                cam.localPosition = killCamLP;
                cam.localRotation = killCamLR;
            }
            if (player.cam != null)
            {
                player.cam.fieldOfView = killFov0;
                player.cam.rect = killCameraRect0;
                if (killCameraSettingsSaved)
                {
                    var cameraData = player.cam.GetUniversalAdditionalCameraData();
                    cameraData.renderPostProcessing = killPostFx0;
                    cameraData.antialiasing = killAa0;
                    if (killCameraStackSaved)
                    {
                        cameraData.cameraStack.Clear();
                        foreach (var stackedCamera in killCameraStack0)
                            if (stackedCamera != null) cameraData.cameraStack.Add(stackedCamera);
                    }
                    killCameraSettingsSaved = false;
                    killCameraStackSaved = false;
                }
            }
            foreach (var state in killDisabledCameras)
                if (state.item != null) state.item.enabled = state.enabled;
            killDisabledCameras.Clear();
            foreach (var state in killHiddenRenderers)
                if (state.item != null) state.item.enabled = state.enabled;
            killHiddenRenderers.Clear();
            foreach (var state in killHiddenLights)
                if (state.item != null) state.item.enabled = state.enabled;
            killHiddenLights.Clear();
            AudioListener.volume = killVol0;
            sIntro = false;
            sAreaTint = Color.clear;
            sDark = Mathf.Max(sDark, 0.95f);
            sFlash = 0f;
            killWhite = 0f;
            shake = 0f;
            sub = "";
            Time.timeScale = 1f;
            if (killRig != null) killRig.Express("clear");
            player.ViewModel(false);
        }

        void KillCleanup()
        {
            if (killActive) KillEnd();
            if (killKeyLight != null) Destroy(killKeyLight.gameObject);
            killKeyLight = null;
            killActive = false;
            killDone = false;
        }
    }
}
