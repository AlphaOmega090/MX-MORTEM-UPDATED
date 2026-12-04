// SESSION QF2 - the recorded audio bed. Every sound the owner downloaded lives in
// Resources/Sounds/<category>/ and is played from here with AudioSource volume, pitch and
// spatialBlend only: no AudioMixer, because WebGL cannot run mixer effects. Three buses ride the
// Settings sliders - master on the listener, music on the beds, sfx on the one-shots.
using System.Collections.Generic;
using UnityEngine;

namespace MXMortem
{
    public static class MXAudio
    {
        static readonly Dictionary<string, AudioClip> cache = new Dictionary<string, AudioClip>();

        static AudioSource one, ui;                 // 2D one-shots
        static AudioSource chaseA, chaseB, lms;     // the chase layers
        static AudioSource ambA, ambB, music;       // beds that crossfade
        static AudioSource vent, grab, magnet;      // loops owned by a mechanic
        static GameObject hostGo;

        public static bool ready;
        static string ambNow = "";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            cache.Clear(); ready = false; ambNow = "";
            one = ui = chaseA = chaseB = lms = ambA = ambB = music = vent = grab = magnet = null;
            hostGo = null;
        }

        public static void Init(GameObject host)
        {
            hostGo = host;
            one = Src(host, "mx_audio_one");
            ui = Src(host, "mx_audio_ui");
            chaseA = Loop(host, "chase/chase_a", "mx_chase_a", 0f);
            chaseB = Loop(host, "chase/chase_b", "mx_chase_b", 0f);
            lms = Loop(host, "lms/omega_lms", "mx_lms", 0f);
            ambA = Src(host, "mx_amb_a");
            ambB = Src(host, "mx_amb_b");
            music = Loop(host, "birthday/musicbox", "mx_music", 0f);
            vent = Loop(host, "vent/scrape", "mx_vent", 0f);
            grab = Loop(host, "tools/beam", "mx_beam", 0f);
            magnet = Loop(host, "magnet/hum", "mx_magnet", 0f);
            ready = true;
            ApplyVolumes();
        }

        static AudioSource Src(GameObject host, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(host.transform, false);
            var a = go.AddComponent<AudioSource>();
            a.playOnAwake = false;
            a.spatialBlend = 0f;
            return a;
        }

        static AudioSource Loop(GameObject host, string path, string name, float vol)
        {
            var a = Src(host, name);
            a.clip = Clip(path);
            a.loop = true;
            a.volume = 0f;
            if (a.clip != null) a.Play();
            return a;
        }

        public static AudioClip Clip(string path)
        {
            AudioClip c;
            if (cache.TryGetValue(path, out c)) return c;
            c = Resources.Load<AudioClip>("Sounds/" + path);
            cache[path] = c;
            if (c == null) Debug.LogWarning("MXAUDIO missing Sounds/" + path);
            return c;
        }

        // ---------------------------------------------------------------- one-shots
        public static void Play(string path, float vol = 1f, float pitch = 1f)
        {
            if (!ready || one == null || Sfx.muted) return;
            var c = Clip(path);
            if (c == null) return;
            one.pitch = pitch;
            one.PlayOneShot(c, Mathf.Clamp01(vol) * Mathf.Clamp01(Sfx.sfx));
        }

        public static void Ui(string path, float vol = 0.7f, float pitch = 1f)
        {
            if (ui == null || Sfx.muted) return;
            var c = Clip(path);
            if (c == null) return;
            ui.pitch = pitch;
            ui.PlayOneShot(c, Mathf.Clamp01(vol) * Mathf.Clamp01(Sfx.sfx));
        }

        // a 3D one-shot: spatialBlend 1, logarithmic rolloff, a sensible max distance
        public static void At(string path, Vector3 pos, float vol = 1f, float pitch = 1f, float maxDist = 32f)
        {
            if (Sfx.muted) return;
            var c = Clip(path);
            if (c == null) return;
            var go = new GameObject("mx_at");
            go.transform.position = pos;
            var a = go.AddComponent<AudioSource>();
            a.clip = c; a.volume = Mathf.Clamp01(vol) * Mathf.Clamp01(Sfx.sfx);
            a.pitch = pitch;
            a.spatialBlend = 1f;
            a.rolloffMode = AudioRolloffMode.Logarithmic;
            a.minDistance = 1.5f;
            a.maxDistance = maxDist;
            a.dopplerLevel = 0f;
            a.Play();
            Object.Destroy(go, Mathf.Min(20f, c.length / Mathf.Max(0.2f, pitch) + 0.2f));
        }

        // ---------------------------------------------------------------- the chase
        // Ignited-animatronics style: two loops layered, cut dead the instant you are caught, faded
        // out two seconds after the chase is lost. Omega's LMS replaces the loop where he is the one
        // chasing and no voice lines play over it.
        static float chaseTarget, chainTarget;
        static bool chaseOn, lmsOn;

        public static void Chase(bool on, bool omegaLms = false)
        {
            chaseOn = on; lmsOn = on && omegaLms;
            if (!ready) return;
            if (!on)
            {
                // caught or lost: the loops go silent at once, the jumpscare takes over
                SetVol(chaseA, 0f); SetVol(chaseB, 0f); SetVol(lms, 0f);
            }
        }

        public static void ChaseFade(float t) { chaseTarget = Mathf.Clamp01(t); }

        public static float ChaseLevel { get { return chaseA != null ? chaseA.volume : 0f; } }

        // QF4: while Omega's own track is playing, nothing else speaks over it
        public static bool LmsPlaying { get { return lmsOn && lms != null && lms.volume > 0.02f; } }

        // ---------------------------------------------------------------- beds
        public static void Ambience(string which)
        {
            if (!ready || which == ambNow) return;
            ambNow = which;
            var from = ambA; var to = ambB;
            ambB = from; ambA = to;             // swap: the new bed fades in on ambA
            string path = which == "factory" ? "amb/factory" : which == "hum" ? "amb/hum" : "amb/drone";
            ambA.clip = Clip(path);
            ambA.loop = true;
            ambA.volume = 0f;
            if (ambA.clip != null) ambA.Play();
        }

        public static void Music(float level)
        {
            if (music == null) return;
            music.volume = Mathf.Clamp01(level) * 0.5f * Mathf.Clamp01(Sfx.music);
        }

        public static void Vent(bool crawling, bool entering)
        {
            if (vent == null) return;
            if (entering) Play("vent/hatch_open", 0.8f, Random.Range(0.95f, 1.05f));
            if (!crawling && vent.volume > 0.01f) Play("vent/hatch_close", 0.7f, Random.Range(0.95f, 1.05f));
            vent.volume = crawling ? 0.35f * Mathf.Clamp01(Sfx.sfx) : 0f;
        }

        public static void Grapple(bool holding) { if (grab != null) grab.volume = holding ? 0.3f * Mathf.Clamp01(Sfx.sfx) : 0f; }
        public static void Magnet(bool holding) { if (magnet != null) magnet.volume = holding ? 0.3f * Mathf.Clamp01(Sfx.sfx) : 0f; }

        // ---------------------------------------------------------------- MX voices
        // each MX gets its own pitch: big ones low, the small ones high
        public static float PitchFor(string kind)
        {
            switch (kind)
            {
                case "omega": return 0.62f; case "exceller": return 0.58f; case "aagar": return 0.72f;
                case "kabob": return 0.80f; case "x": return 0.86f; case "hush": return 0.92f;
                case "teacher": return 1.0f; case "snicker": return 1.18f; case "sudden": return 1.25f;
                case "echo": return 1.1f; case "allas": return 1.05f; case "vellum": return 1.12f;
                case "tick": return 1.38f; case "pup": return 1.55f;
            }
            return 1f;
        }

        // each MX has its own pair of animal+machine growls (Resources/Sounds/mx/growl_1..6), pitched per MX
        public static string GrowlFor(string kind)
        {
            int[] pick;
            switch (kind)
            {
                case "omega": pick = new[] { 1, 4 }; break;
                case "exceller": pick = new[] { 6, 1 }; break;
                case "aagar": pick = new[] { 3, 2 }; break;
                case "kabob": pick = new[] { 5, 2 }; break;
                case "x": pick = new[] { 4, 3 }; break;
                case "teacher": pick = new[] { 2, 5 }; break;
                case "snicker": pick = new[] { 3, 4 }; break;
                case "allas": pick = new[] { 5 }; break;
                case "vellum": pick = new[] { 4 }; break;
                case "echo": pick = new[] { 2 }; break;
                case "sudden": pick = new[] { 4 }; break;
                default: pick = new[] { 3 }; break;
            }
            return "mx/growl_" + pick[Random.Range(0, pick.Length)];
        }

        public static void Voice(string kind, Vector3 pos, bool breathing = false)
        {
            string f = breathing ? "mx/breath" : GrowlFor(kind);
            At(f, pos, 0.55f, PitchFor(kind) * Random.Range(0.96f, 1.05f), 22f);
        }

        public static void Servo(string kind, Vector3 pos)
        {
            At(Random.value < 0.5f ? "mx/servo_a" : "mx/servo_b", pos, 0.35f, PitchFor(kind), 14f);
        }

        // a footfall pitched under the body and synced to how fast the clip is running
        public static void MxStep(string kind, Vector3 pos, float rate)
        {
            At("mx/step_metal", pos, 0.55f, Mathf.Clamp(PitchFor(kind) * 0.9f * Mathf.Max(0.7f, rate), 0.4f, 1.6f), 20f);
        }

        public static void PlayerStep(Vector3 pos, float speed, bool metal)
        {
            if (speed < 0.4f) return;
            float p = Random.Range(0.92f, 1.08f) * Mathf.Clamp(1.15f - speed * 0.06f, 0.75f, 1.1f);
            if (metal) At("player/step_metal", pos, 0.5f, p, 12f);
            else At("player/step_" + Random.Range(1, 5), pos, 0.45f, p, 12f);
        }

        // ---------------------------------------------------------------- each frame
        public static void Tick(float dt, Vector3 listener)
        {
            if (!ready) return;
            float k = 1f - Mathf.Exp(-dt * (chaseOn ? 3f : 0.5f));   // in fast, out over ~2 s
            SetVol(chaseA, Mathf.MoveTowards(chaseA.volume, chaseOn && !lmsOn ? 0.55f * Mathf.Clamp01(Sfx.music) : 0f, dt * (chaseOn ? 2.5f : 0.55f)));
            SetVol(chaseB, Mathf.MoveTowards(chaseB.volume, chaseOn && !lmsOn ? 0.7f * Mathf.Clamp01(Sfx.music) : 0f, dt * (chaseOn ? 2.5f : 0.55f)));
            SetVol(lms, Mathf.MoveTowards(lms.volume, chaseOn && lmsOn ? 0.8f * Mathf.Clamp01(Sfx.music) : 0f, dt * (chaseOn ? 2.5f : 0.55f)));
            // the beds crossfade to whichever was asked for
            if (ambA != null) SetVol(ambA, Mathf.MoveTowards(ambA.volume, 0.35f * Mathf.Clamp01(Sfx.music), dt * 0.5f));
            if (ambB != null) SetVol(ambB, Mathf.MoveTowards(ambB.volume, 0f, dt * 0.5f));
        }

        static void SetVol(AudioSource a, float v)
        {
            if (a != null) a.volume = Mathf.Clamp01(v);
        }

        public static void ApplyVolumes()
        {
            if (one != null) one.volume = 1f;
            if (ui != null) ui.volume = 1f;
        }
    }
}
