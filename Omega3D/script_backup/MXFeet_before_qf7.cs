// MX Mortem - makes the MXs' animations sit properly in the world:
//  * feet plant on the floor while they're on the ground (two-bone leg IK), instead of sliding or floating
//  * the walk / run speed tunes itself to how fast the MX really moves, so the stride matches the ground
//  * the body leans into turns, and the chest breathes when standing still
// Runs after OmegaRig's own LateUpdate (posture, head tracking).
using System.Collections.Generic;
using UnityEngine;

namespace MXMortem
{
    [DefaultExecutionOrder(200)]
    public class MXFeet : MonoBehaviour
    {
        public OmegaRig rig;
        public string who = "";
        [System.NonSerialized] public MXProfile prof;
        float seed;
        Animator anim;
        Transform root, lThigh, lKnee, lFoot, rThigh, rKnee, rFoot, chest, model;
        bool ok;
        float ankleL = 0.1f, ankleR = 0.1f, restSet;
        Vector3 lastRoot; float yawLast, lean, pitchLean;
        // per foot: locked spot while planted
        readonly bool[] planted = new bool[2];
        readonly Vector3[] lockPos = new Vector3[2];
        readonly Vector3[] lastAnimFoot = new Vector3[2];
        float breathe;
        public static bool on = true;   // the tests can switch it off to compare
        public float slideAvg; public int slideSamples;
        readonly float[] lockW = new float[2];
        readonly Vector3[] lastLock = new Vector3[2];          // how fast a foot on the ground slides across the floor (m/s), for the tests
        float slideSum, slideN;
        readonly Vector3[] postFoot = new Vector3[2];

        // learned stride speed multipliers, per MX + clip (shared by every MX of that kind)
        static readonly Dictionary<string, float> mul = new Dictionary<string, float>();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { mul.Clear(); }
        public static float Mul(string who, string clip)
        {
            if (string.IsNullOrEmpty(clip) || !(clip.StartsWith("MX_") || clip == "Crawl" || clip == "Run")) return 1f;
            if (!on) return 1f;
            float m; return mul.TryGetValue(who + "/" + clip, out m) ? m : 1f;
        }

        void Start()
        {
            anim = rig != null ? rig.anim : GetComponentInChildren<Animator>();
            if (anim == null || !anim.isHuman) return;
            lThigh = anim.GetBoneTransform(HumanBodyBones.LeftUpperLeg); lKnee = anim.GetBoneTransform(HumanBodyBones.LeftLowerLeg); lFoot = anim.GetBoneTransform(HumanBodyBones.LeftFoot);
            rThigh = anim.GetBoneTransform(HumanBodyBones.RightUpperLeg); rKnee = anim.GetBoneTransform(HumanBodyBones.RightLowerLeg); rFoot = anim.GetBoneTransform(HumanBodyBones.RightFoot);
            chest = anim.GetBoneTransform(HumanBodyBones.Chest) ?? anim.GetBoneTransform(HumanBodyBones.Spine);
            root = transform;
            model = transform.parent;   // the "body" transform under the Enemy
            ok = lThigh && lKnee && lFoot && rThigh && rKnee && rFoot;
            lastRoot = root.position; yawLast = root.eulerAngles.y;
            prof = MXProfile.For(who);
            seed = Random.value * 100f;
            ankleL = ankleR = 0.3f;
        }

        // the floor under a point (falls back to the MX's own height)
        static readonly RaycastHit[] hits = new RaycastHit[8];
        Transform owner;
        float Ground(Vector3 p)
        {
            if (owner == null) { var en = GetComponentInParent<Enemy>(); owner = en != null ? en.transform : root; }
            int n = Physics.RaycastNonAlloc(p + Vector3.up * 0.9f, Vector3.down, hits, 1.8f, ~(1 << 2), QueryTriggerInteraction.Ignore);
            float best = float.NegativeInfinity;
            for (int k = 0; k < n; k++)
            {
                if (hits[k].transform.IsChildOf(owner)) continue;   // never stand on our own body
                if (hits[k].point.y > best) best = hits[k].point.y;
            }
            return best > float.NegativeInfinity ? best : root.position.y;
        }

        void LateUpdate()
        {
            if (!ok || anim == null || !anim.enabled) return;
            float dt = Mathf.Max(Time.deltaTime, 0.0001f);
            var cam = Camera.main;
            if (cam != null && (cam.transform.position - root.position).sqrMagnitude > 40f * 40f) { lastRoot = root.position; return; }   // far away: not worth it

            Vector3 vel = (root.position - lastRoot) / dt; vel.y = 0f;
            lastRoot = root.position;
            float spd = vel.magnitude;
            string clip = rig != null ? rig.CurName() : "";
            float gL = Ground(lFoot.position), gR = Ground(rFoot.position);

            // ---- the stance foot's slide tells us if the stride is too slow or too fast
            if (spd > 0.4f)
            {
                Vector3 dir = vel / spd;
                for (int i = 0; i < 2; i++)
                {
                    var f = i == 0 ? lFoot : rFoot;
                    Vector3 fv = (f.position - lastAnimFoot[i]) / dt; fv.y = 0f;
                    bool low = f.position.y - (i == 0 ? gL : gR) < (i == 0 ? ankleL : ankleR) + 0.06f;
                    if (low && lastAnimFoot[i] != Vector3.zero)
                    {
                        float along = Vector3.Dot(fv, dir);          // + = foot dragged forward (stride too slow), - = feet outrunning the body
                        string key = who + "/" + clip;
                        float m = mul.TryGetValue(key, out var mm) ? mm : 1f;
                        m = Mathf.Clamp(m * (1f + Mathf.Clamp(along / Mathf.Max(spd, 0.5f), -1f, 1f) * dt * 0.8f), 0.45f, 2.2f);
                        if (clip.StartsWith("MX_") || clip == "Crawl" || clip == "Run") mul[key] = m;

                    }
                }
            }
            lastAnimFoot[0] = lFoot.position; lastAnimFoot[1] = rFoot.position;

            // ---- learn each ankle's height above the floor: the lowest it goes (relaxing slowly so a pose change is picked up)
            ankleL = Mathf.Max(0.02f, Mathf.Min(ankleL + dt * 0.03f, lFoot.position.y - gL));
            ankleR = Mathf.Max(0.02f, Mathf.Min(ankleR + dt * 0.03f, rFoot.position.y - gR));

            // ---- plant the feet
            if (on)
            {
                PlantFoot(0, lThigh, lKnee, lFoot, ankleL, spd);
                PlantFoot(1, rThigh, rKnee, rFoot, ankleR, spd);
            }
            // ---- measure: a foot that's on the ground should not move across the floor
            if (spd > 0.4f)
                for (int i = 0; i < 2; i++)
                {
                    var f = i == 0 ? lFoot : rFoot;
                    bool onFloor = f.position.y - Ground(f.position) < (i == 0 ? ankleL : ankleR) + 0.06f;
                    if (onFloor && postFoot[i] != Vector3.zero)
                    {
                        Vector3 mv = (f.position - postFoot[i]) / dt; mv.y = 0f;
                        slideSum += mv.magnitude; slideN++; slideSamples++;
                        if (slideN >= 60f) { slideAvg = slideSum / slideN; slideSum = 0f; slideN = 0f; }
                    }
                }
            postFoot[0] = lFoot.position; postFoot[1] = rFoot.position;

            // ---- lean into turns and speed changes
            float yaw = root.eulerAngles.y;
            float turn = Mathf.DeltaAngle(yawLast, yaw) / dt; yawLast = yaw;
            lean = Mathf.Lerp(lean, Mathf.Clamp(-turn * 0.035f * Mathf.Clamp01(spd / 2f), -9f, 9f), 1f - Mathf.Exp(-dt * 6f));
            pitchLean = Mathf.Lerp(pitchLean, Mathf.Clamp(spd * 1.2f, 0f, 6f), 1f - Mathf.Exp(-dt * 3f));
            if (model != null && model.GetComponentInParent<Enemy>() != null) model.localRotation = Quaternion.Euler(pitchLean, 0f, lean);

            // ---- breathing when still
            if (chest != null)
            {
                breathe += dt;
                float still = spd < 0.2f ? 1f : 0.3f;
                float b = Mathf.Sin(breathe * 1.6f) * prof.breath * still;
                float t = Time.time * 0.4f;
                float nx = (Mathf.PerlinNoise(seed, t) - 0.5f) * 2f * prof.sway * still;
                float nz = (Mathf.PerlinNoise(seed + 10f, t) - 0.5f) * 2f * prof.sway * still;
                chest.rotation = Quaternion.AngleAxis(b, root.right) * Quaternion.AngleAxis(nx, root.up) * Quaternion.AngleAxis(nz, root.forward) * chest.rotation;
            }
        }

        void PlantFoot(int i, Transform thigh, Transform knee, Transform foot, float ankle, float spd)
        {
            float ground = Ground(foot.position);
            bool down = foot.position.y - ground < ankle + 0.06f;
            if (down && !planted[i]) { planted[i] = true; lockPos[i] = new Vector3(foot.position.x, ground + ankle, foot.position.z); }
            if (!down) planted[i] = false;
            float reach = (thigh.position - knee.position).magnitude + (knee.position - foot.position).magnitude;
            if (planted[i] && spd > 0.1f && (new Vector2(lockPos[i].x - foot.position.x, lockPos[i].z - foot.position.z)).magnitude > reach * 0.55f) planted[i] = false;   // don't over-stretch: let it go
            // ease in/out of the lock so a foot never pops
            lockW[i] = Mathf.MoveTowards(lockW[i], planted[i] ? 1f : 0f, Time.deltaTime / 0.1f);
            if (planted[i]) lastLock[i] = lockPos[i];
            Vector3 free = new Vector3(foot.position.x, Mathf.Max(foot.position.y, ground + ankle), foot.position.z);   // swinging: just keep it above the floor
            Vector3 locked = new Vector3(lastLock[i].x, ground + ankle, lastLock[i].z);
            Vector3 target = lockW[i] > 0f && lastLock[i] != Vector3.zero ? Vector3.Lerp(free, locked, lockW[i] * lockW[i] * (3f - 2f * lockW[i])) : free;
            if ((target - foot.position).sqrMagnitude < 0.0004f) return;
            Quaternion footRot = foot.rotation;
            TwoBone(thigh, knee, foot, target);
            foot.rotation = footRot;   // keep the ankle as animated
        }

        // two-bone IK (thigh-knee-foot) keeping the knee bending the way it already bends
        static void TwoBone(Transform a, Transform b, Transform c, Vector3 t)
        {
            Vector3 ap = a.position, bp = b.position, cp = c.position;
            float lab = (bp - ap).magnitude, lcb = (cp - bp).magnitude;
            if (lab < 1e-4f || lcb < 1e-4f) return;
            float lat = Mathf.Clamp((t - ap).magnitude, 0.01f, lab + lcb - 0.001f);
            float acab0 = Mathf.Acos(Mathf.Clamp(Vector3.Dot((cp - ap).normalized, (bp - ap).normalized), -1f, 1f));
            float babc0 = Mathf.Acos(Mathf.Clamp(Vector3.Dot((ap - bp).normalized, (cp - bp).normalized), -1f, 1f));
            float acat0 = Mathf.Acos(Mathf.Clamp(Vector3.Dot((cp - ap).normalized, (t - ap).normalized), -1f, 1f));
            float acab1 = Mathf.Acos(Mathf.Clamp((lcb * lcb - lab * lab - lat * lat) / (-2f * lab * lat), -1f, 1f));
            float babc1 = Mathf.Acos(Mathf.Clamp((lat * lat - lab * lab - lcb * lcb) / (-2f * lab * lcb), -1f, 1f));
            Vector3 axis0 = Vector3.Cross(cp - ap, bp - ap);
            if (axis0.sqrMagnitude < 1e-8f) axis0 = a.right;
            axis0.Normalize();
            Vector3 axis1 = Vector3.Cross(cp - ap, t - ap);
            Quaternion agr = a.rotation, bgr = b.rotation;
            a.localRotation = a.localRotation * Quaternion.AngleAxis((acab1 - acab0) * Mathf.Rad2Deg, Quaternion.Inverse(agr) * axis0);
            b.localRotation = b.localRotation * Quaternion.AngleAxis((babc1 - babc0) * Mathf.Rad2Deg, Quaternion.Inverse(bgr) * axis0);
            if (axis1.sqrMagnitude > 1e-8f) a.localRotation = a.localRotation * Quaternion.AngleAxis(acat0 * Mathf.Rad2Deg, Quaternion.Inverse(agr) * axis1.normalized);
        }
    }
}
