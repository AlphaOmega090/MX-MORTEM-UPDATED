// MX Mortem - the Production hall: a huge double-height factory floor in the spirit of a toy-factory assembly hall.
// Checkerboard tiles with coloured squares, catwalks with yellow railings along the walls, cone lamps hanging
// on long cables, and a layer of cold fog drifting over the floor.
using System.Collections.Generic;
using UnityEngine;

namespace MXMortem
{
    public static class ProductionHall
    {
        public const float HALL_H = 9.0f;      // twice a normal room
        public const float CATWALK_Y = 3.5f;   // catwalk deck height
        public static bool IsHall(int theme) { return theme == 14 || theme == 30; }
        public static bool IsTall(int theme) { return IsHall(theme) || theme == 24 || theme == 17 || theme == 32 || theme == 35 || theme == 22 || theme == 1 || theme == 8 || theme == 21 || theme == 29 || theme == 34; }   // express (29) and depot (34) are tall for their catwalks   // storage (8) and classrooms (21) are tall for their new catwalks   // Innovation (1) is tall for its catwalk. the Hook Yard is tall too      // greenhouses are tall too
        // how tall each tall room is: the Theater is grand, the Production hall and MX Lobby soar
        public static float TallH(int theme) { return theme == 22 ? 16f : (theme == 14 || theme == 30) ? 13f : (theme == 24 || theme == 1 || theme == 8 || theme == 21 || theme == 29 || theme == 34) ? 12f : HALL_H; }
        public static bool IsDomed(int theme) { return false; } // flat ceilings avoid generated glass/sky meshes intersecting the map

        static Texture2D checker, fogTex;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { checker = null; fogTex = null; }

        // 16 x 16 tiles of 1 m: worn white tiles, every few a red, green, blue or yellow one
        public static Texture2D Checker()
        {
            if (checker != null) return checker;
            const int N = 1024, T = 64;
            checker = new Texture2D(N, N, TextureFormat.RGBA32, true);
            var rnd = new System.Random(4090);
            Color[] cols = { new Color(0.78f, 0.16f, 0.16f), new Color(0.48f, 0.78f, 0.2f), new Color(0.2f, 0.42f, 0.85f), new Color(0.95f, 0.78f, 0.2f) };
            var tileCol = new Color[16, 16];
            for (int ty = 0; ty < 16; ty++)
                for (int tx = 0; tx < 16; tx++)
                {
                    double r = rnd.NextDouble();
                    tileCol[tx, ty] = r < 0.17 ? cols[rnd.Next(cols.Length)] : new Color(0.93f, 0.94f, 0.95f);
                }
            var px = new Color[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    int lx = x % T, ly = y % T;
                    bool grout = lx < 3 || ly < 3;
                    Color c = grout ? new Color(0.32f, 0.32f, 0.34f) : tileCol[x / T, y / T];
                    float n = Mathf.PerlinNoise(x * 0.012f, y * 0.012f) * 0.6f + Mathf.PerlinNoise(x * 0.07f + 31f, y * 0.07f) * 0.25f;
                    float dirt = Mathf.Lerp(0.72f, 1.04f, n);
                    if (!grout && (lx < 6 || ly < 6)) dirt *= 0.9f;   // dirty tile edges
                    px[y * N + x] = c * dirt;
                }
            checker.SetPixels(px);
            checker.wrapMode = TextureWrapMode.Repeat;
            checker.Apply();
            return checker;
        }

        public static Material FloorMat()
        {
            var m = new Material(MX.Mat(new Color(0.8f, 0.8f, 0.82f), 0.5f));
            m.SetTexture("_BaseMap", Checker());
            m.mainTexture = Checker();
            m.SetTextureScale("_BaseMap", new Vector2(0.25f, 0.25f));   // the floor UVs repeat every 4 m; this makes it 16 m
            m.mainTextureScale = new Vector2(0.25f, 0.25f);
            return m;
        }

        public static void Build(Level lv)
        {
            var root = new GameObject("ProductionHall").transform;
            root.SetParent(lv.transform, false);
            // hall bounds
            int x0 = lv.W, y0 = lv.H, x1 = -1, y1 = -1;
            for (int y = 0; y < lv.H; y++)
                for (int x = 0; x < lv.W; x++)
                    if (IsHall(MXData.Theme[x, y]) && !lv.IsWall(new Vector2Int(x, y)))
                    { x0 = Mathf.Min(x0, x); y0 = Mathf.Min(y0, y); x1 = Mathf.Max(x1, x); y1 = Mathf.Max(y1, y); }
            if (x1 < 0) return;
            Catwalks(lv, root);
            ConeLamps(lv, root, x0, y0, x1, y1);
            // Fog(root, x0, y0, x1, y1);   // no more ground fog
            StaticBatchingUtility.Combine(root.gameObject);
        }

        // ---------------------------------------------------------------- catwalks along every hall wall
        static void Catwalks(Level lv, Transform root)
        {
            var grate = MX.Mat(new Color(0.22f, 0.23f, 0.25f), 0.45f, 0f, 0.8f);
            var rail = MX.Mat(new Color(0.75f, 0.85f, 0.15f), 0.55f, 0f, 0.5f);
            var steel = MX.Mat(new Color(0.35f, 0.36f, 0.38f), 0.5f, 0f, 0.9f);
            const float depth = 1.3f;
            foreach (var s in lv.WallSlots)
            {
                if (!IsHall(s.theme)) continue;
                var c = new GameObject("catwalk").transform;
                c.SetParent(root, false);
                c.position = s.pos;
                c.rotation = Quaternion.LookRotation(s.normal);   // +Z points into the room
                float half = MX.S * 0.5f;
                // deck and its edge beams
                MX.Prim(PrimitiveType.Cube, c, new Vector3(0, CATWALK_Y, depth * 0.5f), new Vector3(MX.S + 0.02f, 0.06f, depth), grate);
                MX.Prim(PrimitiveType.Cube, c, new Vector3(0, CATWALK_Y - 0.1f, depth - 0.04f), new Vector3(MX.S + 0.02f, 0.18f, 0.08f), steel);
                // yellow railing on the room side
                for (int i = 0; i < 2; i++)
                    MX.Prim(PrimitiveType.Cube, c, new Vector3(0, CATWALK_Y + 0.5f + i * 0.5f, depth - 0.05f), new Vector3(MX.S + 0.02f, 0.05f, 0.05f), rail);
                MX.Prim(PrimitiveType.Cube, c, new Vector3(-half + 0.05f, CATWALK_Y + 0.5f, depth - 0.05f), new Vector3(0.06f, 1.0f, 0.06f), rail);
                MX.Prim(PrimitiveType.Cube, c, new Vector3(0, CATWALK_Y + 0.08f, depth - 0.05f), new Vector3(MX.S + 0.02f, 0.12f, 0.03f), rail);   // kick plate
                // a diagonal bracket to the wall under every section
                var br = MX.Prim(PrimitiveType.Cube, c, new Vector3(0, CATWALK_Y - 0.65f, depth * 0.45f), new Vector3(0.08f, 0.08f, 1.45f), steel);
                br.transform.localRotation = Quaternion.Euler(-40f, 0, 0);
            }
        }

        // ---------------------------------------------------------------- cone lamps on long cables
        static void ConeLamps(Level lv, Transform root, int x0, int y0, int x1, int y1)
        {
            var shade = MX.Mat(new Color(0.12f, 0.13f, 0.14f), 0.4f, 0f, 0.8f);
            var bulb = MX.Mat(new Color(0.75f, 0.95f, 1f), 0.5f, 3f);
            var cable = MX.Mat(new Color(0.05f, 0.05f, 0.05f));
            const float hang = 5.2f;
            int placed = 0;
            for (int y = y0 + 3; y <= y1 - 2; y += 6)
                for (int x = x0 + 3; x <= x1 - 2; x += 7)
                {
                    var t = new Vector2Int(x, y);
                    if (MXData.Theme[x, y] != 14 || lv.IsWall(t)) continue;   // not over the dome or a wall
                    var g = new GameObject("ConeLamp").transform;
                    g.SetParent(root, false);
                    g.position = MX.W(t, hang);
                    float ch = lv.Ceil(t); MX.Prim(PrimitiveType.Cylinder, g, new Vector3(0, (ch - hang) * 0.5f, 0), new Vector3(0.03f, (ch - hang) * 0.5f, 0.03f), cable);
                    // the cone shade: a squashed cylinder stack
                    MX.Prim(PrimitiveType.Cylinder, g, new Vector3(0, 0.05f, 0), new Vector3(0.22f, 0.06f, 0.22f), shade);
                    MX.Prim(PrimitiveType.Cylinder, g, new Vector3(0, -0.07f, 0), new Vector3(0.45f, 0.06f, 0.45f), shade);
                    MX.Prim(PrimitiveType.Cylinder, g, new Vector3(0, -0.17f, 0), new Vector3(0.68f, 0.05f, 0.68f), shade);
                    MX.Prim(PrimitiveType.Sphere, g, new Vector3(0, -0.2f, 0), Vector3.one * 0.2f, bulb);
                    var l = new GameObject("light").AddComponent<Light>();
                    l.transform.SetParent(g, false);
                    l.transform.localPosition = new Vector3(0, -0.25f, 0);
                    l.transform.localRotation = Quaternion.Euler(90, 0, 0);
                    l.type = LightType.Spot;
                    l.spotAngle = 75f;
                    l.range = 10f;
                    l.intensity = 6f;
                    l.color = new Color(0.62f, 0.88f, 1f);   // cold, blue-white factory light
                    l.shadows = LightShadows.None;
                    l.enabled = false;                      // on when the power comes back, like every lamp
                    lv.lamps.Add(l);
                    placed++;
                }
        }

        // ---------------------------------------------------------------- cold fog drifting low over the floor
        static Texture2D FogTex()
        {
            if (fogTex != null) return fogTex;
            const int N = 256;
            fogTex = new Texture2D(N, N, TextureFormat.RGBA32, true);
            var px = new Color[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    // tileable noise: blend the four wrapped copies
                    float u = x / (float)N, v = y / (float)N;
                    float n = Tile(u, v, 4f) * 0.65f + Tile(u, v, 11f) * 0.35f;
                    float a = Mathf.Clamp01((n - 0.35f) * 1.8f);
                    px[y * N + x] = new Color(1f, 1f, 1f, a);
                }
            fogTex.SetPixels(px);
            fogTex.wrapMode = TextureWrapMode.Repeat;
            fogTex.Apply();
            return fogTex;
        }

        static float Tile(float u, float v, float f)
        {
            float a = Mathf.PerlinNoise(u * f, v * f), b = Mathf.PerlinNoise((u - 1f) * f, v * f);
            float c = Mathf.PerlinNoise(u * f, (v - 1f) * f), d = Mathf.PerlinNoise((u - 1f) * f, (v - 1f) * f);
            return Mathf.Lerp(Mathf.Lerp(a, b, u), Mathf.Lerp(c, d, u), v);
        }

        static void Fog(Transform root, int x0, int y0, int x1, int y1)
        {
            var sh = Shader.Find("Universal Render Pipeline/Unlit");
            if (sh == null) return;
            Vector3 a = MX.W(new Vector2Int(x0, y0)), b = MX.W(new Vector2Int(x1, y1));
            Vector3 c = (a + b) * 0.5f;
            float w = Mathf.Abs(b.x - a.x) + MX.S, d = Mathf.Abs(b.z - a.z) + MX.S;
            float[] heights = { 0.22f, 0.55f };
            for (int i = 0; i < heights.Length; i++)
            {
                var m = new Material(sh);
                m.SetFloat("_Surface", 1f);
                m.SetFloat("_Blend", 0f);
                m.SetOverrideTag("RenderType", "Transparent");
                m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                m.SetInt("_ZWrite", 0);
                m.SetFloat("_Cull", 0f);
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.renderQueue = 3001 + i;
                var fc = new Color(0.55f, 0.7f, 0.78f, i == 0 ? 0.32f : 0.18f);
                m.SetColor("_BaseColor", fc);
                m.color = fc;
                m.SetTexture("_BaseMap", FogTex());
                m.mainTexture = FogTex();
                var sc = new Vector2(w / 9f, d / 9f);
                m.SetTextureScale("_BaseMap", sc);
                m.mainTextureScale = sc;
                var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
                Object.DestroyImmediate(q.GetComponent<Collider>());
                q.name = "floor_fog";
                q.transform.SetParent(root.parent, false);   // not batched: it moves
                q.transform.position = new Vector3(c.x, heights[i], c.z);
                q.transform.rotation = Quaternion.Euler(90, 0, 0);
                q.transform.localScale = new Vector3(w, d, 1f);
                var r = q.GetComponent<Renderer>();
                r.sharedMaterial = m;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
                q.AddComponent<FogDrift>().speed = i == 0 ? new Vector2(0.012f, 0.006f) : new Vector2(-0.008f, 0.01f);
            }
        }
    }

    public class FogDrift : MonoBehaviour
    {
        public Vector2 speed;
        Material m;
        void Start() { m = GetComponent<Renderer>().sharedMaterial; }
        void Update()
        {
            if (m == null) return;
            var o = m.GetTextureOffset("_BaseMap") + speed * Time.deltaTime;
            m.SetTextureOffset("_BaseMap", o);
        }
    }
}
