// MX Mortem - sounds are generated in code; a recorded file in Resources/Sounds with the same name replaces any of them
//
// SESSION QF4: the last code-synthesised sounds are gone. Every MX's looping signature is now BUILT from
// the owner's recordings (layered, low-passed, placed in time - see CueLayers) and pitched per MX on the
// AudioSource (CuePitch), and the five one-shots that had no recording ("pup", "tone", "omega",
// "exceller", "allas") now point at real files in Real. Make() still exists as a last resort, and if it
// is ever reached it logs "SYNTH FALLBACK <name>" - after the playtest that count has to be zero.
using System.Collections.Generic;
using UnityEngine;

namespace MXMortem
{
    public static class Sfx
    {
        const int SR = 22050;
        static readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        static readonly HashSet<string> fellBack = new HashSet<string>();
        static AudioSource src, drone, beat, rain;
        public static bool muted;
        public static float master = 1f, music = 1f, sfx = 1f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            clips.Clear();
            fellBack.Clear();
            muted = false;
            src = null; drone = null; beat = null; rain = null;
        }

        // SESSION QF2: the owner's recordings replace the generated cues by name, so every existing call
        // site (doors, keypads, steps, stingers, zaps, tape whirrs, page turns) plays the real asset.
        // SESSION QF4: pup/tone/omega/exceller/allas added - these were the last five names that still
        // fell through to Make() in normal play.
        static readonly Dictionary<string, string> Real = new Dictionary<string, string>
        {
            { "slam", "door/slam_heavy" }, { "door", "door/slam" }, { "chime", "door/beep" },
            { "stinger", "hit/stinger_pluck" }, { "scream", "hit/roar_a" }, { "stomp", "mx/step_metal" },
            { "whoosh", "grapple/zip" }, { "creak", "door/rattle" }, { "zap", "tools/laser_fire" },
            { "paper", "ui/page" }, { "tape", "tools/switch" }, { "knock", "door/rattle" },
            { "buzz", "door/error" }, { "tone0", "ui/click" }, { "tone1", "ui/click" },
            { "tone2", "ui/click" }, { "tone3", "ui/click" }, { "step", "player/step_1" },
            { "drone", "amb/drone" }, { "heart", "heart/heartbeat" },
            { "tone", "ui/click" }, { "pup", "player/step_2" }, { "omega", "birthday/musicbox" },
            { "exceller", "mx/step_metal" }, { "allas", "birthday/musicbox" }
        };

        public static void Init(GameObject host)
        {
            MXAudio.Init(host);
            MXVoice.Init(host);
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

        // ---------------------------------------------------------------- the MX cues
        // SESSION QF4: one layer list per MX. Each layer is a real recording, optionally repeated at a
        // rhythm, mixed into a short seamless loop and low-passed (lp is the cutoff in Hz) so the big MXs
        // sound muffled and the small ones thin. Pitch is NOT baked in here: Enemy puts CuePitch(kind) on
        // the AudioSource, which is also what lets Tick speed up when he hunts.
        struct Layer { public string path; public float at, every, gain, lp; }
        static Layer L(string path, float at, float every, float gain, float lp)
        {
            return new Layer { path = path, at = at, every = every, gain = gain, lp = lp };
        }

        public static float CuePitch(string kind)
        {
            float p = MXAudio.PitchFor(kind);
            if (kind == "vellum") p *= 1.55f;          // a ballerina box
            else if (kind == "allas") p *= 1.4f;       // a glinting little box
            else if (kind == "snicker") p *= 1.35f;    // quiet, pitched-up growl
            else if (kind == "pup") p *= 1.2f;
            return Mathf.Clamp(p, 0.4f, 2.2f);
        }

        static float CueLen(string k)
        {
            switch (k)
            {
                case "tick": case "sudden": case "echo": return 2f;
                case "pup": return 1.2f;
                case "hush": return 6f;
            }
            return 4f;
        }

        static Layer[] CueLayers(string k)
        {
            switch (k)
            {
                case "omega":   return new[] { L("birthday/musicbox", 0f, 0f, 0.55f, 2400f) };
                case "teacher": return new[] { L("ui/click", 0f, 0.7f, 0.5f, 6000f), L("mx/servo_a", 1.1f, 1.4f, 0.18f, 1500f) };
                case "aagar":   return new[] { L("mx/breath", 0f, 1.9f, 1.1f, 1800f) };
                case "kabob":   return new[] { L("mx/growl_reverb", 0f, 0f, 0.8f, 900f), L("amb/hum", 0.7f, 2.4f, 0.18f, 700f) };
                case "snicker": return new[] { L("mx/growl", 0.2f, 2.1f, 0.4f, 4000f) };
                case "tick":    return new[] { L("ui/click", 0f, 0.5f, 0.6f, 9000f) };
                case "exceller":return new[] { L("mx/step_metal", 0f, 1.4f, 0.9f, 800f), L("mx/breath", 0.5f, 2.8f, 0.5f, 700f) };
                case "hush":    return new[] { L("vent/scrape_soft", 0.3f, 0f, 0.22f, 900f) };
                case "echo":    return new[] { L("player/step_1", 0.12f, 0f, 0.7f, 2600f), L("player/step_1", 0.55f, 0f, 0.3f, 2200f) };
                case "sudden":  return new[] { L("ui/click", 0f, 0.19f, 0.5f, 8000f), L("ui/click", 0.31f, 0.43f, 0.42f, 8000f) };
                case "x":       return new[] { L("amb/hum", 0f, 0f, 0.6f, 500f), L("power/flicker", 0.6f, 1.7f, 0.3f, 3000f) };
                case "vellum":  return new[] { L("birthday/musicbox", 0.1f, 0f, 0.45f, 5000f) };
                case "allas":   return new[] { L("birthday/musicbox", 0f, 0f, 0.5f, 7000f) };
                case "pup":     return new[] { L("player/step_2", 0f, 0.28f, 0.6f, 7000f) };
                case "guard":   return new[] { L("mx/servo_b", 0f, 1.8f, 0.5f, 2000f), L("door/error", 1.2f, 2.6f, 0.28f, 4000f) };
                case "secbot":  return new[] { L("mx/servo_a", 0f, 1.5f, 0.5f, 1600f), L("ui/glitch", 1.1f, 2.4f, 0.35f, 5000f) };
            }
            return new Layer[0];
        }

        // a looping signature sound for each MX (and the guards), assembled from the recordings
        public static AudioClip Cue(string kind)
        {
            string key = "cue_" + kind;
            AudioClip c;
            if (clips.TryGetValue(key, out c) && c != null) return c;
            var layers = CueLayers(kind);
            float len = CueLen(kind);
            var buf = new float[(int)(SR * len)];
            int mixed = 0;
            for (int i = 0; i < layers.Length; i++) if (MixLayer(buf, layers[i])) mixed++;
            if (mixed == 0)
            {
                // no recordings could be read for this MX: keep the old synth rather than go silent
                c = MakeCue(kind);
            }
            else
            {
                Edge(buf);
                c = AudioClip.Create(key, buf.Length, 1, SR, false);
                c.SetData(buf, 0);
            }
            clips[key] = c;
            return c;
        }

        // mix one recording into the loop, resampled to our rate, repeated at its rhythm, low-passed
        static bool MixLayer(float[] dst, Layer l)
        {
            var s = MXAudio.Clip(l.path);
            if (s == null || s.samples <= 0) return false;
            int ch = Mathf.Max(1, s.channels);
            int cnt = s.samples * ch;
            var raw = new float[cnt];
            try { if (!s.GetData(raw, 0)) return false; } catch { return false; }
            float step = s.frequency / SR;
            int n = dst.Length;
            float y = 0f;
            float k = l.lp >= SR * 0.45f ? 1f : 1f - Mathf.Exp(-2f * Mathf.PI * l.lp / SR);   // one-pole low pass
            for (int rep = 0; ; rep++)
            {
                int off = (int)((l.at + rep * l.every) * SR);
                if (off >= n) break;
                for (int i = 0; i < (int)(s.length * SR) && off + i < n; i++)
                {
                    int si = (int)(i * step) * ch;
                    if (si < 0 || si >= cnt - ch) break;
                    float v = 0f;
                    for (int c2 = 0; c2 < ch; c2++) v += raw[si + c2];
                    v /= ch;
                    y += (v - y) * k;
                    dst[off + i] += y * l.gain;
                }
                if (l.every <= 0.0001f) break;
            }
            return true;
        }

        // fades the loop ends so it doesn't click
        static void Edge(float[] d)
        {
            int e = Mathf.Min(d.Length / 2, SR / 15);
            for (int i = 0; i < e; i++)
            {
                float k = (float)i / e;
                d[i] *= k;
                d[d.Length - 1 - i] *= k;
            }
            for (int i = 0; i < d.Length; i++) d[i] = Mathf.Clamp(d[i], -1f, 1f);
        }

        // the old synthesised loop, only reached if no recording could be read at all
        static AudioClip MakeCue(string kind)
        {
            float len = kind == "secbot" ? 2.8f : 2f;
            int n = (int)(SR * len);
            var d = new float[n];
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SR;
                float v = 0f;
                switch (kind)
                {
                    case "aagar": { float b = Mathf.Sin(Mathf.PI * (t % 1f)); v = (Noise() * 0.3f + Mathf.Sin(2f * Mathf.PI * 140f * t) * 0.06f) * b * b; } break;
                    case "hush": lp += (Noise() - lp) * 0.05f; v = lp * 0.8f * (0.5f + 0.5f * Mathf.Sin(Mathf.PI * t)); break;
                    default: v = Noise() * 0.05f; break;
                }
                float edge = Mathf.Min(1f, Mathf.Min(t, len - t) * 20f);
                d[i] = Mathf.Clamp(v * edge, -1f, 1f);
            }
            var c = AudioClip.Create("cue_" + kind, n, 1, SR, false);
            c.SetData(d, 0);
            return c;
        }

        static AudioClip Make(string name)
        {
            // SESSION QF4: this must never run in normal play. If it does, the log names the offender.
            if (fellBack.Add(name)) Debug.Log("SYNTH FALLBACK " + name);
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
