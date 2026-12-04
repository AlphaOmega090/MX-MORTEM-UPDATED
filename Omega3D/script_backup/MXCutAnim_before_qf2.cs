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
            if (bod == null || bod.anim == null) return false;
            var clip = Clip(clipName);
            if (clip == null) { Debug.LogWarning("MXCUT no clip " + clipName); return false; }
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
