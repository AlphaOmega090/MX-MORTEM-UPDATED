// MX Mortem - realism pass.
// Gives every procedurally-built prop a physically plausible surface and softened geometry.
// Everything here is generated at runtime: no new assets, no PlayerPrefs, WebGL-safe.
using System.Collections.Generic;
using UnityEngine;

namespace MXMortem
{
    public static class Realism
    {
        // Flip this to false to compare against the old flat-colour look.
        public static bool enabled = true;

        enum Surface { Concrete, Steel, Rust, Wood, Plastic, Rubber, Fabric, Paper, Paint }
        class Set { public Texture2D albedo, normal; }

        static readonly Dictionary<Surface, Set> sets = new Dictionary<Surface, Set>();
        static Mesh bevel;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { sets.Clear(); bevel = null; enabled = true; }

        // ---------------------------------------------------------------- noise (deterministic: never touches UnityEngine.Random)
        static float Hash(int x, int y, int seed)
        {
            unchecked
            {
                int h = x * 374761393 + y * 668265263 + seed * 1442695041;
                h = (h ^ (h >> 13)) * 1274126177;
                return ((h ^ (h >> 16)) & 0x7fffffff) / 2147483647f;
            }
        }

        static float Smooth(float t) { return t * t * (3f - 2f * t); }

        static float Noise(float x, float y, int seed)
        {
            int xi = Mathf.FloorToInt(x), yi = Mathf.FloorToInt(y);
            float fx = Smooth(x - xi), fy = Smooth(y - yi);
            return Mathf.Lerp(
                Mathf.Lerp(Hash(xi, yi, seed), Hash(xi + 1, yi, seed), fx),
                Mathf.Lerp(Hash(xi, yi + 1, seed), Hash(xi + 1, yi + 1, seed), fx), fy);
        }

        static float Fbm(float x, float y, int seed)
        {
            return Noise(x, y, seed) * 0.55f + Noise(x * 2.1f, y * 2.1f, seed + 7) * 0.28f
                 + Noise(x * 4.3f, y * 4.3f, seed + 19) * 0.17f;
        }

        static float Height(Surface s, float u, float v, int seed)
        {
            switch (s)
            {
                case Surface.Concrete:
                    return Fbm(u * 4f, v * 4f, seed) * 0.7f + Fbm(u * 22f, v * 22f, seed + 3) * 0.3f;
                case Surface.Steel:
                    return Fbm(u * 3f, v * 96f, seed) * 0.62f + Fbm(u * 30f, v * 30f, seed + 5) * 0.38f;
                case Surface.Rust:
                    return Mathf.SmoothStep(0.32f, 0.7f, Fbm(u * 4f, v * 4f, seed)) * 0.8f
                         + Fbm(u * 28f, v * 28f, seed + 11) * 0.2f;
                case Surface.Wood:
                    return 0.5f + Mathf.Sin((u * 11f + Fbm(u * 2f, v * 2f, seed) * 4f) * Mathf.PI) * 0.22f
                         + Fbm(u * 40f, v * 6f, seed + 2) * 0.16f;
                case Surface.Rubber:
                    return Hash((int)(u * 128f), (int)(v * 128f), seed) * 0.35f + Fbm(u * 18f, v * 18f, seed + 4) * 0.65f;
                case Surface.Fabric:
                    return 0.5f + Mathf.Sin(u * 64f * Mathf.PI) * 0.11f + Mathf.Sin(v * 64f * Mathf.PI) * 0.11f
                         + Fbm(u * 12f, v * 12f, seed) * 0.2f;
                case Surface.Paper:
                    return 0.5f + Fbm(u * 26f, v * 4f, seed) * 0.28f
                         + (Hash((int)(u * 128f), (int)(v * 128f), seed + 9) - 0.5f) * 0.22f;
                case Surface.Paint:
                    return Fbm(u * 5f, v * 5f, seed) * 0.55f + Fbm(u * 34f, v * 34f, seed + 13) * 0.45f;
                default: // Plastic: fine orange-peel
                    return Fbm(u * 36f, v * 36f, seed) * 0.55f + 0.45f;
            }
        }

        static Set Make(Surface s, int seed)
        {
            const int N = 128;
            var h = new float[N, N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                    h[x, y] = Height(s, x / (float)N, y / (float)N, seed);

            var alb = new Texture2D(N, N, TextureFormat.RGBA32, true);
            var nrm = new Texture2D(N, N, TextureFormat.RGBA32, true);
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float v = 0.84f + h[x, y] * 0.30f;
                    if (s == Surface.Rust)
                        alb.SetPixel(x, y, new Color(v * 1.06f, v * 0.80f, v * 0.58f, 1f));
                    else
                        alb.SetPixel(x, y, new Color(v, v, v, 1f));

                    float dx = h[(x + 1) % N, y] - h[(x + N - 1) % N, y];
                    float dy = h[x, (y + 1) % N] - h[x, (y + N - 1) % N];
                    var n = new Vector3(-dx * 2.6f, -dy * 2.6f, 1f).normalized;
                    nrm.SetPixel(x, y, new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1f));
                }
            foreach (var t in new[] { alb, nrm })
            {
                t.wrapMode = TextureWrapMode.Repeat;
                t.filterMode = FilterMode.Trilinear;
                t.anisoLevel = 4;
                t.Apply(true, true);
            }
            return new Set { albedo = alb, normal = nrm };
        }

        static Set Get(Surface s)
        {
            Set set;
            if (sets.TryGetValue(s, out set) && set != null) return set;
            set = Make(s, 17 + (int)s * 31);
            sets[s] = set;
            return set;
        }

        // Choose a plausible surface from the flat colour the level code asked for.
        static Surface Classify(Color c, float smooth, float metal)
        {
            float hue, sat, val;
            Color.RGBToHSV(c, out hue, out sat, out val);
            if (metal >= 0.45f) return val < 0.42f ? Surface.Rust : Surface.Steel;
            if (sat < 0.14f) return smooth > 0.45f ? Surface.Plastic : Surface.Concrete;
            if (hue < 0.09f || hue > 0.93f || (hue > 0.045f && hue < 0.13f)) return val < 0.45f ? Surface.Wood : Surface.Paint;
            if (hue > 0.55f && hue < 0.75f) return Surface.Paint;
            if (smooth < 0.12f && val > 0.75f) return Surface.Paper;
            if (smooth > 0.85f) return Surface.Rubber;
            return Surface.Paint;
        }

        // Called from MX.Mat for every flat material in the game. Emissive / near-black / near-white
        // materials are left alone: signs, eyes, lights and UI must stay clean and readable.
        public static void Upgrade(Material m, Color c, float smooth, float emit, float metal)
        {
            if (!enabled || m == null || emit > 0.05f) return;
            float gray = (c.r + c.g + c.b) / 3f;
            if (gray < 0.06f || gray > 0.94f) return;

            Surface s = Classify(c, smooth, metal);
            Set set = Get(s);
            m.SetTexture("_BaseMap", set.albedo);
            m.mainTexture = set.albedo;
            m.SetTextureScale("_BaseMap", new Vector2(2f, 2f));
            m.SetTexture("_BumpMap", set.normal);
            m.EnableKeyword("_NORMALMAP");
            m.SetFloat("_BumpScale", s == Surface.Steel ? 0.35f : (s == Surface.Paper ? 0.25f : 0.6f));
        }

        // ---------------------------------------------------------------- softened geometry
        class Builder
        {
            public readonly List<Vector3> v = new List<Vector3>();
            public readonly List<Vector3> n = new List<Vector3>();
            public readonly List<Vector2> uv = new List<Vector2>();
            public readonly List<int> t = new List<int>();

            void Vert(Vector3 p, Vector3 nn)
            {
                v.Add(p); n.Add(nn);
                Vector3 an = new Vector3(Mathf.Abs(nn.x), Mathf.Abs(nn.y), Mathf.Abs(nn.z));
                if (an.x >= an.y && an.x >= an.z) uv.Add(new Vector2(p.z + 0.5f, p.y + 0.5f));
                else if (an.y >= an.z) uv.Add(new Vector2(p.x + 0.5f, p.z + 0.5f));
                else uv.Add(new Vector2(p.x + 0.5f, p.y + 0.5f));
            }

            public void Tri(Vector3 a, Vector3 b, Vector3 c, Vector3 nn)
            {
                if (Vector3.Dot(Vector3.Cross(b - a, c - a), nn) < 0f) { var q = b; b = c; c = q; }
                int i = v.Count;
                Vert(a, nn); Vert(b, nn); Vert(c, nn);
                t.Add(i); t.Add(i + 1); t.Add(i + 2);
            }

            public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 nn)
            {
                Tri(a, b, c, nn); Tri(a, c, d, nn);
            }
        }

        // A unit cube with a small chamfer on every edge and corner. Catches highlights instead of
        // reading as a razor-sharp block; shared by every MX.Prim cube.
        public static Mesh Bevel
        {
            get
            {
                if (bevel != null) return bevel;
                const float c = 0.018f;
                float q = 0.5f - c;
                var b = new Builder();
                var A = new[] { Vector3.right, Vector3.up, Vector3.forward };
                var signs = new[] { -1f, 1f };

                // six main faces
                for (int ax = 0; ax < 3; ax++)
                    foreach (float sg in signs)
                    {
                        Vector3 nn = A[ax] * sg;
                        int u = (ax + 1) % 3, w = (ax + 2) % 3;
                        b.Quad(nn * 0.5f - A[u] * q - A[w] * q,
                               nn * 0.5f + A[u] * q - A[w] * q,
                               nn * 0.5f + A[u] * q + A[w] * q,
                               nn * 0.5f - A[u] * q + A[w] * q, nn);
                    }

                // twelve edge faces
                for (int ax = 0; ax < 3; ax++)
                {
                    int a1 = ax, a2 = (ax + 1) % 3, a3 = (ax + 2) % 3;
                    foreach (float s1 in signs)
                        foreach (float s2 in signs)
                        {
                            Vector3 nn = (A[a1] * s1 + A[a2] * s2).normalized;
                            Vector3 e0a = A[a1] * (s1 * 0.5f) + A[a2] * (s2 * q);
                            Vector3 e0b = A[a1] * (s1 * q) + A[a2] * (s2 * 0.5f);
                            b.Quad(e0a - A[a3] * q, e0a + A[a3] * q,
                                   e0b + A[a3] * q, e0b - A[a3] * q, nn);
                        }
                }

                // eight corner faces
                foreach (float s0 in signs)
                    foreach (float s1 in signs)
                        foreach (float s2 in signs)
                        {
                            Vector3 nn = (A[0] * s0 + A[1] * s1 + A[2] * s2).normalized;
                            b.Tri(A[0] * (s0 * q) + A[1] * (s1 * 0.5f) + A[2] * (s2 * q),
                                  A[0] * (s0 * 0.5f) + A[1] * (s1 * q) + A[2] * (s2 * q),
                                  A[0] * (s0 * q) + A[1] * (s1 * q) + A[2] * (s2 * 0.5f), nn);
                        }

                bevel = new Mesh { name = "MX_BevelCube" };
                bevel.SetVertices(b.v);
                bevel.SetNormals(b.n);
                bevel.SetUVs(0, b.uv);
                bevel.SetTriangles(b.t, 0);
                bevel.RecalculateBounds();
                return bevel;
            }
        }
    }
}
