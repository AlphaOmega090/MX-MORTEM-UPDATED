// MX Mortem - the MX Express ride dressed like a real theme-park dark ride (Disney / Universal style):
// a castle-and-marquee facade over the boarding track, bunting and chaser lights in the station, and inside the
// tunnel: rainbow light arches, a starry ceiling, giant toys, candy canes, lollipops, spinning pinwheels,
// a toy-soldier parade and big plush MX figures waving from the scenery.
using UnityEngine;

namespace MXMortem
{
    public partial class Game
    {
        void RideDecor(Material gold, Material blk, Material white)
        {
            int firstChild = eRoot.childCount;   // everything made below gets "blacklight paint" afterwards
            Color[] rb = { new Color(1f, 0.2f, 0.25f), new Color(1f, 0.6f, 0.1f), new Color(1f, 0.92f, 0.2f), new Color(0.25f, 0.9f, 0.35f), new Color(0.2f, 0.55f, 1f), new Color(0.65f, 0.3f, 1f) };
            var bulbW = MX.Mat(new Color(1f, 0.9f, 0.6f), 0.5f, 3f);
            var purple = MX.Mat(new Color(0.45f, 0.08f, 0.6f), 0.45f);
            var teal = MX.Mat(new Color(0.08f, 0.55f, 0.6f), 0.45f);
            var redM = MX.Mat(new Color(0.85f, 0.12f, 0.15f), 0.45f);

            // ---------------- station facade over the tunnel mouth (x 10, z ~99.8)
            for (int s = -1; s <= 1; s += 2)
            {
                float tx = 10f + s * 5.2f;
                EDeco(PrimitiveType.Cylinder, new Vector3(tx, 3.2f, 99.2f), new Vector3(1.6f, 3.2f, 1.6f), purple);
                EDeco(PrimitiveType.Cylinder, new Vector3(tx, 6.45f, 99.2f), new Vector3(1.9f, 0.08f, 1.9f), gold);
                for (int i = 0; i < 4; i++)
                    EDeco(PrimitiveType.Cylinder, new Vector3(tx, 6.6f + i * 0.08f, 99.2f), new Vector3(1.4f - i * 0.32f, 0.04f, 1.4f - i * 0.32f), i % 2 == 0 ? teal : gold);
                for (int i = 0; i < 6; i++) EDeco(PrimitiveType.Cube, new Vector3(tx, 1f + i * 0.9f, 98.38f), new Vector3(0.9f, 0.08f, 0.04f), i % 2 == 0 ? gold : teal);
            }
            EDeco(PrimitiveType.Cube, new Vector3(10f, 6.1f, 99.5f), new Vector3(8.6f, 1.3f, 0.4f), purple);
            EDeco(PrimitiveType.Cube, new Vector3(10f, 5.4f, 99.25f), new Vector3(8.6f, 0.1f, 0.2f), gold);
            MX.Text(eRoot, new Vector3(10f, 6.1f, 99.25f), "ALL ABOARD!", new Color(1f, 0.85f, 0.3f), 0.05f, 96).transform.localRotation = Quaternion.identity;
            for (int i = 0; i < 26; i++)   // chaser bulbs round the arch
            {
                float a = i / 25f;
                Vector3 p = a < 0.35f ? new Vector3(6.6f, 0.4f + a / 0.35f * 4.9f, 99.25f) : a < 0.65f ? new Vector3(6.6f + (a - 0.35f) / 0.3f * 6.8f, 5.3f, 99.25f) : new Vector3(13.4f, 5.3f - (a - 0.65f) / 0.35f * 4.9f, 99.25f);
                EDeco(PrimitiveType.Sphere, p, Vector3.one * 0.18f, i % 2 == 0 ? bulbW : MX.Mat(rb[i % 6], 0.5f, 2.5f));
            }
            // bunting across the station ceiling
            for (int row = 0; row < 3; row++)
                for (int i = 0; i < 18; i++)
                {
                    var f = EDeco(PrimitiveType.Cube, new Vector3(1f + i * 1.1f, 6.3f - Mathf.Sin(i / 17f * Mathf.PI) * 0.6f, 88.5f + row * 3.5f), new Vector3(0.55f, 0.55f, 0.02f), MX.Mat(rb[(i + row) % 6], 0.4f));
                    f.transform.localRotation = Quaternion.Euler(0, 0, 45f);
                }
            // striped awning over the ticket booth and a sign
            for (int i = 0; i < 6; i++) EDeco(PrimitiveType.Cube, new Vector3(0.6f + i * 0.5f, 2.95f, 96.0f), new Vector3(0.5f, 0.06f, 1.6f), i % 2 == 0 ? redM : white).transform.localRotation = Quaternion.Euler(-18f, 0, 0);
            MX.Text(eRoot, new Vector3(8f, 3.0f, 86.6f), "PLEASE KEEP HANDS, ARMS & FEET\nINSIDE THE RIDE AT ALL TIMES", Color.white, 0.02f, 64).transform.localRotation = Quaternion.Euler(0, 180, 0);
            // big plush MXs greeting the guests on the platform
            foreach (var pp in new[] { new Vector4(18f, 0, 97f, 0), new Vector4(4.5f, 0, 89f, 2) })
            {
                var t = new GameObject("greeter").transform; t.SetParent(eRoot, false); t.localPosition = new Vector3(pp.x, 0, pp.z); t.localRotation = Quaternion.Euler(0, pp.w == 0 ? -120f : 140f, 0);
                Grand.PlushPublic(t, pp.w == 0 ? new Color(0.42f, 0f, 0.62f) : new Color(0.95f, 0.55f, 0.1f), 2.2f);
            }

            // warm show lighting over the station platform
            foreach (var lp in new[] { new Vector3(4f, 5.8f, 90f), new Vector3(16f, 5.8f, 90f), new Vector3(10f, 5.8f, 96f) })
                ELight(lp, new Color(1f, 0.85f, 0.65f), 15f, 3.2f, false);
            // ---------------- the ride tunnel
            // rainbow arches every 7 m along both straights, each a ring of coloured bulbs
            System.Action<Vector3, bool, int> Arch = (c, alongZ, k) =>
            {
                var m = MX.Mat(rb[k % 6], 0.5f, 1.8f);
                for (int i = 0; i <= 14; i++)
                {
                    float a = Mathf.PI * i / 14f;
                    Vector3 off = new Vector3(Mathf.Cos(a) * 3.1f, Mathf.Sin(a) * 3.1f + 2.6f, 0);
                    if (alongZ) off = new Vector3(off.x, off.y, 0); else off = new Vector3(0, off.y, off.x);
                    EDeco(PrimitiveType.Sphere, c + off, Vector3.one * 0.26f, i % 2 == 0 ? m : bulbW);
                }
                EDeco(PrimitiveType.Cube, c + (alongZ ? new Vector3(-3.15f, 1.3f, 0) : new Vector3(0, 1.3f, -3.15f)), new Vector3(0.18f, 2.6f, 0.18f), gold);
                if (k % 2 == 0) ELight(c + new Vector3(0, 5.2f, 0), Color.Lerp(rb[k % 6], Color.white, 0.4f), 9f, 2.2f, false);
                EDeco(PrimitiveType.Cube, c + (alongZ ? new Vector3(3.15f, 1.3f, 0) : new Vector3(0, 1.3f, 3.15f)), new Vector3(0.18f, 2.6f, 0.18f), gold);
            };
            int n = 0;
            for (float z = 104f; z < 127f; z += 7f) Arch(new Vector3(10f, 0, z), true, n++);
            for (float x = 14f; x < 22f; x += 7f) Arch(new Vector3(x, 0, 130f), false, n++);
            for (float z = 136f; z < 182f; z += 7f) Arch(new Vector3(24f, 0, z), true, n++);
            // a starry ceiling all the way down
            var star = MX.Mat(new Color(1f, 0.95f, 0.8f), 0.5f, 3f);
            for (int i = 0; i < 160; i++)
            {
                var r = new System.Random(i * 7919);
                float u = (float)r.NextDouble();
                Vector3 p = u < 0.3f ? new Vector3(7f + (float)r.NextDouble() * 6f, 6.85f, 100f + (float)r.NextDouble() * 30f)
                          : u < 0.4f ? new Vector3(10f + (float)r.NextDouble() * 14f, 6.85f, 127f + (float)r.NextDouble() * 6f)
                          : new Vector3(21f + (float)r.NextDouble() * 6f, 6.85f, 133f + (float)r.NextDouble() * 52f);
                EDeco(PrimitiveType.Sphere, p, Vector3.one * (0.06f + (float)r.NextDouble() * 0.08f), star);
            }
            // scenes along the walls: giant toy blocks, candy canes, lollipops, pinwheels, toy soldiers, plush MXs
            for (int i = 0; i < 14; i++)
            {
                Vector3 c; float sideX;
                if (i < 4) { sideX = i % 2 == 0 ? 7.3f : 12.7f; c = new Vector3(sideX, 0, 102f + i * 6.5f); }
                else { sideX = i % 2 == 0 ? 21.3f : 26.7f; c = new Vector3(sideX, 0, 136f + (i - 4) * 5f); }
                bool left = (i < 4 ? sideX < 10f : sideX < 24f);
                int kind = i % 5;
                switch (kind)
                {
                    case 0:   // stacked toy blocks with letters
                        for (int b = 0; b < 3; b++)
                        {
                            var bl = EDeco(PrimitiveType.Cube, c + new Vector3(0, 0.5f + b * 1f, 0), Vector3.one * 1f, MX.Mat(rb[(i + b) % 6], 0.4f));
                            bl.transform.localRotation = Quaternion.Euler(0, b * 17f, 0);
                            MX.Text(bl.transform, new Vector3(left ? 0.51f : -0.51f, 0, 0), "MXE".Substring(b, 1), Color.white, 0.08f, 64).transform.localRotation = Quaternion.Euler(0, left ? -90 : 90, 0);
                        }
                        break;
                    case 1:   // candy cane pair
                        foreach (float dz in new[] { -0.8f, 0.8f })
                        {
                            for (int s = 0; s < 8; s++) EDeco(PrimitiveType.Cylinder, c + new Vector3(0, 0.25f + s * 0.5f, dz), new Vector3(0.3f, 0.25f, 0.3f), s % 2 == 0 ? redM : white);
                            EDeco(PrimitiveType.Sphere, c + new Vector3(left ? 0.35f : -0.35f, 4.2f, dz), new Vector3(0.9f, 0.4f, 0.32f), redM);
                        }
                        break;
                    case 2:   // giant lollipops
                        foreach (float dz in new[] { -0.9f, 0.9f })
                        {
                            EDeco(PrimitiveType.Cylinder, c + new Vector3(0, 1.6f, dz), new Vector3(0.12f, 1.6f, 0.12f), white);
                            var d = EDeco(PrimitiveType.Cylinder, c + new Vector3(0, 3.6f, dz), new Vector3(1.6f, 0.12f, 1.6f), MX.Mat(rb[(i + (dz > 0 ? 1 : 3)) % 6], 0.6f, 0.4f));
                            d.transform.localRotation = Quaternion.Euler(0, 0, 90);
                            var sw = EDeco(PrimitiveType.Cylinder, c + new Vector3(left ? 0.08f : -0.08f, 3.6f, dz), new Vector3(0.8f, 0.13f, 0.8f), white);
                            sw.transform.localRotation = Quaternion.Euler(0, 0, 90);
                        }
                        break;
                    case 3:   // toy soldiers on parade
                        for (int s = 0; s < 3; s++)
                        {
                            Vector3 sp = c + new Vector3(0, 0, -1.4f + s * 1.4f);
                            EDeco(PrimitiveType.Cylinder, sp + new Vector3(0, 0.6f, 0), new Vector3(0.22f, 0.6f, 0.22f), MX.Mat(new Color(0.1f, 0.15f, 0.45f), 0.4f));
                            EDeco(PrimitiveType.Cube, sp + new Vector3(0, 1.6f, 0), new Vector3(0.6f, 0.9f, 0.4f), redM);
                            EDeco(PrimitiveType.Sphere, sp + new Vector3(0, 2.35f, 0), Vector3.one * 0.45f, MX.Mat(new Color(0.95f, 0.8f, 0.65f), 0.3f));
                            EDeco(PrimitiveType.Cylinder, sp + new Vector3(0, 2.85f, 0), new Vector3(0.42f, 0.35f, 0.42f), blk);
                            EDeco(PrimitiveType.Cube, sp + new Vector3(0, 1.98f, 0), new Vector3(0.62f, 0.06f, 0.42f), gold);
                        }
                        break;
                    case 4:   // a big plush MX waving
                        {
                            var t = new GameObject("ride_plush").transform; t.SetParent(eRoot, false); t.localPosition = c;
                            t.localRotation = Quaternion.Euler(0, left ? 90f : -90f, 0);
                            Grand.PlushPublic(t, rb[i % 6], 2.6f);
                        }
                        break;
                }
                // every scene gets its own coloured wash
                ELight(c + new Vector3(left ? 1.6f : -1.6f, 4.2f, 0), Color.Lerp(rb[i % 6], Color.white, 0.35f), 9f, 3.2f, false);
            }
                    RideShow(firstChild, rb, gold, white);
        }

        // ================================================================ the show: what makes it a real dark ride
        readonly System.Collections.Generic.List<Transform> rideSpin = new System.Collections.Generic.List<Transform>();
        readonly System.Collections.Generic.List<Transform> rideSway = new System.Collections.Generic.List<Transform>();
        readonly System.Collections.Generic.List<Light> rideSpots = new System.Collections.Generic.List<Light>();
        readonly System.Collections.Generic.List<Renderer> rideChase = new System.Collections.Generic.List<Renderer>();
        Material[] chaseOn; Material chaseOff; Transform rideStar; float rideChaseT; int rideChaseI;
        Color rideAmbPrev; bool rideAmbSet;

        void RideShow(int firstChild, Color[] rb, Material gold, Material white)
        {
            rideSpin.Clear(); rideSway.Clear(); rideSpots.Clear(); rideChase.Clear();
            // 1. blacklight paint: every scenery piece glows softly in its own colour, so it reads in the dark like a real dark ride
            var cache = new System.Collections.Generic.Dictionary<Material, Material>();
            for (int i = firstChild; i < eRoot.childCount; i++)
                foreach (var r in eRoot.GetChild(i).GetComponentsInChildren<Renderer>())
                {
                    if (r.GetComponent<TextMesh>() != null) continue;
                    var m = r.sharedMaterial; if (m == null || !m.HasProperty("_BaseColor")) continue;
                    if (!cache.TryGetValue(m, out var g))
                    {
                        var c = m.GetColor("_BaseColor");
                        bool hasGlow = m.IsKeywordEnabled("_EMISSION");
                        g = hasGlow ? m : MX.Mat(c, 0.45f, 0.55f);
                        cache[m] = g;
                    }
                    r.sharedMaterial = g;
                }
            // 2. painted backdrops along the tunnel walls: Toyland, Starry Night, Candy Canyon, the Big Top
            Panel(new Vector3(6.56f, 3.3f, 115f), 90f, 30f, 6.4f, "toyland");
            Panel(new Vector3(13.44f, 3.3f, 113f), -90f, 26f, 6.4f, "toyland");
            Panel(new Vector3(17f, 3.3f, 133.44f), 180f, 14f, 6.4f, "night");
            Panel(new Vector3(17f, 3.3f, 126.56f), 0f, 14f, 6.4f, "night");
            Panel(new Vector3(20.56f, 3.3f, 148f), 90f, 30f, 6.4f, "candy");
            Panel(new Vector3(27.44f, 3.3f, 148f), -90f, 30f, 6.4f, "candy");
            Panel(new Vector3(20.56f, 3.3f, 174f), 90f, 22f, 6.4f, "bigtop");
            Panel(new Vector3(27.44f, 3.3f, 174f), -90f, 22f, 6.4f, "bigtop");
            // 3. moving show pieces
            for (int i = 0; i < 8; i++)   // giant spinning pinwheels on poles
            {
                Vector3 c = i < 3 ? new Vector3(i % 2 == 0 ? 7.6f : 12.4f, 0, 107f + i * 8f) : new Vector3(i % 2 == 0 ? 21.6f : 26.4f, 0, 140f + (i - 3) * 9f);
                bool left = c.x < (i < 3 ? 10f : 24f);
                EDeco(PrimitiveType.Cylinder, c + new Vector3(0, 1.7f, 0), new Vector3(0.12f, 1.7f, 0.12f), white);
                var hub = new GameObject("pinwheel").transform; hub.SetParent(eRoot, false);
                hub.localPosition = c + new Vector3(left ? 0.15f : -0.15f, 3.6f, 0); hub.localRotation = Quaternion.Euler(0, left ? 90f : -90f, 0);
                for (int bl = 0; bl < 4; bl++)
                {
                    var blade = MX.Prim(PrimitiveType.Cube, hub, Vector3.zero, new Vector3(0.12f, 1.5f, 0.02f), MX.Mat(rb[(i + bl) % 6], 0.5f, 1.2f));
                    blade.transform.localRotation = Quaternion.Euler(0, 0, bl * 90f + 20f);
                    blade.transform.localPosition = blade.transform.localRotation * new Vector3(0.3f, 0.7f, 0);
                }
                MX.Prim(PrimitiveType.Sphere, hub, Vector3.zero, Vector3.one * 0.22f, gold);
                rideSpin.Add(hub);
            }
            // the plush MXs and greeters sway and wave like animatronics
            foreach (Transform t in eRoot) if (t.name == "ride_plush" || t.name == "greeter") rideSway.Add(t);
            // a crescent moon and a shooting star over Starry Night
            var moon = MX.Prim(PrimitiveType.Sphere, eRoot, new Vector3(17f, 5.4f, 132.6f), new Vector3(1.4f, 1.4f, 0.3f), MX.Mat(new Color(1f, 0.95f, 0.7f), 0.5f, 2.5f));
            MX.Prim(PrimitiveType.Sphere, eRoot, new Vector3(17.45f, 5.55f, 132.35f), new Vector3(1.2f, 1.2f, 0.3f), MX.Mat(new Color(0.06f, 0.05f, 0.14f), 0.3f));
            rideSway.Add(moon.transform);
            rideStar = MX.Prim(PrimitiveType.Sphere, eRoot, new Vector3(11f, 6.2f, 130f), new Vector3(0.35f, 0.35f, 0.35f), MX.Mat(Color.white, 0.5f, 6f)).transform;
            // 4. chaser lights racing along both top edges of the tunnel
            chaseOff = MX.Mat(new Color(0.25f, 0.2f, 0.15f), 0.5f, 0.2f);
            chaseOn = new Material[6]; for (int k = 0; k < 6; k++) chaseOn[k] = MX.Mat(Color.Lerp(rb[k], Color.white, 0.3f), 0.5f, 3f);
            System.Action<Vector3, Vector3> Row = (a2, b2) =>
            {
                float len = Vector3.Distance(a2, b2);
                for (float u = 0; u < len; u += 1.1f) rideChase.Add(EDeco(PrimitiveType.Sphere, Vector3.Lerp(a2, b2, u / len), Vector3.one * 0.16f, chaseOff).GetComponent<Renderer>());
            };
            Row(new Vector3(6.7f, 6.6f, 100f), new Vector3(6.7f, 6.6f, 126.6f)); Row(new Vector3(13.3f, 6.6f, 100f), new Vector3(13.3f, 6.6f, 133.3f));
            Row(new Vector3(6.7f, 6.6f, 126.7f), new Vector3(20.7f, 6.6f, 126.7f)); Row(new Vector3(13.4f, 6.6f, 133.3f), new Vector3(27.3f, 6.6f, 133.3f));
            Row(new Vector3(20.7f, 6.6f, 126.7f), new Vector3(20.7f, 6.6f, 185f)); Row(new Vector3(27.3f, 6.6f, 133.4f), new Vector3(27.3f, 6.6f, 185f));
            // 5. sweeping show spotlights
            foreach (var sp in new[] { new Vector3(10f, 6.6f, 108f), new Vector3(10f, 6.6f, 122f), new Vector3(17f, 6.6f, 130f), new Vector3(24f, 6.6f, 142f), new Vector3(24f, 6.6f, 158f), new Vector3(24f, 6.6f, 174f) })
            {
                var l = new GameObject("show_spot").AddComponent<Light>();
                l.transform.SetParent(eRoot, false); l.transform.localPosition = sp;
                l.type = LightType.Spot; l.spotAngle = 38f; l.range = 14f; l.intensity = 9f; l.shadows = LightShadows.None;
                l.color = Color.Lerp(rb[rideSpots.Count % 6], Color.white, 0.35f);
                rideSpots.Add(l);
            }
        }

        // a big painted backdrop flat (self-lit, like UV paint under blacklight)
        void Panel(Vector3 c, float yaw, float width, float height, string theme)
        {
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Destroy(q.GetComponent<Collider>());
            q.name = "backdrop_" + theme;
            q.transform.SetParent(eRoot, false);
            q.transform.localPosition = c; q.transform.localRotation = Quaternion.Euler(0, yaw + 180f, 0);
            q.transform.localScale = new Vector3(width, height, 1f);
            var sh = Shader.Find("Universal Render Pipeline/Unlit"); if (sh == null) sh = Shader.Find("Unlit/Texture");
            var m = new Material(sh);
            var tex = BackdropTex(theme);
            m.SetTexture("_BaseMap", tex); m.mainTexture = tex;
            m.SetTextureScale("_BaseMap", new Vector2(width / height, 1f)); m.mainTextureScale = new Vector2(width / height, 1f);
            m.SetColor("_BaseColor", new Color(0.8f, 0.8f, 0.85f));
            q.GetComponent<Renderer>().sharedMaterial = m;
        }

        static readonly System.Collections.Generic.Dictionary<string, Texture2D> backdrops = new System.Collections.Generic.Dictionary<string, Texture2D>();
        static Texture2D BackdropTex(string theme)
        {
            if (backdrops.TryGetValue(theme, out var t) && t != null) return t;
            const int N = 256;
            t = new Texture2D(N, N, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear, anisoLevel = 4 };
            var px = new Color[N * N];
            var rnd = new System.Random(theme.GetHashCode());
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float u = x / (float)N, v = y / (float)N; Color c;
                    switch (theme)
                    {
                        case "toyland":   // a sky-blue wall with soft clouds over a red and white checker floor line
                            c = Color.Lerp(new Color(0.35f, 0.65f, 1f), new Color(0.65f, 0.85f, 1f), v);
                            float cl = Mathf.PerlinNoise(u * 4f, v * 3f + 7f);
                            if (v > 0.45f && cl > 0.6f) c = Color.Lerp(c, Color.white, Mathf.Clamp01((cl - 0.6f) * 6f));
                            if (v < 0.22f) c = ((x / 32 + y / 32) % 2 == 0) ? new Color(0.9f, 0.15f, 0.2f) : new Color(0.97f, 0.95f, 0.9f);
                            else if (v < 0.25f) c = new Color(1f, 0.8f, 0.2f);
                            break;
                        case "night":     // deep blue to purple, a band of hills, stars
                            c = Color.Lerp(new Color(0.03f, 0.03f, 0.15f), new Color(0.3f, 0.08f, 0.45f), 1f - v);
                            float hill = 0.22f + Mathf.Sin(u * 12.6f) * 0.06f + Mathf.Sin(u * 31f) * 0.02f;
                            if (v < hill) c = new Color(0.05f, 0.12f, 0.1f);
                            break;
                        case "candy":     // pastel diagonal stripes with sugar dots
                            int band = ((x + y) / 22) % 4;
                            c = band == 0 ? new Color(1f, 0.6f, 0.8f) : band == 1 ? new Color(1f, 0.97f, 0.9f) : band == 2 ? new Color(0.55f, 0.9f, 0.85f) : new Color(1f, 0.97f, 0.9f);
                            break;
                        default:          // the Big Top: red and white circus stripes, gold trim at the bottom
                            c = (x / 32) % 2 == 0 ? new Color(0.85f, 0.1f, 0.15f) : new Color(0.98f, 0.95f, 0.88f);
                            if (v < 0.1f) c = new Color(0.95f, 0.7f, 0.2f);
                            else if (v > 0.9f) c = new Color(0.3f, 0.05f, 0.4f);
                            break;
                    }
                    px[y * N + x] = c;
                }
            // sprinkle stars / sparkles / sugar dots
            int dots = theme == "night" ? 260 : theme == "candy" ? 120 : theme == "bigtop" ? 40 : 0;
            for (int i = 0; i < dots; i++)
            {
                int sx = rnd.Next(N), sy = rnd.Next(theme == "night" ? N / 3 : 0, N), r = theme == "bigtop" ? 4 : (rnd.Next(3) == 0 ? 2 : 1);
                Color dc = theme == "night" ? Color.white : theme == "bigtop" ? new Color(1f, 0.85f, 0.3f) : new Color(1f, 1f, 1f);
                for (int dy = -r; dy <= r; dy++) for (int dx = -r; dx <= r; dx++) if (dx * dx + dy * dy <= r * r) px[((sy + dy + N) % N) * N + (sx + dx + N) % N] = dc;
            }
            t.SetPixels(px); t.Apply(true);
            backdrops[theme] = t;
            return t;
        }

        // every frame while the ending runs
        void RideTick(float dt)
        {
            if (eRoot == null) return;
            float tm = Time.time;
            foreach (var h in rideSpin) if (h != null) h.Rotate(0, 0, 140f * dt, Space.Self);
            for (int i = 0; i < rideSway.Count; i++)
            {
                var t = rideSway[i]; if (t == null) continue;
                var e = t.localEulerAngles;
                t.localRotation = Quaternion.Euler(Mathf.Sin(tm * 1.3f + i) * 4f, e.y, Mathf.Sin(tm * 2.1f + i * 0.7f) * 6f);
            }
            if (rideStar != null)
            {
                float k = Mathf.Repeat(tm * 0.35f, 1f);
                rideStar.localPosition = Vector3.Lerp(new Vector3(11f, 6.3f, 128f), new Vector3(23f, 5.2f, 132f), k);
                rideStar.gameObject.SetActive(k < 0.6f);
            }
            rideChaseT -= dt;
            if (rideChaseT <= 0f && chaseOn != null)
            {
                rideChaseT = 0.09f; rideChaseI++;
                for (int i = 0; i < rideChase.Count; i++) if (rideChase[i] != null) rideChase[i].sharedMaterial = (i + rideChaseI) % 4 == 0 ? chaseOn[(i / 4) % 6] : chaseOff;
            }
            for (int i = 0; i < rideSpots.Count; i++)
            {
                var l = rideSpots[i]; if (l == null) continue;
                l.transform.localRotation = Quaternion.Euler(70f + Mathf.Sin(tm * 0.9f + i) * 18f, Mathf.Sin(tm * 0.6f + i * 1.3f) * 60f, 0);
            }
        }
    }
}
