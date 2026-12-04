// SESSION M2 - the bridge between an MX body built by OmegaRig (read-only) and the Mixamo rig that
// actually gets drawn. Attached by MXModel.Build right after OmegaRig.Build, so every in-game MX
// (Enemy.model) and the tour studio run the same code. OmegaRig keeps running underneath - it owns the
// logic, the colliders and the nav - but its renderers are hidden and the Mixamo body is what you see.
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
        public float height = 2f;
        public string clip = "";    // the state currently playing

        Enemy enemy;
        Vector3 lastPos;
        float speed;
        bool measured;

        // clips are authored for a 1.8 m performer; a 3.4 m MX takes a longer stride
        static float RefSpeed(string state, float h)
        {
            float k = Mathf.Clamp(h / 1.8f, 0.5f, 3f);
            if (state == "Walk") return 1.45f * k;
            if (state == "Run") return 4.30f * k;
            return 1f;
        }

        // Swaps the visible body of an MX that OmegaRig just built. Returns the new body, or null when
        // this MX has no Mixamo rig or sits inside a cutscene that poses the original skeleton itself.
        public static MXM2Body Attach(Transform parent, OmegaRig rig, Transform builtHead, string kind)
        {
            if (!forceAttach && !IsLiveMx(parent)) return null;
            string mxName = MXM2View.NameFor(kind);
            if (mxName == null) return null;
            if (rig == null) return null;

            // the height the game has always drawn this MX at: measure the body OmegaRig just sized
            float h = 0f;
            var b = new Bounds(); bool any = false;
            foreach (var r in rig.GetComponentsInChildren<Renderer>(true))
            {
                if (r == null || r.name.StartsWith("Screen")) continue;
                if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
            }
            if (any) h = b.size.y;
            if (h < 0.6f || h > 8f) h = kind == "aagar" ? 3.4f : kind == "kabob" ? 3.8f : kind == "teacher" ? 3.3f : kind == "snicker" ? 3.75f : 2.6f;

            var go = new GameObject("m2_body").transform;
            go.SetParent(parent, false);
            var bod = go.gameObject.AddComponent<MXM2Body>();
            bod.kind = kind; bod.mx = mxName; bod.rig = rig; bod.height = h;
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
            return true;
        }

        void Start()
        {
            enemy = GetComponentInParent<Enemy>();
            lastPos = transform.position;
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
            float refS = RefSpeed(want, height);
            anim.speed = (want == "Walk" || want == "Run") ? Mathf.Clamp(speed / Mathf.Max(0.2f, refS), 0.45f, 2.1f) : 1f;
        }
    }
}
