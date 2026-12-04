// MX Mortem - the shared jumpscare driver (SESSION H). The choreography itself lives in
// JumpscareChoreo.cs; this builds the body on the lens, samples the sequence on the real rig every
// LateUpdate, frames the face by construction, drives the camera, the hands and the beats.
using UnityEngine;

namespace MXMortem
{
    [DefaultExecutionOrder(10000)]   // after OmegaRig's own LateUpdate, so our bone offsets are the last word
    public class Jumpscare : MonoBehaviour
    {
        public const float LUNGE = 0.35f;

        public string kind = "omega";
        public float pitch = 1f;
        public bool usedRig, usedClip;
        public float Length = 1.35f;
        public JumpscareChoreo.Seq seq;
        public string faceName = "none";
        public GameObject scareBody;   // SESSION QF: the Mixamo mesh the player actually sees
        Renderer[] allRend;
        Renderer[] headRend;
        bool faceIsScreen;

        Camera cam;
        float modelTop, modelBottom;
        Player player;
        Transform model;
        OmegaRig rig;
        Transform face;
        float near0, fov0, flash, black, t0, t;
        bool stopped;
        Vector3 camHome;
        Quaternion camHomeRot, modelHomeRot;
        Transform[] bones;
        Quaternion[] binds;
        int[] trackIdx;
        Vector3 handsHome; Quaternion handsHomeRot; bool handsOn;
        bool hitSent;
        float pull, pullNow, hitNow;
        bool[] beatDone = new bool[4];

        public float Flash { get { return flash; } }
        public float Black { get { return black; } }

        public static float PitchFor(string k)
        {
            switch (k)
            {
                case "pup": return 1.55f; case "tick": return 1.45f; case "snicker": return 1.30f;
                case "hush": return 0.72f; case "sudden": return 1.38f; case "x": return 0.85f;
                case "echo": return 0.92f; case "exceller": return 0.62f; case "aagar": return 0.68f;
                case "omega": return 0.78f; case "vellum": return 1.18f; case "kabob": return 0.95f;
                case "teacher": return 1.05f;
            }
            return 1f;
        }

        public static Jumpscare Play(string k, Player p, Vector3 from)
        {
            if (p == null || p.cam == null) return null;
            var go = new GameObject("Jumpscare_" + k);
            var js = go.AddComponent<Jumpscare>();
            js.Build(k, p);
            return js;
        }

        void Build(string k, Player p)
        {
            kind = k; player = p; cam = p.cam;
            seq = JumpscareChoreo.For(k);
            Length = seq.len;
            pitch = PitchFor(k);
            transform.SetParent(cam.transform, false);
            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.identity;
            fov0 = cam.fieldOfView; near0 = cam.nearClipPlane;
            cam.nearClipPlane = 0.05f;
            camHome = cam.transform.localPosition; camHomeRot = cam.transform.localRotation;

            var m = new GameObject("js_model").transform;
            m.SetParent(transform, false);
            MXModel.Build(k, m, 1f, null);
            model = m;
            rig = m.GetComponentInChildren<OmegaRig>();
            face = JumpscareChoreo.FaceOf(k, m);
            if (face == null)
            {
                var rb = m.GetComponentsInChildren<Renderer>();
                if (rb.Length > 0)
                {
                    var b = rb[0].bounds; for (int i = 1; i < rb.Length; i++) b.Encapsulate(rb[i].bounds);
                    var marker = new GameObject("js_face").transform;
                    marker.SetParent(m, false);
                    marker.position = new Vector3(b.center.x, b.max.y - b.size.y * 0.14f, b.center.z);
                    face = marker;
                }
            }
            faceName = face != null ? face.name : "none";
            faceIsScreen = faceName.ToLowerInvariant().Contains("screen");
            allRend = m.GetComponentsInChildren<Renderer>();
            var hl = new System.Collections.Generic.List<Renderer>();
            string[] hw = { "head", "hair", "face", "jaw", "eye", "glass", "mouth", "teeth", "tongue", "brow", "snout", "muzzle", "ear", "horn", "antler", "crown", "hat", "cap", "chef", "toque", "mask", "visor", "screen", "monitor" };
            foreach (var tr in m.GetComponentsInChildren<Transform>())
            {
                var n = tr.name.ToLowerInvariant();
                bool match = false;
                foreach (var w in hw) if (n.Contains(w)) { match = true; break; }
                if (!match) continue;
                foreach (var rr in tr.GetComponentsInChildren<Renderer>()) if (!hl.Contains(rr)) hl.Add(rr);
            }
            headRend = hl.ToArray();
            if (allRend.Length > 0)
            {
                var mb = allRend[0].bounds;
                for (int i = 1; i < allRend.Length; i++) mb.Encapsulate(allRend[i].bounds);
                modelTop = mb.max.y; modelBottom = mb.min.y;
            }
            // SESSION QF: the Mixamo body is what lunges into the lens. The old rig keeps running the
            // choreography underneath (hidden), so every character still moves the way its own sequence
            // says, while the mesh and the clips the player sees are the real MX's.
            scareBody = MXM2View.Scare(k, m, rig, 1f);
            if (scareBody != null)
            {
                var sa = scareBody.GetComponentInChildren<Animator>();
                if (sa != null) { sa.speed = 1f; sa.CrossFade("Attack", 0.08f, 0, 0f); }
                var mh = MXM2View.FindBone(scareBody, "mixamorig:Head", "Head");
                if (mh != null) { face = mh; faceName = "mixamorig:Head"; faceIsScreen = false; }
            }
            modelHomeRot = m.localRotation = Quaternion.Euler(0, 180f, 0);
            m.localPosition = new Vector3(0, 0, 3f);

            // cache every bone we are going to pose, with the bind rotation we offset from
            var list = new System.Collections.Generic.List<Transform>();
            var bl = new System.Collections.Generic.List<Quaternion>();
            var ti = new System.Collections.Generic.List<int>();
            for (int bi = 0; bi < seq.bones.Length; bi++)
            {
                var track = seq.bones[bi];
                Transform bt = null;
                string want = track.bone.ToLowerInvariant();
                if (want == "@self") bt = m;
                else
                {
                    foreach (var tr in m.GetComponentsInChildren<Transform>())
                    {
                        var n = tr.name.ToLowerInvariant();
                        if (!n.Contains(want)) continue;
                        if (want == "leftarm" && n.Contains("fore")) continue;
                        if (want == "rightarm" && n.Contains("fore")) continue;
                        bt = tr; break;
                    }
                }
                if (bt == null) continue;
                list.Add(bt); bl.Add(bt.localRotation); ti.Add(bi);
            }
            bones = list.ToArray(); binds = bl.ToArray(); trackIdx = ti.ToArray();
            usedRig = bones.Length > 0;
            usedClip = rig != null;
            if (rig != null) { rig.Scare(); }

            // the technician's hands react too
            if (player.Hands != null)
            {
                handsOn = player.Hands.gameObject.activeSelf;
                player.Hands.gameObject.SetActive(true);
                handsHome = player.Hands.localPosition; handsHomeRot = player.Hands.localRotation;
            }
            // the technician's own body comes on show for the scare and takes the hit with the arms
            if (PlayerBody.I != null) PlayerBody.I.ScareOn(true);
            Sfx.Play("whoosh", 0.35f, 1.15f);
            flash = 0f;
        }

        // called from the dead tick: time-based audio + the overlay values
        public void Tick(float time)
        {
            t = time;
            if (seq == null) return;
            var b = seq.beats;
            if (!beatDone[0] && t >= b[0] * 0.6f) { beatDone[0] = true; Sfx.Play("creak", 0.6f, pitch * 1.1f); }
            if (!beatDone[1] && t >= b[1])
            {
                beatDone[1] = true; Sfx.Play(kind, 1f, pitch); Sfx.Play(seq.clip, 0.8f, Mathf.Clamp(pitch * 1.05f, 0.5f, 2f));
                // the lunge becomes the scream: the MX's own Scream clip takes over from Attack
                if (scareBody != null)
                {
                    var sa = scareBody.GetComponentInChildren<Animator>();
                    if (sa != null) sa.CrossFade("Scream", 0.12f, 0, 0f);
                }
            }
            if (!beatDone[2] && t >= b[2]) { beatDone[2] = true; Sfx.Play("stomp", 0.5f, pitch * 0.9f); }
            if (!beatDone[3] && t >= b[3])
            {
                beatDone[3] = true; Sfx.Play("slam", 0.9f, pitch); Sfx.Play("zap", 0.5f, 0.6f);
                // SESSION P11: the hit beat is the impact frame - three frames of stamped black and
                // white, inverted on the alternate one, with speed lines bursting from the face
                ImpactFrame.Fire(face != null ? face.position : transform.position + transform.forward * 1f, cam, 0.09f);
                flash = 0f;
            }
            flash = Mathf.Max(0f, flash - Time.deltaTime * 7f);
            black = Mathf.Clamp01((t - (Length - 0.18f)) / 0.16f);
        }

        void LateUpdate()
        {
            if (stopped || cam == null || model == null || seq == null) return;
            float tt = t;
            // 1) pose the bones (offsets on top of the bind rotation)
            for (int i = 0; i < bones.Length; i++)
            {
                Vector3 e = JumpscareChoreo.Sample(seq.bones[trackIdx[i]].keys, tt);
                bones[i].localRotation = binds[i] * Quaternion.Euler(e.x, e.y, e.z);
            }
            // 2) the camera takes the hit FIRST: the face is framed inside the camera's final pose,
            //    so a whip, a tilt or a floor knock can never throw the face out of composition
            cam.transform.localPosition = camHome + JumpscareChoreo.Sample(seq.camPos, tt);
            Vector3 cr = JumpscareChoreo.Sample(seq.camRot, tt);
            // haul the head down with the body: the technician's own chest and knocked-out legs come
            // into the lower frame. The face is pinned afterwards, so the composition holds.
            pullNow = Mathf.Lerp(pullNow, hitSent ? 0f : pull, Time.deltaTime * 6f);
            hitNow = hitSent ? Mathf.Lerp(hitNow, 1f, Time.deltaTime * 5f) : 0f;
            cr.x += 34f * pullNow + 26f * hitNow;
            cam.transform.localRotation = camHomeRot * Quaternion.Euler(cr.x, cr.y, cr.z);
            float u = Mathf.Clamp01(tt / Mathf.Max(0.01f, seq.beats[1]));
            cam.fieldOfView = Mathf.Lerp(seq.fov0, seq.fov1, u * u * (3f - 2f * u) * 0.35f + u * 0.65f);
            // 3) put the FACE exactly where the sequence wants it, clamped into the frame with margin
            Vector3 aim = JumpscareChoreo.Sample(seq.aim, tt);
            Vector3 anchor = face != null ? face.position : Vector3.zero;
            float standoff = seq.minZ;
            if (!faceIsScreen && face != null)
            {
                // The rigs' Head bone sits at the base of the skull, so the face is a fixed fraction of
                // the body ABOVE it. Frame that point, and stand back in proportion to the body so a 4 m
                // MX and a 2 m MX both fill the lens by the same amount.
                float mh = Mathf.Max(1f, modelTop - modelBottom);
                anchor = face.position + Vector3.up * (Mathf.Abs(seq.faceUp) > 0.001f ? seq.faceUp : 0.075f * mh);
                standoff = Mathf.Min(3.2f, Mathf.Max(standoff, 0.80f * mh));
            }
            aim.z = Mathf.Max(aim.z, standoff);
            float halfV = Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) * Mathf.Max(0.2f, aim.z) * 0.62f;
            aim.y = Mathf.Clamp(aim.y, -halfV, halfV);
            float halfH = halfV * Mathf.Max(0.5f, cam.aspect) * 1.15f;
            aim.x = Mathf.Clamp(aim.x, -halfH, halfH);
            if (face != null)
            {
                Vector3 faceCam = transform.InverseTransformPoint(anchor);
                model.localPosition += aim - faceCam;
            }
            // 4) the technician's hands: up to block, then knocked away on the impact
            if (player != null && player.Hands != null && handsOn)
            {
                bool hit = tt >= seq.beats[3];
                float k2 = Mathf.Clamp01(tt / 0.25f);
                Vector3 up = new Vector3(0f, 0.16f, -0.06f);
                Vector3 away = new Vector3(Mathf.Sin(pitch * 9f) * 0.34f, -0.10f, -0.14f);
                player.Hands.localPosition = handsHome + (hit ? away : up * k2);
                player.Hands.localRotation = handsHomeRot * Quaternion.Euler(hit ? 55f : -18f * k2, hit ? 18f : 0f, hit ? 22f : 0f);
                // the body is pulled toward the attacker as it closes in, then its legs are knocked out
                if (PlayerBody.I != null)
                {
                    if (hit)
                    {
                        if (!hitSent) { hitSent = true; PlayerBody.I.HeavyHit(Mathf.Sin(pitch * 9f) >= 0f ? 1f : -1f); }
                    }
                    else
                    {
                        pull = Mathf.Clamp01((tt - seq.beats[0]) / Mathf.Max(0.05f, seq.beats[1] - seq.beats[0]));
                        PlayerBody.I.Grab(pull);
                    }
                }
            }
        }

        public void Stop()
        {
            if (stopped) return;
            stopped = true;
            if (cam != null) { cam.nearClipPlane = near0; cam.fieldOfView = fov0; cam.transform.localPosition = camHome; cam.transform.localRotation = camHomeRot; }
            if (player != null && player.Hands != null && handsOn)
            {
                player.Hands.localPosition = handsHome;
                player.Hands.localRotation = handsHomeRot;
            }
            if (bones != null) for (int i = 0; i < bones.Length; i++) if (bones[i] != null) bones[i].localRotation = binds[i];
            if (rig != null) rig.Express("clear");
            if (PlayerBody.I != null) PlayerBody.I.ScareOn(false);
        }

        void OnDestroy() { Stop(); }
    }
}
