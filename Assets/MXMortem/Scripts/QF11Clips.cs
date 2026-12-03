// SESSION QF11 - the owner's 22 downloaded Mixamo clips. They live as Humanoid FBX files under
// Resources/MixamoClips and are played through the same Scream slot MXCutAnim already uses, so every
// MX body retargets them with its own avatar. The table also names the four looping performances.
using System.Collections.Generic;
using UnityEngine;

namespace MXMortem
{
    public static class QF11Clips
    {
        public const string Folder = "MixamoClips/";

        // every clip the owner dropped in ~/Downloads/MixamoClips, in the order the brief lists them
        public static readonly string[] All =
        {
            "Zombie Scream", "Zombie Attack", "Zombie Biting", "Zombie Running",
            "Standing Melee Attack Downward", "Roar", "Hook Punch", "Jab Cross", "Uppercut",
            "Right Block", "Hit Reaction", "Shoved", "Taunt", "Falling Back Death",
            "Falling Flat Impact", "Sneak Walk", "Pointing Gesture", "Crouch Idle 02 Looking Around",
            "Button Pushing", "Getting Up", "Dying", "Crying"
        };

        public static readonly HashSet<string> Looping = new HashSet<string>
        {
            "Sneak Walk", "Zombie Running", "Crying", "Crouch Idle 02 Looking Around"
        };

        static readonly Dictionary<string, AnimationClip> cache = new Dictionary<string, AnimationClip>();
        static readonly Dictionary<Animator, AnimatorOverrideController> overrides = new Dictionary<Animator, AnimatorOverrideController>();
        static readonly Dictionary<Animator, string> baseName = new Dictionary<Animator, string>();

        public static AnimationClip Get(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            AnimationClip c;
            if (cache.TryGetValue(name, out c)) return c;
            var all = Resources.LoadAll<AnimationClip>(Folder + name);
            c = null;
            if (all != null)
                foreach (var a in all)
                    if (a != null && !a.name.StartsWith("__preview")) { c = a; break; }
            cache[name] = c;
            if (c == null) Debug.LogWarning("QF11 CLIP missing Resources/" + Folder + name);
            return c;
        }

        // Play on a live MX body through MXCutAnim's override path (the Animator's Scream state).
        public static bool Play(MXM2Body bod, string name, float fade = 0.2f)
        {
            var clip = Get(name);
            if (clip == null || bod == null) return false;
            bool ok = MXCutAnim.PlayClip(bod, clip, fade);
            Debug.Log("QF11 CLIP body kind=" + bod.kind + " clip=" + name + " played=" + ok +
                      " length=" + clip.length.ToString("0.00") + " loop=" + Looping.Contains(name));
            return ok;
        }

        // Play on a Mixamo scare body that has an Animator but no MXM2Body wrapper (FnafScare,
        // KillCutscene copies). The controller's Scream clip is overridden by name.
        public static bool PlayOn(Animator anim, string name, string state = "Scream", float fade = 0.15f)
        {
            var clip = Get(name);
            if (clip == null || anim == null || anim.runtimeAnimatorController == null) return false;
            AnimatorOverrideController ov;
            if (!overrides.TryGetValue(anim, out ov) || ov == null ||
                ov.runtimeAnimatorController != anim.runtimeAnimatorController)
            {
                ov = new AnimatorOverrideController(anim.runtimeAnimatorController);
                overrides[anim] = ov;
            }
            string slot = null;
            foreach (var c in ov.runtimeAnimatorController.animationClips)
                if (c != null && c.name.ToLowerInvariant().Contains(state.ToLowerInvariant())) { slot = c.name; break; }
            if (slot == null)
            {
                var all = ov.runtimeAnimatorController.animationClips;
                if (all.Length > 0 && all[0] != null) slot = all[0].name;
            }
            if (slot == null) return false;
            ov[slot] = clip;
            anim.runtimeAnimatorController = ov;
            anim.speed = 1f;
            anim.CrossFade(state, fade, 0, 0f);
            Debug.Log("QF11 CLIP animator clip=" + name + " state=" + state + " slot=" + slot +
                      " length=" + clip.length.ToString("0.00"));
            return true;
        }

        public static void Reset(Animator anim)
        {
            if (anim == null) return;
            AnimatorOverrideController ov;
            if (overrides.TryGetValue(anim, out ov) && ov != null && ov.runtimeAnimatorController != null)
                anim.runtimeAnimatorController = ov.runtimeAnimatorController;
            overrides.Remove(anim);
        }

        // Which fight beat uses which clip. Kept in one table so the choreography and the evidence
        // route cannot drift apart.
        public static class Fight
        {
            public const string Stare = "Taunt";
            public const string KabobLunge = "Jab Cross";
            public const string KabobHook = "Hook Punch";
            public const string OmegaBlock = "Right Block";
            public const string OmegaCounter = "Uppercut";
            public const string KabobHit = "Hit Reaction";
            public const string OmegaShove = "Shoved";
            public const string KabobFly = "Falling Back Death";
            public const string KabobImpact = "Falling Flat Impact";
            public const string KabobGetUp = "Getting Up";
            public const string OmegaRoar = "Roar";
            public const string KabobPoint = "Pointing Gesture";
        }
    }
}
