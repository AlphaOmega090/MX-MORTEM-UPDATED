// MX Mortem - "make everything look good": the grand Theater, Kabob's big kitchen, the gift shop in the lobby,
// gold statues made from the real MX models, storage racks, the Hook Yard control booth, and the stage lights the
// Theater generator powers.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace MXMortem
{
    public static class Grand
    {
        static Material gold, velvet, velvetDk, wood, woodDk, steel, chrome, white, black, cream, marble, red, teal, purple, tileM;
        public static readonly List<Light> stageLights = new List<Light>();
        public static readonly List<Renderer> stageBulbs = new List<Renderer>();
        static bool built;
        public const float SEAT_TURN = 0f, CURTAIN_TURN = 0f, BOX_TURN = 180f, GEN_TURN = 180f;   // which way the downloaded models were facing

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { stageLights.Clear(); stageBulbs.Clear(); gold = null; statueGraphs.Clear(); }

        static void Mats()
        {
            if (gold != null) return;
            gold = MX.Mat(new Color(0.95f, 0.72f, 0.25f), 0.75f, 0.12f, 0.75f);
            velvet = MX.Mat(new Color(0.55f, 0.03f, 0.08f), 0.25f);
            velvetDk = MX.Mat(new Color(0.32f, 0.02f, 0.05f), 0.2f);
            wood = MX.Mat(new Color(0.45f, 0.26f, 0.13f), 0.55f);
            woodDk = MX.Mat(new Color(0.22f, 0.12f, 0.07f), 0.5f);
            steel = MX.Mat(new Color(0.62f, 0.64f, 0.67f), 0.75f, 0f, 0.85f);
            chrome = MX.Mat(new Color(0.8f, 0.82f, 0.85f), 0.9f, 0f, 1f);
            white = MX.Mat(new Color(0.93f, 0.93f, 0.9f), 0.5f);
            black = MX.Mat(new Color(0.05f, 0.05f, 0.06f), 0.4f);
            cream = MX.Mat(new Color(0.95f, 0.9f, 0.78f), 0.4f);
            marble = MX.Mat(new Color(0.88f, 0.86f, 0.84f), 0.85f);
            red = MX.Mat(new Color(0.75f, 0.1f, 0.12f), 0.45f);
            teal = MX.Mat(new Color(0.05f, 0.5f, 0.55f), 0.45f);
            purple = MX.Mat(new Color(0.45f, 0.05f, 0.65f), 0.45f);
        }

        static GameObject Box(Transform p, Vector3 pos, Vector3 size, Material m) { return MX.Prim(PrimitiveType.Cube, p, pos, size, m); }
        static GameObject Cyl(Transform p, Vector3 pos, Vector3 size, Material m) { return MX.Prim(PrimitiveType.Cylinder, p, pos, size, m); }
        static GameObject Ball(Transform p, Vector3 pos, Vector3 size, Material m) { return MX.Prim(PrimitiveType.Sphere, p, pos, size, m); }

        // ================================================================ downloaded models (Resources/Props/<kind>.fbx + <kind>_tex.png)
        public static bool Has(string kind) { return Resources.Load<GameObject>("Props/" + kind) != null; }
        // fits the model into a box of the given size (local to parent), feet on the bottom of the box
        public static Transform FitBox(string kind, Transform parent, Vector3 localCenter, Quaternion localRot, Vector3 size, bool uniform)
        {
            var prefab = Resources.Load<GameObject>("Props/" + kind);
            if (prefab == null) return null;
            var holder = new GameObject("model_" + kind).transform;
            holder.SetParent(parent, false);
            holder.localPosition = localCenter; holder.localRotation = localRot;
            var inst = Object.Instantiate(prefab, holder, false);
            inst.transform.localPosition = Vector3.zero;
            inst.transform.localRotation = prefab.transform.localRotation;
            foreach (var c in inst.GetComponentsInChildren<Collider>()) Object.Destroy(c);
            PropFit.Materials(inst, kind);
            var b = PropFit.Measure(inst, holder);
            if (b.size.sqrMagnitude < 1e-8f) return holder;
            Vector3 k = new Vector3(size.x / Mathf.Max(0.001f, b.size.x), size.y / Mathf.Max(0.001f, b.size.y), size.z / Mathf.Max(0.001f, b.size.z));
            if (uniform) { float u = Mathf.Min(k.y, Mathf.Min(k.x, k.z)); k = Vector3.one * u; }
            // scale in the holder's space: wrap the instance so non-uniform scaling follows the holder axes
            var wrap = new GameObject("fit").transform; wrap.SetParent(holder, false);
            inst.transform.SetParent(wrap, true);
            wrap.localScale = k;
            b = PropFit.Measure(inst, holder);
            wrap.localPosition -= new Vector3(b.center.x, b.min.y, b.center.z);
            return holder;
        }

        // ================================================================ props (called from Level.BuildProp)
        public static bool Prop(string k, Transform p, Vector2Int t, string statueKind)
        {
            Mats();
            float s = MX.S;
            switch (k)
            {
                case "none": return true;   // part of a bigger piece next to it
                case "seat":   // two plush theater chairs, facing the stage in the east
                    p.localRotation = Quaternion.Euler(0, 90f, 0);
                    if (Has("seat"))
                    {
                        foreach (float sx in new[] { -0.5f, 0.5f })
                            FitBox("seat", p, new Vector3(sx, 0, 0), Quaternion.Euler(0, SEAT_TURN, 0), new Vector3(0.95f, 1.15f, 0.95f), true);
                        return true;
                    }
                    foreach (float sx in new[] { -0.48f, 0.48f })
                    {
                        Box(p, new Vector3(sx, 0.42f, 0.05f), new Vector3(0.82f, 0.16f, 0.72f), velvet);
                        Box(p, new Vector3(sx, 0.85f, -0.36f), new Vector3(0.82f, 0.9f, 0.14f), velvet);
                        Box(p, new Vector3(sx, 1.31f, -0.36f), new Vector3(0.84f, 0.05f, 0.16f), gold);
                        Box(p, new Vector3(sx, 0.2f, -0.05f), new Vector3(0.7f, 0.4f, 0.5f), woodDk);
                    }
                    foreach (float ax in new[] { -0.95f, 0f, 0.95f })
                        Box(p, new Vector3(ax, 0.62f, -0.05f), new Vector3(0.1f, 0.12f, 0.75f), woodDk);
                    return true;
                case "statue":
                    Statue(p, t, statueKind);
                    return true;
                case "plushpile":
                    {
                        var rnd = new System.Random(t.x * 131 + t.y * 17);
                        string[] kinds = { "omega", "aagar", "kabob", "snicker", "teacher", "pup", "x", "echo" };
                        for (int i = 0; i < 5; i++)
                        {
                            var pl = new GameObject("plush").transform;
                            pl.SetParent(p, false);
                            pl.localPosition = new Vector3((float)rnd.NextDouble() * 1.2f - 0.6f, 0f, (float)rnd.NextDouble() * 1.2f - 0.6f);
                            pl.localRotation = Quaternion.Euler(0, (float)rnd.NextDouble() * 360f, i % 3 == 0 ? 70f : 0f);
                            Plush(pl, MXData.KindColor(kinds[rnd.Next(kinds.Length)]), 0.35f + (float)rnd.NextDouble() * 0.2f);
                        }
                        // a toy block or ball among the plushies
                        Box(p, new Vector3(0.5f, 0.12f, -0.5f), Vector3.one * 0.24f, MX.Mat(new Color(0.95f, 0.75f, 0.1f), 0.5f));
                        Ball(p, new Vector3(-0.55f, 0.15f, 0.45f), Vector3.one * 0.3f, MX.Mat(new Color(0.2f, 0.5f, 0.95f), 0.7f));
                    }
                    return true;
                case "gifttable":
                    {
                        Cyl(p, new Vector3(0, 0.45f, 0), new Vector3(1.6f, 0.45f, 1.6f), white);
                        Cyl(p, new Vector3(0, 0.91f, 0), new Vector3(1.7f, 0.02f, 1.7f), gold);
                        var rnd = new System.Random(t.x * 7 + t.y * 3);
                        for (int i = 0; i < 6; i++)
                        {
                            float a = i / 6f * Mathf.PI * 2f;
                            var pl = new GameObject("plush").transform; pl.SetParent(p, false);
                            pl.localPosition = new Vector3(Mathf.Cos(a) * 0.5f, 0.93f, Mathf.Sin(a) * 0.5f);
                            pl.localRotation = Quaternion.Euler(0, -a * Mathf.Rad2Deg - 90f, 0);
                            Plush(pl, Color.HSVToRGB((float)rnd.NextDouble(), 0.55f, 0.9f), 0.3f);
                        }
                        var big = new GameObject("plush").transform; big.SetParent(p, false); big.localPosition = new Vector3(0, 0.93f, 0);
                        Plush(big, new Color(0.42f, 0.0f, 0.62f), 0.6f);
                        MX.Text(p, new Vector3(0, 0.5f, -0.82f), "$19.93", new Color(0.9f, 0.1f, 0.1f), 0.02f, 64);
                    }
                    return true;
                case "giftcounter":
                    p.localRotation = Quaternion.Euler(0, 90f, 0);
                    Box(p, new Vector3(0, 0.55f, 0), new Vector3(s, 1.1f, 0.9f), purple);
                    Box(p, new Vector3(0, 1.12f, 0), new Vector3(s + 0.04f, 0.06f, 1.0f), gold);
                    Box(p, new Vector3(0, 0.55f, -0.46f), new Vector3(s * 0.9f, 0.7f, 0.02f), teal);
                    if ((t.y & 1) == 0)
                    {
                        Box(p, new Vector3(0.3f, 1.3f, 0.1f), new Vector3(0.45f, 0.3f, 0.4f), MX.Mat(new Color(0.2f, 0.2f, 0.22f), 0.6f));
                        Box(p, new Vector3(0.3f, 1.52f, 0.2f), new Vector3(0.36f, 0.2f, 0.04f), MX.Mat(new Color(0.2f, 0.9f, 0.5f), 0.9f, 1.2f));
                    }
                    else MX.Text(p, new Vector3(0, 0.6f, -0.48f), "GIFTS", new Color(1f, 0.85f, 0.3f), 0.04f, 64);
                    return true;
                case "island":   // stainless prep table with a lower shelf and hanging pots above
                    Box(p, new Vector3(0, 0.95f, 0), new Vector3(s, 0.06f, 1.5f), chrome);
                    Box(p, new Vector3(0, 0.3f, 0), new Vector3(s * 0.95f, 0.04f, 1.4f), steel);
                    foreach (float lx in new[] { -0.9f, 0.9f }) foreach (float lz in new[] { -0.65f, 0.65f })
                            Box(p, new Vector3(lx, 0.47f, lz), new Vector3(0.06f, 0.95f, 0.06f), steel);
                    if ((t.x & 1) == 0) { Cyl(p, new Vector3(-0.3f, 1.1f, 0.2f), new Vector3(0.5f, 0.15f, 0.5f), steel); Box(p, new Vector3(0.4f, 1.0f, -0.2f), new Vector3(0.6f, 0.04f, 0.4f), wood); }
                    else { Ball(p, new Vector3(0.2f, 1.06f, 0f), new Vector3(0.3f, 0.12f, 0.3f), MX.Mat(new Color(0.9f, 0.6f, 0.2f), 0.4f)); Box(p, new Vector3(-0.4f, 1.0f, 0.1f), new Vector3(0.12f, 0.04f, 0.5f), chrome); }
                    // pot rack above
                    Box(p, new Vector3(0, 3.2f, 0), new Vector3(s * 0.9f, 0.05f, 0.05f), black);
                    Box(p, new Vector3(0, 4.2f, 0), new Vector3(0.03f, 2f, 0.03f), black);
                    for (int i = 0; i < 3; i++)
                    {
                        float hx = -0.6f + i * 0.6f;
                        Box(p, new Vector3(hx, 3.0f, 0), new Vector3(0.02f, 0.4f, 0.02f), black);
                        Cyl(p, new Vector3(hx, 2.75f, 0), new Vector3(0.38f, 0.08f, 0.38f), i == 1 ? MX.Mat(new Color(0.7f, 0.35f, 0.15f), 0.8f, 0f, 0.8f) : steel);
                    }
                    return true;
                case "sink":
                    p.localRotation = Level.I.FaceOpen(t);
                    Box(p, new Vector3(0, 0.45f, 0), new Vector3(s * 0.98f, 0.9f, 1.1f), steel);
                    Box(p, new Vector3(0, 0.88f, 0), new Vector3(s * 0.7f, 0.08f, 0.7f), black);
                    Cyl(p, new Vector3(0, 1.15f, 0.42f), new Vector3(0.05f, 0.25f, 0.05f), chrome);
                    Box(p, new Vector3(0, 1.38f, 0.3f), new Vector3(0.05f, 0.05f, 0.28f), chrome);
                    Box(p, new Vector3(0, 1.6f, 0.58f), new Vector3(s, 1.4f, 0.04f), white);   // tiled splashback
                    return true;
                case "spit":   // Kabob's giant rotisserie: two vertical kebab spits glowing in front of the burners
                    p.localRotation = Level.I.FaceOpen(t);
                    Box(p, new Vector3(0, 1.2f, 0.45f), new Vector3(s, 2.4f, 0.4f), steel);
                    Box(p, new Vector3(0, 1.2f, 0.24f), new Vector3(s * 0.8f, 1.8f, 0.02f), MX.Mat(new Color(1f, 0.35f, 0.08f), 0.4f, 2.2f));
                    Box(p, new Vector3(0, 0.3f, 0), new Vector3(s, 0.6f, 1.2f), steel);
                    Cyl(p, new Vector3(0, 1.3f, -0.05f), new Vector3(0.05f, 1.0f, 0.05f), chrome);
                    for (int i = 0; i < 6; i++)
                        Cyl(p, new Vector3(0, 0.75f + i * 0.2f, -0.05f), new Vector3(0.62f - Mathf.Abs(i - 2.5f) * 0.06f, 0.1f, 0.62f - Mathf.Abs(i - 2.5f) * 0.06f), MX.Mat(new Color(0.5f, 0.25f, 0.1f), 0.6f));
                    {
                        var l = new GameObject("spit_glow").AddComponent<Light>();
                        l.transform.SetParent(p, false); l.transform.localPosition = new Vector3(0, 1.3f, -0.6f);
                        l.type = LightType.Point; l.range = 6f; l.intensity = 2.2f; l.color = new Color(1f, 0.55f, 0.25f); l.shadows = LightShadows.None;
                    }
                    return true;
                case "rack":   // dish rack / bakery rack
                    p.localRotation = Level.I.FaceOpen(t);
                    foreach (float lx in new[] { -0.85f, 0.85f }) foreach (float lz in new[] { -0.4f, 0.4f })
                            Box(p, new Vector3(lx, 1.1f, lz), new Vector3(0.05f, 2.2f, 0.05f), chrome);
                    for (int i = 0; i < 5; i++)
                    {
                        Box(p, new Vector3(0, 0.3f + i * 0.45f, 0), new Vector3(1.75f, 0.03f, 0.85f), chrome);
                        for (int j = 0; j < 4; j++)
                            Cyl(p, new Vector3(-0.6f + j * 0.4f, 0.36f + i * 0.45f, 0), new Vector3(0.34f, 0.04f, 0.34f), i % 2 == 0 ? white : MX.Mat(new Color(0.2f, 0.45f, 0.75f), 0.6f));
                    }
                    return true;
                case "kebabsign":   // a big hanging menu tower in the middle of the kitchen
                    Box(p, new Vector3(0, 0.6f, 0), new Vector3(1.2f, 1.2f, 1.2f), red);
                    Box(p, new Vector3(0, 1.22f, 0), new Vector3(1.3f, 0.06f, 1.3f), gold);
                    for (int i = 0; i < 4; i++)
                    {
                        var f = new GameObject("face").transform; f.SetParent(p, false); f.localRotation = Quaternion.Euler(0, i * 90f, 0);
                        MX.Text(f, new Vector3(0, 0.7f, -0.62f), "KABOB'S\nGRILL", new Color(1f, 0.85f, 0.3f), 0.03f, 64);
                    }
                    Cyl(p, new Vector3(0, 2.2f, 0), new Vector3(0.2f, 1f, 0.2f), steel);
                    Ball(p, new Vector3(0, 3.3f, 0), Vector3.one * 0.6f, MX.Mat(new Color(1f, 0.8f, 0.3f), 0.5f, 2f));
                    return true;
                case "palletrack":   // tall orange-and-blue warehouse racking full of boxes
                    {
                        var org = MX.Mat(new Color(0.95f, 0.45f, 0.08f), 0.5f);
                        var blu = MX.Mat(new Color(0.1f, 0.25f, 0.6f), 0.5f);
                        var card = MX.Mat(new Color(0.65f, 0.48f, 0.28f), 0.2f);
                        var pal = MX.Mat(new Color(0.55f, 0.42f, 0.25f), 0.2f);
                        foreach (float lx in new[] { -0.95f, 0.95f }) foreach (float lz in new[] { -0.55f, 0.55f })
                                Box(p, new Vector3(lx, 2.1f, lz), new Vector3(0.09f, 4.2f, 0.09f), blu);
                        var rnd = new System.Random(t.x * 31 + t.y * 7);
                        for (int lvl = 0; lvl < 3; lvl++)
                        {
                            float y = 0.1f + lvl * 1.4f;
                            foreach (float lz in new[] { -0.55f, 0.55f }) Box(p, new Vector3(0, y + 0.1f, lz), new Vector3(1.95f, 0.12f, 0.08f), org);
                            Box(p, new Vector3(0, y + 0.2f, 0), new Vector3(1.8f, 0.1f, 1.05f), pal);
                            int n = 1 + rnd.Next(3);
                            for (int i = 0; i < n; i++)
                            {
                                float bw = 0.45f + (float)rnd.NextDouble() * 0.3f, bh = 0.4f + (float)rnd.NextDouble() * 0.5f;
                                Box(p, new Vector3(-0.6f + i * 0.6f, y + 0.25f + bh * 0.5f, ((float)rnd.NextDouble() - 0.5f) * 0.3f), new Vector3(bw, bh, 0.8f), rnd.NextDouble() < 0.2 ? MX.Mat(new Color(0.85f, 0.85f, 0.82f), 0.3f) : card);
                            }
                        }
                    }
                    return true;
                case "forklift":
                    {
                        p.localRotation = Quaternion.Euler(0, 200f, 0);
                        var yel = MX.Mat(new Color(0.95f, 0.75f, 0.1f), 0.5f);
                        Box(p, new Vector3(0, 0.55f, 0.2f), new Vector3(1.1f, 0.7f, 1.6f), yel);
                        Box(p, new Vector3(0, 1.0f, 0.55f), new Vector3(1.0f, 0.3f, 0.7f), black);
                        foreach (float lx in new[] { -0.5f, 0.5f }) foreach (float lz in new[] { -0.1f, 0.7f })
                                Box(p, new Vector3(lx, 1.6f, lz), new Vector3(0.06f, 1.6f, 0.06f), black);
                        Box(p, new Vector3(0, 2.4f, 0.3f), new Vector3(1.1f, 0.06f, 0.9f), black);
                        foreach (float lx in new[] { -0.35f, 0.35f }) Box(p, new Vector3(lx, 1.5f, -0.65f), new Vector3(0.08f, 2.6f, 0.08f), steel);
                        foreach (float lx in new[] { -0.3f, 0.3f }) Box(p, new Vector3(lx, 0.15f, -1.05f), new Vector3(0.12f, 0.06f, 0.9f), steel);
                        foreach (float lx in new[] { -0.58f, 0.58f }) foreach (float lz in new[] { -0.35f, 0.8f })
                                Cyl(p, new Vector3(lx, 0.28f, lz), new Vector3(0.5f, 0.1f, 0.5f), black).transform.localRotation = Quaternion.Euler(0, 0, 90);
                    }
                    return true;
                case "booth":   // the Hook Yard control booth: a little glass cabin with a console and a warning beacon
                    {
                        var yel = MX.Mat(new Color(0.95f, 0.75f, 0.1f), 0.5f);
                        var glass = MX.Mat(new Color(0.4f, 0.6f, 0.7f, 0.35f), 0.95f);
                        Box(p, new Vector3(0, 0.6f, 0), new Vector3(1.9f, 1.2f, 1.9f), MX.Mat(new Color(0.3f, 0.32f, 0.36f), 0.5f, 0f, 0.6f));
                        Box(p, new Vector3(0, 1.8f, 0), new Vector3(1.8f, 1.2f, 1.8f), glass);
                        Box(p, new Vector3(0, 2.45f, 0), new Vector3(2.1f, 0.1f, 2.1f), yel);
                        Cyl(p, new Vector3(0, 2.65f, 0), new Vector3(0.3f, 0.15f, 0.3f), MX.Mat(new Color(1f, 0.5f, 0.05f), 0.5f, 3f));
                        MX.Text(p, new Vector3(0, 0.75f, -0.97f), "YARD\nCONTROL", Color.black, 0.03f, 64);
                    }
                    return true;
            }
            return false;
        }

        public static void PlushPublic(Transform p, Color c, float size) { Mats(); Plush(p, c, size); }
        // a little stuffed MX: body, head, ears, two button eyes
        static void Plush(Transform p, Color c, float size)
        {
            var m = MX.Mat(c, 0.1f);
            var dk = MX.Mat(c * 0.6f, 0.1f);
            Ball(p, new Vector3(0, size * 0.35f, 0), new Vector3(size * 0.7f, size * 0.7f, size * 0.6f), m);
            Ball(p, new Vector3(0, size * 0.85f, 0), Vector3.one * size * 0.6f, m);
            foreach (float sx in new[] { -1f, 1f })
            {
                Ball(p, new Vector3(sx * size * 0.22f, size * 1.12f, 0), Vector3.one * size * 0.2f, dk);
                Ball(p, new Vector3(sx * size * 0.11f, size * 0.9f, -size * 0.27f), Vector3.one * size * 0.09f, black);
                Ball(p, new Vector3(sx * size * 0.32f, size * 0.4f, -size * 0.05f), new Vector3(size * 0.18f, size * 0.32f, size * 0.18f), m);
            }
        }

        // ================================================================ gold statues made from the real MX models
        // The Hall of MX is a theme-park hall, so no two exhibits are staged the same way. Each
        // MX gets its own plinth (round drum, stepped marble, plain block, slim column), its own
        // quarter turn and lean, and one small gold motif at its feet: a balloon, a stack of
        // daycare blocks, a ball. The heights step up to Omega 090, who stands tallest on the
        // round drum; Omega 030 is smaller than him, the way the show floor shows them.
        struct Stage
        {
            public float yaw, lean, height, baseH, baseW, dx, dz;
            public int plinth;   // 0 marble block, 1 round drum, 2 stepped marble, 3 slim column
            public int motif;    // 0 none, 1 balloon, 2 toy blocks, 3 ball
        }

        static Stage StageOf(string kind)
        {
            switch (kind)
            {
                // the first MX: tallest exhibit in the hall, dead centre, round drum
                case "omega":    return new Stage { height = 4.35f, baseH = 1.25f, baseW = 3.0f, plinth = 1 };
                // Omega 030 is smaller than 090 and looks back over her shoulder toward the door
                case "teacher":  return new Stage { yaw = 26f, lean = -1.5f, height = 3.3f, baseH = 1.0f, baseW = 1.6f, plinth = 2, motif = 2, dx = 0.12f, dz = -0.1f };
                case "snicker":  return new Stage { yaw = -22f, lean = 1.2f, height = 3.5f, baseH = 1.2f, baseW = 1.4f, plinth = 1, motif = 1 };
                case "exceller": return new Stage { yaw = 16f, lean = 1.2f, height = 3.15f, baseH = 0.8f, baseW = 1.5f, plinth = 3, motif = 3, dx = -0.14f };
                case "kabob":    return new Stage { yaw = -28f, lean = 1.0f, height = 3.6f, baseH = 1.0f, baseW = 1.7f, plinth = 0, motif = 2, dz = 0.12f };
                case "aagar":    return new Stage { yaw = 20f, lean = -1.8f, height = 2.9f, baseH = 0.7f, baseW = 1.55f, plinth = 2, motif = 1 };
                case "hush":     return new Stage { yaw = -14f, lean = 0f, height = 3.2f, baseH = 1.05f, baseW = 1.35f, plinth = 3, motif = 3 };
                case "tick":     return new Stage { yaw = 30f, lean = 1.8f, height = 2.75f, baseH = 0.6f, baseW = 1.3f, plinth = 0, motif = 2, dx = 0.16f };
                case "pup":      return new Stage { yaw = -34f, lean = 0f, height = 2.1f, baseH = 0.55f, baseW = 1.2f, plinth = 1, motif = 3, dz = -0.12f };
                default:         return new Stage { height = 3.2f, baseH = 0.9f, baseW = 1.5f, plinth = 0, motif = 1 };
            }
        }

        public static void Statue(Transform p, Vector2Int t, string kind)
        {
            Mats();
            bool omega = kind == "omega";
            var lv = Level.I;
            var s = StageOf(kind);
            // Omega's statue stands in the middle of a 2x2 block; the others face into the hall,
            // each turned and nudged a little differently so the gallery is not a row of copies
            if (omega) { p.position += new Vector3(MX.S * 0.5f, 0, -MX.S * 0.5f); p.rotation = Quaternion.Euler(0, 180f, 0); }
            else p.rotation = lv.FaceOpen(t) * Quaternion.Euler(0, s.yaw, 0);
            if (s.dx != 0f || s.dz != 0f) p.position += p.rotation * new Vector3(s.dx, 0f, s.dz);
            float top = Plinth(p, s);
            Plaque(p, s, omega, kind);
            Motif(p, s, top);
            if (kind == "") return;
            var holder = new GameObject("statue_" + kind).transform;
            holder.SetParent(p, false);
            holder.localPosition = new Vector3(0, top, 0);
            holder.localRotation = Quaternion.Euler(s.lean, 0f, 0f);
            // The exhibits are the real MX characters. GoldModel bakes the posed rig into
            // static meshes, so the silhouette is the authored model with none of the
            // skinned-mesh stretching; the blocky project mesh is only a last resort.
            if (!GoldModel(holder, kind, s.height, omega))
            {
                Debug.LogWarning("STATUE " + kind + " fell back to the project mesh (see the warning above)");
                MXModel.Build(kind, holder, 0.75f, gold);   // fallback: the old blocky statue
            }
            // a warm spotlight hung at the exhibit's own height
            var sl = new GameObject("statue_spot").AddComponent<Light>();
            sl.transform.SetParent(p, false);
            sl.transform.localPosition = new Vector3(0, top + s.height * 1.1f + 1.4f, s.baseW * 0.5f + 1.8f);
            sl.transform.LookAt(p.position + Vector3.up * (top + s.height * 0.55f));
            sl.type = LightType.Spot; sl.spotAngle = omega ? 46f : 36f; sl.range = omega ? 14f : 10f; sl.intensity = omega ? 9f : 5f;
            sl.color = new Color(1f, 0.88f, 0.65f); sl.shadows = LightShadows.None;
        }

        // Each exhibit stands on its own kind of plinth, all of them gold trimmed. Returns the
        // height of the surface the statue stands on.
        static float Plinth(Transform p, Stage s)
        {
            // dark stone footing under every plinth, flush with the hall floor
            Box(p, new Vector3(0, 0.1f, 0), new Vector3(s.baseW + 0.3f, 0.2f, s.baseW + 0.3f), MX.Mat(new Color(0.15f, 0.13f, 0.16f), 0.6f));
            float y0 = 0.2f, h = Mathf.Max(0.2f, s.baseH - y0);
            switch (s.plinth)
            {
                case 1:   // round drum with gold rims, for the show pieces
                    Cyl(p, new Vector3(0, y0 + h * 0.5f, 0), new Vector3(s.baseW, h * 0.5f, s.baseW), marble);
                    Cyl(p, new Vector3(0, s.baseH, 0), new Vector3(s.baseW + 0.14f, 0.03f, s.baseW + 0.14f), gold);
                    Cyl(p, new Vector3(0, y0 + 0.06f, 0), new Vector3(s.baseW + 0.16f, 0.05f, s.baseW + 0.16f), gold);
                    break;
                case 2:   // a wide step, then the narrower block the statue stands on
                    {
                        float lowH = h * 0.4f, upW = s.baseW * 0.86f;
                        Box(p, new Vector3(0, y0 + lowH * 0.5f, 0), new Vector3(s.baseW + 0.3f, lowH, s.baseW + 0.3f), marble);
                        Box(p, new Vector3(0, y0 + lowH + (h - lowH) * 0.5f, 0), new Vector3(upW, h - lowH, upW), marble);
                        Box(p, new Vector3(0, s.baseH + 0.03f, 0), new Vector3(upW + 0.1f, 0.06f, upW + 0.1f), gold);
                        Box(p, new Vector3(0, y0 + lowH + 0.03f, 0), new Vector3(s.baseW + 0.32f, 0.06f, s.baseW + 0.32f), gold);
                    }
                    break;
                case 3:   // slim column with a square cap, for the smaller exhibits
                    {
                        float shaft = s.baseW * 0.52f;
                        Cyl(p, new Vector3(0, y0 + (h - 0.14f) * 0.5f, 0), new Vector3(shaft, (h - 0.14f) * 0.5f, shaft), marble);
                        Box(p, new Vector3(0, s.baseH - 0.07f, 0), new Vector3(s.baseW, 0.14f, s.baseW), marble);
                        Box(p, new Vector3(0, s.baseH + 0.02f, 0), new Vector3(s.baseW + 0.08f, 0.04f, s.baseW + 0.08f), gold);
                    }
                    break;
                default:  // the plain marble block the gallery always had
                    Box(p, new Vector3(0, y0 + h * 0.5f, 0), new Vector3(s.baseW, h, s.baseW), marble);
                    Box(p, new Vector3(0, s.baseH + 0.03f, 0), new Vector3(s.baseW + 0.1f, 0.06f, s.baseW + 0.1f), gold);
                    Box(p, new Vector3(0, y0 + 0.03f, 0), new Vector3(s.baseW + 0.08f, 0.06f, s.baseW + 0.08f), gold);
                    break;
            }
            return s.baseH + 0.06f;
        }

        // The name plate. On a flat plinth it sits on the front face; a round drum or a slim
        // column has no flat face to mount it on, so those exhibits get a small gold sign on a
        // post in front of them instead.
        static void Plaque(Transform p, Stage s, bool omega, string kind)
        {
            float w = Mathf.Clamp(s.baseW * 0.66f, 0.8f, 1.15f);
            var plate = new GameObject("plaque").transform;
            plate.SetParent(p, false);
            if (s.plinth == 1 || s.plinth == 3)
            {
                float zf = s.baseW * 0.5f + 0.34f;
                Cyl(p, new Vector3(0, 0.17f, zf), new Vector3(0.08f, 0.17f, 0.08f), gold);
                plate.localPosition = new Vector3(0, 0.5f, zf);
            }
            else plate.localPosition = new Vector3(0, s.baseH * (s.plinth == 2 ? 0.66f : 0.56f), (s.plinth == 2 ? s.baseW * 0.43f : s.baseW * 0.5f) + 0.012f);
            plate.localRotation = Quaternion.Euler(0, 180f, 0);
            Box(plate, Vector3.zero, new Vector3(w, 0.3f, 0.02f), gold);
            var ptxt = MX.Text(plate, new Vector3(0, 0, -0.02f), omega ? "MX 090  -  THE FIRST" : MXData.Name(kind).ToUpper(), new Color(0.15f, 0.08f, 0.02f), omega ? 0.018f : 0.016f, 64);
            // shrink the words until they fit inside the gold plate
            var tr = ptxt.GetComponent<Renderer>();
            for (int i = 0; i < 12 && tr != null && Mathf.Max(tr.bounds.size.x, tr.bounds.size.z) > w * 0.86f; i++) ptxt.characterSize *= 0.88f;
        }

        // One small gold theme-park prop beside each exhibit's feet: a balloon on a string, a
        // stack of toy blocks from the daycare, or a ball. A few pieces only, so the hall still
        // reads as a memorial rather than a toy shop.
        static void Motif(Transform p, Stage s, float top)
        {
            if (s.motif == 0) return;
            var at = new Vector3(s.baseW * 0.32f, 0f, s.baseW * 0.2f);
            switch (s.motif)
            {
                case 1:   // a gold balloon on a thin string
                    Cyl(p, at + Vector3.up * (top + 0.55f), new Vector3(0.02f, 0.55f, 0.02f), MX.Mat(new Color(0.95f, 0.92f, 0.85f), 0.4f));
                    Ball(p, at + Vector3.up * (top + 1.24f) + new Vector3(0.06f, 0f, 0.04f), new Vector3(0.32f, 0.4f, 0.32f), gold);
                    break;
                case 2:   // two daycare blocks, one stacked on the other
                    Box(p, at + Vector3.up * (top + 0.11f), Vector3.one * 0.22f, gold).transform.localRotation = Quaternion.Euler(0, 12f, 0);
                    Box(p, at + Vector3.up * (top + 0.33f) + new Vector3(0.05f, 0f, 0.03f), Vector3.one * 0.2f, gold).transform.localRotation = Quaternion.Euler(0, -22f, 0);
                    break;
                default:  // a gold ball
                    Ball(p, at + Vector3.up * (top + 0.16f), Vector3.one * 0.32f, gold);
                    break;
            }
        }

        // ---------------------------------------------------------------- posing the exhibits
        // The FINAL MX art is authored in a T-pose, which reads as a scarecrow when a row of
        // statues faces the visitors. A statue is baked static art with no bones, so its pose is
        // bent into a copy of the mesh: everything beyond the shoulder joint is turned about that
        // joint with a soft seam, leaving the hands and props attached. Each MX gets its own arm
        // angles, so one waves at the door, the next keeps its arms down, and Omega 090 stands
        // with a fist raised as the first of them.
        struct Arms { public float left, right; }   // degrees, positive lifts the arm
        static Arms ArmsOf(string kind)
        {
            switch (kind)
            {
                case "omega":    return new Arms { left = -26f, right = 22f };    // the first MX, chest out, arms a little open
                case "teacher":  return new Arms { left = -58f, right = -36f };   // hands down, the strict one
                case "snicker":  return new Arms { left = -54f, right = 26f };    // waving at the door
                case "exceller": return new Arms { left = -40f, right = -40f };   // a gentle spread
                default:         return new Arms { left = -48f, right = -48f };
            }
        }

        static float Axis(Vector3 v, int i) { return i == 0 ? v.x : i == 1 ? v.y : v.z; }
        static Vector3 Swap(Vector3 v, int i, float a) { if (i == 0) v.x = a; else if (i == 1) v.y = a; else v.z = a; return v; }

        static void BendArms(GameObject inst, string kind)
        {
            var pose = ArmsOf(kind);
            if (Mathf.Approximately(pose.left, 0f) && Mathf.Approximately(pose.right, 0f)) return;
            foreach (var mf in inst.GetComponentsInChildren<MeshFilter>(true))
            {
                var src = mf.sharedMesh;
                if (src == null || !src.isReadable) continue;
                var v = src.vertices;
                var n = src.normals;
                if (v.Length == 0) continue;
                // The FINAL art is authored Z-up with the feet at one end of the tallest axis, so
                // the bend works along the mesh's own axes rather than assuming Unity's Y-up.
                Vector3 size = src.bounds.size;
                int aUp = size.x >= size.y && size.x >= size.z ? 0 : (size.y >= size.z ? 1 : 2);
                int aSide = aUp == 0 ? (size.y >= size.z ? 1 : 2) : (aUp == 1 ? (size.x >= size.z ? 0 : 2) : (size.x >= size.y ? 0 : 1));
                float loUp = float.MaxValue, hiUp = float.MinValue, reach = 0f;
                foreach (var q in v)
                {
                    float u = Axis(q, aUp);
                    loUp = Mathf.Min(loUp, u); hiUp = Mathf.Max(hiUp, u);
                    reach = Mathf.Max(reach, Mathf.Abs(Axis(q, aSide)));
                }
                float height = hiUp - loUp;
                if (height < 0.05f || reach < height * 0.22f) continue;   // not arms-out art
                // the arms reach out at shoulder height: the widest vertex is the hand, and it
                // says which end of the tall axis the head is on
                float handUp = 0f, widest = 0f;
                foreach (var q in v) { float x = Mathf.Abs(Axis(q, aSide)); if (x > widest) { widest = x; handUp = Axis(q, aUp); } }
                bool upPositive = (handUp - loUp) / height > 0.5f;
                // Only the arm band is bent: the feet and hips are wider than the torso and used to
                // be caught by a plain sideways test, which dragged them into flat gold slabs.
                float shoulder = reach * 0.4f, seam = Mathf.Max(0.01f, reach * 0.2f), band = height * 0.3f;
                var copy = Object.Instantiate(src);
                copy.name = src.name + "_posed";
                for (int i = 0; i < v.Length; i++)
                {
                    var q = v[i];
                    float ax = Mathf.Abs(Axis(q, aSide));
                    if (ax <= shoulder || Mathf.Abs(Axis(q, aUp) - handUp) > band) continue;
                    float w = Mathf.Clamp01((ax - shoulder) / seam);
                    w = w * w * (3f - 2f * w);                           // soft seam so the shoulder does not crease
                    bool right = Axis(q, aSide) >= 0f;
                    float rad = (right ? pose.right : -pose.left) * w * Mathf.Deg2Rad;
                    float cs = Mathf.Cos(rad), sn = Mathf.Sin(rad);
                    float x = Axis(q, aSide) - (right ? shoulder : -shoulder);
                    float y = upPositive ? Axis(q, aUp) - handUp : handUp - Axis(q, aUp);
                    q = Swap(q, aSide, x * cs - y * sn + (right ? shoulder : -shoulder));
                    float y2 = x * sn + y * cs;
                    q = Swap(q, aUp, upPositive ? handUp + y2 : handUp - y2);
                    v[i] = q;
                    if (n != null && n.Length == v.Length)
                    {
                        float nx = Axis(n[i], aSide), ny = upPositive ? Axis(n[i], aUp) : -Axis(n[i], aUp);
                        float rx = nx * cs - ny * sn, ry = nx * sn + ny * cs;
                        n[i] = Swap(Swap(n[i], aSide, rx), aUp, upPositive ? ry : -ry);
                    }
                }
                copy.vertices = v;
                if (n != null && n.Length == v.Length) copy.normals = n;
                copy.RecalculateBounds();
                mf.sharedMesh = copy;
            }
        }

        public static readonly List<PlayableGraph> statueGraphs = new List<PlayableGraph>();
        public static void Cleanup() { foreach (var g in statueGraphs) if (g.IsValid()) g.Destroy(); statueGraphs.Clear(); }
        static readonly Dictionary<string, AnimationClip> poseClips = new Dictionary<string, AnimationClip>();
        static AnimationClip PoseClip(string file, string name)
        {
            string key = file + "|" + name;
            if (poseClips.TryGetValue(key, out var c) && c != null) return c;
            foreach (var cl in Resources.LoadAll<AnimationClip>("Omega/Anims/" + file))
                if (!cl.name.StartsWith("__preview__") && (name == "" || cl.name.EndsWith(name))) { poseClips[key] = cl; return cl; }
            return null;
        }
        // The FINAL_<name>_MODEL art ships as a glb (glTFast imports it). These are the
        // authored models the MXs are meant to be shown as, in Resources/FinalMXModels.
        static string FinalName(string kind)
        {
            switch (kind)
            {
                case "snicker": return "Snickee";
                case "teacher": return "Omega_030";
                case "exceller": return "Exceller";
                default: return null;
            }
        }
        // The pod exhibits show the same characters as the gallery. Snicker, teacher and
        // exceller only exist intact as their FINAL_<name>_MODEL glb; their rigged FBX is torn
        // (hundreds of metres of stray skin, which is what sliced slabs across the hall).
        public static bool FinalExhibit(Transform parent, string kind, float height)
        {
            string fin = FinalName(kind);
            if (fin == null) return false;
            var prefab = Resources.Load<GameObject>("FinalMXModels/FINAL_" + fin + "_MODEL");
            if (prefab == null) return false;
            var inst = Object.Instantiate(prefab, parent, false);
            inst.name = "final_" + kind;
            BendArms(inst, kind);   // the show floor shows the same posed characters as the gallery
            var b = OmegaRig.MeasureBounds(inst);
            if (b.size.y > 0.05f) inst.transform.localScale *= height / b.size.y;
            b = OmegaRig.MeasureBounds(inst);
            inst.transform.position += new Vector3(parent.position.x - b.center.x, parent.position.y - b.min.y, parent.position.z - b.center.z);
            return true;
        }

        // The show floor keeps the gallery's order: Omega 090 is the big exhibit, Omega 030
        // stands a head shorter than him, and the rest sit between them.
        public static float ExhibitHeight(string kind)
        {
            return kind == "omega" ? 3.7f : kind == "teacher" ? 2.95f : kind == "kabob" ? 3.45f : kind == "snicker" ? 3.3f : 3.2f;
        }
        static bool GoldModel(Transform holder, string kind, float height, bool omega)
        {
            // Snicker, teacher and exceller: their rigged FBX arrives torn (a 12 m and a 27 m
            // skin, which is what left those plinths empty), so the gallery shows the FINAL model.
            string fin = FinalName(kind);
            if (fin != null)
            {
                var final = Resources.Load<GameObject>("FinalMXModels/FINAL_" + fin + "_MODEL");
                if (final != null)
                {
                    var fx = Object.Instantiate(final, holder, false);
                    fx.name = "gold_" + kind;
                    foreach (var an in fx.GetComponentsInChildren<Animator>(true)) { an.speed = 0f; an.applyRootMotion = false; an.Update(0.05f); an.Update(0f); }
                    BendArms(fx, kind);
                    if (Place(holder, fx, height, kind))
                    {
                        Debug.LogWarning("STATUE " + kind + ": displayed from the FINAL " + fin + " model");
                        return true;
                    }
                }
                else Debug.LogWarning("STATUE " + kind + ": FINAL model missing (FinalMXModels/FINAL_" + fin + "_MODEL)");
            }
            string nm = kind == "omega" ? "Omega090" : kind == "aagar" ? "Aagar" : kind == "kabob" ? "Kabob" : kind == "teacher" ? "Omega030" : kind == "snicker" ? "Snickee"
                      : kind == "pup" ? "Pup" : kind == "secbot" ? "Secbot" : OmegaRig.SheetName(kind);
            if (nm == null) { Debug.LogWarning("STATUE " + kind + ": no rig name known"); return false; }
            string modelPath = "Omega/FinalModels/" + nm + ((kind == "pup" || kind == "secbot") ? "_Gameplay_Static" : "_Gameplay_Rigged");
            string legacyPath = "Omega/" + nm + ((kind == "pup" || kind == "secbot") ? "_Static" : "_Rigged");
            GameObject prefab;
            if (kind == "omega")
                prefab = OmegaRig.LoadHumanoidPrefab(modelPath, legacyPath, "Omega/Omega090_Rigged", "Omega/Omega090_New_Rigged");
            else if (kind == "teacher")
                prefab = OmegaRig.LoadHumanoidPrefab(modelPath, legacyPath, "Omega/Omega030_User_Final_Rigged", "Omega/Omega030_Final_Rigged", "Omega/Omega030_V3_Rigged", "Omega/Omega030_Rigged");
            else if (kind == "pup" || kind == "secbot")
                prefab = Resources.Load<GameObject>(modelPath) ?? Resources.Load<GameObject>(legacyPath) ?? Resources.Load<GameObject>("Omega/" + nm + "_Final_Rigged");
            else
                prefab = OmegaRig.LoadHumanoidPrefab(modelPath, legacyPath, "Omega/" + nm + "_Final_Rigged", "Omega/" + nm + "_Rigged");
            // Gold displays are static. If the humanoid checklist rejects an imported rig,
            // still use the authored mesh as a frozen exhibit instead of an empty plinth.
            if (prefab == null)
                prefab = Resources.Load<GameObject>(modelPath) ?? Resources.Load<GameObject>(legacyPath)
                    ?? Resources.Load<GameObject>("Omega/" + nm + "_Final_Rigged") ?? Resources.Load<GameObject>("Omega/" + nm + "_Rigged");
            if (prefab == null) { Debug.LogWarning("STATUE " + kind + ": no rigged prefab could be loaded for " + nm); return false; }
            var inst = Object.Instantiate(prefab, holder, false);
            OmegaRig.NormalizeImportedModel(inst);
            inst.name = "gold_" + kind;
            if (kind == "pup") inst.transform.localRotation = Quaternion.Euler(0, -90f, 0) * inst.transform.localRotation;
            // Apply the project-authored relaxed arms-at-sides pose to each transferred rig.
            // This avoids T-posing while keeping hands clear of torsos, badges, and dresses.
            // Imported FBXs can contain more than one Animator. Pose every humanoid
            // rig before measuring or scaling so hidden child rigs cannot keep
            // animating their skin into the long spikes seen on the gallery statues.
            var animators = inst.GetComponentsInChildren<Animator>(true);
            bool humanoid = animators.Length == 0;   // static props have no rig to pose
            foreach (var an in animators)
            {
                if (an == null) continue;
                an.applyRootMotion = false;
                if (an.isHuman && an.avatar != null) humanoid = true;
                // The skin only collapses without a state to evaluate: an Animator that is
                // merely switched off leaves these imported bones uninitialised (measured
                // (0.01, 0.02, 0.00)), which is what turned exhibits into gold slivers. Hold
                // the rig on the first frame of its idle state instead, with time stopped, so
                // the exhibit stands posed and nothing moves.
                if (an.runtimeAnimatorController != null)
                {
                    an.speed = 0f;
                    an.Play(0, 0, 0f);
                    // one small step writes the state's pose into the bones; frame zero alone
                    // leaves some imported rigs collapsed
                    an.Update(0.05f);
                    an.Update(0f);
                }
                else an.enabled = false;
            }
            // A rig that is not humanoid keeps the imported bind pose (arms straight out), so
            // freezing it would bake a T-pose exhibit. Prefer the project mesh in that case.
            if (!humanoid && inst.GetComponentInChildren<SkinnedMeshRenderer>(true) != null)
            {
                Debug.LogWarning("STATUE " + kind + ": rig has no humanoid avatar, so it cannot be posed (would bake a T-pose)");
                Object.Destroy(inst); return false;
            }
            // Freeze the posed skin into static meshes. A frozen Animator still leaves an
            // imported skin open to bind-pose stretching (the long spikes that used to tear
            // across the gallery), while a baked snapshot keeps the authored silhouette and
            // has no bones left to go wrong. Baked parts stay under the renderer's own
            // transform, so no matrix maths is involved.
            // The skinned renderer draws these rigs correctly, while snapshotted geometry
            // (BakeMesh) came out torn, so the exhibit keeps its rig frozen on frame one.
            // Take the animator out of the picture once its frame is written, so the gesture below
            // is the pose the exhibit keeps. Disabling an Animator normally writes the bind pose
            // back over the bones (the T-poses the gallery used to show), unless that is off.
            foreach (var an in inst.GetComponentsInChildren<Animator>(true))
            {
                if (an == null) continue;
                an.speed = 0f;
                an.applyRootMotion = false;
                an.writeDefaultValuesOnDisable = false;
                an.enabled = false;
            }
            OmegaRig.StatueGesture(inst, kind);
            if (Place(holder, inst, height, kind)) return true;
            return GameplayRigModel(holder, height, kind);
        }

        // Exhibits are built the way the game builds every other MX: OmegaRig.Build, with the
        // same prefab, textures, avatar and idle state. Some of the authored rigs only stand up
        // under that builder (the raw prefab arrives collapsed), so this is the path for them.
        // The unit is then handed to Place, which gilds it and freezes it on its first pose.
        static bool GameplayRigModel(Transform holder, float height, string kind)
        {
            var rig = OmegaRig.Build(holder, 1f, kind);
            if (rig == null) return false;
            Transform top = rig;
            while (top.parent != null && top.parent != holder) top = top.parent;
            if (top.parent != holder)
            {
                Debug.LogWarning("STATUE " + kind + ": gameplay rig did not attach under the exhibit");
                return false;
            }
            var behaviour = top.GetComponent<OmegaRig>();
            if (behaviour != null) behaviour.enabled = false;   // no idle ticks, no face animation
            foreach (var an in top.GetComponentsInChildren<Animator>(true))
            {
                an.speed = 0f;
                an.applyRootMotion = false;
                an.Update(0.05f);   // write a posed frame, then hold it
                an.Update(0f);
            }
            if (Place(holder, top.gameObject, height, kind))
            {
                Debug.LogWarning("STATUE " + kind + ": displayed through the gameplay rig builder");
                return true;
            }
            return false;
        }

        // Gold material, statue height, feet on the plinth. Rejects geometry that is stretched
        // or collapsed, which is how a broken rig is recognised before it reaches the gallery.
        static bool Place(Transform holder, GameObject inst, float height, string kind)
        {
            var gm = MX.Mat(new Color(0.95f, 0.72f, 0.25f), 0.78f, 0.1f, 0.7f);
            foreach (var r in inst.GetComponentsInChildren<Renderer>(true))
            {
                var ms = new Material[r.sharedMaterials.Length];
                for (int i = 0; i < ms.Length; i++) ms[i] = gm;
                r.sharedMaterials = ms;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                // The statues are frozen, but their skin still needs updating after
                // they leave the camera frustum and come back into view.
                if (r is SkinnedMeshRenderer smr) smr.updateWhenOffscreen = true;
            }
            var rs = inst.GetComponentsInChildren<Renderer>(true);
            if (rs.Length == 0) { Debug.LogWarning("STATUE " + kind + ": model contains no renderers"); Object.Destroy(inst); return false; }
            var b = OmegaRig.MeasureBounds(inst);
            if (b.size.y < 0.1f || b.size.x > b.size.y * 2.2f || b.size.z > b.size.y * 2.2f)
            {
                Debug.LogWarning("STATUE " + kind + ": geometry is stretched (" + b.size + "), rejecting it");
                Object.Destroy(inst); return false;
            }
            inst.transform.localScale *= height / Mathf.Max(0.1f, b.size.y);
            b = OmegaRig.MeasureBounds(inst);
            inst.transform.position += new Vector3(holder.position.x - b.center.x, holder.position.y - b.min.y, holder.position.z - b.center.z);
            return true;
        }

        // ================================================================ rooms
        public static void Build(Level lv)
        {
            Mats();
            stageLights.Clear(); stageBulbs.Clear();
            var root = new GameObject("Grand").transform;
            root.SetParent(lv.transform, false);
            Theater(lv, root);
            GrandUp.Theater(lv, root);
            Kitchen(lv, root);
            LobbyExtras(lv, root);
            GrandUp.Production(lv, root);
            GrandUp.LobbyRig(lv, root);
            GrandUp.Entrance(lv, root);
            GrandUp.Wings(lv, root);
            YardSpill(lv, root);
        }

        // ================================================================ the Hook Yard: why the mxm is all over the floor
        // Storage Tank 3 was torn open FROM THE INSIDE (the steel petals bend outward, claw marks round the hole):
        // something that was being grown in the serum broke out. The feed pipe snapped, a catwalk fell in, and a worker
        // who got caught in the flood is still reaching out of it... his arm turned to chrome. mxm turns flesh to metal.
        static void YardSpill(Level lv, Transform root)
        {
            var r = MX.Area("hookyard");
            if (r.width == 0) return;
            var y = new GameObject("YardSpill").transform; y.SetParent(root, false);
            var tankM = MX.Mat(new Color(0.62f, 0.66f, 0.7f), 0.5f, 0f, 0.35f);
            var rust = MX.Mat(new Color(0.42f, 0.22f, 0.12f), 0.3f);
            var goo = MX.Mat(new Color(0.75f, 0.2f, 0.55f), 0.95f, 0.9f);
            var gooDk = MX.Mat(new Color(0.3f, 0.05f, 0.22f), 0.9f, 0.2f);
            var yel = MX.Mat(new Color(0.95f, 0.75f, 0.1f), 0.5f);
            var claw = MX.Mat(new Color(0.08f, 0.07f, 0.08f), 0.3f);
            float H = lv.Ceil(new Vector2Int(126, 40));
            // ---- the tank, against the north wall over the sludge
            Vector3 tc = T(126.5f, 33.6f);   // centre of the tank's footprint
            float R = 3.6f, TH = H - 1.2f;
            var tank = new GameObject("Tank3").transform; tank.SetParent(y, false); tank.position = tc;
            // the shell is built from vertical staves so we can leave a hole torn in the front
            int staves = 28;
            for (int i = 0; i < staves; i++)
            {
                float a = i / (float)staves * Mathf.PI * 2f;          // a = -90deg faces south (toward the player)
                Vector3 dir = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                float fromFront = Mathf.Abs(Mathf.DeltaAngle(a * Mathf.Rad2Deg, -130f));   // the tear faces the yard entrance (south-west)
                bool hole = fromFront < 30f;
                float lo = hole ? 3.6f + (30f - fromFront) * 0.02f : 0f;    // the tear: open from the floor up to ~4 m
                var st = Box(tank, dir * R + Vector3.up * (lo + (TH - lo) * 0.5f), new Vector3(0.85f, TH - lo, 0.12f), i % 7 == 3 ? rust : tankM);
                st.transform.localRotation = Quaternion.LookRotation(dir);
                if (hole)
                {
                    // steel petals peeled OUTWARD and down - it burst from inside
                    var pet = Box(tank, dir * (R + 0.9f) + Vector3.up * (0.6f + (30f - fromFront) * 0.03f), new Vector3(0.75f, 2.4f, 0.1f), tankM);
                    pet.transform.localRotation = Quaternion.LookRotation(dir) * Quaternion.Euler(55f + fromFront, 0, (i % 2 == 0 ? 12f : -14f));
                }
            }
            for (int i = 0; i < 4; i++) Cyl(tank, new Vector3(0, 0.3f + i * (TH / 3.6f), 0), new Vector3(R * 2.05f, 0.08f, R * 2.05f), rust);   // hoops
            Cyl(tank, new Vector3(0, TH, 0), new Vector3(R * 2.1f, 0.15f, R * 2.1f), tankM);
            Box(tank, new Vector3(0, 0.5f, 0), new Vector3(R * 1.8f, 0.05f, R * 1.8f), gooDk);   // inside: dark serum residue
            var inl = new GameObject("tank_inside").AddComponent<Light>();   // the serum glows inside the torn tank
            inl.transform.SetParent(tank, false); inl.transform.localPosition = new Vector3(-0.8f, 1.8f, -0.8f);
            inl.type = LightType.Point; inl.range = 7f; inl.intensity = 3f; inl.color = new Color(1f, 0.25f, 0.7f); inl.shadows = LightShadows.None;
            // jagged black edge round the tear so the hole reads from far away
            for (int i = 0; i < 9; i++)
            {
                float a = (-130f - 28f + i * 7f) * Mathf.Deg2Rad;
                var e = Box(tank, new Vector3(Mathf.Cos(a) * (R + 0.02f), 3.7f + ((i * 37) % 5) * 0.12f, Mathf.Sin(a) * (R + 0.02f)), new Vector3(0.7f, 0.18f, 0.14f), claw);
                e.transform.localRotation = Quaternion.Euler(0, -a * Mathf.Rad2Deg + 90f, (i % 2 == 0 ? 20f : -25f));
            }
            // the label, the gauge pinned in the red, and claw gouges round the hole
            var lab = new GameObject("label").transform; lab.SetParent(tank, false);
            lab.localPosition = new Vector3(-R * 0.72f, 5.6f, -R * 0.72f); lab.localRotation = Quaternion.Euler(0, 45f, 0);
            Box(lab, Vector3.zero, new Vector3(2.4f, 1.1f, 0.04f), yel);
            MX.Text(lab, new Vector3(0, 0, -0.03f), "mxm STORAGE\nTANK 3\nDO NOT OPEN", Color.black, 0.03f, 64);
            var g = new GameObject("gauge").transform; g.SetParent(tank, false);
            g.localPosition = new Vector3(R * 0.72f, 4.2f, -R * 0.72f - 0.1f); g.localRotation = Quaternion.Euler(0, -45f, 0);
            Cyl(g, Vector3.zero, new Vector3(0.7f, 0.05f, 0.7f), MX.Mat(new Color(0.95f, 0.95f, 0.9f), 0.5f)).transform.localRotation = Quaternion.Euler(90, 0, 0);
            Box(g, new Vector3(0.12f, 0.1f, -0.06f), new Vector3(0.04f, 0.3f, 0.02f), MX.Mat(Color.red, 0.5f, 1.5f)).transform.localRotation = Quaternion.Euler(0, 0, -50f);
            Box(g, new Vector3(0.18f, 0.18f, -0.04f), new Vector3(0.22f, 0.04f, 0.01f), MX.Mat(Color.red, 0.5f));
            for (int i = 0; i < 4; i++)
            {
                foreach (float da in new[] { -38f, 34f })
                {
                    float ca = (-130f + da + i * 3f) * Mathf.Deg2Rad;
                    var c = Box(tank, new Vector3(Mathf.Cos(ca) * (R + 0.07f), 3.4f + i * 0.15f, Mathf.Sin(ca) * (R + 0.07f)), new Vector3(0.06f, 1.4f, 0.02f), claw);
                    c.transform.localRotation = Quaternion.LookRotation(new Vector3(Mathf.Cos(ca), 0, Mathf.Sin(ca))) * Quaternion.Euler(0, 0, da > 0 ? 22f : -22f);
                }
            }
            // ---- the spill pouring out of the hole into the pool
            Vector3 hd = new Vector3(Mathf.Cos(-130f * Mathf.Deg2Rad), 0, Mathf.Sin(-130f * Mathf.Deg2Rad));
            var spill = Box(y, tc + hd * (R + 2.2f) + Vector3.up * 0.45f, new Vector3(4.4f, 0.3f, 5f), goo);
            spill.transform.rotation = Quaternion.LookRotation(hd) * Quaternion.Euler(6f, 0, 0);
            var lip = Box(y, tc + hd * (R - 0.4f) + Vector3.up * 0.5f, new Vector3(3.6f, 0.25f, 1.8f), goo);
            lip.transform.rotation = Quaternion.LookRotation(hd);
            for (int i = 0; i < 10; i++) Ball(y, tc + hd * (R + Random.Range(0.5f, 6f)) + new Vector3(Random.Range(-1.5f, 1.5f), 0.35f, Random.Range(-1.5f, 1.5f)), new Vector3(1.2f, 0.25f, 1.2f), goo);
            var gl = new GameObject("spill_glow").AddComponent<Light>();
            gl.transform.SetParent(y, false); gl.transform.position = tc + hd * (R + 1.5f) + Vector3.up * 2.5f;
            gl.type = LightType.Point; gl.range = 12f; gl.intensity = 2.2f; gl.color = new Color(1f, 0.3f, 0.75f); gl.shadows = LightShadows.None;
            // ---- the snapped feed pipe overhead, still dripping
            Vector3 p0 = T(114.5f, 33f, H - 0.6f), p1 = tc + new Vector3(-1.5f, H - 0.6f, 0);
            var pipe = Cyl(y, (p0 + p1) * 0.5f, new Vector3(0.6f, Vector3.Distance(p0, p1) * 0.5f, 0.6f), tankM);
            pipe.transform.rotation = Quaternion.FromToRotation(Vector3.up, p1 - p0);
            var stub = Cyl(y, p1 + new Vector3(1.0f, -0.7f, -0.6f), new Vector3(0.6f, 1.0f, 0.6f), tankM);
            stub.transform.rotation = Quaternion.Euler(30f, 0, 40f);
            for (int i = 0; i < 6; i++) Ball(y, p1 + new Vector3(0.4f, -1.4f - i * 0.9f, -0.3f), new Vector3(0.12f, 0.25f, 0.12f), goo);
            // ---- a catwalk that tore off the wall and slid into the sludge
            var cw = new GameObject("fallen_catwalk").transform; cw.SetParent(y, false);
            cw.position = T(131.5f, 36f, 2.2f); cw.rotation = Quaternion.Euler(28f, 20f, -8f);
            Box(cw, Vector3.zero, new Vector3(2.2f, 0.1f, 8f), MX.Mat(new Color(0.25f, 0.26f, 0.28f), 0.5f, 0f, 0.7f));
            foreach (float sx in new[] { -1.05f, 1.05f })
            {
                Box(cw, new Vector3(sx, 0.55f, 0), new Vector3(0.06f, 0.06f, 8f), yel);
                for (int i = 0; i < 5; i++) Box(cw, new Vector3(sx, 0.28f, -3.6f + i * 1.8f), new Vector3(0.06f, 0.55f, 0.06f), yel);
            }
            // ---- the worker. Hard hat floating, and his arm still reaching out of the sludge - turned to chrome
            var chrome = MX.Mat(new Color(0.7f, 0.72f, 0.76f), 0.92f, 0.04f, 0.7f);
            var arm = new GameObject("chrome_arm").transform; arm.SetParent(y, false);
            arm.position = T(119.6f, 44f, 0.15f); arm.rotation = Quaternion.Euler(0, 60f, 0); arm.localScale = Vector3.one * 1.5f;
            var glint = new GameObject("arm_glint").AddComponent<Light>(); glint.transform.SetParent(arm, false); glint.transform.localPosition = new Vector3(-0.6f, 2.4f, -0.4f);
            glint.type = LightType.Point; glint.range = 4f; glint.intensity = 2f; glint.color = new Color(0.85f, 0.9f, 1f); glint.shadows = LightShadows.None;
            var up = Cyl(arm, new Vector3(0, 0.55f, 0), new Vector3(0.22f, 0.5f, 0.22f), chrome); up.transform.localRotation = Quaternion.Euler(-12f, 0, 0);
            var fore = Cyl(arm, new Vector3(0, 1.35f, 0.25f), new Vector3(0.19f, 0.42f, 0.19f), chrome); fore.transform.localRotation = Quaternion.Euler(-30f, 0, 0);
            Ball(arm, new Vector3(0, 1.0f, 0.12f), Vector3.one * 0.24f, chrome);
            Box(arm, new Vector3(0, 1.82f, 0.5f), new Vector3(0.24f, 0.28f, 0.1f), chrome).transform.localRotation = Quaternion.Euler(-30f, 0, 0);
            for (int f = 0; f < 4; f++)
            {
                var fg = Cyl(arm, new Vector3(-0.09f + f * 0.06f, 2.05f, 0.62f), new Vector3(0.045f, 0.12f, 0.045f), chrome);
                fg.transform.localRotation = Quaternion.Euler(-30f - f * 6f, 0, (f - 1.5f) * 6f);
            }
            Ball(arm, new Vector3(0.12f, 0.1f, 0), new Vector3(0.9f, 0.12f, 0.9f), goo);
            var hat = Ball(y, T(121.3f, 45.2f, 0.28f), new Vector3(0.55f, 0.32f, 0.55f), yel); hat.transform.rotation = Quaternion.Euler(18f, 40f, 12f);
            Box(y, T(121.3f, 45.2f, 0.22f), new Vector3(0.65f, 0.03f, 0.65f), yel).transform.rotation = Quaternion.Euler(18f, 40f, 12f);
            // a boot left on the edge, half metal already
            Box(y, T(117.2f, 46.4f, 0.12f), new Vector3(0.3f, 0.24f, 0.5f), MX.Mat(new Color(0.25f, 0.18f, 0.12f), 0.3f));
            Box(y, T(117.2f, 46.4f, 0.27f), new Vector3(0.28f, 0.1f, 0.25f), chrome);
            // ---- the warning sign on the west wall that tells you what the serum does
            var ws = new GameObject("mxm_warning").transform; ws.SetParent(y, false);
            ws.position = T(114f, 40.5f, 2.6f) + new Vector3(-0.9f, 0, 0); ws.rotation = Quaternion.Euler(0, -90f, 0);
            Box(ws, Vector3.zero, new Vector3(3.2f, 2f, 0.05f), yel);
            Box(ws, new Vector3(0, 0.62f, -0.03f), new Vector3(3.0f, 0.5f, 0.02f), MX.Mat(Color.black, 0.4f));
            MX.Text(ws, new Vector3(0, 0.62f, -0.05f), "DANGER", Color.yellow, 0.05f, 96);
            MX.Text(ws, new Vector3(0, -0.25f, -0.05f), "mxm SERUM\nCONTACT TURNS FLESH TO METAL\nKEEP TANK 3 SEALED AT ALL TIMES", Color.black, 0.022f, 64);
            // ---- hazard posts along the west edge, the tape between two of them snapped and trailing in the sludge
            for (int i = 0; i < 6; i++)
            {
                float yy = 34f + i * 3f;
                Cyl(y, T(117.3f, yy, 0.55f), new Vector3(0.12f, 0.55f, 0.12f), yel);
                if (i < 5 && i != 2) Box(y, T(117.3f, yy + 1.5f, 0.95f), new Vector3(0.04f, 0.1f, 5.9f), yel);
            }
            Box(y, T(117.6f, 41.2f, 0.4f), new Vector3(0.04f, 0.1f, 2.6f), yel).transform.rotation = Quaternion.Euler(-25f, 15f, 0);
        }

        static Vector3 T(float x, float y, float h = 0f) { return MX.W(new Vector2(x, y), h); }

        static void Theater(Level lv, Transform root)
        {
            var r = MX.Area("theater");
            if (r.width == 0) return;
            var th = new GameObject("GrandTheater").transform; th.SetParent(root, false);
            float H = lv.Ceil(new Vector2Int(60, 42));
            // the stage front edge is the west side of tile 72
            float fx = 72 * MX.S, zN = -36 * MX.S, zS = -50 * MX.S, zc = (zN + zS) * 0.5f, depth = zN - zS;
            const float SH = 1.2f;
            // wooden stage deck + apron edge with footlights
            Box(th, new Vector3(fx + 6f, SH + 0.02f, zc), new Vector3(12f, 0.04f, depth), wood);
            Box(th, new Vector3(fx + 0.05f, SH * 0.5f, zc), new Vector3(0.1f, SH, depth), woodDk);
            Box(th, new Vector3(fx - 0.02f, SH - 0.06f, zc), new Vector3(0.12f, 0.1f, depth), gold);
            for (int i = 0; i < 12; i++)
            {
                float z = zN - 1.2f - i * (depth - 2.4f) / 11f;
                var bulb = Ball(th, new Vector3(fx + 0.3f, SH + 0.12f, z), new Vector3(0.22f, 0.14f, 0.22f), MX.Mat(new Color(1f, 0.85f, 0.5f), 0.5f, 3f));
                stageBulbs.Add(bulb.GetComponent<Renderer>());
            }
            // proscenium: two gold-trimmed columns and a big arched header
            float colH = H - 1.0f;
            foreach (float z in new[] { zN - 0.8f, zS + 0.8f })
            {
                Box(th, new Vector3(fx + 0.3f, colH * 0.5f, z), new Vector3(1.0f, colH, 1.4f), velvetDk);
                Box(th, new Vector3(fx - 0.22f, colH * 0.5f, z), new Vector3(0.06f, colH, 1.0f), gold);
                Cyl(th, new Vector3(fx - 0.1f, colH * 0.5f, z), new Vector3(0.5f, colH * 0.5f, 0.5f), gold);
            }
            Box(th, new Vector3(fx + 0.3f, H - 1.0f, zc), new Vector3(1.0f, 2.0f, depth), velvetDk);
            Box(th, new Vector3(fx - 0.22f, H - 2.0f, zc), new Vector3(0.08f, 0.12f, depth - 2f), gold);
            Box(th, new Vector3(fx - 0.22f, H - 0.15f, zc), new Vector3(0.08f, 0.12f, depth), gold);
            var mq = new GameObject("marquee").transform; mq.SetParent(th, false);
            mq.position = new Vector3(fx - 0.27f, H - 1.0f, zc); mq.rotation = Quaternion.Euler(0, 90f, 0);
            MX.Text(mq, Vector3.zero, "~  THE MX SHOW  ~", new Color(1f, 0.82f, 0.3f), 0.09f, 96);
            bool realCurtain = Has("curtain");
            if (realCurtain)
            {
                float ch = H - 2.2f - SH;
                foreach (float z in new[] { zN - 2.2f, zS + 2.2f })
                    FitBox("curtain", th, new Vector3(fx + 0.8f, SH, z), Quaternion.Euler(0, CURTAIN_TURN, 0), new Vector3(0.35f, ch, 3.2f), false);
                FitBox("curtain", th, new Vector3(155.4f, 0f, zc), Quaternion.Euler(0, CURTAIN_TURN, 0), new Vector3(0.3f, H, depth), false);
            }
            // the main red curtains, drawn open to both sides, with a scalloped valance
            for (int side = 0; side < 2 && !realCurtain; side++)
            {
                float z0 = side == 0 ? zN - 1.6f : zS + 1.6f, dir = side == 0 ? -1f : 1f;
                for (int i = 0; i < 9; i++)
                {
                    var f = Cyl(th, new Vector3(fx + 0.8f, SH + (H - 2.2f - SH) * 0.5f, z0 + dir * i * 0.32f), new Vector3(0.36f, (H - 2.2f - SH) * 0.5f, 0.26f), i % 2 == 0 ? velvet : velvetDk);
                }
                Ball(th, new Vector3(fx + 0.6f, SH + 2.2f, z0 + dir * 1.4f), new Vector3(0.25f, 0.5f, 0.25f), gold);
            }
            for (int i = 0; i < 18; i++)
            {
                float z = zN - 0.6f - i * (depth - 1.2f) / 17f;
                Ball(th, new Vector3(fx + 0.6f, H - 2.2f, z), new Vector3(0.3f, 0.8f, 1.8f), velvet);
            }
            // back curtain (deep purple with stars) and side wings
            if (!realCurtain) Box(th, new Vector3(155.6f, H * 0.5f, zc), new Vector3(0.1f, H, depth), MX.Mat(new Color(0.12f, 0.03f, 0.2f), 0.2f));
            for (int i = 0; i < 40; i++)
            {
                var rnd = new System.Random(i * 13 + 1);
                Ball(th, new Vector3(155.1f, SH + 1f + (float)rnd.NextDouble() * (H - SH - 3f), zN - 1f - (float)rnd.NextDouble() * (depth - 2f)), Vector3.one * 0.12f, MX.Mat(new Color(1f, 0.9f, 0.5f), 0.5f, 2.5f));
            }
            // stage spotlights: these come on when the Theater generator runs
            foreach (var sp in new[] { new Vector2(55f, 37f), new Vector2(55f, 48f), new Vector2(64f, 37f), new Vector2(64f, 48f) })
            {
                var can = Cyl(th, T(sp.x, sp.y, H - 0.6f), new Vector3(0.5f, 0.35f, 0.5f), black);
                can.transform.LookAt(new Vector3(fx + 5f, SH + 1.2f, zc));
                can.transform.Rotate(90, 0, 0);
                var l = new GameObject("stage_spot").AddComponent<Light>();
                l.transform.SetParent(th, false);
                l.transform.position = T(sp.x, sp.y, H - 0.9f);
                l.transform.LookAt(new Vector3(fx + 5f, SH + 1f, zc + (sp.y < 42 ? 3f : -3f)));
                l.type = LightType.Spot; l.spotAngle = 30f; l.range = 45f; l.intensity = 0f;
                l.color = sp.x < 60 ? new Color(1f, 0.85f, 0.7f) : new Color(0.8f, 0.6f, 1f);
                l.shadows = LightShadows.None;
                stageLights.Add(l);
            }
            // two crystal chandeliers over the seats
            foreach (float cx in new[] { 58f, 65f })
            {
                float chY = Mathf.Min(H - 2.4f, 10.5f); var ch = new GameObject("chandelier").transform; ch.SetParent(th, false); ch.position = T(cx, 42.5f, chY);
                Cyl(ch, new Vector3(0, (H - chY) * 0.5f, 0), new Vector3(0.04f, (H - chY) * 0.5f, 0.04f), gold);   // a long chain to the tall ceiling
                Cyl(ch, new Vector3(0, 1.2f, 0), new Vector3(0.05f, 1.2f, 0.05f), gold);
                Cyl(ch, Vector3.zero, new Vector3(2.2f, 0.06f, 2.2f), gold);
                Cyl(ch, new Vector3(0, -0.5f, 0), new Vector3(1.3f, 0.05f, 1.3f), gold);
                var cry = MX.Mat(new Color(1f, 0.95f, 0.85f), 0.95f, 1.6f);
                for (int i = 0; i < 16; i++)
                {
                    float a = i / 16f * Mathf.PI * 2f;
                    Ball(ch, new Vector3(Mathf.Cos(a) * 1.05f, -0.25f, Mathf.Sin(a) * 1.05f), new Vector3(0.12f, 0.35f, 0.12f), cry);
                    if (i % 2 == 0) Ball(ch, new Vector3(Mathf.Cos(a) * 0.6f, -0.75f, Mathf.Sin(a) * 0.6f), new Vector3(0.1f, 0.3f, 0.1f), cry);
                }
                Ball(ch, new Vector3(0, -1.1f, 0), new Vector3(0.35f, 0.5f, 0.35f), cry);
                var l = new GameObject("chandelier_light").AddComponent<Light>();
                l.transform.SetParent(ch, false); l.transform.localPosition = new Vector3(0, -0.8f, 0);
                l.type = LightType.Point; l.range = 18f; l.intensity = 2.6f; l.color = new Color(1f, 0.85f, 0.6f); l.shadows = LightShadows.None;
            }
            // velvet wall panels with gold pilasters and glowing sconces on the long walls
            foreach (int wy in new[] { 36, 49 })
            {
                float wz = wy == 36 ? zN - 0.08f : zS + 0.08f;
                for (int x = 53; x <= 71; x += 2)
                {
                    float wx = x * MX.S + MX.S;
                    if (wx + 1.7f > 123.5f && wx - 1.7f < 130.5f) continue;   // keep the doorways to the Play Wing clear
                    Box(th, new Vector3(wx, 2.6f, wz), new Vector3(3.2f, 4.2f, 0.06f), velvetDk);
                    Box(th, new Vector3(wx - 1.95f, H * 0.5f, wz), new Vector3(0.35f, H, 0.14f), gold);
                    var sc = Ball(th, new Vector3(wx, 3.4f, wz + (wy == 36 ? -0.15f : 0.15f)), new Vector3(0.25f, 0.4f, 0.2f), MX.Mat(new Color(1f, 0.8f, 0.5f), 0.5f, 2.2f));
                }
                Box(th, new Vector3(115f, 0.4f, wz), new Vector3(18f, 0.8f, 0.08f), woodDk);   // dado rail (stops at the doorway)
                Box(th, new Vector3(138f, 0.4f, wz), new Vector3(16f, 0.8f, 0.08f), woodDk);
                Box(th, new Vector3(126f, 4.8f, wz), new Vector3(40f, 0.12f, 0.1f), gold);
            }
            // side opera boxes near the stage
            foreach (int wy in new[] { 36, 49 })
            {
                float wz = wy == 36 ? zN - 0.9f : zS + 0.9f, dz = wy == 36 ? -1f : 1f;
                var bx = new GameObject("opera_box").transform; bx.SetParent(th, false); bx.position = new Vector3(138f, 3.6f, wz);
                Box(bx, new Vector3(0, 0, 0), new Vector3(5f, 0.2f, 1.8f), woodDk);
                Box(bx, new Vector3(0, 0.55f, dz * -0.85f), new Vector3(5f, 1.0f, 0.12f), velvet);
                Box(bx, new Vector3(0, 1.08f, dz * -0.85f), new Vector3(5.1f, 0.08f, 0.16f), gold);
                Box(bx, new Vector3(0, -0.5f, dz * -0.85f), new Vector3(5f, 0.8f, 0.1f), gold);
            }
            // red carpet runners in the aisles
            var carpet = MX.Mat(new Color(0.5f, 0.05f, 0.08f), 0.05f);
            Box(th, T(62f, 42.5f, 0.015f), new Vector3(28f, 0.01f, 3.6f), carpet);
            foreach (float y in new[] { 36f, 49f }) Box(th, T(62f, y, 0.015f), new Vector3(28f, 0.01f, 1.6f), carpet);
        }

        public static void TickStage(bool on, float dt)
        {
            foreach (var l in stageLights) if (l != null) l.intensity = Mathf.MoveTowards(l.intensity, on ? 14f : 0f, dt * 8f);
            GrandUp.Tick(on, dt);
        }

        static void Kitchen(Level lv, Transform root)
        {
            var r = MX.Area("kitchen");
            if (r.width == 0) return;
            var k = new GameObject("GrandKitchen").transform; k.SetParent(root, false);
            // checkered floor
            var tex = new Texture2D(8, 8) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Repeat };
            for (int y = 0; y < 8; y++) for (int x = 0; x < 8; x++) tex.SetPixel(x, y, ((x / 4 + y / 4) & 1) == 0 ? new Color(0.92f, 0.92f, 0.9f) : new Color(0.12f, 0.12f, 0.14f));
            tex.Apply();
            var fm = new Material(MX.Mat(Color.white, 0.55f)); fm.SetTexture("_BaseMap", tex); fm.mainTexture = tex;
            fm.SetTextureScale("_BaseMap", new Vector2(21f, 19f)); fm.mainTextureScale = new Vector2(21f, 19f);
            var fl = Box(k, T(12f, 50f, 0.008f), new Vector3(21 * MX.S, 0.01f, 19 * MX.S), fm);
            // red-and-white tiled band round the walls and big menu boards over the back counter
            float zN = -41 * MX.S, zS = -60 * MX.S, xW = 2 * MX.S;
            string[] menu = { "KABOB WRAP  $3", "MX MEAL  $5", "FRIES  $1", "SODA  $1" };
            for (int i = 0; i < 4; i++)
            {
                var mb = new GameObject("menu").transform; mb.SetParent(k, false);
                mb.position = new Vector3(xW + 3f + i * 4.6f, 3.6f, zN - 0.1f);
                Box(mb, Vector3.zero, new Vector3(4f, 1.6f, 0.08f), black);
                Box(mb, new Vector3(0, 0, 0.05f), new Vector3(4.15f, 1.75f, 0.04f), red);
                MX.Text(mb, new Vector3(0, 0.3f, -0.06f), menu[i], new Color(1f, 0.9f, 0.4f), 0.05f, 64);
                MX.Text(mb, new Vector3(0, -0.35f, -0.06f), "* HOT & FRESH *", new Color(0.9f, 0.3f, 0.2f), 0.03f, 64);
            }
            // extractor hood over the stoves
            Box(k, new Vector3(15f * MX.S + 1f, 3.4f, zN - 1.0f), new Vector3(12.4f, 0.9f, 1.8f), steel);
            Box(k, new Vector3(15f * MX.S + 1f, 4.6f, zN - 0.6f), new Vector3(1.2f, 1.6f, 0.9f), steel);
            // a big Kabob mascot sign on the south wall
            var sg = new GameObject("kabob_sign").transform; sg.SetParent(k, false); sg.position = new Vector3(12f * MX.S, 3.4f, zS + 0.12f); sg.rotation = Quaternion.Euler(0, 180f, 0);
            Cyl(sg, Vector3.zero, new Vector3(3.2f, 0.06f, 3.2f), red).transform.localRotation = Quaternion.Euler(90, 0, 0);
            Cyl(sg, new Vector3(0, 0, 0.05f), new Vector3(3.4f, 0.04f, 3.4f), gold).transform.localRotation = Quaternion.Euler(90, 0, 0);
            MX.Text(sg, new Vector3(0, 0, -0.05f), "KABOB'S\nKITCHEN", new Color(1f, 0.9f, 0.4f), 0.06f, 96);
        }

        // the MX LOBBY (the MX Center in Production): medallion carpet, a gold chandelier over Omega and a ring of
        // MX banners hanging from the dome on long cables
        static void LobbyExtras(Level lv, Transform root)
        {
            var r = MX.Area("lobby");
            if (r.width == 0) return;
            var lb = new GameObject("GrandLobby").transform; lb.SetParent(root, false);
            float H = lv.Ceil(new Vector2Int(39, 22));
            Vector3 c = T(39f, 24.5f);
            AreaDressing.CarpetAt(lb, c + new Vector3(1f, 0, 0), 22f);
            string[] who = { "kabob", "snicker", "sudden", "exceller", "teacher", "echo", "aagar", "hush", "tick", "x" };
            for (int i = 0; i < 10; i++)
            {
                float a = i / 10f * Mathf.PI * 2f;
                var bn = new GameObject("banner").transform; bn.SetParent(lb, false);
                const float bannerHeight = 2.2f;
                float bannerY = Mathf.Min(H - bannerHeight * 0.5f - 0.25f, 7.0f);   // long cords from the tall roof
                bn.position = c + new Vector3(1f + Mathf.Cos(a) * 9.5f, bannerY, Mathf.Sin(a) * 9.5f);
                bn.rotation = Quaternion.LookRotation(new Vector3(-Mathf.Cos(a), 0, -Mathf.Sin(a))) * Quaternion.Euler(0, 180f, 0);
                Box(bn, Vector3.zero, new Vector3(1.1f, bannerHeight, 0.04f), MX.Mat(MXData.KindColor(who[i]) * 0.9f, 0.2f));
                float top = bannerHeight * 0.5f;
                Box(bn, new Vector3(0, top, 0), new Vector3(1.25f, 0.1f, 0.1f), gold);
                float cord = Mathf.Max(0f, H - (bannerY + top + 0.05f));
                if (cord > 0.05f) Box(bn, new Vector3(0, top + 0.05f + cord * 0.5f, 0), new Vector3(0.02f, cord, 0.02f), black);
                foreach (float side in new[] { -1f, 1f })
                {
                    var t = MX.Text(bn, new Vector3(0, 0.2f, side * 0.03f), MXData.Name(who[i]).ToUpper().Replace(" ", "\n"), Color.white, 0.035f, 64);
                    if (side > 0) t.transform.localRotation = Quaternion.Euler(0, 180f, 0);
                }
            }
            float lcy = Mathf.Min(H - 1.6f, 10.6f); var ch = new GameObject("lobby_chandelier").transform; ch.SetParent(lb, false); ch.position = T(39f, 25f, lcy);
            Cyl(ch, new Vector3(0, (H - lcy) * 0.5f, 0), new Vector3(0.05f, (H - lcy) * 0.5f, 0.05f), gold);
            Cyl(ch, Vector3.zero, new Vector3(4f, 0.08f, 4f), gold);
            Cyl(ch, new Vector3(0, 0.8f, 0), new Vector3(0.05f, 0.8f, 0.05f), gold);
            for (int i = 0; i < 20; i++)
            {
                float a = i / 20f * Mathf.PI * 2f;
                Ball(ch, new Vector3(Mathf.Cos(a) * 1.9f, -0.3f, Mathf.Sin(a) * 1.9f), new Vector3(0.18f, 0.45f, 0.18f), MX.Mat(new Color(1f, 0.92f, 0.75f), 0.9f, 1.8f));
            }
        }
    }
}
