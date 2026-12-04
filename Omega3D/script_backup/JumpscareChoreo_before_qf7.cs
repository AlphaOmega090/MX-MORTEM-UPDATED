// MX Mortem - per-MX jumpscare choreography (SESSION H).
// A sequence is a set of keyframed camera-space aim points for the FACE, camera local offset / rotation
// keys, and bone rotation offsets in degrees sampled on the real rig. Nothing is shared between MXs.
using UnityEngine;

namespace MXMortem
{
    public static class JumpscareChoreo
    {
        public struct K
        {
            public float t; public Vector3 v;
            public K(float t, float x, float y, float z) { this.t = t; v = new Vector3(x, y, z); }
        }
        public struct B
        {
            public string bone; public K[] keys;
            public B(string b, params K[] k) { bone = b; keys = k; }
        }

        public class Seq
        {
            public string kind;
            public float len = 1.35f;
            public float fov0 = 72f, fov1 = 30f;
            public K[] aim;             // where the FACE sits in camera space (x right, y up, z forward)
            public K[] camPos;          // extra camera local offset
            public K[] camRot;          // extra camera euler (pitch, yaw, roll)
            public B[] bones;
            public float[] beats = { 0.12f, 0.32f, 0.78f, 1.02f };   // anticipation, lunge, confrontation, impact
            public string clip = "scream";
            public float minZ = 1.0f;      // standoff so the head reads instead of filling the lens
            public float faceUp = 0f;      // metres from the Head bone (neck base) up to the face      // standoff so the head reads instead of filling the lens
        }

        static float Ease(float a, float b, float u)
        {
            u = Mathf.Clamp01(u); u = u * u * (3f - 2f * u);
            return Mathf.Lerp(a, b, u);
        }

        public static Vector3 Sample(K[] keys, float t)
        {
            if (keys == null || keys.Length == 0) return Vector3.zero;
            if (t <= keys[0].t) return keys[0].v;
            for (int i = 1; i < keys.Length; i++)
            {
                if (t > keys[i].t) continue;
                float u = (t - keys[i - 1].t) / Mathf.Max(0.0001f, keys[i].t - keys[i - 1].t);
                return Vector3.Lerp(keys[i - 1].v, keys[i].v, u);   // linear: physical, never floaty
            }
            return keys[keys.Length - 1].v;
        }

        static K K0(float t, float x, float y, float z) { return new K(t, x, y, z); }

        // ------------------------------------------------------------------ the thirteen
        public static Seq For(string k)
        {
            var s = new Seq { kind = k };
            switch (k)
            {
                case "omega": s.minZ = 1.15f; break;
                case "teacher": s.minZ = 1.55f; s.faceUp = 0.30f; break;
                case "kabob": s.minZ = 1.45f; s.faceUp = 0.34f; break;
                case "exceller": s.minZ = 1.55f; s.faceUp = 0.55f; break;
                case "snicker": s.minZ = 1.10f; s.faceUp = 0.42f; break;
                case "x": s.minZ = 1.25f; s.faceUp = 0.55f; break;
                case "echo": s.minZ = 1.15f; s.faceUp = 0.15f; break;
                case "hush": s.minZ = 1.35f; s.faceUp = 0.55f; break;
                case "tick": s.minZ = 1.05f; s.faceUp = 0.45f; break;
                case "sudden": s.minZ = 1.05f; s.faceUp = 0.50f; break;
                case "aagar": s.minZ = 1.50f; s.faceUp = 0.45f; break;
                case "pup": s.minZ = 1.60f; s.faceUp = -0.22f; break;
                case "vellum": s.minZ = 1.25f; s.faceUp = 0.18f; break;
            }
            switch (k)
            {
                // Omega 090: towers in from above, the TV screen drops level with the lens, cables swing
                case "omega":
                    s.len = 1.5f; s.fov0 = 72f; s.fov1 = 34f;
                    s.aim = new[] { K0(0f, 0.05f, 0.85f, 2.75f), K0(0.22f, 0.02f, 0.72f, 2.45f), K0(0.62f, 0f, 0.02f, 1.18f), K0(1.05f, 0f, -0.03f, 1.05f), K0(1.5f, 0f, -0.05f, 1.0f) };
                    s.camRot = new[] { K0(0f, 14f, 0f, 0f), K0(0.2f, 10f, -4f, -3f), K0(0.62f, -8f, 3f, 2f), K0(1.02f, -14f, 0f, 0f), K0(1.5f, -6f, 0f, 0f) };
                    s.camPos = new[] { K0(0f, 0f, 0.06f, 0f), K0(0.62f, 0f, 0f, -0.06f), K0(1.02f, 0f, -0.12f, 0.05f), K0(1.5f, 0f, -0.06f, 0.02f) };
                    s.bones = new[]
                    {
                        new B("spine", K0(0f, -12f, 0f, 0f), K0(0.3f, 8f, 0f, 0f), K0(0.65f, 12f, 0f, 0f), K0(1.05f, 8f, 0f, -4f)),
                        new B("head", K0(0f, 10f, 0f, 0f), K0(0.32f, -2f, 0f, 8f), K0(0.66f, -8f, 0f, -6f), K0(1.05f, -10f, 4f, 6f)),
                        new B("leftarm", K0(0f, -30f, 0f, -10f), K0(0.45f, -80f, 0f, -25f), K0(0.7f, -105f, 0f, -30f)),
                        new B("rightarm", K0(0f, -30f, 0f, 10f), K0(0.45f, -80f, 0f, 25f), K0(0.7f, -105f, 0f, 30f)),
                    };
                    s.beats = new[] { 0.14f, 0.34f, 0.80f, 1.06f };
                    break;

                // MX 030: fast and erratic, grabs both shoulders, unnatural head tilts
                case "teacher":
                    s.len = 1.35f; s.fov0 = 72f; s.fov1 = 30f;
                    s.aim = new[] { K0(0f, -0.55f, 0.28f, 2.1f), K0(0.18f, -0.35f, 0.2f, 1.6f), K0(0.35f, 0.05f, 0.05f, 1.05f), K0(0.5f, -0.04f, 0.02f, 1.0f), K0(0.62f, 0.05f, 0.03f, 1.02f), K0(0.78f, -0.05f, -0.02f, 0.98f), K0(1.0f, 0.02f, 0f, 1.0f), K0(1.35f, 0.0f, 0f, 0.99f) };
                    s.camRot = new[] { K0(0f, 0f, -14f, -6f), K0(0.35f, 4f, 6f, 4f), K0(0.5f, -4f, -7f, -5f), K0(0.62f, 5f, 8f, 6f), K0(0.78f, -3f, -6f, -4f), K0(1.0f, 2f, 2f, 0f), K0(1.35f, 0f, 0f, 0f) };
                    s.camPos = new[] { K0(0f, -0.04f, 0.02f, 0f), K0(0.35f, 0f, 0f, -0.03f), K0(0.62f, 0.03f, 0f, 0f), K0(0.78f, -0.03f, 0f, 0f), K0(1.35f, 0f, 0f, 0f) };
                    s.bones = new[]
                    {
                        new B("head", K0(0f, -18f, 12f, 28f), K0(0.35f, 6f, -18f, -32f), K0(0.55f, -10f, 22f, 30f), K0(0.7f, 4f, -14f, -26f), K0(0.9f, -6f, 8f, 16f), K0(1.35f, 0f, 0f, 12f)),
                        new B("spine", K0(0f, 4f, -8f, -6f), K0(0.35f, 16f, 6f, 4f), K0(0.6f, 20f, -4f, -3f), K0(1.35f, 14f, 0f, 0f)),
                        new B("leftarm", K0(0f, -20f, 0f, -18f), K0(0.4f, -92f, 0f, -34f), K0(0.6f, -88f, 0f, -28f), K0(0.8f, -94f, 0f, -32f)),
                        new B("rightarm", K0(0f, -20f, 0f, 18f), K0(0.4f, -92f, 0f, 34f), K0(0.6f, -86f, 0f, 26f), K0(0.8f, -94f, 0f, 32f)),
                    };
                    s.beats = new[] { 0.10f, 0.30f, 0.70f, 1.00f };
                    break;

                // Kabob: huge, slow windup from the left, the whole body slams the lens
                case "kabob":
                    s.len = 1.6f; s.fov0 = 72f; s.fov1 = 32f;
                    s.aim = new[] { K0(0f, -0.95f, -0.2f, 2.6f), K0(0.3f, -0.7f, -0.1f, 2.35f), K0(0.75f, -0.05f, 0.02f, 1.25f), K0(1.12f, 0f, -0.02f, 1.08f), K0(1.6f, 0f, -0.04f, 1.05f) };
                    s.camRot = new[] { K0(0f, 0f, 16f, 4f), K0(0.3f, -4f, 12f, 3f), K0(0.75f, 3f, -6f, -5f), K0(1.12f, -12f, 2f, -8f), K0(1.6f, -4f, 0f, -3f) };
                    s.camPos = new[] { K0(0f, 0.06f, 0f, 0f), K0(0.75f, -0.05f, -0.04f, 0.08f), K0(1.12f, -0.10f, -0.16f, 0.12f), K0(1.6f, -0.05f, -0.08f, 0.06f) };
                    s.bones = new[]
                    {
                        new B("spine", K0(0f, -8f, 14f, 0f), K0(0.35f, -16f, 10f, 0f), K0(0.78f, 22f, -6f, 0f), K0(1.12f, 30f, 0f, -6f)),
                        new B("head", K0(0f, 8f, 22f, -8f), K0(0.35f, 4f, 14f, -6f), K0(0.78f, -14f, -10f, 8f), K0(1.12f, -22f, 0f, 4f)),
                        new B("leftarm", K0(0f, -14f, 0f, -12f), K0(0.4f, -36f, 0f, -18f), K0(0.8f, -96f, 0f, -30f)),
                        new B("rightarm", K0(0f, -14f, 0f, 12f), K0(0.4f, -36f, 0f, 18f), K0(0.8f, -96f, 0f, 30f)),
                    };
                    s.beats = new[] { 0.16f, 0.40f, 0.85f, 1.15f };
                    break;

                // Exceller: rises out of the floor, huge, and knocks the camera down
                case "exceller":
                    s.len = 1.7f; s.fov0 = 72f; s.fov1 = 34f;
                    s.aim = new[] { K0(0f, 0.1f, -0.95f, 1.9f), K0(0.3f, 0.05f, -0.6f, 1.75f), K0(0.85f, 0f, 0.12f, 1.25f), K0(1.2f, 0f, 0.3f, 1.1f), K0(1.7f, 0.05f, 0.45f, 1.05f) };
                    s.camRot = new[] { K0(0f, -18f, 0f, 0f), K0(0.35f, -12f, 0f, 2f), K0(0.9f, 10f, 0f, -4f), K0(1.2f, 34f, 0f, -10f), K0(1.7f, 42f, 0f, -14f) };
                    s.camPos = new[] { K0(0f, 0f, -0.1f, 0f), K0(0.9f, 0f, 0.04f, -0.05f), K0(1.2f, 0f, -0.45f, 0.1f), K0(1.7f, 0f, -0.62f, 0.16f) };
                    s.bones = new[]
                    {
                        new B("spine", K0(0f, 26f, 0f, 0f), K0(0.5f, 14f, 0f, 0f), K0(1.0f, -10f, 0f, 0f), K0(1.3f, -18f, 0f, 0f)),
                        new B("head", K0(0f, -26f, 0f, 0f), K0(0.5f, -10f, 0f, 0f), K0(1.0f, 12f, 0f, 6f), K0(1.3f, 20f, 0f, -4f)),
                        new B("leftarm", K0(0f, -8f, 0f, -8f), K0(0.7f, -50f, 0f, -18f), K0(1.1f, -100f, 0f, -28f)),
                        new B("rightarm", K0(0f, -8f, 0f, 8f), K0(0.7f, -50f, 0f, 18f), K0(1.1f, -100f, 0f, 28f)),
                    };
                    s.beats = new[] { 0.18f, 0.45f, 0.95f, 1.25f };
                    break;

                // Snickee: drops in from above-right, head twitching, jaw snapping
                case "snicker":
                    s.len = 1.25f; s.fov0 = 72f; s.fov1 = 28f;
                    s.aim = new[] { K0(0f, 0.55f, 0.7f, 1.8f), K0(0.15f, 0.3f, 0.35f, 1.35f), K0(0.32f, 0f, 0.02f, 0.95f), K0(0.45f, -0.03f, -0.03f, 0.9f), K0(0.55f, 0.04f, 0.02f, 0.93f), K0(0.68f, -0.02f, -0.02f, 0.88f), K0(0.9f, 0f, 0f, 0.9f), K0(1.25f, 0f, 0f, 0.9f) };
                    s.camRot = new[] { K0(0f, 12f, -10f, -5f), K0(0.32f, -6f, 4f, 6f), K0(0.5f, 4f, -3f, -6f), K0(0.7f, -2f, 2f, 3f), K0(1.25f, 0f, 0f, 0f) };
                    s.bones = new[]
                    {
                        new B("head", K0(0f, -22f, 0f, 20f), K0(0.3f, 10f, 0f, -26f), K0(0.45f, -6f, 0f, 22f), K0(0.6f, 8f, 0f, -18f), K0(0.8f, -4f, 0f, 10f), K0(1.25f, 0f, 0f, 0f)),
                        new B("spine", K0(0f, 12f, -6f, 0f), K0(0.32f, 22f, 0f, 0f), K0(1.25f, 18f, 0f, 0f)),
                        new B("leftarm", K0(0f, -40f, 0f, -20f), K0(0.35f, -100f, 0f, -34f)),
                        new B("rightarm", K0(0f, -40f, 0f, 20f), K0(0.35f, -100f, 0f, 34f)),
                    };
                    s.beats = new[] { 0.08f, 0.26f, 0.62f, 0.92f };
                    break;

                // MX X: stalks in low from the side, the hood falls back, it pulls your hand away
                case "x":
                    s.len = 1.55f; s.fov0 = 70f; s.fov1 = 30f;
                    s.aim = new[] { K0(0f, 1.05f, -0.45f, 2.3f), K0(0.35f, 0.85f, -0.4f, 2.0f), K0(0.7f, 0.3f, -0.15f, 1.35f), K0(1.0f, 0.02f, 0f, 1.05f), K0(1.35f, -0.12f, 0.02f, 0.98f), K0(1.55f, -0.16f, 0.02f, 0.98f) };
                    s.camRot = new[] { K0(0f, -6f, -26f, 10f), K0(0.35f, -4f, -22f, 9f), K0(0.7f, 2f, -8f, 3f), K0(1.0f, -4f, 4f, -8f), K0(1.55f, -2f, 10f, -6f) };
                    s.camPos = new[] { K0(0f, 0.05f, 0f, 0.02f), K0(0.7f, 0f, 0f, 0f), K0(1.0f, -0.06f, 0f, 0.04f), K0(1.35f, -0.03f, 0f, 0.02f) };
                    s.bones = new[]
                    {
                        new B("spine", K0(0f, 24f, -16f, 8f), K0(0.7f, 12f, -6f, 3f), K0(1.0f, -6f, 6f, -6f), K0(1.4f, 4f, 0f, 0f)),
                        new B("head", K0(0f, -28f, 14f, -12f), K0(0.7f, -6f, 6f, 4f), K0(1.0f, 10f, -4f, -10f), K0(1.4f, 0f, 0f, 0f)),
                        new B("rightarm", K0(0f, -18f, 0f, 14f), K0(0.6f, -70f, 0f, 30f), K0(0.95f, -110f, 0f, 44f), K0(1.3f, -60f, 0f, 10f)),
                        new B("leftarm", K0(0f, -12f, 0f, -10f), K0(0.8f, -40f, 0f, -20f)),
                    };
                    s.beats = new[] { 0.14f, 0.40f, 0.92f, 1.18f };
                    break;

                // Echo: stutters in step with its own static, in three jumps
                case "echo":
                    s.len = 1.45f; s.fov0 = 72f; s.fov1 = 30f;
                    s.aim = new[] { K0(0f, 0f, 0f, 2.9f), K0(0.16f, 0.35f, 0.1f, 2.3f), K0(0.17f, -0.3f, -0.05f, 2.25f), K0(0.42f, -0.1f, 0.05f, 1.35f), K0(0.43f, 0.12f, 0.0f, 1.3f), K0(0.8f, 0f, 0f, 1.0f), K0(0.92f, 0.06f, -0.03f, 1.02f), K0(1.45f, 0f, 0f, 1.0f) };
                    s.camRot = new[] { K0(0f, 0f, 0f, 0f), K0(0.17f, 3f, -6f, 4f), K0(0.43f, -3f, 7f, -5f), K0(0.8f, 2f, -4f, 3f), K0(1.45f, 0f, 0f, 0f) };
                    s.bones = new[]
                    {
                        new B("head", K0(0f, 6f, 0f, 0f), K0(0.16f, -14f, 16f, 12f), K0(0.43f, 10f, -18f, -14f), K0(0.8f, -8f, 10f, 8f), K0(1.1f, 4f, 0f, 0f)),
                        new B("spine", K0(0f, 10f, 0f, 0f), K0(0.43f, 24f, 0f, 0f), K0(1.0f, 18f, 0f, 0f)),
                        new B("leftarm", K0(0f, -26f, 0f, -10f), K0(0.5f, -96f, 0f, -30f)),
                        new B("rightarm", K0(0f, -26f, 0f, 10f), K0(0.5f, -96f, 0f, 30f)),
                    };
                    s.beats = new[] { 0.12f, 0.36f, 0.82f, 1.02f };
                    break;

                // Hush: no sound at all, it drifts up from behind and is just suddenly there
                case "hush":
                    s.len = 1.65f; s.fov0 = 72f; s.fov1 = 32f;
                    s.aim = new[] { K0(0f, -0.2f, -0.75f, 3.0f), K0(0.55f, -0.1f, -0.5f, 2.4f), K0(0.95f, 0f, -0.1f, 1.4f), K0(1.05f, 0f, 0f, 1.02f), K0(1.65f, 0.01f, 0.01f, 1.0f) };
                    s.camRot = new[] { K0(0f, 0f, 0f, 0f), K0(0.95f, -2f, 0f, 3f), K0(1.05f, 6f, 0f, -6f), K0(1.65f, 2f, 0f, -2f) };
                    s.camPos = new[] { K0(0f, 0f, 0f, 0f), K0(1.05f, 0f, -0.05f, 0.03f), K0(1.65f, 0f, -0.02f, 0.01f) };
                    s.bones = new[]
                    {
                        new B("head", K0(0f, 16f, -10f, 8f), K0(0.95f, 6f, -4f, 4f), K0(1.05f, -16f, 0f, -8f), K0(1.65f, -10f, 0f, -6f)),
                        new B("spine", K0(0f, -6f, 0f, 0f), K0(0.95f, 2f, 0f, 0f), K0(1.1f, 14f, 0f, 0f)),
                        new B("leftarm", K0(0f, -6f, 0f, -4f), K0(1.0f, -58f, 0f, -16f)),
                        new B("rightarm", K0(0f, -6f, 0f, 4f), K0(1.0f, -58f, 0f, 16f)),
                    };
                    s.beats = new[] { 0.30f, 0.95f, 1.10f, 1.28f };
                    s.clip = "whoosh";
                    break;

                // Tick: mechanical, arrives in three hard steps and its head clicks sideways
                case "tick":
                    s.len = 1.3f; s.fov0 = 72f; s.fov1 = 30f;
                    s.aim = new[] { K0(0f, 0f, 0.35f, 2.6f), K0(0.2f, 0f, 0.3f, 1.95f), K0(0.21f, 0.08f, 0.28f, 1.9f), K0(0.45f, 0f, 0.12f, 1.3f), K0(0.46f, -0.04f, 0.1f, 1.28f), K0(0.75f, 0f, 0f, 1.0f), K0(1.3f, 0f, 0f, 1.0f) };
                    s.camRot = new[] { K0(0f, 2f, 0f, 0f), K0(0.2f, 0f, -3f, 0f), K0(0.45f, 0f, 3f, 0f), K0(0.75f, -5f, 0f, -4f), K0(1.3f, -1f, 0f, -1f) };
                    s.bones = new[]
                    {
                        new B("head", K0(0f, 0f, 0f, 0f), K0(0.2f, 0f, 0f, 34f), K0(0.45f, 0f, 0f, -38f), K0(0.75f, -12f, 0f, 30f), K0(1.0f, -8f, 0f, 26f)),
                        new B("leftarm", K0(0f, 0f, 0f, 0f), K0(0.45f, -40f, 0f, -40f), K0(0.75f, -86f, 0f, -46f)),
                        new B("rightarm", K0(0f, 0f, 0f, 0f), K0(0.45f, -40f, 0f, 40f), K0(0.75f, -86f, 0f, 46f)),
                    };
                    s.beats = new[] { 0.10f, 0.30f, 0.70f, 0.95f };
                    break;

                // Sudden: nothing on screen, then the whole face exists 20 cm away
                case "sudden":
                    s.len = 1.15f; s.fov0 = 74f; s.fov1 = 34f;
                    s.aim = new[] { K0(0f, 0f, 0.3f, 3.4f), K0(0.18f, 0f, 0.28f, 3.2f), K0(0.21f, 0f, 0f, 0.95f), K0(0.32f, 0.02f, 0.02f, 0.9f), K0(0.5f, -0.02f, 0f, 0.92f), K0(1.15f, 0f, 0f, 0.9f) };
                    s.camRot = new[] { K0(0f, 0f, 0f, 0f), K0(0.21f, -12f, 0f, 6f), K0(0.35f, 8f, 0f, -8f), K0(0.6f, -3f, 0f, 2f), K0(1.15f, 0f, 0f, 0f) };
                    s.camPos = new[] { K0(0f, 0f, 0f, 0f), K0(0.21f, 0f, -0.08f, 0.1f), K0(0.5f, 0f, -0.03f, 0.03f), K0(1.15f, 0f, 0f, 0f) };
                    s.bones = new[]
                    {
                        new B("head", K0(0f, 0f, 0f, 0f), K0(0.21f, -24f, 0f, 14f), K0(0.4f, -14f, 0f, -10f), K0(0.7f, -18f, 0f, 4f)),
                        new B("spine", K0(0f, 0f, 0f, 0f), K0(0.21f, 28f, 0f, 0f), K0(0.6f, 22f, 0f, 0f)),
                        new B("leftarm", K0(0f, 0f, 0f, 0f), K0(0.25f, -100f, 0f, -30f)),
                        new B("rightarm", K0(0f, 0f, 0f, 0f), K0(0.25f, -100f, 0f, 30f)),
                    };
                    s.beats = new[] { 0.10f, 0.20f, 0.42f, 0.55f };
                    break;

                // Aagar: the heavy one. Slow, enormous, the camera goes to the floor
                case "aagar":
                    s.len = 1.75f; s.fov0 = 72f; s.fov1 = 34f;
                    s.aim = new[] { K0(0f, 0f, 0.5f, 2.8f), K0(0.45f, 0f, 0.45f, 2.5f), K0(0.95f, 0f, 0.1f, 1.3f), K0(1.3f, 0f, -0.05f, 1.1f), K0(1.75f, 0f, -0.1f, 1.1f) };
                    s.camRot = new[] { K0(0f, 8f, 0f, 0f), K0(0.45f, 6f, 0f, -2f), K0(1.0f, -8f, 0f, 4f), K0(1.3f, -30f, 0f, 8f), K0(1.75f, -46f, 0f, 12f) };
                    s.camPos = new[] { K0(0f, 0f, 0.05f, 0f), K0(1.0f, 0f, -0.02f, 0.04f), K0(1.3f, 0f, -0.55f, 0.16f), K0(1.75f, 0f, -0.72f, 0.22f) };
                    s.bones = new[]
                    {
                        new B("spine", K0(0f, -14f, 0f, 0f), K0(0.5f, 6f, 0f, 0f), K0(1.05f, 26f, 0f, 0f), K0(1.35f, 32f, 0f, -4f)),
                        new B("head", K0(0f, 14f, 0f, 0f), K0(0.5f, 2f, 0f, -4f), K0(1.05f, -18f, 0f, 6f), K0(1.35f, -26f, 0f, 2f)),
                        new B("leftarm", K0(0f, -10f, 0f, -8f), K0(0.8f, -60f, 0f, -22f), K0(1.2f, -110f, 0f, -34f)),
                        new B("rightarm", K0(0f, -10f, 0f, 8f), K0(0.8f, -60f, 0f, 22f), K0(1.2f, -110f, 0f, 34f)),
                    };
                    s.beats = new[] { 0.20f, 0.55f, 1.05f, 1.35f };
                    break;

                // Pup: springs up over the bottom edge, jaws snapping, and recoils
                case "pup":
                    s.len = 1.2f; s.fov0 = 74f; s.fov1 = 34f;
                    s.aim = new[] { K0(0f, 0.05f, -0.85f, 1.15f), K0(0.18f, 0.02f, -0.55f, 0.95f), K0(0.34f, 0f, 0.05f, 0.78f), K0(0.45f, 0f, -0.02f, 0.72f), K0(0.55f, 0f, 0.06f, 0.8f), K0(0.66f, 0f, -0.02f, 0.72f), K0(0.85f, 0f, 0.03f, 0.78f), K0(1.2f, 0f, 0f, 0.78f) };
                    s.camRot = new[] { K0(0f, -8f, 0f, 0f), K0(0.34f, 10f, 0f, 4f), K0(0.5f, -6f, 0f, -3f), K0(0.7f, 6f, 0f, 2f), K0(1.2f, 2f, 0f, 0f) };
                    s.camPos = new[] { K0(0f, 0f, 0.02f, 0f), K0(0.34f, 0f, 0.05f, -0.04f), K0(0.5f, 0f, -0.06f, 0.05f), K0(1.2f, 0f, 0f, 0f) };
                    s.bones = new[]
                    {
                        new B("head", K0(0f, -18f, 0f, 0f), K0(0.34f, 12f, 0f, 6f), K0(0.5f, -8f, 0f, -6f), K0(0.66f, 10f, 0f, 4f), K0(1.2f, 0f, 0f, 0f)),
                    };
                    s.beats = new[] { 0.08f, 0.22f, 0.45f, 0.62f };
                    break;

                // Vellum: a twirl, a bow far too close, then the snap
                case "vellum":
                    s.len = 1.55f; s.fov0 = 72f; s.fov1 = 30f;
                    s.aim = new[] { K0(0f, -0.8f, 0.35f, 2.2f), K0(0.3f, -0.45f, 0.4f, 1.9f), K0(0.65f, 0f, 0.5f, 1.5f), K0(0.95f, 0f, 0.28f, 1.15f), K0(1.12f, 0f, -0.02f, 0.95f), K0(1.55f, 0f, -0.03f, 0.95f) };
                    s.camRot = new[] { K0(0f, 0f, -10f, -14f), K0(0.3f, -2f, -6f, -8f), K0(0.65f, 10f, 0f, 0f), K0(0.95f, 4f, 2f, 3f), K0(1.12f, -8f, 0f, -6f), K0(1.55f, -4f, 0f, -2f) };
                    s.camPos = new[] { K0(0f, 0f, 0f, 0f), K0(0.65f, 0f, -0.03f, 0f), K0(1.12f, 0f, -0.09f, 0.06f), K0(1.55f, 0f, -0.04f, 0.02f) };
                    s.bones = new[]
                    {
                        new B("spine", K0(0f, 0f, -22f, 0f), K0(0.35f, 0f, 14f, 0f), K0(0.65f, 18f, 0f, 0f), K0(0.95f, 26f, 0f, 0f), K0(1.12f, 34f, 0f, -4f), K0(1.55f, 30f, 0f, -2f)),
                        new B("head", K0(0f, -8f, 18f, -12f), K0(0.35f, 6f, -10f, 10f), K0(0.65f, -18f, 0f, 6f), K0(0.95f, -8f, 0f, -4f), K0(1.12f, -26f, 0f, 8f), K0(1.55f, -22f, 0f, 6f)),
                        new B("leftarm", K0(0f, 10f, 0f, -30f), K0(0.35f, -30f, 0f, -50f), K0(0.7f, -70f, 0f, -60f), K0(1.12f, -100f, 0f, -40f)),
                        new B("rightarm", K0(0f, 10f, 0f, 30f), K0(0.35f, -30f, 0f, 50f), K0(0.7f, -70f, 0f, 60f), K0(1.12f, -100f, 0f, 40f)),
                    };
                    s.beats = new[] { 0.16f, 0.42f, 1.00f, 1.16f };
                    break;

                // everyone else: a direct, heavy two-handed grab that lifts you
                default:
                    s.len = 1.35f; s.fov0 = 72f; s.fov1 = 30f;
                    s.aim = new[] { K0(0f, 0.05f, 0.3f, 2.3f), K0(0.2f, 0.03f, 0.25f, 2.0f), K0(0.55f, 0f, 0.02f, 1.1f), K0(0.8f, 0f, 0.06f, 1.05f), K0(1.35f, 0f, 0.03f, 1.05f) };
                    s.camRot = new[] { K0(0f, 6f, 0f, 0f), K0(0.55f, -4f, 0f, 3f), K0(0.8f, 4f, 0f, -4f), K0(1.35f, 0f, 0f, 0f) };
                    s.bones = new[]
                    {
                        new B("spine", K0(0f, 6f, 0f, 0f), K0(0.55f, 22f, 0f, 0f), K0(1.1f, 18f, 0f, 0f)),
                        new B("head", K0(0f, -6f, 0f, 0f), K0(0.55f, -18f, 0f, 5f), K0(1.1f, -12f, 0f, -3f)),
                        new B("leftarm", K0(0f, -20f, 0f, -12f), K0(0.6f, -100f, 0f, -30f)),
                        new B("rightarm", K0(0f, -20f, 0f, 12f), K0(0.6f, -100f, 0f, 30f)),
                    };
                    break;
            }
            return s;
        }

        // the point on the model the camera must look at: the TV screen for Omega, the head bone otherwise
        public static Transform FaceOf(string kind, Transform model)
        {
            var all = model.GetComponentsInChildren<Transform>();
            string want = kind == "omega" ? "screenanchor" : null;
            if (kind == "omega")
            {
                foreach (var t in all) if (t.name.ToLowerInvariant().Contains("screenanchor")) return t;
                foreach (var t in all) if (t.name.ToLowerInvariant().Contains("screen_glow")) return t;
            }
            foreach (var t in all) { var n = t.name.ToLowerInvariant(); if (n == "head") return t; }
            foreach (var t in all) { var n = t.name.ToLowerInvariant(); if (n.Contains("head")) return t; }
            return null;
        }
    }
}
