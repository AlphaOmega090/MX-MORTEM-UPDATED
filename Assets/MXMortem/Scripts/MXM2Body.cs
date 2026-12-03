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
        public bool cutscene;       // SESSION QF: MXCutAnim is driving the Animator, leave it alone
        public float animRate = 1f;  // the playback rate the speed matcher settled on
        public MXFace face;          // SESSION QF2: the eyes / lenses / jaw re-skinned onto this body
        // SESSION QF11: the visible-foot skate check. The lower sole is the planted one; while the body
        // travels, that sole should hold still against the floor. Its world speed is the slide.
        public float slideAvg, slideMax;
        public int slideSamples;
        Vector3 slidePrevL, slidePrevR, slidePrevRoot;
        int slideSide = -1;
        float slideAcc, slidePeak;
        int slideN;

        public void ResetSlide()
        {
            slideAcc = slidePeak = 0f; slideN = 0; slideSide = -1;
            slideAvg = slideMax = 0f; slideSamples = 0;
            slidePrevRoot = transform.position;
            if (footL != null) slidePrevL = footL.position;
            if (footR != null) slidePrevR = footR.position;
        }

        Enemy enemy;
        Vector3 lastPos;
        float speed;
        bool measured;
        int fits;   // SESSION P2: frames spent squaring the drawn body to the authored height
        // SESSION QF: how far the body has been lifted this frame so its lowest point stays on the floor
        float groundLift;
        float baseLocalY;
        bool grabbedBase;
        float footBase;    // the ankle's height above the floor in the settled pose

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
            // SESSION QF: re-measured with the planted-ankle method (see Tour.MeasureStride). The old
            // figures came from the 80th percentile of the LEFT ankle alone, which reads the peak of the
            // swing, not the ground the clip covers - every one of them was 1.5-3x too high, which made
            // the legs cycle too slowly for the distance travelled.
            // Final figures: the ankle's peak-to-peak forward excursion, two steps per cycle, divided by
            // the clip's own length. X is the one worth naming - it used to read a 4.28 m/s "walk" and a
            // 3.51 m/s "run" because the old method took the peak of the left ankle's swing; measured
            // properly its walk covers 1.82 m/s and its run 3.37, which is what the clips actually do.
            // QF9: the qf9 slide check re-measured every walk against the table; three were off by more
            // than 10% (Hush +25%, Sudden -34%, Echo +15%), which is the skate you can see on the floor.
            // QF11: re-measured with the same planted-ankle method. Three RUN entries were still off by
            // more than 15%: Vellum read 4.05 (table 1.63), Hush 2.00 (1.59), Omega 3.56 (4.30).
            Set("Aagar", 2.57f, 3.38f); Set("Allas", 1.96f, 4.05f); Set("Echo", 0.43f, 4.73f);
            Set("Exceller", 1.99f, 7.41f); Set("Hush", 1.96f, 2.00f); Set("Kabob", 2.14f, 3.20f);
            // QF5: re-measured on the borrowed upright clips (mxchase omega): his walk covers 1.75 m/s
            // and his run 3.46 at anim.speed 1 (the old 0.73/4.73 belonged to the crouched clips). His
            // speed matcher now animates at 1.07/1.75 = 0.61 plant, instead of sliding 0.9 m a step.
            // QF7: the walk is Vellum's now (15.13 s loop) - the speed matcher re-measures it at runtime
            Set("Omega090", 1.80f, 3.56f); Set("Snickee", 0.89f, 3.42f); Set("Sudden", 1.08f, 7.49f);
            Set("Omega030", 0.48f, 3.01f); Set("Tick", 1.00f, 2.68f); Set("X", 1.82f, 3.37f);
            Set("Vellum", 2.02f, 4.05f);
        }
        static void Set(string mx, float walk, float run)
        {
            if (walk > 0.35f) Stride[mx + "|Walk"] = walk;
            if (run > 0.35f) Stride[mx + "|Run"] = run;
        }

        // SESSION QF5: an MX whose own Mixamo clips are hunched, deep-knee crouches that shrink him and
        // crumple his clothes borrows another MX's upright clip for that slot. All thirteen rigs are
        // Humanoid, so a borrowed clip retargets onto this body's avatar through an override controller:
        // the state machine, the blend and the foot-plant code all stay exactly as they are.
        public static readonly Dictionary<string, string> UprightFrom = new Dictionary<string, string>
        {
            // SESSION QF5 PART 1, measured by the omegatune tour over all thirteen rigs (mean hip height,
            // lowest head and mean torso lean across a full second of every slot). Omega's own clips lean
            // 16 / 27 / 29 degrees off vertical and fold him into a crouch; these three stand him up:
            //   Idle  Allas      hip 110% of rest, lean  5.8 deg (his own: 100%, 15.9)
            //   Walk  Allas      hip 109% of rest, lean  6.0 deg (his own: 112%, 27.1)
            //   Run   Omega030   hip 102% of rest, lean 21.3 deg (his own: 104%, 28.8)
            // QF7: re-measured with the qf7sweep metric (hips->head vs vertical, drawn body), every rig:
            //   Idle  Snickee  2.4 deg (was Allas 3.4, his own Idle 20.8)
            //   Walk  Vellum   2.5 deg (was Allas 10.0, his own Walk 30.1 - the qf7 shots looked hunched)
            //   Run   Omega030 21.2 deg (was 21.2 too on this metric; every Mixamo run leans 21-32, so the
            //                        "run under 18" target is not reachable with any clip in the sweep)
            // QF9: Vellum's Walk covers only 0.19 m/s at 1x (a 15 s catwalk), so at 1.75 m/s Omega's legs
            // needed 9x playback and clamped dead at 4.2 - a skate you can see. Allas walks 2.02 m/s and
            // matches him at 0.87x, and Vellum takes the same clip for the same reason.
            { "Omega090", "Idle=Snickee,Walk=Allas,Run=Omega030" },
            { "Vellum", "Walk=Allas" },
            // Vellum: her own Look clip was in her Idle slot and turned her head 32 degrees off the camera
            // (lean 28.8 deg). Omega 030 is the other female rig - her idle stands at 10.3 deg and her run
            // at 21.3, so Vellum borrows those two and keeps her own Walk (6.3 deg, the best walk measured)
            // and her own Look, which her search state needs.
            // QF6: Vellum is fixed in her own CONTROLLER, not here. Her Idle and Look states shared one
            // clip (Vellum_Look), so a clip-level override could not replace her idle without replacing her
            // look. Vellum.controller now plays Omega030_Idle for Idle and Allas_Run for Run, and her Look
            // and Walk (6.3 deg lean, the best walk measured) stay her own.
            //   Idle  Omega030_Idle  lean 10.3 deg (was Vellum_Look, 28.8)
            //   Run   Allas_Run      lean 24.1 deg (was Vellum_Run, 46.4)
        };
        AnimatorOverrideController aoc;
        public static int skipped;

        public static AnimationClip LoadSlot(string mx, string slot)
        {
            var all = Resources.LoadAll<AnimationClip>("MixamoMX/" + mx + "/" + mx + "@" + mx + "_" + slot);
            return all != null && all.Length > 0 ? all[0] : null;
        }

        static AnimationClip SlotClip(RuntimeAnimatorController rc, string slot)
        {
            if (rc == null) return null;
            foreach (var c in rc.animationClips)
                if (c != null && c.name.IndexOf(slot, System.StringComparison.OrdinalIgnoreCase) >= 0) return c;
            return null;
        }

        // Replaces one slot's clip with a borrowed one (the tour uses this to audition every candidate).
        public void OverrideSlot(string slot, AnimationClip c)
        {
            if (anim == null || c == null) return;
            if (aoc == null)
            {
                var baseCtrl = anim.runtimeAnimatorController;
                if (baseCtrl == null) return;
                aoc = baseCtrl as AnimatorOverrideController;
                if (aoc == null) aoc = new AnimatorOverrideController(baseCtrl);
            }
            // key by STATE name first (Vellum's Idle state plays her Look clip, which my clip-name search
            // would never find), then by the original clip's name
            aoc[slot] = c;
            if (aoc[slot] != c)
            {
                var orig = SlotClip(aoc.runtimeAnimatorController, slot);
                if (orig == null) { Debug.Log("M2OV no clip for " + slot + " on " + mx); return; }
                aoc[orig.name] = c;
            }
            // QF6: the check is against the OVERRIDE CONTROLLER, not the playing clip. Straight after
            // anim.Play the animator still reports the PREVIOUS state's clip (that was the false
            // "Vellum Run override did not take, playing Vellum_Look" - the Run state had not run yet).
            bool okKey = aoc[slot] == c || (SlotClip(aoc.runtimeAnimatorController, slot) != null && aoc[SlotClip(aoc.runtimeAnimatorController, slot).name] == c);
            if (okKey) skipped++;
            else Debug.Log("M2OV " + mx + " " + slot + " override did not take");
            anim.runtimeAnimatorController = aoc;
            anim.Play(slot, 0, 0f);
            clip = slot;
        }

        // Applies the shipped decision (see UprightFrom) once, before the first clip plays. The value is
        // either one folder for every slot ("Allas") or a per-slot list ("Idle=Allas,Walk=Allas,Run=Omega030"),
        // because the most upright idle, walk and run here come from three different MXs.
        void ApplyUpright()
        {
            string spec;
            if (!UprightFrom.TryGetValue(mx, out spec) || string.IsNullOrEmpty(spec)) return;
            int n = 0;
            if (spec.IndexOf('=') < 0)
            {
                foreach (var slot in new[] { "Idle", "Walk", "Run", "Attack", "Scream" })
                {
                    var c = LoadSlot(spec, slot);
                    if (c == null) continue;
                    OverrideSlot(slot, c); n++;
                }
                Debug.Log("M2UPRIGHT " + mx + " borrowing " + n + " clips from " + spec);
                return;
            }
            foreach (var pair in spec.Split(','))
            {
                var kv = pair.Split('=');
                if (kv.Length != 2) continue;
                var c = LoadSlot(kv[1].Trim(), kv[0].Trim());
                if (c == null) { Debug.Log("M2UPRIGHT " + mx + " no " + kv[0] + " clip in " + kv[1]); continue; }
                OverrideSlot(kv[0].Trim(), c); n++;
            }
            Debug.Log("M2UPRIGHT " + mx + " borrowing " + n + " clips: " + spec);
        }

        public static bool forceMeasure;   // the tour plays a clip at 1x, to read the feet without the AI

        // QF9: the table value the speed matcher is using for this MX and state (for the slide check)
        public static float Ref(string mx, string state, float h) { return RefSpeed(mx, state, h); }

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
        public static MXM2Body Attach(Transform parent, OmegaRig rig, Transform builtHead, string kind, float scale = 1f, bool force = false)
        {
            // SESSION QF2: the ending's Omega and the cinema's actors are not Enemy components, but they
            // act on screen, so they get a Mixamo body too (force=true skips the live-MX test).
            if (!force && !forceAttach && !IsLiveMx(parent)) return null;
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
            ApplyUpright();
            if (anim.runtimeAnimatorController != null) { anim.Play("Idle", 0, 0f); clip = "Idle"; }
            else Debug.LogWarning("M2 " + mx + ": no Animator Controller");
            head = head != null ? head : root.transform;
            // SESSION P2: the ANKLE, not the toe. The exported avatars on eleven of the thirteen rigs do
            // not drive the toe bone at all (it stays rigid to the root, which made every foot reading
            // come out as "moving with the body"), while every Humanoid clip drives the foot.
            footL = MXM2View.FindBone(root, "mixamorig:LeftFoot", "mixamorig:LeftToeBase", "LeftFoot");
            footR = MXM2View.FindBone(root, "mixamorig:RightFoot", "mixamorig:RightToeBase", "RightFoot");
            // SESSION QF2: the face kit goes on last, once the body is skinned and facing the right way, so
            // the kit's bones can be matched by name against the live skeleton.
            face = MXFace.Attach(root, mx, head);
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

        float headYaw, headPitch;
        Transform neckBone;
        float leanW;
        Transform Neck
        {
            get
            {
                if (neckBone == null && body != null) neckBone = MXM2View.FindBone(body, "mixamorig:Neck", "Neck");
                return neckBone;
            }
        }

        // SESSION QF3: head tracking. The exported controllers have no IK Pass (Unity cannot turn one on at
        // runtime), so the head bone is turned in LateUpdate, after the animator has written the pose, by
        // the world-space delta between where it points and where it should. Aware MXs look at the player
        // (0.6 of the way), everyone else levels out along the walk - which is also what fixes Vellum, whose
        // idle clip bends her head right down.
        void AimHead(Enemy e)
        {
            if (head == null || head.parent == null) return;
            float dt = Mathf.Max(0.0001f, Time.deltaTime);
            bool aware = e != null && (e.state == "chase" || e.state == "search");
            var pl = Game.I != null ? Game.I.player : null;
            Vector3 target;
            if (aware && pl != null) target = pl.transform.position + Vector3.up * 1.4f;
            else
            {
                Vector3 f = transform.forward; f.y = 0f;
                if (f.sqrMagnitude < 0.01f) f = Vector3.forward;
                target = head.position + f.normalized * 6f - Vector3.up * 0.35f;
            }
            Vector3 d = target - head.position;
            if (d.sqrMagnitude < 0.0001f) return;
            d.Normalize();
            Vector3 fwd = head.forward;
            Vector3 fd = Vector3.ProjectOnPlane(fwd, Vector3.up), dd = Vector3.ProjectOnPlane(d, Vector3.up);
            float yaw = fd.sqrMagnitude > 0.0001f && dd.sqrMagnitude > 0.0001f ? Vector3.SignedAngle(fd, dd, Vector3.up) : 0f;
            float pitch = Mathf.Asin(Mathf.Clamp(d.y, -1f, 1f)) * Mathf.Rad2Deg - Mathf.Asin(Mathf.Clamp(fwd.y, -1f, 1f)) * Mathf.Rad2Deg;
            float k = aware ? 1f : 0.55f;
            float wantYaw = Mathf.Clamp(yaw, -75f, 75f) * k;
            float wantPitch = Mathf.Clamp(pitch, -32f, 28f) * k;
            // QF3: Vellum and Hush's idle clip folds the head right down, so "look forward" is a large lift
            // that the 0.55 blend under-corrects. Give them the whole correction at idle, and take it out of
            // the neck as well so it does not read as a broken head bone.
            if (!aware && (mx == "Vellum" || mx == "Hush"))
            {
                wantPitch = Mathf.Clamp(pitch, -12f, 55f);
                wantYaw = Mathf.Clamp(yaw, -75f, 75f);   // QF4: face you at idle too, not past your shoulder
            }
            else if (!aware) wantPitch *= 0.55f;
            var neck = (mx == "Vellum" || mx == "Hush") ? Neck : null;
            if (neck != null && !aware)
            {
                Quaternion np = neck.parent != null ? neck.parent.rotation : Quaternion.identity;
                // QF4: rotating about the bone's right axis by +angle pitches the nose DOWN in Unity, so the
                // lift has to be applied as -pitch. With the sign the wrong way round the correction pushed
                // a folded head further down, which is what kept landing the camera on Vellum's crown.
                Quaternion nd = Quaternion.AngleAxis(-Mathf.Clamp(pitch, -8f, 34f) * 0.7f, neck.right);
                neck.localRotation = (Quaternion.Inverse(np) * nd * np) * neck.localRotation;
            }
            headYaw = Mathf.Lerp(headYaw, wantYaw, 1f - Mathf.Exp(-dt / 0.25f));
            headPitch = Mathf.Lerp(headPitch, wantPitch, 1f - Mathf.Exp(-dt / 0.25f));
            if (Mathf.Abs(headYaw) < 0.05f && Mathf.Abs(headPitch) < 0.05f) return;
            Quaternion delta = Quaternion.AngleAxis(headYaw, Vector3.up) * Quaternion.AngleAxis(-headPitch, head.right);
            Quaternion p = head.parent.rotation;
            head.localRotation = (Quaternion.Inverse(p) * delta * p) * head.localRotation;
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
            // SESSION QF: keep the drawn body out of the floor. Omega 090's chase drop the soles ~0.5 m
            // below the ground at the deepest crouch. The pose is measured every frame with the lift
            // already applied taken back out (so the correction cannot chase its own tail): up is
            // instant, down eases, and it never touches the fit or the authored height.
            if (fits >= 3 && body != null && footL != null && footR != null)
            {
                if (!grabbedBase)
                {
                    baseLocalY = body.transform.localPosition.y;
                    footBase = FootY() - transform.position.y;
                    grabbedBase = true;
                }
                float dtG = Mathf.Max(0.0001f, Time.deltaTime);
                // SESSION QF: the ANKLE is the reference, not the skinned world bounds. Those are baked
                // by the animation update and do not follow a parent moved later in the frame, so
                // feeding them back floated the MX up. The lowest ankle sits at a fixed height above
                // the soles, so any drop below that height is exactly how far the soles are under the
                // floor - up instantly, down eased, and it can never run away.
                float fy = FootY() - transform.position.y;
                if (footBase > 0.02f)
                {
                    float wantLift = Mathf.Clamp(footBase - fy, 0f, 1.2f);
                    if (wantLift > groundLift) groundLift = wantLift;
                    else groundLift = Mathf.Lerp(groundLift, wantLift, 1f - Mathf.Exp(-dtG * 5f));
                }
                var lp = body.transform.localPosition;
                body.transform.localPosition = new Vector3(lp.x, baseLocalY + groundLift, lp.z);
            }
            // SESSION QF3: faces and head tracking read the live AI state and are driven here, after the
            // animator has written the pose - and before the cutscene return, so a cutscene MX emotes too.
            if (face != null)
            {
                if (enemy == null) enemy = GetComponentInParent<Enemy>();
                face.Drive(enemy, Time.deltaTime);
                AimHead(enemy);
            }
            // SESSION QF9: every Mixamo run clip leans 21-32 deg. Straighten the torso toward a 9 deg lean
            // while the Run state plays, after the animator wrote the pose (eased in and out, so no pop).
            {
                float wantW = (!cutscene && clip == "Run") ? 1f : 0f;
                leanW = Mathf.Lerp(leanW, wantW, 1f - Mathf.Exp(-Mathf.Max(Time.deltaTime, 0.0001f) / 0.15f));
                if (leanW > 0.01f && anim.isHuman && head != null)
                {
                    var hipsT = anim.GetBoneTransform(HumanBodyBones.Hips);
                    var spineT = anim.GetBoneTransform(HumanBodyBones.Spine);
                    if (hipsT != null && spineT != null)
                    {
                        Vector3 torso = head.position - hipsT.position;
                        float lean = Vector3.Angle(torso, Vector3.up);
                        float cut = Mathf.Clamp(lean - 9f, 0f, 30f) * leanW;
                        if (cut > 0.1f)
                        {
                            Vector3 axis = Vector3.Cross(torso, Vector3.up);
                            if (axis.sqrMagnitude > 1e-6f)
                                spineT.rotation = Quaternion.AngleAxis(cut, axis.normalized) * spineT.rotation;
                        }
                    }
                }
            }
            // QF9: a frozen MX holds one frame of Idle - the animator is stopped outright, so not even the
            // idle breathing (or a cutscene clip) moves it. This has to come before the cutscene path.
            if (enemy == null) enemy = GetComponentInParent<Enemy>();
            if (enemy != null && enemy.frozen)
            {
                if (clip != "Idle") { anim.Play("Idle", 0, 0f); clip = "Idle"; }
                anim.speed = 0f;
                return;
            }
            // SESSION QF: while a cutscene clip plays through the override controller, the state machine
            // must not crossfade over it
            if (cutscene) { anim.speed = 1f; return; }
            if (enemy == null) enemy = GetComponentInParent<Enemy>();
            var src = enemy != null ? enemy.transform : transform;
            float dt = Mathf.Max(Time.deltaTime, 0.0001f);

            // SESSION QF11: measure the skate on the body that is actually drawn. MXFeet reads the hidden
            // rig, whose feet never move, so the old footSlide test was always 0 samples.
            if (footL != null && footR != null)
            {
                Vector3 rootNow = src.position;
                float travelled = Vector3.Distance(new Vector3(rootNow.x, 0f, rootNow.z), new Vector3(slidePrevRoot.x, 0f, slidePrevRoot.z)) / dt;
                float vl = Vector3.Distance(new Vector3(footL.position.x, 0f, footL.position.z), new Vector3(slidePrevL.x, 0f, slidePrevL.z)) / dt;
                float vr = Vector3.Distance(new Vector3(footR.position.x, 0f, footR.position.z), new Vector3(slidePrevR.x, 0f, slidePrevR.z)) / dt;
                if (travelled > 0.45f && slideSide >= 0)
                {
                    // the more stationary sole is the planted one; its world speed is the skate. Picking
                    // the LOWER sole instead mis-read the swing foot passing the planted one (QF11: it
                    // reported 2-3 m/s on bodies whose stride matched the table exactly).
                    float sp = Mathf.Min(vl, vr);
                    slideAcc += sp; slideN++;
                    if (sp > slidePeak) slidePeak = sp;
                }
                slideSide = travelled > 0.45f ? 0 : -1;
                slideAvg = slideN > 0 ? slideAcc / slideN : 0f;
                slideMax = slidePeak; slideSamples = slideN;
                slidePrevL = footL.position; slidePrevR = footR.position; slidePrevRoot = rootNow;
            }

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
            // SESSION QF2: Hush's Run clip covers almost exactly what his Walk does (1.59 vs 1.57 m/s),
            // so at 5.7 m/s his legs were pinned to the old 3x ceiling and his chase read as a walk. The
            // ceiling is now high enough for the stride to be matched (5.7 / 1.59 = 3.6x): the same feet
            // still stick to the floor, and the cycle visibly turns over twice as fast as his walk.
            animRate = (want == "Walk" || want == "Run") ? Mathf.Clamp(speed / Mathf.Max(0.2f, refS), 0.3f, 4.2f) : 1f;
            anim.speed = forceMeasure ? 1f : animRate;
        }
    }
}
