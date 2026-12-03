// SESSION QF - the Mixamo cutscene clips. Twenty CS_* performances (wake up, stand up, roar, crawl,
// climb, lunge, grab, ...) imported as Humanoid, retargeted onto whichever MX body is on screen through
// its own controller: the clip is swapped into the Animator's "Scream" slot by an override, so the
// Humanoid avatar does the retargeting and nothing has to be baked per MX.
using System.Collections.Generic;
using UnityEngine;

namespace MXMortem
{
    public static class MXCutAnim
    {
        public const string Folder = "MixamoMX/_Cutscene/";

        // the twenty clips, in the order the session lists them
        public static readonly string[] Names =
        {
            "CS_WakeUp", "CS_StandUp", "CS_Roar", "CS_Stumble", "CS_KnockedDown", "CS_FallBack",
            "CS_Dying", "CS_HitReact", "CS_Crawl", "CS_ClimbUp", "CS_JumpDown", "CS_Lunge",
            "CS_Grab", "CS_Agony", "CS_LookAround", "CS_Point", "CS_Wave", "CS_Bow", "CS_Dance", "CS_Turn180"
        };

        static readonly Dictionary<string, AnimationClip> cache = new Dictionary<string, AnimationClip>();
        static readonly Dictionary<Animator, RuntimeAnimatorController> baseCtrl = new Dictionary<Animator, RuntimeAnimatorController>();
        static readonly Dictionary<Animator, AnimatorOverrideController> overrides = new Dictionary<Animator, AnimatorOverrideController>();

        public static AnimationClip Clip(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            AnimationClip c;
            if (cache.TryGetValue(name, out c)) return c;
            c = Resources.Load<AnimationClip>(Folder + name);
            cache[name] = c;
            return c;
        }

        // the controller's own Scream clip is the slot every cutscene is routed through
        static AnimationClip SlotOf(RuntimeAnimatorController ctrl)
        {
            if (ctrl == null) return null;
            foreach (var c in ctrl.animationClips)
                if (c != null && c.name.ToLowerInvariant().Contains("scream")) return c;
            var all = ctrl.animationClips;
            return all.Length > 0 ? all[0] : null;
        }

        public static bool Play(MXM2Body bod, string clipName, float fade = 0.22f)
        {
            var clip = Clip(clipName);
            if (clip == null) { Debug.LogWarning("MXCUT no clip " + clipName); return false; }
            return PlayClip(bod, clip, fade);
        }

        // SESSION QF11: play a clip that did not come from the CS_* folder (the owner's downloaded
        // Mixamo performances). Same override slot, same retargeting, same hand-back on Stop().
        public static bool PlayClip(MXM2Body bod, AnimationClip clip, float fade = 0.22f)
        {
            if (bod == null || bod.anim == null || clip == null) return false;
            RuntimeAnimatorController b;
            if (!baseCtrl.TryGetValue(bod.anim, out b) || b == null) { b = bod.anim.runtimeAnimatorController; baseCtrl[bod.anim] = b; }
            if (b == null) { Debug.LogWarning("MXCUT no controller on " + bod.mx); return false; }
            AnimatorOverrideController ov;
            if (!overrides.TryGetValue(bod.anim, out ov) || ov == null || ov.runtimeAnimatorController != b)
            {
                ov = new AnimatorOverrideController(b);
                overrides[bod.anim] = ov;
            }
            var slot = SlotOf(b);
            if (slot != null) ov[slot] = clip;
            bod.anim.runtimeAnimatorController = ov;
            bod.anim.speed = 1f;
            bod.cutscene = true;
            bod.anim.CrossFade("Scream", fade, 0, 0f);
            bod.clip = "Scream";
            return true;
        }

        // SESSION QF2: a plain state on the MX's own controller, no override. Used by the scripts that
        // keep a Mixamo body on screen for a whole scene (the ending's Omega, the cinema's actors): the
        // state machine would otherwise crossfade the body back to Idle under the clip.
        public static void State(MXM2Body bod, string state, float fade = 0.2f)
        {
            if (bod == null || bod.anim == null) return;
            RuntimeAnimatorController b;
            if (baseCtrl.TryGetValue(bod.anim, out b) && b != null && bod.anim.runtimeAnimatorController != b)
                bod.anim.runtimeAnimatorController = b;
            bod.cutscene = true;
            bod.anim.speed = 1f;
            bod.anim.CrossFade(state, fade, 0, 0f);
            bod.clip = state;
        }

        // SESSION QF2: the cutscene poses the old rigs act out. Each one has a performance in the
        // twenty clips, so an actor with a Mixamo body performs the same beat the rig is posing.
        static readonly Dictionary<string, string> PoseMap = new Dictionary<string, string>
        {
            { "scream", "CS_Roar" }, { "roar", "CS_Roar" }, { "lunge", "CS_Lunge" },
            { "grab", "CS_Grab" }, { "claw", "CS_Grab" }, { "pull", "CS_Grab" },
            { "climb", "CS_ClimbUp" }, { "hang", "CS_ClimbUp" }, { "crouch", "CS_Crawl" },
            { "point", "CS_Point" }, { "stare", "CS_LookAround" }, { "lurch", "CS_Stumble" },
            { "knock", "CS_KnockedDown" }, { "fall", "CS_FallBack" }, { "die", "CS_Dying" },
            { "hit", "CS_HitReact" }, { "agony", "CS_Agony" }, { "wake", "CS_WakeUp" }
        };

        public static string ClipForPose(string poseName)
        {
            if (string.IsNullOrEmpty(poseName)) return null;
            string c;
            return PoseMap.TryGetValue(poseName.ToLowerInvariant(), out c) ? c : null;
        }

        // plays the performance that matches a pose name; false when the pose has no clip
        public static bool Pose(MXM2Body bod, string poseName, float fade = 0.22f)
        {
            var clip = ClipForPose(poseName);
            return clip != null && Play(bod, clip, fade);
        }

        // play by MX kind: finds the body of a live enemy or the first one in the scene
        public static bool Play(string kind, string clipName, float fade = 0.22f)
        {
            var bod = BodyOf(kind);
            return bod != null && Play(bod, clipName, fade);
        }

        public static MXM2Body BodyOf(string kind)
        {
            var all = Object.FindObjectsByType<MXM2Body>(FindObjectsSortMode.None);
            MXM2Body best = null;
            foreach (var b in all)
            {
                if (b == null || b.kind != kind) continue;
                if (b.GetComponentInParent<Enemy>() != null) return b;
                if (best == null) best = b;
            }
            return best;
        }

        public static void Stop(MXM2Body bod, float fade = 0.25f)
        {
            if (bod == null || bod.anim == null) return;
            RuntimeAnimatorController b;
            if (baseCtrl.TryGetValue(bod.anim, out b) && b != null) bod.anim.runtimeAnimatorController = b;
            bod.cutscene = false;
            bod.anim.speed = 1f;
            bod.anim.CrossFade("Idle", fade, 0, 0f);
            bod.clip = "Idle";
        }
    }
}
