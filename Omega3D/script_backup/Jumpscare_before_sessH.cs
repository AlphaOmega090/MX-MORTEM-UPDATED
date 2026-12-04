// MX Mortem - the FNAF 2 style jumpscare. Every MX kill goes through this one class:
// input is frozen by the dead state, the camera is already snapped at the MX, then the face
// lunges from ~2 m into the lens in 0.35 s, shakes, screeches, flashes red and cuts to black.
using UnityEngine;

namespace MXMortem
{
    public class Jumpscare : MonoBehaviour
    {
        public const float LEN = 1.2f;       // whole scare, then the death screen
        public const float LUNGE = 0.35f;    // 2 m -> in your face
        public const float HOLD_FOV = 26f;   // a telephoto on the face: it fills the frame without the body clipping the lens

        public string kind = "omega";
        public float pitch = 1f;
        public bool usedRig, usedClip;

        Camera cam;
        Transform model;
        OmegaRig rig;
        Transform headT;
        float near0, fov0, headY, startZ, endZ, flash, black, t;
        bool stopped;

        public float Flash { get { return flash; } }
        public float Black { get { return black; } }

        // per-MX screech pitch and how far out it starts (FNAF 2 pacing: a hair further for the big ones)
        public static float PitchFor(string k)
        {
            switch (k)
            {
                case "pup": return 1.55f;
                case "tick": return 1.45f;
                case "snicker": return 1.30f;
                case "hush": return 0.72f;
                case "sudden": return 1.38f;
                case "x": return 0.85f;
                case "echo": return 0.92f;
                case "exceller": return 0.62f;
                case "aagar": return 0.68f;
                case "omega": return 0.78f;
                case "vellum": return 1.18f;
                case "kabob": return 0.95f;
                case "teacher": return 1.05f;
            }
            return 1f;
        }

        public static Jumpscare Play(string k, Player p, Vector3 from)
        {
            if (p == null || p.cam == null) return null;
            var go = new GameObject("Jumpscare_" + k);
            var js = go.AddComponent<Jumpscare>();
            js.Build(k, p.cam);
            // freeze and snap: no drift from whatever the player was doing when it landed
            js.cam.transform.SetPositionAndRotation(p.cam.transform.position, js.cam.transform.rotation);
            return js;
        }

        void Build(string k, Camera c)
        {
            kind = k; cam = c;
            transform.SetParent(cam.transform, false);
            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.identity;
            fov0 = cam.fieldOfView; near0 = cam.nearClipPlane;
            cam.nearClipPlane = 0.05f;

            var m = new GameObject("js_model").transform;
            m.SetParent(transform, false);
            MXModel.Build(k, m, 1f, null);             // the same body the game uses, or its sheet stand-in
            model = m;
            rig = m.GetComponentInChildren<OmegaRig>();
            // the head: a bone called head on the imported rig, else the top of the mesh
            foreach (var tr in m.GetComponentsInChildren<Transform>())
                if (tr != m && tr.name.ToLowerInvariant().Contains("head")) { headT = tr; break; }
            if (headT == null && rig != null && rig.head != null) headT = rig.head;
            usedRig = headT != null;

            float modelH = 2f;
            var rb = m.GetComponentsInChildren<Renderer>();
            if (rb.Length > 0)
            {
                var b = rb[0].bounds; for (int i = 1; i < rb.Length; i++) b.Encapsulate(rb[i].bounds);
                modelH = Mathf.Max(0.3f, b.size.y);
            }
            headY = modelH * 0.80f;
            if (rb.Length > 0)
            {
                var bb = rb[0].bounds; for (int i = 1; i < rb.Length; i++) bb.Encapsulate(rb[i].bounds);
                headY = m.InverseTransformPoint(new Vector3(bb.center.x, bb.max.y - bb.size.y * 0.17f, bb.center.z)).y;
            }
            if (headY < 0.15f) headY = modelH * 0.80f;

            // stay a metre off the face and get the size from the lens: nothing of the body can cross the near plane
            endZ = 1.15f;
            startZ = endZ + 1.0f;
            pitch = PitchFor(k);

            m.localRotation = Quaternion.Euler(0, 180f, 0);
            m.localPosition = new Vector3(0, -headY, startZ);
            if (rig != null)
            {
                rig.Scare();                            // eyes wide, jaw open, the horror twitch
                rig.ExpressKill("lunge", 1.2f);          // its own lunge pose, arms thrown at the lens
                usedClip = rig.ExpressName == "lunge";
            }
            Sfx.Play(k, 1f, pitch);                     // the MX's own voice, pitched up per MX
            Sfx.Play("scream", 0.9f, Mathf.Clamp(pitch * 1.05f, 0.5f, 2f));
            flash = 1f;
        }

        public void Tick(float time)
        {
            if (cam == null || model == null) return;
            t = time;
            float k = Mathf.Clamp01(t / LUNGE);
            float e = 1f - Mathf.Pow(1f - k, 3f);        // slams in, then stops dead
            float z = Mathf.Lerp(startZ, endZ, e);
            float amp = 0.012f + 0.05f * e;
            float jx = Random.Range(-amp, amp), jy = Random.Range(-amp, amp);
            float roll = Random.Range(-2.5f, 2.5f) * e, yawJ = Random.Range(-2.5f, 2.5f) * e;
            // anchor on the head bone every frame: the lunge pose moves the head, the lens must stay on the face
            // steer the head onto the lens in camera space: the lunge pose can move it, the shot must not lose it
            if (headT != null)
            {
                Vector3 headCam = transform.InverseTransformPoint(headT.position);
                Vector3 want = new Vector3(0f, -0.02f, z);
                model.localPosition += (want - headCam) * Mathf.Clamp01(Time.deltaTime * 45f + 0.35f);
                model.localPosition = new Vector3(model.localPosition.x + jx, model.localPosition.y + jy, model.localPosition.z);
            }
            else model.localPosition = new Vector3(jx, -headY + jy, z);
            model.localRotation = Quaternion.Euler(-1.5f * e, 180f + yawJ, roll);
            cam.fieldOfView = Mathf.Lerp(fov0, HOLD_FOV, e);
            flash = t < 0.06f ? 1f : Mathf.Max(0f, 1f - (t - 0.06f) / 0.30f);
            black = Mathf.Clamp01((t - 1.00f) / 0.16f);   // cut, not a fade
        }

        public void Stop()
        {
            if (stopped) return;
            stopped = true;
            if (cam != null) { cam.nearClipPlane = near0; cam.fieldOfView = fov0; }
            if (rig != null) rig.Express("clear");
        }

        void OnDestroy() { Stop(); }
    }
}
