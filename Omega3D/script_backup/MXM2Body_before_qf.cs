// SESSION M2 - the bridge between an MX body built by OmegaRig (read-only) and the Mixamo rig that
// actually gets drawn. Attached by MXModel.Build right after OmegaRig.Build, so every in-game MX
// (Enemy.model) and the tour studio run the same code. OmegaRig keeps running underneath - it owns the
// logic, the colliders and the nav - but its renderers are hidden and the Mixamo body is what you see.
using System.Collections.Generic;
using UnityEngine;

namespace MXMortem
{
    [DefaultExecutionOrder(150)]   // after OmegaRig's LateUpdate (posture, head tracking), before MXFeet
    public class MXM2Body : MonoBehaviour
    {
        public static bool forceAttach;      // the tour builds MXs with no Enemy above them
        public static string forceState = ""; // the tour's studio gallery drives the states itself
        public static float forceSpeed;
        public static int attached;           // how many bodies this run swapped (a test hook)

        public OmegaRig rig;        // the hidden original
        public string kind;         // the MX kind ("aagar", "omega", ...)
        public string mx;           // the Mixamo folder name ("Aagar", "Omega090", ...)
        public GameObject body;     // the drawn Mixamo body
        public Animator anim;
        public Transform head;      // mixamorig:Head - the jumpscare face aim and the TV hang off this
        public Transform footL, footR;   // the toes, for the foot-plant / slide test (SESSION P2)
        public float height = 2f;   // the AUTHORED height this MX is drawn at
        public float authored;      // the design-sheet height before any cutscene scale
        public string clip = "";    // the state currently playing
        public float animRate = 1f;  // the playback rate the speed matcher settled on

        Enemy enemy;
        Vector3 lastPos;
        float speed;
        bool measured;
        int fits;   // SESSION P2: frames spent squaring the drawn body to the authored height

        // SESSION P2: how far the clip itself carries a planted foot per second at anim.speed 1. Measured
        // per MX by the mxchase tour (the toe, played at 1x with the body held still) and registered
        // here, because "authored for a 1.8 m performer" turned out to be a bad guess: the exported
        // controllers all run their own stride. Without a measurement the height guess still applies.
        // SESSION P2: the ground speed a clip really covers at anim.speed 1, in metres per second, per
        // MX and per state, as measured by the mxchase tour. The height guess below is only a fallback:
        // the exported controllers carry very different strides (Snickee's run covers ~1.5 m/s at 1x
        // while the guess assumes nearly 9), which is exactly what made the feet skate.
        static readonly Dictionary<string, float> Stride = new Dictionary<string, float>();

        // Measured (Omega3D/tour, SESSION P2 mxchase) by playing each clip at 1x on a still MX and reading
        // the ankle: metres per second of ground the clip covers. The tour re-measures and registers the
        // same figures at runtime, so this table is the shipped default, not a one-off.
        static MXM2Body()
        {
            Set("Aagar", 2.95f, 2.76f); Set("Allas", 1.91f, 4.49f); Set("Echo", 0.54f, 3.56f);
            Set("Exceller", 3.92f, 9.37f); Set("Hush", 1.99f, 4.87f); Set("Kabob", 2.29f, 3.79f);
            Set("Omega090", 1.09f, 5.83f); Set("Snickee", 1.25f, 3.86f); Set("Sudden", 3.94f, 10.95f);
            Set("Omega030", 0f, 3.07f); Set("Tick", 1.25f, 3.64f); Set("X", 4.28f, 3.51f);
            Set("Vellum", 3.65f, 3.72f);
        }
        static void Set(string mx, float walk, float run)
        {
            if (walk > 0.35f) Stride[mx + "|Walk"] = walk;
            if (run > 0.35f) Stride[mx + "|Run"] = run;
        }

        public static bool forceMeasure;   // the tour plays a clip at 1x, to read the feet without the AI

        public static void RegisterStride(string mx, string clip, float metresPerSecond)
        {
            if (string.IsNullOrEmpty(mx) || metresPerSecond < 0.35f || metresPerSecond > 20f) return;
            Stride[mx + "|" + clip] = metresPerSecond;
        }

        static float RefSpeed(string mx, string state, float h)
        {
            float m;
            if (mx != null && Stride.TryGetValue(mx + "|" + state, out m)) return m;
            float k = Mathf.Clamp(h / 1.8f, 0.5f, 3f);
            if (state == "Walk") return 1.45f * k;
            if (state == "Run") return 4.30f * k;
            return 1f;
        }

        // SESSION P2: the heights the turnaround sheets authored, and the very numbers OmegaRig sizes
        // its own models with. The Mixamo body is scaled to exactly this - not to the old body's
        // renderer bounds, which included hair, hats and Omega 090's TV bezel and so came out about a
        // tenth too tall on every MX. Omega 090 keeps OmegaRig's own 4.6 m (it towers over the others).
        public static float AuthoredHeight(string kind)
        {
            switch (kind)
            {
                case "omega": return 4.6f;   // OmegaRig.HEIGHT
                case "aagar": return 3.4f;   // 11 ft
                case "kabob": return 3.8f;   // ~12.5 ft
                case "teacher": return 3.3f; // Omega 030, 7 ft on top of the plinth
                case "snicker": return 3.75f;
            }
            float h = OmegaRig.SheetHeight(kind, 0f);
            return h > 0f ? h : 0f;
        }

        // Swaps the visible body of an MX that OmegaRig just built. Returns the new body, or null when
        // this MX has no Mixamo rig or sits inside a cutscene that poses the original skeleton itself.
        public static MXM2Body Attach(Transform parent, OmegaRig rig, Transform builtHead, string kind, float scale = 1f)
        {
            if (!forceAttach && !IsLiveMx(parent)) return null;
            string mxName = MXM2View.NameFor(kind);
            if (mxName == null) return null;
            if (rig == null) return null;

            // SESSION P2: draw the AUTHORED height. What the old rig's bounds measured is kept as a
            // fallback (and printed), but it is no longer the target: those bounds wrapped hair, hats
            // and the TV bezel, which is where the ~10% oversize came from.
            float measured = 0f;
            var b = new Bounds(); bool any = false;
            foreach (var r in rig.GetComponentsInChildren<Renderer>(true))
            {
                if (r == null || r.name.StartsWith("Screen")) continue;
                if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
            }
            if (any) measured = b.size.y;
            if (measured < 0.6f || measured > 8f) measured = 0f;
            float auth = AuthoredHeight(kind);
            float h = auth * Mathf.Max(0.01f, scale);
            if (h < 0.6f) h = measured > 0f ? measured : 2.6f;

            var go = new GameObject("m2_body").transform;
            go.SetParent(parent, false);
            var bod = go.gameObject.AddComponent<MXM2Body>();
            bod.kind = kind; bod.mx = mxName; bod.rig = rig; bod.height = h; bod.authored = auth;
            Debug.Log("M2BODY " + kind + " mx=" + mxName + " authored=" + auth.ToString("0.00") +
                      " scale=" + scale.ToString("0.00") + " drawn=" + h.ToString("0.00") +
                      " measured=" + measured.ToString("0.00"));
            if (!bod.BuildBody(go, builtHead)) { Object.Destroy(go.gameObject); return null; }

            // the original is now only a puppet: hide what it draws, keep what it does
            foreach (var r in rig.GetComponentsInChildren<Renderer>(true)) if (r != null) r.enabled = false;
            attached++;
            return bod;
        }

        // Only living MXs are swapped. The jumpscare and kill-cutscene copies are posed bone by bone by
        // JumpscareChoreo / KillCutscene on the original skeleton, so they keep the original body.
        static bool IsLiveMx(Transform parent)
        {
            for (var t = parent; t != null; t = t.parent)
            {
                if (t.name.IndexOf("Jumpscare", System.StringComparison.OrdinalIgnoreCase) >= 0) return false;
                if (t.name.IndexOf("js_model", System.StringComparison.OrdinalIgnoreCase) >= 0) return false;
                if (t.name.IndexOf("KillCutscene", System.StringComparison.OrdinalIgnoreCase) >= 0) return false;
                if (t.GetComponent<Jumpscare>() != null) return false;
            }
            return parent.GetComponentInParent<Enemy>() != null;
        }

        bool BuildBody(Transform holder, Transform builtHead)
        {
            var root = MXM2View.Build(holder, mx, height, out head);
            if (root == null) return false;
            body = root;
            anim = root.GetComponentInChildren<Animator>();
            if (anim == null) { Debug.LogWarning("M2 " + mx + ": no Animator on the Mixamo body"); return false; }
            MXM2View.CopyMaterials(root, rig, mx);
            MXM2View.DressScreen(rig, root, head, height);
            if (anim.runtimeAnimatorController != null) { anim.Play("Idle", 0, 0f); clip = "Idle"; }
            else Debug.LogWarning("M2 " + mx + ": no Animator Controller");
            head = head != null ? head : root.transform;
            // SESSION P2: the ANKLE, not the toe. The exported avatars on eleven of the thirteen rigs do
            // not drive the toe bone at all (it stays rigid to the root, which made every foot reading
            // come out as "moving with the body"), while every Humanoid clip drives the foot.
            footL = MXM2View.FindBone(root, "mixamorig:LeftFoot", "mixamorig:LeftToeBase", "LeftFoot");
            footR = MXM2View.FindBone(root, "mixamorig:RightFoot", "mixamorig:RightToeBase", "RightFoot");
            return true;
        }

        void Start()
        {
            enemy = GetComponentInParent<Enemy>();
            lastPos = transform.position;
        }

        public float DrawnHeight()
        {
            float low, high;
            return MXM2View.Bounds(body, out low, out high) ? high - low : 0f;
        }

        // the lower toe in world y: how far the soles are off the floor this frame
        public float FootY()
        {
            if (footL == null || footR == null) return transform.position.y;
            return Mathf.Min(footL.position.y, footR.position.y);
        }

        // What the MX should be doing right now, from the Enemy's own state machine.
        static string StateFor(string st, float spd)
        {
            // the tour's studio gallery asks for a clip by name
            if (st == "Idle" || st == "Walk" || st == "Run" || st == "Look" || st == "Attack" || st == "Scream") return st;
            switch (st)
            {
                case "chase": return spd > 0.35f ? "Run" : "Idle";
                case "patrol": return spd > 0.15f ? "Walk" : "Idle";
                case "search": return "Look";
                case "sniff": return spd > 0.15f ? "Walk" : "Look";
                case "sleep": return "Idle";
                case "frozen": return "Scream";
            }
            return spd > 0.15f ? "Walk" : "Idle";
        }

        void LateUpdate()
        {
            if (anim == null) return;
            // the first frames, with the state machine already playing: make the mesh that is really on
            // screen exactly the authored height, soles on the enemy's floor (the bind pose lied)
            if (fits < 3)
            {
                fits++;
                MXM2View.Fit(body, height, transform.position.y);
                if (fits == 3) Debug.Log("M2FIT " + kind + " mx=" + mx + " target=" + height.ToString("0.00") +
                                        " drawn=" + DrawnHeight().ToString("0.00") + " footY=" + (FootY() - transform.position.y).ToString("0.00"));
            }
            if (enemy == null) enemy = GetComponentInParent<Enemy>();
            var src = enemy != null ? enemy.transform : transform;
            float dt = Mathf.Max(Time.deltaTime, 0.0001f);

            if (forceState.Length > 0) { speed = forceSpeed; }
            else
            {
                if (measured) speed = Mathf.Lerp(speed, Vector3.Distance(new Vector3(src.position.x, 0f, src.position.z), new Vector3(lastPos.x, 0f, lastPos.z)) / dt, 1f - Mathf.Exp(-dt * 10f));
                lastPos = src.position; measured = true;
            }

            string st = forceState.Length > 0 ? forceState : (enemy != null ? enemy.state : "linger");
            string want = StateFor(st, speed);

            // the grab beat: a chasing MX right on top of you swings
            if (enemy != null && st == "chase" && Game.I != null && Game.I.player != null &&
                Vector3.Distance(src.position, Game.I.player.transform.position) < 2.4f) want = "Attack";

            if (want != clip)
            {
                anim.CrossFadeInFixedTime(want, 0.2f, 0, 0f);
                clip = want;
            }
            float refS = RefSpeed(mx, want, height);
            animRate = (want == "Walk" || want == "Run") ? Mathf.Clamp(speed / Mathf.Max(0.2f, refS), 0.3f, 3f) : 1f;
            anim.speed = forceMeasure ? 1f : animRate;
        }
    }
}
