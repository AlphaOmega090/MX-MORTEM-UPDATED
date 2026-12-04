// SESSION QF4 - the owner's recorded voice lines, played as recordings (never processed further).
//
// Every line is a mono WAV in Resources/Voice/. Three kinds of playback:
//   MX lines    - 3D on the MX that owns them (spatialBlend 1), one line per MX at a time, and the
//                 wandering lines are spaced 9-15 s apart. The subtitle for the same beat comes from
//                 MXData.Line() in Enemy.cs, so picture, words and voice line up.
//   Saldgs      - 2D, straight over the camera (he is the one you are playing).
//   Tapes       - 3D from the VHS TV that is playing the tape, so walking away takes the voice with it.
// Everything rides the SFX slider (no AudioMixer: WebGL cannot run mixer effects) and nothing plays
// while Omega's LMS track owns the mix, except the death-screen line after a catch.
using System.Collections.Generic;
using UnityEngine;

namespace MXMortem
{
    public static class MXVoice
    {
        static readonly Dictionary<string, AudioClip> cache = new Dictionary<string, AudioClip>();
        static readonly Dictionary<string, float> nextWander = new Dictionary<string, float>();
        static AudioSource flat, breath;      // Saldgs, and his locker breathing loop
        static int hushSpot;

        // which line means what, per MX (per the owner's list). Kinds that are not here have no lines.
        static readonly Dictionary<string, string[]> Spot = new Dictionary<string, string[]>
        {
            { "aagar", new[] { "aagar_01" } }, { "echo", new[] { "echo_01" } },
            { "hush", new[] { "hush_01", "hush_02" } }, { "snicker", new[] { "snickee_01" } },
            { "teacher", new[] { "mx030_01", "mx030_02", "mx030_03" } },
            { "kabob", new[] { "kabob_01", "kabob_02", "kabob_03" } },
            { "tick", new[] { "tick_01a", "tick_01b", "tick_01c" } }, { "x", new[] { "x_01a", "x_01b", "x_01c", "x_01d", "x_02a", "x_02b", "x_02c", "x_02d" } }, { "omega", new[] { "omega_02", "omega_03", "omega_04" } }, { "vellum", new[] { "vellum_01", "vellum_02" } },
        };
        static readonly Dictionary<string, string[]> Wander = new Dictionary<string, string[]>
        {
            { "allas", new[] { "allas_10", "allas_11", "allas_12", "allas_13", "allas_14", "allas_15", "allas_16", "allas_17" } },
            { "aagar", new[] { "aagar_02", "aagar_03", "aagar_04" } },
            { "echo", new[] { "echo_02", "echo_03" } },
            { "hush", new[] { "hush_03", "hush_04" } },
            { "kabob", new[] { "kabob_04", "kabob_05", "kabob_06" } },
            { "tick", new[] { "tick_02a", "tick_02b", "tick_02c", "tick_02d", "tick_03a", "tick_03b", "tick_03c", "tick_03d" } },
            { "x", new[] { "x_03a", "x_03b", "x_03c", "x_03d", "x_04a", "x_04b", "x_04c", "x_04d", "x_05a", "x_05b", "x_05c", "x_05d" } },
            { "omega", new[] { "omega_05", "omega_06", "omega_07", "omega_08", "omega_09", "omega_12" } },
            { "teacher", new[] { "mx030_04", "mx030_05", "mx030_06", "mx030_07", "mx030_08", "mx030_09" } },
            { "vellum", new[] { "vellum_07", "vellum_08", "vellum_10", "vellum_11", "vellum_12" } },
            { "exceller", new[] { "exceller_02", "exceller_03", "exceller_extra" } },
            { "snicker", new[] { "snickee_02", "snickee_03", "snickee_extra", "snickee_extra2" } },
        };
        // hunting: Exceller breathes when he wanders and roars a line once he is on you (01 is the THOOM stomp)
        static readonly Dictionary<string, string> Hunt = new Dictionary<string, string>
        {
            { "exceller", "exceller_04" }, { "omega", "omega_11" },
        };
        static readonly Dictionary<string, string> Death = new Dictionary<string, string>
        {
            { "aagar", "aagar_05" }, { "echo", "echo_04" }, { "teacher", "mx030_10" }, { "kabob", "kabob_07" }, { "x", "x_06a" }, { "omega", "omega_19" }, { "allas", "allas_18" }, { "vellum", "vellum_13" },
        };
        // the tape recordings: only these five tapes were voiced
        static readonly Dictionary<int, string> TapeClips = new Dictionary<int, string>
        {
            { 1, "tape_01" }, { 3, "tape_03" }, { 4, "tape_04" }, { 5, "tape_05" }, { 7, "tape_07" },
        };

        public static bool ready;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            cache.Clear(); nextWander.Clear();
            flat = breath = null; ready = false; hushSpot = 0;
        }

        public static void Init(GameObject host)
        {
            flat = Make2D(host, "mx_voice_flat");
            breath = Make2D(host, "mx_voice_breath");
            ready = true;
        }

        static AudioSource Make2D(GameObject host, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(host.transform, false);
            var a = go.AddComponent<AudioSource>();
            a.playOnAwake = false;
            a.spatialBlend = 0f;
            a.dopplerLevel = 0f;
            return a;
        }

        public static AudioClip Clip(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            AudioClip c;
            if (cache.TryGetValue(id, out c) && c != null) return c;
            c = Resources.Load<AudioClip>("Voice/" + id);
            cache[id] = c;
            if (c == null) Debug.LogWarning("MXVOICE missing Voice/" + id);
            return c;
        }

        static float Vol() { return Mathf.Clamp01(Sfx.sfx); }

        // ---------------------------------------------------------------- MX lines
        static AudioSource SrcFor(Enemy e)
        {
            string nm = "mx_voice_" + e.kind;
            var have = e.transform.Find(nm);
            if (have != null) { var got = have.GetComponent<AudioSource>(); if (got != null) return got; }
            var go = new GameObject(nm);
            go.transform.SetParent(e.transform, false);
            go.transform.localPosition = Vector3.up * 1.5f;   // out of the mouth, not the feet
            var a = go.AddComponent<AudioSource>();
            a.playOnAwake = false;
            a.spatialBlend = 1f;
            a.rolloffMode = AudioRolloffMode.Linear;   // logarithmic with a 1.2 m min made every line near-silent past a few metres
            a.minDistance = 7f;
            // Hush whispers right in your ear and has to stay audible; the big ones carry further
            a.maxDistance = e.kind == "hush" ? 22f : 48f;
            a.dopplerLevel = 0f;
            a.spatialBlend = 0.8f;
            if (e.kind == "omega")
            {
                // Mr Puzzles-style menace on top of the actor's own voice: a touch of doubling and a small cold room, nothing that changes who is speaking
                var ch = go.AddComponent<AudioChorusFilter>();
                ch.dryMix = 0.9f; ch.wetMix1 = 0.3f; ch.wetMix2 = 0.0f; ch.wetMix3 = 0.0f; ch.delay = 28f; ch.rate = 0.6f; ch.depth = 0.04f;
                var rv = go.AddComponent<AudioReverbFilter>();
                rv.reverbPreset = AudioReverbPreset.Hallway; rv.dryLevel = 0f; rv.room = -1500f; rv.reverbLevel = -900f; rv.decayTime = 1.3f;
            }
            return a;
        }

        // true when this MX has recorded lines: its written captions are then skipped, so a caption never shows without its voice
        public static bool HasLines(string kind) { return Spot.ContainsKey(kind) || Wander.ContainsKey(kind) || Hunt.ContainsKey(kind); }

        static string Pick(string kind, string why)
        {
            if (why == "spot")
            {
                string hunt;
                if (Hunt.TryGetValue(kind, out hunt)) return hunt;
                string[] s;
                if (Spot.TryGetValue(kind, out s) && s.Length > 0)
                {
                    if (kind == "hush") return s[(hushSpot++) % s.Length];
                    return s[0];
                }
                return null;
            }
            if (why == "chase")
            {
                string hunt; string[] sp; string[] wd;
                var pool = new List<string>();
                if (Hunt.TryGetValue(kind, out hunt)) pool.Add(hunt);
                if (Spot.TryGetValue(kind, out sp)) pool.AddRange(sp);
                if (Wander.TryGetValue(kind, out wd)) pool.AddRange(wd);
                return pool.Count > 0 ? pool[Random.Range(0, pool.Count)] : null;
            }
            if (why == "wander")
            {
                string[] w;
                if (Wander.TryGetValue(kind, out w) && w.Length > 0) return w[Random.Range(0, w.Length)];
            }
            return null;
        }

        // why: "spot" (it just saw you), "wander" (the 9-15 s idle line)
        public static void MX(Enemy e, string why)
        {
            if (e == null || Sfx.muted || !ready) return;
            if (MXAudio.LmsPlaying) return;                        // never over Omega's track
            string id = Pick(e.kind, why);
            if (id == null) return;
            var clip = Clip(id);
            if (clip == null) return;
            var a = SrcFor(e);
            if (a.isPlaying) return;                               // one line at a time, per MX
            if (why == "wander" || why == "chase")
            {
                float t; string key = e.kind + (why == "chase" ? "#c" : "");
                if (nextWander.TryGetValue(key, out t) && Time.time < t) return;
                nextWander[key] = Time.time + (why == "chase" ? Random.Range(6f, 10f) : Random.Range(7f, 12f));
            }
            a.Stop();
            a.clip = clip;
            a.pitch = (e.kind == "omega" ? 0.94f : MXAudio.PitchFor(e.kind)) * Random.Range(0.99f, 1.01f);   // Omega: only a hair below the actor's natural voice (0.62x was far too deep)
            a.volume = 1f * Vol();
            a.Play();
            Debug.Log("MXVOICE " + e.kind + " " + why + " -> " + id);
        }

        // the line that plays once over that MX's death screen
        public static void DeathLine(string kind)
        {
            if (Sfx.muted || flat == null) return;
            string id;
            if (!Death.TryGetValue(kind, out id)) return;
            if (kind == "x") id = new[] { "x_06a", "x_06b", "x_06c" }[Random.Range(0, 3)];
            var c = Clip(id);
            if (c == null) return;
            flat.Stop();
            flat.clip = c;
            flat.pitch = kind == "omega" ? 0.94f : 1f;
            flat.volume = 0.9f * Vol();
            flat.Play();
            Debug.Log("MXVOICE death " + kind + " -> " + id);
        }

        // ---------------------------------------------------------------- Saldgs (2D)
        public static void Sal(string id, float vol = 1f, bool restart = true)
        {
            if (flat == null || Sfx.muted) return;
            var c = Clip(id);
            if (c == null) return;
            if (flat.isPlaying && !restart) return;
            flat.Stop();
            flat.clip = c;
            flat.pitch = 1f;
            flat.volume = Mathf.Clamp01(vol) * Vol();
            flat.Play();
            Debug.Log("MXVOICE sal " + id);
        }

        // QF8: cut the 2D voice (the intro voiceover) dead when the tape picture hands over to the menu
        // Allas over the speakers: n = script line 1..22 (allas_01..allas_22)
        public static void Allas(int n, float vol = 1f) { Sal("allas_" + n.ToString("00"), vol); }
        public static bool SalBusy() { return flat != null && flat.isPlaying; }
        public static void SalStop() { if (flat != null) flat.Stop(); }

        // seconds into the 2D Saldgs/intro voice clip that is playing now, or -1 when it isn't
        public static float SalTime(string id)
        {
            if (flat == null || flat.clip == null || !flat.isPlaying || flat.clip.name != id) return -1f;
            return flat.time;
        }

        // the quiet breathing loop Saldgs does while he is shut in a locker
        public static void Breathe(bool on)
        {
            if (breath == null) return;
            if (!on) { breath.Stop(); return; }
            if (breath.isPlaying) return;
            var c = Clip("saldgs_17");
            if (c == null) return;
            breath.clip = c;
            breath.loop = true;
            breath.pitch = 1f;
            breath.volume = 0.5f * Vol();
            breath.Play();
            Debug.Log("MXVOICE locker breathing on");
        }

        // ---------------------------------------------------------------- tapes (3D at the TV)
        public static AudioSource Tape(int id, Transform at)
        {
            string cid;
            if (at == null || Sfx.muted || !TapeClips.TryGetValue(id, out cid)) return null;
            var c = Clip(cid);
            if (c == null) return null;
            var go = new GameObject("tape_vo_" + id);
            go.transform.position = at.position + Vector3.up * 1.2f;
            var a = go.AddComponent<AudioSource>();
            a.clip = c;
            a.spatialBlend = 1f;
            a.rolloffMode = AudioRolloffMode.Logarithmic;
            a.minDistance = 2f;
            a.maxDistance = 22f;
            a.dopplerLevel = 0f;
            a.volume = 0.9f * Vol();
            a.Play();
            Debug.Log("MXVOICE tape " + id + " -> " + cid + " (" + c.length.ToString("0.0") + "s)");
            Object.Destroy(go, c.length + 0.5f);
            return a;
        }

        public static bool TapeHasVoice(int id) { return TapeClips.ContainsKey(id) && Clip(TapeClips[id]) != null; }
        public static float TapeLength(int id)
        {
            string cid;
            if (!TapeClips.TryGetValue(id, out cid)) return 0f;
            var c = Clip(cid);
            return c != null ? c.length : 0f;
        }

        // ---------------------------------------------------------------- each frame
        public static void Tick(float dt)
        {
            if (!ready) return;
            if (flat != null && flat.isPlaying) flat.volume = Mathf.Clamp01(flat.volume);   // keeps the slider honest
            if (breath != null && breath.isPlaying) breath.volume = 0.5f * Vol();
        }
    }
}
