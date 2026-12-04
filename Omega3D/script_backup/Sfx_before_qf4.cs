// MX Mortem - sounds are generated in code; a recorded file in Resources/Sounds with the same name replaces any of them
using System.Collections.Generic;
using UnityEngine;

namespace MXMortem
{
    public static class Sfx
    {
        const int SR = 22050;
        static readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        static AudioSource src, drone, beat, rain;
        public static bool muted;
        public static float master = 1f, music = 1f, sfx = 1f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            clips.Clear();
            muted = false;
            src = null; drone = null; beat = null; rain = null;
        }

        // SESSION QF2: the owner's recordings replace the generated cues by name, so every existing call
        // site (doors, keypads, steps, stingers, zaps, tape whirrs, page turns) plays the real asset.
        static readonly Dictionary<string, string> Real = new Dictionary<string, string>
        {
            { "slam", "door/slam_heavy" }, { "door", "door/slam" }, { "chime", "door/beep" },
            { "stinger", "hit/stinger_pluck" }, { "scream", "hit/roar_a" }, { "stomp", "mx/step_metal" },
            { "whoosh", "grapple/zip" }, { "creak", "door/rattle" }, { "zap", "tools/laser_fire" },
            { "paper", "ui/page" }, { "tape", "tools/switch" }, { "knock", "door/rattle" },
            { "buzz", "door/error" }, { "tone0", "ui/click" }, { "tone1", "ui/click" },
            { "tone2", "ui/click" }, { "tone3", "ui/click" }, { "step", "player/step_1" },
            { "drone", "amb/drone" }, { "heart", "heart/heartbeat" }
        };

        public static void Init(GameObject host)
        {
            MXAudio.Init(host);
            src = host.AddComponent<AudioSource>();
            src.playOnAwake = false;
            drone = host.AddComponent<AudioSource>();
            drone.clip = Get("drone");
            drone.loop = true;
            drone.volume = 0.35f;
            drone.Play();
            beat = host.AddComponent<AudioSource>();
            beat.clip = Get("heart");
            beat.loop = true;
            beat.volume = 0f;
            beat.Play();
            // Kavish's rain: a seamless loop that plays under everything (the building sits in a storm)
            var rc = Resources.Load<AudioClip>("Sounds/mx_rain");
            if (rc != null)
            {
                rain = host.AddComponent<AudioSource>();
                rain.clip = rc;
                rain.loop = true;
                rain.volume = 0.45f;
                rain.Play();
            }
        }

        public static void Play(string name, float vol = 1f, float pitch = 1f)
        {
            if (src == null || muted) return;
            src.pitch = pitch;
            src.PlayOneShot(Get(name), vol * sfx);
        }

        public static void At(string name, Vector3 pos, float vol = 1f, float pitch = 1f)
        {
            if (muted) return;
            // recording first, as a real 3D source (logarithmic rolloff, sensible max distance).
            // PlayClipAtPoint is a flat 2D blip, which is what made distance feel wrong before.
            string real;
            if (Real.TryGetValue(name, out real) && Resources.Load<AudioClip>("Sounds/" + real) != null)
            { MXAudio.At(real, pos, vol, pitch, 26f); return; }
            AudioSource.PlayClipAtPoint(Get(name), pos, vol * sfx);
        }

        public static void Heart(float amount)
        {
            if (beat == null) return;
            beat.volume = muted ? 0f : Mathf.Clamp01(amount) * 0.9f * music;
            beat.pitch = 0.8f + amount * 0.7f;
        }

        // master rides the listener, music rides the looping beds, sfx rides the one-shots
        public static void ApplyVolumes()
        {
            AudioListener.volume = muted ? 0f : Mathf.Clamp01(master);
            if (drone != null) drone.volume = 0.35f * Mathf.Clamp01(music);
            if (rain != null) rain.volume = 0.45f * Mathf.Clamp01(music);
        }

        public static void SetMute(bool m)
        {
            muted = m;
            AudioListener.volume = m ? 0f : Mathf.Clamp01(master);
            if (drone != null) drone.mute = m;
            if (beat != null) beat.mute = m;
            if (rain != null) rain.mute = m;
            if (src != null) src.mute = m;
        }

        static AudioClip Get(string name)
        {
            AudioClip c;
            if (clips.TryGetValue(name, out c) && c != null) return c;
            string real;
            if (Real.TryGetValue(name, out real)) c = Resources.Load<AudioClip>("Sounds/" + real);
            if (c == null) c = Resources.Load<AudioClip>("Sounds/" + name);   // a recorded replacement, if there is one
            if (c == null) c = Make(name);
            clips[name] = c;
            return c;
        }

        static float Noise() { return Random.value * 2f - 1f; }

        // a looping signature sound for each MX (and the guards)
        public static AudioClip Cue(string kind)
        {
            string key = "cue_" + kind;
            AudioClip c;
            if (clips.TryGetValue(key, out c) && c != null) return c;
            c = Resources.Load<AudioClip>("Sounds/" + kind);   // a recorded MX loop, if there is one
            if (c != null) { clips[key] = c; return c; }
            float len = kind == "secbot" ? 2.8f : 2f;
            int n = (int)(SR * len);
            var d = new float[n];
            float lp = 0f;
            float[] notes = { 784f, 659f, 523f, 659f, 587f, 494f, 523f, 659f };
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SR;
                float v = 0f;
                switch (kind)
                {
                    case "omega": { float lt = t % 0.25f; v = Mathf.Sin(2f * Mathf.PI * notes[(int)(t / 0.25f) % 8] * t) * Mathf.Exp(-lt * 12f) * 0.3f; } break;
                    case "snicker": { float g = t % 1f < 0.6f ? 0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * 7f * t) : 0f; v = Mathf.Sin(2f * Mathf.PI * (520f + 120f * Mathf.Sin(2f * Mathf.PI * 7f * t)) * t) * g * 0.25f; } break;
                    case "kabob": v = Noise() * 0.18f * (0.6f + 0.4f * Mathf.Sin(2f * Mathf.PI * 31f * t)); break;
                    case "aagar": { float b = Mathf.Sin(Mathf.PI * (t % 1f)); v = (Noise() * 0.3f + Mathf.Sin(2f * Mathf.PI * 140f * t) * 0.06f) * b * b; } break;
                    case "pup": { float pt = t % 0.5f; v = pt < 0.12f ? Mathf.Sin(2f * Mathf.PI * (900f - 1400f * pt) * pt) * Mathf.Exp(-pt * 14f) * 0.35f : 0f; } break;
                    case "hush": lp += (Noise() - lp) * 0.05f; v = lp * 0.8f * (0.5f + 0.5f * Mathf.Sin(Mathf.PI * t)); break;
                    case "tick": { float tt = t % 0.5f; v = Mathf.Sin(2f * Mathf.PI * 1300f * tt) * Mathf.Exp(-tt * 70f) * 0.5f; } break;
                    case "x": v = ((int)(t * 30f) % 3 != 0 ? Mathf.Sign(Mathf.Sin(2f * Mathf.PI * (200f + 400f * Random.value) * t)) : 0f) * 0.1f; break;
                    case "echo": { float et = t % 1f; v = Noise() * (Mathf.Exp(-et * 40f) + 0.5f * (et > 0.3f ? Mathf.Exp(-(et - 0.3f) * 40f) : 0f)) * 0.45f; } break;
                    case "teacher": { float ct = t % 0.7f; v = Mathf.Sin(2f * Mathf.PI * 220f * t) * 0.08f + Noise() * Mathf.Exp(-ct * 50f) * 0.35f; } break;
                    case "exceller": v = Mathf.Sin(2f * Mathf.PI * (48f + 6f * Mathf.Sin(2f * Mathf.PI * 2f * t)) * t) * 0.45f + Noise() * 0.06f; break;
                    case "sudden": { float st = t % 0.14f; v = (t % 1f < 0.5f) ? Noise() * Mathf.Exp(-st * 200f) * 0.55f : 0f; } break;
                    case "guard": { float rt = t % 2f; v = (rt < 0.6f ? Noise() * 0.2f : 0f) + (rt < 0.08f ? Mathf.Sin(2f * Mathf.PI * 1000f * t) * 0.1f : 0f); } break;
                    case "secbot":
                        {
                            // a deep, slow double heartbeat
                            float bt = t % 1.4f;
                            float env = Mathf.Exp(-bt * 18f) + 0.8f * (bt > 0.28f ? Mathf.Exp(-(bt - 0.28f) * 18f) : 0f);
                            v = Mathf.Sin(2f * Mathf.PI * 42f * t) * env * 0.7f;
                        }
                        break;
                    case "allas": v = Mathf.Sin(2f * Mathf.PI * (330f + 30f * Mathf.Sin(2f * Mathf.PI * 5f * t)) * t) * 0.15f + Noise() * 0.12f; break;
                    default: v = 0f; break;
                }
                // fade the loop ends so it doesn't click
                float edge = Mathf.Min(1f, Mathf.Min(t, len - t) * 20f);
                d[i] = Mathf.Clamp(v * edge, -1f, 1f);
            }
            c = AudioClip.Create(key, n, 1, SR, false);
            c.SetData(d, 0);
            clips[key] = c;
            return c;
        }

        static AudioClip Make(string name)
        {
            float len = 0.3f;
            switch (name)
            {
                case "drone": len = 8f; break;
                case "heart": len = 1f; break;
                case "scream": len = 1.4f; break;
                case "stomp": len = 0.5f; break;
                case "stinger": len = 1.6f; break;
                case "chime": len = 0.9f; break;
                case "tape": len = 0.6f; break;
                case "slam": len = 0.6f; break;
                case "door": len = 0.5f; break;
                case "whoosh": len = 0.4f; break;
            }
            int n = (int)(SR * len);
            var d = new float[n];
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SR;
                float u = t / len;
                float v = 0f;
                switch (name)
                {
                    case "step":
                        lp += (Noise() - lp) * 0.08f;
                        v = lp * Mathf.Exp(-t * 40f) * 2.5f;
                        break;
                    case "stomp":
                        v = (Mathf.Sin(2f * Mathf.PI * (55f - 30f * u) * t) + Noise() * 0.3f) * Mathf.Exp(-t * 9f) * 1.2f;
                        break;
                    case "slam":
                        lp += (Noise() - lp) * 0.2f;
                        v = (lp * 1.5f + Mathf.Sin(2f * Mathf.PI * 70f * t) * 0.8f) * Mathf.Exp(-t * 10f);
                        break;
                    case "knock":
                        v = (Mathf.Sin(2f * Mathf.PI * 140f * t) + Noise() * 0.4f) * Mathf.Exp(-t * 30f);
                        break;
                    case "door":
                        v = (Mathf.Sin(2f * Mathf.PI * (200f + 80f * Mathf.Sin(t * 30f)) * t) * 0.3f + Noise() * 0.15f) * Mathf.Sin(Mathf.PI * u);
                        break;
                    case "creak":
                        v = Mathf.Sin(2f * Mathf.PI * (300f + 200f * Mathf.Sin(t * 40f)) * t) * 0.3f * Mathf.Sin(Mathf.PI * u);
                        break;
                    case "scream":
                        v = (Mathf.Sin(2f * Mathf.PI * (520f + 260f * Mathf.Sin(t * 33f)) * t) * 0.6f + Noise() * 0.6f) * Mathf.Min(1f, t * 20f) * (1f - u);
                        break;
                    case "stinger":
                        v = (Mathf.Sin(2f * Mathf.PI * 110f * t) + Mathf.Sin(2f * Mathf.PI * 116.5f * t) + Mathf.Sin(2f * Mathf.PI * 233f * t) * 0.5f) * 0.3f * Mathf.Exp(-t * 2f);
                        break;
                    case "chime":
                        v = (Mathf.Sin(2f * Mathf.PI * 880f * t) + Mathf.Sin(2f * Mathf.PI * 1320f * t) * 0.5f) * 0.4f * Mathf.Exp(-t * 4f);
                        break;
                    case "buzz":
                        v = Mathf.Sign(Mathf.Sin(2f * Mathf.PI * 110f * t)) * 0.25f * (1f - u);
                        break;
                    case "zap":
                        v = (Noise() * 0.5f + Mathf.Sin(2f * Mathf.PI * (1200f - 900f * u) * t) * 0.5f) * (1f - u);
                        break;
                    case "whoosh":
                        lp += (Noise() - lp) * (0.05f + 0.2f * Mathf.Sin(Mathf.PI * u));
                        v = lp * 2f * Mathf.Sin(Mathf.PI * u);
                        break;
                    case "paper":
                        v = Noise() * 0.3f * Mathf.Sin(Mathf.PI * u);
                        break;
                    case "tape":
                        v = (Mathf.Sin(2f * Mathf.PI * 60f * t) * 0.3f + Noise() * 0.1f) * (u < 0.15f ? 1f : 0.4f);
                        break;
                    case "tone0": v = Mathf.Sin(2f * Mathf.PI * 330f * t) * 0.4f * (1f - u); break;
                    case "tone1": v = Mathf.Sin(2f * Mathf.PI * 392f * t) * 0.4f * (1f - u); break;
                    case "tone2": v = Mathf.Sin(2f * Mathf.PI * 494f * t) * 0.4f * (1f - u); break;
                    case "tone3": v = Mathf.Sin(2f * Mathf.PI * 587f * t) * 0.4f * (1f - u); break;
                    case "heart":
                        {
                            float a = Mathf.Exp(-Mathf.Pow((t - 0.05f) * 30f, 2f)) + 0.7f * Mathf.Exp(-Mathf.Pow((t - 0.28f) * 30f, 2f));
                            v = Mathf.Sin(2f * Mathf.PI * 50f * t) * a;
                        }
                        break;
                    case "drone":
                        lp += (Noise() - lp) * 0.01f;
                        v = (Mathf.Sin(2f * Mathf.PI * 55f * t) * 0.25f + Mathf.Sin(2f * Mathf.PI * 82.4f * t + Mathf.Sin(t * 0.785f) * 2f) * 0.12f + lp * 0.6f) * 0.5f;
                        break;
                    default:
                        v = Noise() * 0.2f * (1f - u);
                        break;
                }
                d[i] = Mathf.Clamp(v, -1f, 1f);
            }
            var clip = AudioClip.Create(name, n, 1, SR, false);
            clip.SetData(d, 0);
            return clip;
        }
    }
}
