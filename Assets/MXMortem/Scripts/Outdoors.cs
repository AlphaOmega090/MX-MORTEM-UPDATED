using System.Collections.Generic;
using UnityEngine;

namespace MXMortem
{
    // the world outside the factory: painted night views behind real glass (the front entrance and the greenhouse),
    // the glass sliding doors the player came in through, and the greenhouse fountain
    public static class Outdoors
    {
        static readonly Dictionary<string, Material> views = new Dictionary<string, Material>();

        // an unlit, self-lit painted view (so the outside reads at night without lights leaking through walls)
        public static Material ViewMat(string name)
        {
            Material m;
            if (views.TryGetValue(name, out m) && m != null) return m;
            var tex = Resources.Load<Texture2D>("Outside/" + name);
            var sh = Shader.Find("Universal Render Pipeline/Unlit");
            if (sh == null) sh = Shader.Find("Unlit/Texture");
            m = new Material(sh);
            if (tex != null)
            {
                tex.wrapMode = TextureWrapMode.Repeat;
                tex.anisoLevel = 4;
                m.SetTexture("_BaseMap", tex);
                m.mainTexture = tex;
            }
            m.SetColor("_BaseColor", new Color(0.85f, 0.85f, 0.9f));
            m.SetFloat("_Cull", 0f);
            views[name] = m;
            return m;
        }

        // a flat quad on a wall: centre on the wall face, `right` along it, from height y0 to y1, with its own UV window
        public static GameObject ViewQuad(Transform parent, Vector3 centre, Vector3 right, float halfW, float y0, float y1, Vector2 uv0, Vector2 uv1, Material m)
        {
            var go = new GameObject("outside_view");
            go.transform.SetParent(parent, false);
            var mesh = new Mesh();
            Vector3 l = centre - right * halfW, r = centre + right * halfW;
            mesh.vertices = new[] { l + Vector3.up * y0, r + Vector3.up * y0, r + Vector3.up * y1, l + Vector3.up * y1 };
            mesh.uv = new[] { uv0, new Vector2(uv1.x, uv0.y), uv1, new Vector2(uv0.x, uv1.y) };
            mesh.triangles = new[] { 0, 2, 1, 0, 3, 2, 0, 1, 2, 0, 2, 3 };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = m;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go;
        }

        // ---------------------------------------------------------------- front entrance
        static Vector2Int entranceTile = new Vector2Int(-99, -99), entranceDir;

        static void FindEntrance(Level lv)
        {
            if (entranceTile.x != -99 || !MXData.Map.ContainsKey("exit")) return;
            var ex = J.T(MXData.Map["exit"]);
            entranceTile = ex;
            entranceDir = Vector2Int.zero;
            foreach (var d in new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right })
                if (lv.IsWall(ex + d) && lv.IsWall(ex + d + new Vector2Int(d.y, d.x)) && lv.IsWall(ex + d - new Vector2Int(d.y, d.x))) { entranceDir = d; break; }
        }

        // wall slots the storefront covers (no posters, bands or wall boxes there)
        public static bool IsEntranceSlot(Level lv, Level.WallSlot s)
        {
            FindEntrance(lv);
            if (entranceDir == Vector2Int.zero || s.dir != entranceDir) return false;
            var side = new Vector2Int(entranceDir.y, entranceDir.x);
            for (int i = -1; i <= 1; i++) if (s.tile == entranceTile + side * i) return true;
            return false;
        }

        public static void Build(Level lv)
        {
            entranceTile = new Vector2Int(-99, -99);
            FindEntrance(lv);
            if (entranceDir == Vector2Int.zero) return;
            float hs = MX.S * 0.5f;
            Vector3 into = new Vector3(entranceDir.x, 0, -entranceDir.y);       // from the lobby into the wall
            var root = new GameObject("FrontEntrance").transform;
            root.SetParent(lv.transform, false);
            root.position = MX.W(entranceTile) + into * hs;
            root.rotation = Quaternion.LookRotation(into);                        // local +Z into the wall, +X to the viewer's right
            float W = MX.S * 3f - 0.3f, Wh = W * 0.5f, H = Mathf.Min(3.3f, lv.Ceil(entranceTile) - 0.25f);
            float doorH = 2.5f, doorW = 1.45f;

            var alu = MX.Mat(new Color(0.62f, 0.63f, 0.66f), 0.7f, 0f, 0.9f);
            var darkAlu = MX.Mat(new Color(0.18f, 0.18f, 0.2f), 0.5f, 0f, 0.8f);
            var glass = MX.Glass(new Color(0.55f, 0.7f, 0.8f), 0.2f);
            var rubber = MX.Mat(new Color(0.06f, 0.06f, 0.07f), 0.2f);
            var purple = MX.Mat(new Color(0.42f, 0.0f, 0.62f), 0.45f);
            var gold = MX.Mat(new Color(0.85f, 0.65f, 0.2f), 0.7f, 0f, 0.9f);

            // the outside, seen through the glass: a rainy parking lot at night
            ViewQuad(root, new Vector3(0, 0, -0.004f), Vector3.right, Wh, 0f, H, new Vector2(0.22f, 0f), new Vector2(0.78f, H / 3.6f), ViewMat("entrance_view"));
            // a recessed vestibule floor strip and a dark reveal around the opening
            MX.Prim(PrimitiveType.Cube, root, new Vector3(0, 0.005f, -0.25f), new Vector3(W, 0.01f, 0.5f), MX.Mat(new Color(0.12f, 0.12f, 0.13f), 0.6f));
            foreach (float sx in new[] { -1f, 1f })
                MX.Prim(PrimitiveType.Cube, root, new Vector3(sx * (Wh + 0.08f), H * 0.5f, -0.15f), new Vector3(0.16f, H, 0.3f), darkAlu);
            MX.Prim(PrimitiveType.Cube, root, new Vector3(0, H + 0.08f, -0.15f), new Vector3(W + 0.32f, 0.16f, 0.3f), darkAlu);
            // storefront frame: sill, transom bar, mullions
            MX.Prim(PrimitiveType.Cube, root, new Vector3(0, 0.04f, -0.08f), new Vector3(W, 0.08f, 0.12f), alu);
            MX.Prim(PrimitiveType.Cube, root, new Vector3(0, doorH + 0.06f, -0.08f), new Vector3(W, 0.12f, 0.14f), alu);
            foreach (float x in new[] { -Wh, -doorW, doorW, Wh })
                MX.Prim(PrimitiveType.Cube, root, new Vector3(x, H * 0.5f, -0.08f), new Vector3(0.09f, H, 0.12f), alu);
            // fixed side lights and transom glass
            foreach (float sx in new[] { -1f, 1f })
                MX.Prim(PrimitiveType.Cube, root, new Vector3(sx * (doorW + Wh) * 0.5f, doorH * 0.5f, -0.08f), new Vector3(Wh - doorW - 0.08f, doorH - 0.1f, 0.02f), glass);
            MX.Prim(PrimitiveType.Cube, root, new Vector3(0, (doorH + H) * 0.5f + 0.06f, -0.08f), new Vector3(W - 0.08f, H - doorH - 0.12f, 0.02f), glass);
            // door operator box with the motion sensor
            MX.Prim(PrimitiveType.Cube, root, new Vector3(0, doorH + 0.25f, -0.2f), new Vector3(doorW * 2f, 0.3f, 0.18f), alu);
            MX.Prim(PrimitiveType.Cube, root, new Vector3(0, doorH + 0.12f, -0.3f), new Vector3(0.22f, 0.07f, 0.05f), rubber);
            var led = MX.Prim(PrimitiveType.Sphere, root, new Vector3(0.08f, doorH + 0.12f, -0.33f), Vector3.one * 0.03f, MX.Mat(new Color(1f, 0.15f, 0.1f), 0.5f, 3f));

            // the two sliding leaves
            Transform Leaf(float side)
            {
                var lf = new GameObject("slide_leaf").transform;
                lf.SetParent(root, false);
                lf.localPosition = new Vector3(side * doorW * 0.5f, 0, -0.17f);
                float lw = doorW - 0.02f;
                MX.Prim(PrimitiveType.Cube, lf, new Vector3(0, doorH * 0.5f, 0), new Vector3(lw - 0.1f, doorH - 0.12f, 0.02f), glass);
                MX.Prim(PrimitiveType.Cube, lf, new Vector3(0, 0.07f, 0), new Vector3(lw, 0.14f, 0.05f), alu);
                MX.Prim(PrimitiveType.Cube, lf, new Vector3(0, doorH - 0.04f, 0), new Vector3(lw, 0.08f, 0.05f), alu);
                foreach (float e in new[] { -1f, 1f })
                    MX.Prim(PrimitiveType.Cube, lf, new Vector3(e * lw * 0.5f, doorH * 0.5f, 0), new Vector3(0.06f, doorH, 0.05f), alu);
                // vertical pull handle on the meeting edge, both faces
                foreach (float f in new[] { -1f, 1f })
                    MX.Prim(PrimitiveType.Cube, lf, new Vector3(-side * (lw * 0.5f - 0.12f), 1.05f, f * 0.05f), new Vector3(0.03f, 0.7f, 0.03f), alu);
                // decals: a purple Life Co. band and the "AUTOMATIC DOOR" sticker
                MX.Prim(PrimitiveType.Cube, lf, new Vector3(0, 1.45f, -0.015f), new Vector3(lw - 0.1f, 0.1f, 0.004f), purple);
                MX.Text(lf, new Vector3(0, 1.45f, -0.02f), side < 0 ? "WELCOME" : "FRIEND!", new Color(1f, 0.88f, 0.4f), 0.012f, 64);
                MX.Text(lf, new Vector3(0, 1.22f, -0.02f), "AUTOMATIC DOOR", new Color(0.85f, 0.85f, 0.9f), 0.006f, 48);
                return lf;
            }
            var a = Leaf(-1f);
            var b = Leaf(1f);

            // lit sign over the doors
            MX.Prim(PrimitiveType.Cube, root, new Vector3(0, H + 0.55f, -0.12f), new Vector3(3.4f, 0.62f, 0.12f), purple);
            MX.Prim(PrimitiveType.Cube, root, new Vector3(0, H + 0.55f, -0.19f), new Vector3(3.5f, 0.7f, 0.01f), gold);
            MX.Prim(PrimitiveType.Cube, root, new Vector3(0, H + 0.55f, -0.2f), new Vector3(3.3f, 0.54f, 0.01f), purple);
            MX.Text(root, new Vector3(0, H + 0.6f, -0.21f), "MAIN ENTRANCE", new Color(1f, 0.9f, 0.45f), 0.03f, 96);
            MX.Text(root, new Vector3(0, H + 0.38f, -0.21f), "THANK YOU FOR VISITING LIFE CO.!", new Color(0.8f, 0.92f, 1f), 0.009f, 64);

            // rubber walk-off mat inside the doors
            MX.Prim(PrimitiveType.Cube, root, new Vector3(0, 0.012f, -1.0f), new Vector3(doorW * 2f + 0.4f, 0.02f, 1.3f), rubber);
            for (int i = 0; i < 9; i++)
                MX.Prim(PrimitiveType.Cube, root, new Vector3(-doorW + 0.1f + i * (doorW * 2f - 0.2f) / 8f, 0.024f, -1.0f), new Vector3(0.04f, 0.005f, 1.15f), MX.Mat(new Color(0.12f, 0.12f, 0.14f), 0.3f));
            var mt = MX.Text(root, new Vector3(0, 0.03f, -1.0f), "LIFE CO.", new Color(0.85f, 0.65f, 0.2f), 0.04f, 96);
            mt.transform.localRotation = Quaternion.Euler(90, 0, 0);

            // cold moonlight / parking-lot spill coming in through the glass
            var l = new GameObject("outside_light").AddComponent<Light>();
            l.transform.SetParent(root, false);
            l.transform.localPosition = new Vector3(0, 2.6f, -0.35f);
            l.transform.localRotation = Quaternion.Euler(35f, 180f, 0);
            l.type = LightType.Spot; l.spotAngle = 110f; l.range = 9f; l.intensity = 3f; l.color = new Color(0.55f, 0.65f, 0.95f); l.shadows = LightShadows.None;

            // nobody walks through the glass
            var col = new GameObject("glass_block").AddComponent<BoxCollider>();
            col.transform.SetParent(root, false);
            col.center = new Vector3(0, H * 0.5f, -0.15f);
            col.size = new Vector3(W, H, 0.3f);

            var sd = root.gameObject.AddComponent<SlidingGlassDoor>();
            sd.a = a; sd.b = b; sd.halfW = doorW * 0.5f; sd.led = led.GetComponent<Renderer>();
        }

        // ---------------------------------------------------------------- the fountain (one per 2x2 cluster)
        public static void Fountain(Transform p, Vector2Int t)
        {
            string k;
            if ((MXData.Props.TryGetValue(t + Vector2Int.left, out k) && k == "fountain") || (MXData.Props.TryGetValue(t + Vector2Int.down, out k) && k == "fountain")) return;
            bool wide = MXData.Props.TryGetValue(t + Vector2Int.right, out k) && k == "fountain";
            bool deep = MXData.Props.TryGetValue(t + Vector2Int.up, out k) && k == "fountain";
            var f = new GameObject("fountain").transform;
            f.SetParent(p, false);
            f.localPosition = new Vector3(wide ? MX.S * 0.5f : 0f, 0, deep ? -MX.S * 0.5f : 0f);
            float R = (wide && deep) ? 1.8f : 0.9f;      // basin radius
            float sc = R / 1.8f;
            var stone = MX.Mat(new Color(0.78f, 0.76f, 0.71f), 0.25f);
            var stoneD = MX.Mat(new Color(0.55f, 0.53f, 0.5f), 0.25f);
            var tileM = MX.Mat(new Color(0.08f, 0.35f, 0.42f), 0.75f, 0.25f);
            var water = MX.Glass(new Color(0.3f, 0.7f, 0.85f), 0.55f);
            var gold = MX.Mat(new Color(0.85f, 0.65f, 0.2f), 0.75f, 0f, 0.9f);
            Color[] mosaic = { new Color(0.42f, 0.0f, 0.62f), new Color(0.05f, 0.55f, 0.6f), new Color(0.95f, 0.75f, 0.1f) };

            // basin: a ring of stone segments so the water sits inside it, with a purple/teal/gold mosaic band
            const int SEG = 24;
            for (int i = 0; i < SEG; i++)
            {
                float ang = i * Mathf.PI * 2f / SEG;
                var dir = new Vector3(Mathf.Sin(ang), 0, Mathf.Cos(ang));
                var rot = Quaternion.LookRotation(dir);
                float len = 2f * Mathf.PI * R / SEG * 1.08f;
                MX.Prim(PrimitiveType.Cube, f, dir * (R - 0.11f) + Vector3.up * 0.3f, new Vector3(len, 0.6f, 0.24f), stone).transform.localRotation = rot;
                MX.Prim(PrimitiveType.Cube, f, dir * (R - 0.1f) + Vector3.up * 0.65f, new Vector3(len * 1.04f, 0.1f, 0.36f), stoneD).transform.localRotation = rot;
                MX.Prim(PrimitiveType.Cube, f, dir * (R + 0.012f) + Vector3.up * 0.3f, new Vector3(len * 0.9f, 0.16f, 0.01f), MX.Mat(mosaic[i % 3], 0.6f)).transform.localRotation = rot;
            }
            MX.Prim(PrimitiveType.Cylinder, f, new Vector3(0, 0.04f, 0), new Vector3(R * 2f - 0.3f, 0.04f, R * 2f - 0.3f), tileM);
            MX.Prim(PrimitiveType.Cylinder, f, new Vector3(0, 0.5f, 0), new Vector3(R * 2f - 0.34f, 0.01f, R * 2f - 0.34f), water);
            // coins at the bottom
            var rnd = new System.Random(t.x * 31 + t.y);
            for (int i = 0; i < 14; i++)
            {
                float a = (float)rnd.NextDouble() * 6.28f, r = (0.5f + (float)rnd.NextDouble() * 0.7f) * R;
                MX.Prim(PrimitiveType.Cylinder, f, new Vector3(Mathf.Sin(a) * r, 0.09f, Mathf.Cos(a) * r), new Vector3(0.07f, 0.005f, 0.07f), gold);
            }
            // pedestal, middle bowl, upper column, top bowl, finial
            MX.Prim(PrimitiveType.Cylinder, f, new Vector3(0, 0.25f, 0), new Vector3(0.7f * sc + 0.2f, 0.25f, 0.7f * sc + 0.2f), stoneD);
            MX.Prim(PrimitiveType.Cylinder, f, new Vector3(0, 0.9f * sc + 0.2f, 0), new Vector3(0.42f * sc, 0.45f * sc, 0.42f * sc), stone);
            MX.Prim(PrimitiveType.Cylinder, f, new Vector3(0, 0.75f * sc + 0.2f, 0), new Vector3(0.55f * sc, 0.04f, 0.55f * sc), gold);
            float y1 = 1.35f * sc + 0.15f;
            MX.Prim(PrimitiveType.Sphere, f, new Vector3(0, y1 - 0.08f, 0), new Vector3(1.7f * sc, 0.4f * sc, 1.7f * sc), stone);
            MX.Prim(PrimitiveType.Cylinder, f, new Vector3(0, y1 + 0.05f, 0), new Vector3(1.75f * sc, 0.06f, 1.75f * sc), stoneD);
            MX.Prim(PrimitiveType.Cylinder, f, new Vector3(0, y1 + 0.1f, 0), new Vector3(1.55f * sc, 0.01f, 1.55f * sc), water);
            MX.Prim(PrimitiveType.Cylinder, f, new Vector3(0, y1 + 0.45f * sc, 0), new Vector3(0.28f * sc, 0.35f * sc, 0.28f * sc), stone);
            float y2 = y1 + 0.85f * sc;
            MX.Prim(PrimitiveType.Sphere, f, new Vector3(0, y2 - 0.05f, 0), new Vector3(0.95f * sc, 0.26f * sc, 0.95f * sc), stone);
            MX.Prim(PrimitiveType.Cylinder, f, new Vector3(0, y2 + 0.04f, 0), new Vector3(1.0f * sc, 0.04f, 1.0f * sc), stoneD);
            MX.Prim(PrimitiveType.Cylinder, f, new Vector3(0, y2 + 0.08f, 0), new Vector3(0.85f * sc, 0.01f, 0.85f * sc), water);
            MX.Prim(PrimitiveType.Sphere, f, new Vector3(0, y2 + 0.22f * sc, 0), Vector3.one * 0.22f * sc, gold);
            MX.Prim(PrimitiveType.Cylinder, f, new Vector3(0, y2 + 0.38f * sc, 0), new Vector3(0.06f, 0.1f * sc, 0.06f), gold);

            // running water: a jet from the top, sheets falling off each bowl's rim, ripples where it lands, a soft glow
            var fx = f.gameObject.AddComponent<FountainFX>();
            fx.top = y2 + 0.48f * sc; fx.bowl2 = new Vector2(y2 + 0.08f, 0.45f * sc); fx.bowl1 = new Vector2(y1 + 0.1f, 0.86f * sc);
            fx.pool = 0.5f; fx.poolR = R - 0.3f;
            var l = new GameObject("fountain_glow").AddComponent<Light>();
            l.transform.SetParent(f, false);
            l.transform.localPosition = new Vector3(0, 0.9f, 0);
            l.type = LightType.Point; l.range = 4.5f * sc + 1.5f; l.intensity = 1.4f; l.color = new Color(0.45f, 0.8f, 1f); l.shadows = LightShadows.None;
        }
    }

    // the front doors: they were open when you came in and slide shut behind you; walk back up to them and the
    // motor tries, judders a hand's width open, and gives up (the power's out)
    public class SlidingGlassDoor : MonoBehaviour
    {
        public Transform a, b;
        public float halfW;
        public Renderer led;
        float open = 1f, t, hold = 1.2f;
        bool closedOnce;

        void Update()
        {
            t += Time.deltaTime;
            float target = 0f;
            var g = Game.I;
            if (hold > 0f) { hold -= Time.deltaTime; target = 1f; }
            else if (g != null && g.player != null && MX.Flat(g.player.transform.position, transform.position) < 3.2f)
                target = (Mathf.Sin(t * 1.7f) > 0f ? 0.16f : 0.05f) + 0.03f * Mathf.Sin(t * 23f);
            float prev = open;
            open = Mathf.MoveTowards(open, target, Time.deltaTime * (target > 0.5f ? 0.9f : 0.6f));
            if (!closedOnce && prev > 0.02f && open <= 0.02f) { closedOnce = true; Sfx.At("slam", transform.position, 0.35f); }
            if (prev < 0.04f && open >= 0.04f) Sfx.At("door", transform.position, 0.2f);
            float slide = open * halfW * 1.9f;
            a.localPosition = new Vector3(-halfW - slide, a.localPosition.y, a.localPosition.z);
            b.localPosition = new Vector3(halfW + slide, b.localPosition.y, b.localPosition.z);
            if (led != null) led.enabled = Mathf.Repeat(t, 1.4f) < 0.7f;
        }
    }

    // particle water for the fountain
    public class FountainFX : MonoBehaviour
    {
        public float top, pool, poolR;
        public Vector2 bowl1, bowl2;          // (water height, rim radius)
        static Material ringMat;

        void Start()
        {
            var drop = SteamVent.SteamMat();
            // the jet out of the finial
            Make("jet", new Vector3(0, top, 0), Quaternion.Euler(-90, 0, 0), drop, ps =>
            {
                var m = ps.main; m.startSpeed = new ParticleSystem.MinMaxCurve(2.0f, 2.4f); m.startLifetime = 0.55f; m.gravityModifier = 1f;
                m.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.09f);
                var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 6f; sh.radius = 0.02f;
                var em = ps.emission; em.rateOverTime = 120f;
            }, true);
            // sheets of water spilling over each bowl's rim
            foreach (var bw in new[] { bowl2, bowl1 })
                Make("spill", new Vector3(0, bw.x, 0), Quaternion.Euler(-90, 0, 0), drop, ps =>
                {
                    var m = ps.main; m.startSpeed = new ParticleSystem.MinMaxCurve(0.25f, 0.45f); m.gravityModifier = 1f;
                    m.startLifetime = Mathf.Sqrt(2f * Mathf.Max(0.1f, bw.x - pool) / 9.81f) + 0.05f;
                    m.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.1f);
                    var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Circle; sh.radius = bw.y; sh.radiusThickness = 0f;
                    sh.rotation = new Vector3(0, 0, 0);
                    var em = ps.emission; em.rateOverTime = 320f * bw.y;
                    var vel = ps.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.Local; vel.radial = 0.35f;
                }, true);
            // ripples on the pool and the middle bowl where the water lands
            if (ringMat == null) ringMat = RingMat();
            foreach (var r in new[] { new Vector3(bowl1.y + 0.05f, pool + 0.02f, 0), new Vector3(bowl2.y + 0.05f, bowl1.x + 0.02f, 0) })
                Make("ripples", new Vector3(0, r.y, 0), Quaternion.Euler(-90, 0, 0), ringMat, ps =>
                {
                    var m = ps.main; m.startSpeed = 0f; m.startLifetime = 1.4f; m.gravityModifier = 0f;
                    m.startSize = new ParticleSystem.MinMaxCurve(0.15f, 0.3f);
                    var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Circle; sh.radius = r.x; sh.radiusThickness = 0.15f;
                    var em = ps.emission; em.rateOverTime = 22f * r.x;
                    var sz = ps.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.3f, 1f, 3.5f));
                    var pr = ps.GetComponent<ParticleSystemRenderer>(); pr.renderMode = ParticleSystemRenderMode.HorizontalBillboard;
                }, false);
        }

        void Make(string name, Vector3 lp, Quaternion rot, Material mat, System.Action<ParticleSystem> setup, bool stretch)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = lp;
            go.transform.localRotation = rot;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 600;
            main.startColor = new Color(0.75f, 0.9f, 1f, 0.55f);
            var col = ps.colorOverLifetime; col.enabled = true;
            var gr = new Gradient();
            gr.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                       new[] { new GradientAlphaKey(0.9f, 0f), new GradientAlphaKey(0.7f, 0.7f), new GradientAlphaKey(0f, 1f) });
            col.color = gr;
            setup(ps);
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.material = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            if (stretch) { r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = 0.12f; r.lengthScale = 1.5f; }
            ps.Play();
        }

        static Material RingMat()
        {
            const int N = 64;
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, false);
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(N * 0.5f, N * 0.5f)) / (N * 0.5f);
                    float a = Mathf.Clamp01(1f - Mathf.Abs(d - 0.8f) / 0.12f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
                }
            tex.Apply();
            var m = new Material(SteamVent.SteamMat());
            m.SetTexture("_BaseMap", tex);
            m.mainTexture = tex;
            return m;
        }
    }
}
