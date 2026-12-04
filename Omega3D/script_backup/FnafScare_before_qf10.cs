// MX Mortem - FNAF 2 Reimagined-style jumpscare (Claude, Dec 1).
// The MX lunges into the lens on an isolated, lit stage far below the level, so walls, seats and props
// can never block it: a snap in (~0.12 s), a violent shaking scream hold with red eyes / open jaw / angry
// screen, a red flash on the hit, then a hard cut to black and the death screen.
using UnityEngine;

namespace MXMortem
{
    [DefaultExecutionOrder(10001)]
    public class FnafScare : MonoBehaviour
    {
        public string kind;
        public float Length = 1.55f;
        public float Flash { get { return flash; } }
        public float Black { get { return black; } }

        const float SNAP = 0.12f, HOLD_END = 1.25f;

        Camera scareCam;
        Transform root, body, head, model;
        MXFace face;
        float h, dNear, dFar, headY, flash, black, t;
        bool soundDone, stopped;
        Player player;
        Vector3 stage;
        float pitch = 1f;
        System.Random rnd = new System.Random();

        public static FnafScare Play(string kind, Player p)
        {
            if (p == null || p.cam == null) return null;
            var go = new GameObject("FnafScare_" + kind);
            var s = go.AddComponent<FnafScare>();
            if (!s.Build(kind, p)) { Destroy(go); return null; }
            return s;
        }

        bool Build(string k, Player p)
        {
            kind = k; player = p;
            pitch = Jumpscare.PitchFor(k);
            // a private stage well below the level: nothing of the world can get between the MX and the lens
            stage = new Vector3(p.transform.position.x, -400f, p.transform.position.z);
            root = transform; root.position = stage;

            // the old rig is built first (it supplies the materials and Omega's TV screen), then hidden
            var m = new GameObject("scare_model").transform;
            m.SetParent(root, false);
            MXModel.Build(k, m, 1f, null);
            model = m;
            var rig = m.GetComponentInChildren<OmegaRig>();
            var bodyGo = MXM2View.Scare(k, m, rig, 1f);
            if (bodyGo == null) return false;
            body = bodyGo.transform;
            if (rig != null) { rig.Scare(); for (int i = 0; i < 3; i++) rig.Drive(0f, "chase", 0.05f); }

            head = MXM2View.FindBone(bodyGo, "mixamorig:Head", "Head");
            var rends = bodyGo.GetComponentsInChildren<Renderer>(true);
            if (rends.Length == 0) return false;
            var b = rends[0].bounds; for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);
            h = Mathf.Max(0.6f, b.size.y);
            headY = head != null ? head.position.y : b.max.y - h * 0.12f;

            // face the stage camera (which looks along +Z from in front of the MX)
            m.rotation = Quaternion.Euler(0f, 180f, 0f);
            var an = bodyGo.GetComponentInChildren<Animator>();
            if (an != null) { an.speed = 1.15f; an.Play("Scream", 0, 0.05f); }

            // the face: red wide eyes, open jaw, 030 Enraged, 090 angry
            string mx = MXM2View.NameFor(k);
            face = MXFace.Attach(bodyGo, mx, head);
            if (face != null) { face.EyesNow("scare"); face.JawNow(1f); face.SetNow("Enraged"); }

            // framing: from a step back to filling the lens with the face
            dNear = Mathf.Clamp(h * 0.2f, 0.32f, 1.0f);
            dFar = Mathf.Clamp(h * 0.85f, 1.4f, 4f);

            // the stage camera draws over everything (HUD is OnGUI, so it still shows on top)
            var cg = new GameObject("scare_cam");
            cg.transform.SetParent(root, false);
            scareCam = cg.AddComponent<Camera>();
            scareCam.depth = 100f;
            scareCam.clearFlags = CameraClearFlags.SolidColor;
            scareCam.backgroundColor = new Color(0.01f, 0.0f, 0.0f);
            scareCam.nearClipPlane = 0.03f; scareCam.farClipPlane = 60f;
            scareCam.fieldOfView = 62f;
            try { Game.EnablePost(scareCam); } catch { }

            // lights: a hard key from just above the lens, a red rim from behind, a faint fill
            // pale-painted MXs blow out to white under the same key (and bloom): give them less
            float keyK = k == "vellum" ? 0.35f : (k == "allas" || k == "hush" || k == "snicker" || k == "x") ? 0.55f : 1f;
            CamLight(new Vector3(0.18f, 0.28f, 0.05f), 2.4f * keyK, new Color(1f, 0.93f, 0.85f), 4f);
            CamLight(new Vector3(-0.3f, -0.3f, 0f), 0.7f, new Color(0.5f, 0.55f, 0.8f), 4f);
            Light(new Vector3(-0.9f, h * 0.3f, 1.4f), 4f, new Color(1f, 0.08f, 0.05f), h * 2f, false);
            headS = head != null ? head.position : new Vector3(stage.x, headY, stage.z);

            if (player.Hands != null) player.Hands.gameObject.SetActive(false);
            if (PlayerBody.I != null) PlayerBody.I.SetVisible(false);
            Place(0f);
            return true;
        }

        void Light(Vector3 offFromHead, float intensity, Color c, float range, bool camSide)
        {
            var lg = new GameObject("scare_light");
            lg.transform.SetParent(root, false);
            // camera-side lights sit in front of the face (toward -Z), rim lights behind it
            lg.transform.position = new Vector3(stage.x + offFromHead.x, headY + offFromHead.y, stage.z + offFromHead.z - (camSide ? dNear : 0f));
            var l = lg.AddComponent<Light>();
            l.type = LightType.Point; l.intensity = intensity; l.color = c; l.range = range; l.shadows = LightShadows.None;
        }

        Vector3 headS;
        void CamLight(Vector3 local, float intensity, Color c, float range)
        {
            var lg = new GameObject("scare_camlight");
            lg.transform.SetParent(scareCam.transform, false);
            lg.transform.localPosition = local;
            var l = lg.AddComponent<Light>();
            l.type = LightType.Point; l.intensity = intensity; l.color = c; l.range = range; l.shadows = LightShadows.None;
        }

        float Rand() { return (float)rnd.NextDouble() * 2f - 1f; }

        void Place(float tt)
        {
            if (scareCam == null) return;
            // snap in with a slight overshoot, then hold close and shake violently
            float k = Mathf.Clamp01(tt / SNAP);
            float ease = 1f - Mathf.Pow(1f - k, 3f);
            float overshoot = tt < SNAP + 0.08f ? Mathf.Sin(Mathf.Clamp01((tt - SNAP) / 0.08f) * Mathf.PI) * 0.12f : 0f;
            float d = Mathf.Lerp(dFar, dNear, ease) - overshoot * dNear;
            float hold = tt >= SNAP ? 1f : 0f;
            float shake = hold * Mathf.Lerp(1f, 0.55f, Mathf.Clamp01((tt - SNAP) / (HOLD_END - SNAP)));
            Vector3 jit = new Vector3(Rand(), Rand(), 0f) * (0.035f * h * 0.15f) * shake;
            // follow the head as the Scream clip throws it forward: the face stays centred in the lens
            Vector3 hp = head != null ? head.position : new Vector3(stage.x, headY, stage.z);
            headS = Vector3.Lerp(headS, hp, 1f - Mathf.Exp(-Time.deltaTime * 18f));
            Vector3 target = headS + Vector3.up * (0.035f * h);
            Vector3 camPos = target + new Vector3(0f, -0.02f * h, -d) + jit;
            scareCam.transform.position = camPos;
            // anything between the lens and the face (a raised arm, a hand) is clipped away
            scareCam.nearClipPlane = Mathf.Max(0.03f, d * (kind == "exceller" ? 0.55f : 0.3f));
            scareCam.transform.rotation = Quaternion.LookRotation(target - camPos + new Vector3(Rand(), Rand(), 0f) * 0.02f * shake, Vector3.up)
                                          * Quaternion.Euler(0f, 0f, Rand() * 2.5f * shake);
            scareCam.fieldOfView = Mathf.Lerp(62f, 74f, ease) + Rand() * 1.5f * shake;
            // the MX's own head-thrash: small fast yaw/roll twitches on the whole body
            if (model != null) model.rotation = Quaternion.Euler(Rand() * 3f * shake, 180f + Rand() * 6f * shake, Rand() * 5f * shake);
        }

        // called from the dead tick
        public void Tick(float time)
        {
            t = time;
            if (!soundDone)
            {
                soundDone = true;
                MXAudio.Play(pitch < 0.85f ? "hit/roar_b" : "hit/roar_a", 1f, Mathf.Clamp(pitch, 0.55f, 1.5f));
                MXAudio.Play("hit/stinger_metal", 0.8f, Mathf.Clamp(pitch * 1.05f, 0.6f, 1.6f));
                if (Game.I != null) Game.I.Shake(1f);
            }
            flash = t < SNAP ? 0f : Mathf.Clamp01(1f - (t - SNAP) / 0.18f);
            black = t < HOLD_END ? 0f : Mathf.Clamp01((t - HOLD_END) / 0.08f);
        }

        void LateUpdate()
        {
            if (stopped) return;
            Place(t);
            if (face != null) { try { face.EyesNow("scare"); face.JawNow(1f); face.Drive(null, Time.deltaTime); } catch { } }
        }

        public void Stop()
        {
            if (stopped) return;
            stopped = true;
            if (scareCam != null) scareCam.enabled = false;
            if (player != null && player.Hands != null) player.Hands.gameObject.SetActive(true);
            if (PlayerBody.I != null) PlayerBody.I.SetVisible(true);
        }

        void OnDestroy() { Stop(); }
    }
}
