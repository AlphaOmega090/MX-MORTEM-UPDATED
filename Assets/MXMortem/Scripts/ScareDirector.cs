// MX Mortem - cinematic jumpscare director.
//
// Modern horror set-up (Mimic / Huggy Wuggy / FNAF): the scare is not the lunge, it is the WAIT.
// The monster stands dead still, the sound drops out, the camera creeps in, then it SNAPS -
// a whip pan, a FOV punch, one stinger, real camera shake - before the death fight takes over.
//
// Each MX gets its own stare length, lunge speed, shake signature, roll, FOV hit and stinger.
// The area the player dies in can override the profile (furnace / locker / theater / greenhouse / ride).
// Data: Resources/Omega/mx_scare_beats.json. The existing death fight (Struggle.cs) is untouched.
using System.Collections.Generic;
using UnityEngine;

namespace MXMortem
{
    public partial class Game
    {
        class ScareBeat
        {
            public float stare = 0f, rush = 0.3f, dist = 6f;
            public float shake = 1f, freq = 1f, roll = 1f, fov = 10f;
            public float height = 0f;            // >0 = the monster drops in from above (Sudden)
            public float eyes = 1f;              // how hard its eye light blooms during the stare
            public string sting = "stinger", cue = "scream", move = "";
        }

        static Dictionary<string, ScareBeat> beats;
        static ScareBeat BeatFor(string key)
        {
            if (beats == null)
            {
                beats = new Dictionary<string, ScareBeat>();
                var ta = Resources.Load<TextAsset>("Omega/mx_scare_beats");
                if (ta != null)
                {
                    var d = J.D(MiniJson.Parse(ta.text));
                    if (d != null) foreach (var kv in d)
                    {
                        var o = J.D(kv.Value); if (o == null) continue;
                        beats[kv.Key] = new ScareBeat
                        {
                            stare = J.GF(o, "stare", 0f), rush = J.GF(o, "rush", 0.3f), dist = J.GF(o, "dist", 6f),
                            shake = J.GF(o, "shake", 1f), freq = J.GF(o, "freq", 1f), roll = J.GF(o, "roll", 1f),
                            fov = J.GF(o, "fov", 10f), height = J.GF(o, "height", 0f), eyes = J.GF(o, "eyes", 1f),
                            sting = J.GS(o, "sting", "stinger"), cue = J.GS(o, "cue", "scream"), move = J.GS(o, "move")
                        };
                    }
                }
            }
            if (beats.TryGetValue(key, out var b)) return b;
            int us = key.IndexOf('_');
            if (us > 0)
            {
                string baseKey = key.Substring(0, us), areaKey = "default_" + key.Substring(us + 1);
                if (beats.TryGetValue(areaKey, out var ab) && beats.TryGetValue(baseKey, out var bb))
                    // the MX keeps its timing, the room supplies the shake, the sting and the light
                    return new ScareBeat
                    {
                        stare = bb.stare, rush = bb.rush, dist = bb.dist, height = bb.height, move = bb.move,
                        shake = ab.shake, freq = ab.freq, roll = ab.roll, fov = ab.fov, eyes = ab.eyes,
                        sting = ab.sting, cue = ab.cue
                    };
                if (beats.TryGetValue(baseKey, out var b2)) return b2;
            }
            return beats.TryGetValue("default", out var d0) ? d0 : new ScareBeat();
        }

        // area tag set by the level when the player enters a set-piece room; cleared on chapter rebuild
        public string scareArea = "";

        // Where did they die? Lockers, the furnaces, the theater, the greenhouse and the ride
        // each get their own framing and sting. Areas come straight from mx_map.json.
        string CurrentScareArea()
        {
            if (!string.IsNullOrEmpty(scareArea)) return scareArea;
            if (player == null) return "";
            if (player.hidden) return "locker";
            var pt = MX.Tile(player.transform.position);
            var areas = J.D(MXData.Map["areas"]);
            if (areas == null) return "";
            foreach (var kv in areas)
            {
                var r = J.L(kv.Value); if (r.Count < 4) continue;
                int x = J.I(r[0]), y = J.I(r[1]), w = J.I(r[2]), h = J.I(r[3]);
                if (pt.x < x || pt.x >= x + w || pt.y < y || pt.y >= y + h) continue;
                switch (kv.Key)
                {
                    case "powerplant": case "production": return "furnace";
                    case "theater": return "theater";
                    case "greenhouse": return "greenhouse";
                    case "express": case "genhall": return "ride";
                }
            }
            if (state == "finale") return "ride";
            return "";
        }

        ScareBeat sBeat;
        bool sIntro, sSnap, sDidIntro;
        float sIntroLen, sVolBase, sStareHeartT, sEyeL0;
        Vector3 sFarEye, sFarMon, sNearMon, sFwd, sRightS;
        Quaternion sRot0;
        float sFovBase;
        Light sEyeLight;
        Color sAreaTint = Color.clear;   // the room colours the stare: furnace amber, greenhouse green, stage gold...

        // Called by Die() instead of starting the fight straight away.
        void BeginScare(string kind)
        {
            // a peek may still be holding the FOV narrow - clear it before we capture the baseline
            if (ghost != null)
            {
                Destroy(ghost); ghost = null;
                if (pkFov0 > 0f && player != null && player.cam != null) player.cam.fieldOfView = pkFov0;
            }
            // an area-specific profile wins over the plain MX profile
            var area = CurrentScareArea();
            sBeat = BeatFor(string.IsNullOrEmpty(area) ? kind : kind + "_" + area);
            switch (area)
            {
                case "furnace": sAreaTint = new Color(1f, 0.32f, 0.08f, 0.17f); break;
                case "locker": sAreaTint = new Color(0f, 0f, 0f, 0.55f); break;
                case "theater": sAreaTint = new Color(0.95f, 0.72f, 0.25f, 0.14f); break;
                case "greenhouse": sAreaTint = new Color(0.15f, 0.7f, 0.35f, 0.15f); break;
                case "ride": sAreaTint = new Color(0.9f, 0.08f, 0.15f, 0.16f); break;
                default: sAreaTint = Color.clear; break;
            }
            if (sBeat.stare <= 0f)
            {
                var r = scare != null ? scare.GetComponentInChildren<OmegaRig>() : null;
                if (r != null) r.Scare();
                sIntro = false; sIntroLen = 0f; sDidIntro = false; return;
            }

            var cam = player.cam.transform;
            sFarEye = cam.position; sRot0 = cam.rotation; sFovBase = player.cam.fieldOfView;
            sFwd = cam.forward; sFwd.y = 0f;
            if (sFwd.sqrMagnitude < 0.01f) sFwd = player.transform.forward;
            sFwd.Normalize(); sRightS = Vector3.Cross(Vector3.up, sFwd);
            Vector3 baseP = player.transform.position;
            sFarMon = baseP + sFwd * sBeat.dist + Vector3.up * sBeat.height;
            sNearMon = baseP + sFwd * 1.5f;
            sIntroLen = sBeat.stare + sBeat.rush;
            sIntro = true; sSnap = false; sDidIntro = true;
            sStareHeartT = 0f; sVolBase = AudioListener.volume;
            sEyeLight = scare != null ? scare.GetComponent<Light>() : null;
            sEyeL0 = sEyeLight != null ? sEyeLight.intensity : 0f;

            // the monster is placed in WORLD space: the camera is about to whip around underneath it
            if (scare != null)
            {
                scare.transform.SetParent(chRoot != null ? chRoot : null, true);
                scare.transform.position = sFarMon;
                scare.transform.rotation = Quaternion.LookRotation(-sFwd);
            }
            shake = 0f;
        }

        // ---------------------------------------------------------------- the two cinematic beats
        public void TickDeathScare(float t)
        {
            // hit-stop: a big blow hangs for a handful of unscaled frames. The update loop returns
            // early while dead, so it has to be applied here (this also fixes the existing fight).
            if (sHitStop > 0f) { sHitStop -= Time.unscaledDeltaTime; Time.timeScale = Mathf.Clamp(sHitStop / 0.08f, 0.06f, 1f); }
            else Time.timeScale = 1f;
            if (sIntro) TickScareIntro(t);
            else if (scare != null) StruggleTick(t - sIntroLen);
        }

        void TickScareIntro(float t)
        {
            if (scare == null || sBeat == null) { FinishIntro(); return; }
            var b = sBeat;
            float camT = Mathf.Min(t, b.stare);
            float u = b.stare > 0f ? Mathf.Clamp01(camT / b.stare) : 1f;

            if (t < b.stare)
            {
                // ---- BEAT 1: THE STARE. Nothing moves. Sound drains away. The camera creeps in.
                float breathe = Mathf.Sin(t * 2.2f);
                player.cam.transform.position = sFarEye + Vector3.up * (breathe * 0.012f) + sFwd * (u * u * 0.35f);
                float creep = Mathf.Sin(u * Mathf.PI * 0.5f);
                player.cam.transform.rotation = sRot0 * Quaternion.Euler(Mathf.Sin(t * 1.7f) * 0.4f, Mathf.Sin(t * 1.1f) * 0.6f, -creep * 0.7f * b.roll);
                player.cam.fieldOfView = Mathf.Lerp(sFovBase, sFovBase - 5f, creep);

                // it does not walk. It only leans in - the stillness is the scare.
                scare.transform.position = sFarMon + Vector3.up * Mathf.Sin(t * 1.9f) * 0.035f + sFwd * (u * u * 0.5f);
                scare.transform.rotation = Quaternion.LookRotation(-sFwd) * Quaternion.Euler(0, Mathf.Sin(t * 1.3f) * 2f, Mathf.Sin(t * 2.3f) * 1.2f);
                if (sEyeLight != null) sEyeLight.intensity = Mathf.Lerp(sEyeL0, sEyeL0 * (1f + b.eyes * 2.2f) + 1.5f * b.eyes, Sm(u));

                // silence, then one slow heartbeat - the "something is wrong" cue
                AudioListener.volume = sVolBase * Mathf.Lerp(1f, 0.22f, Sm(u));
                sMuffle = Mathf.Clamp01(u);
                sStareHeartT -= Time.deltaTime;
                if (sStareHeartT <= 0f) { Sfx.Play("heart", 0.25f + u * 0.45f, 0.75f + u * 0.15f); sStareHeartT = Mathf.Lerp(0.95f, 0.46f, u); }
                return;
            }

            // ---- BEAT 2: THE SNAP. One frame of stillness, then the whole view is taken.
            if (!sSnap)
            {
                sSnap = true;
                var rig = scare.GetComponentInChildren<OmegaRig>();
                if (rig != null) rig.Scare();                      // face rips into the grin, jaw opens
                Sfx.Play(string.IsNullOrEmpty(b.sting) ? "stinger" : b.sting, 1f, Random.Range(0.94f, 1.06f));
                if (!string.IsNullOrEmpty(b.cue)) Sfx.Play(b.cue, deathKind == "hush" ? 0.35f : 0.85f, deathKind == "tick" ? 1.5f : 1f);
                sFlash = 0.65f;
                shake = Mathf.Max(shake, b.shake);
                sJoltV += new Vector3(b.shake * 22f, -b.shake * 14f, b.shake * 9f);
                sHitStop = 0.045f;                                 // the impact hangs for a frame
                AudioListener.volume = sVolBase;
            }
            float r = b.rush > 0f ? Mathf.Clamp01((t - b.stare) / b.rush) : 1f;
            float punch = Sm(r);                                   // accelerate into the face
            float decay = 1f - Sm(Mathf.Clamp01((r - 0.55f) / 0.45f)) * 0.55f;
            var cam = player.cam.transform;
            // sFarMon already carries the drop height; the lerp brings it all the way down
            scare.transform.position = Vector3.Lerp(sFarMon, sNearMon, punch);
            scare.transform.rotation = Quaternion.LookRotation((sFarEye - scare.transform.position).normalized, Vector3.up);

            // whip pan + tilt + roll, then a fast decaying shake - this is the camera work from the reference
            float f = b.freq;
            float sh = b.shake * decay;
            float wob = Mathf.Sin(r * 40f * f) * (1f - r) * 9f;
            cam.position = sFarEye + sFwd * (punch * 0.55f) + new Vector3(
                (Mathf.PerlinNoise(Time.time * 27f * f, 0.4f) - 0.5f) * 0.24f * sh,
                -punch * 0.28f + (Mathf.PerlinNoise(0.8f, Time.time * 31f * f) - 0.5f) * 0.24f * sh, 0f);
            cam.rotation = sRot0 * Quaternion.Euler(-punch * 12f + wob * 0.6f, Mathf.Sin(r * 26f * f) * (1f - r) * 11f,
                punch * b.roll * 4f + (Mathf.PerlinNoise(Time.time * 24f * f, 1.7f) - 0.5f) * 7f * sh);
            player.cam.fieldOfView = Mathf.Lerp(sFovBase - 5f, sFovBase + b.fov, punch) + sh * 2f;
            if (r >= 1f) FinishIntro();
        }

        void FinishIntro()
        {
            sIntro = false;
            AudioListener.volume = sVolBase;
            sMuffle = 0f;
            // hand the camera back in its ORIGINAL state. StruggleStart() captures FOV and local
            // position as its baseline; if we left the rush's wide FOV and roll there, the whole
            // fight would play through a fisheye lens.
            if (player != null && player.cam != null)
            {
                player.cam.transform.position = sFarEye;
                player.cam.transform.rotation = sRot0;
                player.cam.fieldOfView = sFovBase;
            }
            StruggleStart(deathKind);   // the existing fight picks up from here, time-shifted by sIntroLen
        }

        // ------------------------------------------------------------ non-lethal set-piece scares
        // A "peek" is the short MX silhouette the chapter events drop in front of you. Originally
        // it just appeared with a stinger. Now it HOLDS still while the camera squeezes in, then
        // hits you with the sting and a lunge - the same grammar as the death scares.
        float pkSnapT, pkFov0;
        bool pkSnapped;

        void PeekStare()
        {
            pkSnapT = 0.55f;
            pkSnapped = false;
            pkFov0 = player != null && player.cam != null ? player.cam.fieldOfView : 72f;
            ghostT = 1.35f;
        }

        public void TickPeek(float dt)
        {
            if (ghost == null) return;
            if (!pkSnapped)
            {
                pkSnapT -= dt;
                float u = 1f - Mathf.Clamp01(pkSnapT / 0.55f);
                if (player != null && player.cam != null)
                    player.cam.fieldOfView = Mathf.Lerp(pkFov0, pkFov0 - 4f, Sm(u));
                if (pkSnapT <= 0f)
                {
                    pkSnapped = true;
                    Sfx.Play("stinger", 1f, Random.Range(0.94f, 1.06f));
                    Shake(0.75f);
                    // the silhouette stops being a statue: one hard step into your face
                    ghost.transform.position += ghost.transform.forward * 1.2f;
                    ghost.transform.localScale *= 1.12f;
                }
            }
            else if (player != null && player.cam != null)
                player.cam.fieldOfView = Mathf.MoveTowards(player.cam.fieldOfView, pkFov0, dt * 22f);

            ghostT -= dt;
            if (ghostT <= 0f)
            {
                Destroy(ghost); ghost = null;
                if (player != null && player.cam != null) player.cam.fieldOfView = pkFov0;
            }
        }

        // Hiding is not safe: when a hunting MX gets close to your locker you get one slow
        // heartbeat, a beat of nothing, then a single knock on the door. No stinger - the
        // dread is in wondering whether it knows you are in there.
        float lkCool, lkBeatT;
        bool lkBeatPending;

        public void TickLockerTension(float dt)
        {
            if (player == null || !player.hidden) { lkBeatPending = false; lkCool = 0f; return; }
            if (lkBeatPending)
            {
                lkBeatT -= dt;
                if (lkBeatT <= 0f) { lkBeatPending = false; Sfx.Play("knock", 0.8f, 0.65f); Shake(0.28f); }
                return;
            }
            lkCool -= dt;
            if (lkCool > 0f) return;
            float near = 999f;
            foreach (var e in enemies)
            {
                if (e == null || e.state != "chase") continue;
                near = Mathf.Min(near, MX.Flat(e.transform.position, player.transform.position));
            }
            if (near > 3.2f) return;
            lkCool = 7f;
            Sfx.Play("heart", 0.45f, 0.78f);
            lkBeatPending = true; lkBeatT = 0.5f;
        }
    }
}
