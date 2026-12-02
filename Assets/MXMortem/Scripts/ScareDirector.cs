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

        // The Mimic animatronic chase, condensed from the six-beat reference breakdown:
        // doorway stare, eye whip, raised arms in the dark, red alert, face close-up, final rush.
        // One global profile; each MX keeps its own model, eye colour and sting from its ScareBeat.
        class MimicBeat
        {
            public bool on;
            public float stare, whip, dark, alert, flash, rush;
            public float dist, shake, eyes, fov, roll;
            public string sting;
            public float Total { get { return stare + whip + dark + alert + flash + rush; } }
        }

        static MimicBeat mimic;
        static MimicBeat Mimic()
        {
            if (mimic != null) return mimic;
            mimic = new MimicBeat();
            var ta = Resources.Load<TextAsset>("Omega/mx_scare_beats");
            if (ta == null) return mimic;
            var d = J.D(MiniJson.Parse(ta.text));
            if (d == null || !d.TryGetValue("mimic", out var mv)) return mimic;
            var o = J.D(mv);
            if (o == null) return mimic;
            mimic.on = J.GF(o, "on", 0f) > 0.5f;
            mimic.stare = J.GF(o, "stare", 1.1f);
            mimic.whip = J.GF(o, "whip", 0.55f);
            mimic.dark = J.GF(o, "dark", 0.85f);
            mimic.alert = J.GF(o, "alert", 0.65f);
            mimic.flash = J.GF(o, "flash", 0.7f);
            mimic.rush = J.GF(o, "rush", 0.45f);
            mimic.dist = J.GF(o, "dist", 7.5f);
            mimic.shake = J.GF(o, "shake", 1.35f);
            mimic.eyes = J.GF(o, "eyes", 2.4f);
            mimic.fov = J.GF(o, "fov", 16f);
            mimic.roll = J.GF(o, "roll", 14f);
            mimic.sting = J.GS(o, "sting", "stinger");
            return mimic;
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

        // Mimic chase sequence state (layered on top of the existing scare for every MX)
        MimicBeat mb;
        bool mimicMode;
        int mStep;
        float mT0, mT1, mT2, mT3, mT4, mT5;
        OmegaRig mRig;
        // sRig lives in Struggle.cs (same partial Game class) - it drives expressive poses through every beat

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
                if (r != null) { r.Scare(); r.Express("lunge"); }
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
            sRig = scare != null ? scare.GetComponentInChildren<OmegaRig>() : null;
            if (sRig != null) sRig.Express("stare");   // totally still at first, arms bolt straight

            // the Mimic chase can layer over every MX: same six camera beats, the MX's own face.
            var mm = Mimic();
            mimicMode = mm != null && mm.on;
            if (mimicMode)
            {
                mb = mm;
                mStep = 0;
                mT0 = mb.stare; mT1 = mT0 + mb.whip; mT2 = mT1 + mb.dark;
                mT3 = mT2 + mb.alert; mT4 = mT3 + mb.flash; mT5 = mT4 + mb.rush;
                sIntroLen = mT5;
                sFarMon = player.transform.position + sFwd * mb.dist + Vector3.up * sBeat.height;
                mRig = sRig;
                if (mRig != null) mRig.SetRed(true);
                if (sEyeLight != null) sEyeLight.color = new Color(1f, 0.12f, 0.16f);
            }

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
            if (killActive) { TickKill(t); return; }
            if (sIntro)
            {
                if (mimicMode) TickMimic(t);
                else TickScareIntro(t);
            }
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
                if (rig != null) { rig.Scare(); rig.Express("whip"); }   // face rips into the grin, arm snaps out
                Sfx.Play(string.IsNullOrEmpty(b.sting) ? "stinger" : b.sting, 1f, Random.Range(0.94f, 1.06f));
                if (!string.IsNullOrEmpty(b.cue)) Sfx.Play(b.cue, deathKind == "hush" ? 0.35f : 0.85f, deathKind == "tick" ? 1.5f : 1f);
                sFlash = 0.65f;
                shake = Mathf.Max(shake, b.shake);
                sJoltV += new Vector3(b.shake * 22f, -b.shake * 14f, b.shake * 9f);
                sHitStop = 0.045f;                                 // the impact hangs for a frame
                AudioListener.volume = sVolBase;
            }
            float r = b.rush > 0f ? Mathf.Clamp01((t - b.stare) / b.rush) : 1f;
            if (sRig != null) sRig.Express(r < 0.45f ? "whip" : (r < 0.75f ? "claw" : "lunge"));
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

        // Six beats from the Mimic reference: doorway stare, eye whip, raised arms in the dark,
        // red alert, huge glowing face, final rush. Compressed to ~4.3s so play keeps flowing.
        void TickMimic(float t)
        {
            if (scare == null || player == null || player.cam == null || mb == null) { FinishIntro(); return; }
            var cam = player.cam.transform;
            Vector3 fwd = sFwd, right = sRightS;
            float eye = mb.eyes;

            // 1. DOORWAY STARE - far away, dead still, one red eye burning, slow camera creep
            if (t < mT0)
            {
                float u = mT0 > 0f ? Mathf.Clamp01(t / mT0) : 1f;
                float s = Sm(u);
                if (mRig != null) mRig.Express(u > 0.68f ? "lurch" : "stare");   // holds, then begins to lurch
                cam.position = sFarEye + Vector3.up * (Mathf.Sin(t * 2.1f) * 0.01f) + fwd * (s * 0.42f);
                cam.rotation = sRot0 * Quaternion.Euler(Mathf.Sin(t * 1.4f) * 0.3f, Mathf.Sin(t * 0.9f) * 0.45f, -s * mb.roll * 0.12f);
                player.cam.fieldOfView = Mathf.Lerp(sFovBase, sFovBase - 6f, s);
                scare.transform.position = sFarMon + Vector3.up * Mathf.Sin(t * 1.7f) * 0.025f + fwd * (s * s * 0.55f);
                scare.transform.rotation = Quaternion.LookRotation(-fwd) * Quaternion.Euler(0f, Mathf.Sin(t * 1.1f) * 1.5f, 0f);
                scare.transform.localScale = Vector3.one;
                if (sEyeLight != null) sEyeLight.intensity = Mathf.Lerp(sEyeL0, sEyeL0 * (1f + eye * 2f) + 2f * eye, s);
                sAreaTint = Color.Lerp(new Color(0.06f, 0.42f, 0.22f, 0.13f), new Color(0.62f, 0.26f, 0.03f, 0.10f), s);
                AudioListener.volume = sVolBase * Mathf.Lerp(1f, 0.24f, s);
                sMuffle = s;
                sStareHeartT -= Time.deltaTime;
                if (sStareHeartT <= 0f) { Sfx.Play("heart", 0.28f + s * 0.4f, 0.72f + s * 0.12f); sStareHeartT = Mathf.Lerp(0.9f, 0.44f, s); }
                return;
            }

            // 2. FIRST CONTACT - whip onto one eye, stinger, hit-stop, cracked screen
            if (t < mT1)
            {
                float u = mb.whip > 0f ? Mathf.Clamp01((t - mT0) / mb.whip) : 1f;
                if (mStep < 2)
                {
                    mStep = 2;
                    Sfx.Play(string.IsNullOrEmpty(mb.sting) ? sBeat.sting : mb.sting, 1f, Random.Range(0.94f, 1.06f));
                    if (!string.IsNullOrEmpty(sBeat.cue)) Sfx.Play(sBeat.cue, 0.8f, 1f);
                    sFlash = 0.55f;
                    shake = Mathf.Max(shake, mb.shake);
                    sJoltV += new Vector3(mb.shake * 24f, -mb.shake * 12f, mb.shake * 10f);
                    sHitStop = 0.045f;
                    if (mRig != null) { mRig.Scare(); mRig.Express("whip"); }
                    AudioListener.volume = sVolBase;
                }
                float p = Sm(u);
                Vector3 face = sFarMon - fwd * 0.85f + right * 0.22f + Vector3.up * 0.35f;
                scare.transform.position = Vector3.Lerp(sFarMon, face, p);
                scare.transform.rotation = Quaternion.LookRotation((sFarEye - scare.transform.position).normalized, Vector3.up);
                cam.position = Vector3.Lerp(sFarEye + fwd * 0.42f, face - fwd * 1.35f + right * 0.18f, p);
                cam.rotation = sRot0 * Quaternion.Euler(-p * 8f, -p * 16f, p * mb.roll * 1.6f);
                player.cam.fieldOfView = Mathf.Lerp(sFovBase - 6f, sFovBase - 13f, p);
                if (sEyeLight != null) sEyeLight.intensity = sEyeL0 * (1f + eye * 3.2f) + 3f * eye;
                sAreaTint = Color.Lerp(new Color(0.08f, 0.5f, 0.3f, 0.13f), new Color(0.1f, 0.2f, 0.75f, 0.2f), p);
                sMuffle = 0f;
                return;
            }

            // 3. DARK ROOM - arms raised in a blue doorway, then it closes in through warm light
            if (t < mT2)
            {
                float u = mb.dark > 0f ? Mathf.Clamp01((t - mT1) / mb.dark) : 1f;
                if (mStep < 3) { mStep = 3; if (mRig != null) mRig.Once("Roar", 1.25f, 0.55f); Sfx.Play("creak", 0.55f, 0.7f); }
                float p = Sm(u);
                if (mRig != null) mRig.Express(p < 0.55f ? "raised" : "reach");   // arms overhead, then out toward you
                Vector3 far = sFarMon + right * 1.6f + Vector3.up * 0.15f;
                Vector3 near = sNearMon + right * 0.35f;
                scare.transform.position = Vector3.Lerp(far, near, p * p);
                scare.transform.rotation = Quaternion.LookRotation((sFarEye - scare.transform.position).normalized, Vector3.up);
                scare.transform.localScale = Vector3.one * Mathf.Lerp(1f, 1.08f, p);
                cam.position = sFarEye + fwd * (0.35f + p * 0.25f) + Vector3.up * Mathf.Sin(t * 9f) * 0.012f;
                cam.rotation = sRot0 * Quaternion.Euler(-4f - p * 5f, Mathf.Lerp(10f, -6f, p), Mathf.Lerp(-9f, 5f, p));
                player.cam.fieldOfView = Mathf.Lerp(sFovBase - 11f, sFovBase - 3f, p);
                if (sEyeLight != null) sEyeLight.intensity = sEyeL0 * (1f + eye * 3.6f) + 3.5f * eye;
                sAreaTint = Color.Lerp(new Color(0.05f, 0.03f, 0.2f, 0.42f), new Color(0.85f, 0.35f, 0.05f, 0.16f), p);
                return;
            }

            // 4. RED ALERT - alarm wash, crouched by a lit window, camera tilts up to the ceiling
            if (t < mT3)
            {
                float u = mb.alert > 0f ? Mathf.Clamp01((t - mT2) / mb.alert) : 1f;
                if (mStep < 4) { mStep = 4; Sfx.Play("tone0", 0.5f, 1.4f); shake = Mathf.Max(shake, mb.shake * 0.8f); }
                if (u > 0.72f && mStep < 5) { mStep = 5; Sfx.Play("stinger", 0.65f, 0.8f); sFlash = Mathf.Max(sFlash, 0.4f); }
                float tilt = Mathf.Sin(u * Mathf.PI);
                if (mRig != null) mRig.Express(u < 0.72f ? "crouch" : "scream");
                scare.transform.position = sNearMon + right * 1.05f - Vector3.up * 0.32f;
                scare.transform.rotation = Quaternion.LookRotation((sFarEye - scare.transform.position).normalized, Vector3.up);
                scare.transform.localScale = Vector3.one * 1.06f;
                cam.position = sFarEye + fwd * 0.5f + Vector3.up * (Mathf.Sin(t * 11f) * 0.02f);
                cam.rotation = sRot0 * Quaternion.Euler(-tilt * 34f, tilt * 12f, tilt * 10f * mb.roll / 14f);
                player.cam.fieldOfView = sFovBase + tilt * 7f;
                if (sEyeLight != null) sEyeLight.intensity = sEyeL0 * (1f + eye * 3f) + 3f * eye;
                sAreaTint = new Color(0.62f, 0.015f, 0.02f, 0.32f);
                return;
            }

            // 5. FACE CLOSE-UP - full red flash, huge eyes, jaw and camera shaking at peak intensity
            if (t < mT4)
            {
                float u = mb.flash > 0f ? Mathf.Clamp01((t - mT3) / mb.flash) : 1f;
                if (mStep < 6)
                {
                    mStep = 6;
                    sFlash = 1f;
                    shake = Mathf.Max(shake, mb.shake * 1.4f);
                    sJoltV += new Vector3(-mb.shake * 18f, mb.shake * 16f, mb.shake * 12f);
                    Sfx.Play("whoosh", 0.9f, 0.85f);
                    if (mRig != null) mRig.Once("Attack", 0.9f, 0.5f);
                }
                float p = Sm(u);
                if (mRig != null) mRig.Express(p < 0.5f ? "scream" : "claw");   // jaw wide, then fingers raking the screen
                float sh = (1f - p * 0.45f) * mb.shake;
                scare.transform.position = sNearMon + Vector3.up * 0.15f + right * Mathf.Sin(t * 17f) * 0.05f;
                scare.transform.rotation = Quaternion.LookRotation((sFarEye - scare.transform.position).normalized, Vector3.up);
                scare.transform.localScale = Vector3.one * Mathf.Lerp(1.12f, 1.3f, p);
                cam.position = sFarEye + fwd * 0.75f + new Vector3(
                    (Mathf.PerlinNoise(Time.time * 31f, 1.1f) - 0.5f) * 0.16f * sh,
                    (Mathf.PerlinNoise(2.3f, Time.time * 29f) - 0.5f) * 0.16f * sh, 0f);
                cam.rotation = sRot0 * Quaternion.Euler(Mathf.Sin(t * 26f) * 3f * sh, Mathf.Sin(t * 19f) * 4f * sh,
                    Mathf.Sin(t * 33f) * 6f * sh + p * mb.roll * 0.5f);
                player.cam.fieldOfView = sFovBase + mb.fov * p + sh * 2f;
                if (sEyeLight != null) sEyeLight.intensity = sEyeL0 * (1f + eye * 4.5f) + 5f * eye;
                sAreaTint = new Color(0.85f, 0.03f, 0.03f, Mathf.Lerp(0.4f, 0.22f, p));
                return;
            }

            // 6. FINAL RUSH - it fills the frame edges, then the existing death fight takes over
            {
                float u = mb.rush > 0f ? Mathf.Clamp01((t - mT4) / mb.rush) : 1f;
                if (mStep < 7)
                {
                    mStep = 7;
                    Sfx.Play(string.IsNullOrEmpty(mb.sting) ? "stinger" : mb.sting, 1f, 0.9f);
                    sHitStop = 0.04f;
                    shake = Mathf.Max(shake, mb.shake * 1.5f);
                }
                float p = Sm(u);
                if (mRig != null) mRig.Express("lunge");
                scare.transform.position = Vector3.Lerp(sNearMon + right * 0.75f, sNearMon + fwd * 0.35f, p);
                scare.transform.rotation = Quaternion.LookRotation((sFarEye - scare.transform.position).normalized, Vector3.up);
                scare.transform.localScale = Vector3.one * Mathf.Lerp(1.3f, 1.45f, p);
                cam.position = sFarEye + fwd * (0.75f + p * 0.5f);
                cam.rotation = sRot0 * Quaternion.Euler(p * 6f, p * -8f, p * mb.roll);
                player.cam.fieldOfView = sFovBase + mb.fov + p * 6f;
                if (sEyeLight != null) sEyeLight.intensity = sEyeL0 * (1f + eye * 5f) + 6f * eye;
                sAreaTint = new Color(0.32f, 0.005f, 0.01f, 0.42f);
                if (t >= mT5)
                {
                    scare.transform.localScale = Vector3.one;   // Struggle repositions the transform
                    FinishIntro();
                }
            }
        }

        void FinishIntro()
        {
            if (sRig != null) sRig.Express("grab");   // the fight starts with both hands already reaching for you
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
