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
        public static void Statue(Transform p, Vector2Int t, string kind)
        {
            Mats();
            bool omega = kind == "omega";
            var lv = Level.I;
            // Omega's statue stands in the middle of a 2x2 block; the others face into the hall
            if (omega) { p.position += new Vector3(MX.S * 0.5f, 0, -MX.S * 0.5f); p.rotation = Quaternion.Euler(0, 180f, 0); }
            else p.rotation = lv.FaceOpen(t);
            float baseW = omega ? 3.2f : 1.5f, baseH = omega ? 1.1f : 0.9f;
            // marble plinth, gold rims, name plaque
            Box(p, new Vector3(0, 0.12f, 0), new Vector3(baseW + 0.3f, 0.24f, baseW + 0.3f), MX.Mat(new Color(0.15f, 0.13f, 0.16f), 0.6f));
            Box(p, new Vector3(0, baseH * 0.5f + 0.2f, 0), new Vector3(baseW, baseH, baseW), marble);
            Box(p, new Vector3(0, baseH + 0.22f, 0), new Vector3(baseW + 0.1f, 0.06f, baseW + 0.1f), gold);
            Box(p, new Vector3(0, 0.27f, 0), new Vector3(baseW + 0.08f, 0.05f, baseW + 0.08f), gold);
            var plate = new GameObject("plaque").transform; plate.SetParent(p, false); plate.localPosition = new Vector3(0, baseH * 0.55f + 0.2f, baseW * 0.5f + 0.01f);
            plate.localRotation = Quaternion.Euler(0, 180f, 0);
            Box(plate, Vector3.zero, new Vector3(baseW * 0.7f, 0.32f, 0.02f), gold);
            var ptxt = MX.Text(plate, new Vector3(0, 0, -0.02f), omega ? "MX 090  -  THE FIRST" : MXData.Name(kind).ToUpper(), new Color(0.15f, 0.08f, 0.02f), omega ? 0.018f : 0.016f, 64);
            // shrink the words until they fit inside the gold plate
            var tr = ptxt.GetComponent<Renderer>();
            for (int i = 0; i < 12 && tr != null && Mathf.Max(tr.bounds.size.x, tr.bounds.size.z) > baseW * 0.62f; i++) ptxt.characterSize *= 0.88f;
            if (kind == "") return;
            float height = omega ? 4.4f : 2.3f;
            var holder = new GameObject("statue_" + kind).transform;
            holder.SetParent(p, false);
            holder.localPosition = new Vector3(0, baseH + 0.25f, 0);
            if (!GoldModel(holder, kind, height, omega))
                MXModel.Build(kind, holder, 0.75f, gold);   // fallback: the old blocky statue
            // a warm spotlight on each statue
            var sl = new GameObject("statue_spot").AddComponent<Light>();
            sl.transform.SetParent(p, false);
            sl.transform.localPosition = new Vector3(0, omega ? 8.0f : 5.2f, omega ? 4f : 2.6f);
            sl.transform.LookAt(p.position + Vector3.up * (baseH + height * 0.55f));
            sl.type = LightType.Spot; sl.spotAngle = omega ? 45f : 38f; sl.range = 12f; sl.intensity = omega ? 9f : 5f;
            sl.color = new Color(1f, 0.88f, 0.65f); sl.shadows = LightShadows.None;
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

        static bool GoldModel(Transform holder, string kind, float height, bool omega)
        {
            string nm = kind == "omega" ? "Omega090" : kind == "aagar" ? "Aagar" : kind == "kabob" ? "Kabob" : kind == "teacher" ? "Omega030" : kind == "snicker" ? "Snickee"
                      : kind == "pup" ? "Pup" : kind == "secbot" ? "Secbot" : OmegaRig.SheetName(kind);
            if (nm == null) return false;
            var prefab = Resources.Load<GameObject>("Omega/" + nm + "_Rigged");
            if (prefab == null) return false;
            var inst = Object.Instantiate(prefab, holder, false);
            inst.name = "gold_" + kind;
            if (kind == "pup") inst.transform.localRotation = Quaternion.Euler(0, -90f, 0) * inst.transform.localRotation;
            // strike a pose: Omega mid-roar, the others with folded arms (proud founders)
            var an = inst.GetComponent<Animator>();
            if (an != null && an.avatar != null && an.avatar.isHuman)
            {
                var clip = omega ? PoseClip("Omega_Roar", "") : PoseClip("UAL2", "Idle_FoldArms_Loop");
                if (clip != null)
                {
                    an.applyRootMotion = false;
                    an.Rebind();
                    var gph = PlayableGraph.Create("statue_pose");
                    var o = AnimationPlayableOutput.Create(gph, "pose", an);
                    var cp = AnimationClipPlayable.Create(gph, clip);
                    cp.SetTime(clip.length * (omega ? 0.45f : 0.3f));
                    cp.SetSpeed(0);
                    o.SetSourcePlayable(cp);
                    gph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
                    gph.Play();
                    gph.Evaluate(0f);
                    statueGraphs.Add(gph);   // kept alive: the statue holds its pose
                    an.cullingMode = AnimatorCullingMode.CullCompletely;
                }
            }
            var gm = MX.Mat(new Color(0.95f, 0.72f, 0.25f), 0.78f, 0.1f, 0.7f);
            foreach (var r in inst.GetComponentsInChildren<Renderer>(true))
            {
                var ms = new Material[r.sharedMaterials.Length];
                for (int i = 0; i < ms.Length; i++) ms[i] = gm;
                r.sharedMaterials = ms;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                if (r is SkinnedMeshRenderer smr) smr.updateWhenOffscreen = false;
            }
            // scale to the statue height, feet on the plinth
            var rs = inst.GetComponentsInChildren<Renderer>(true);
            if (rs.Length == 0) return true;
            var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
            float k = height / Mathf.Max(0.1f, b.size.y);
            inst.transform.localScale *= k;
            b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
            float footY = b.min.y;
            // the mesh bounds still describe the bind pose: stand the statue on its posed feet instead
            if (an != null && an.avatar != null && an.avatar.isHuman)
            {
                float best = float.MaxValue;
                foreach (var hb in new[] { HumanBodyBones.LeftToes, HumanBodyBones.RightToes })
                { var tr = an.GetBoneTransform(hb); if (tr != null) best = Mathf.Min(best, tr.position.y - height * 0.025f); }
                if (best == float.MaxValue)
                    foreach (var hb in new[] { HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot })
                    { var tr = an.GetBoneTransform(hb); if (tr != null) best = Mathf.Min(best, tr.position.y - height * 0.06f); }
                if (best != float.MaxValue) footY = best;
            }
            inst.transform.position += new Vector3(holder.position.x - b.center.x, holder.position.y - footY, holder.position.z - b.center.z);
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
            Kitchen(lv, root);
            LobbyExtras(lv, root);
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
                var ch = new GameObject("chandelier").transform; ch.SetParent(th, false); ch.position = T(cx, 42.5f, H - 2.4f);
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
            float zN = -41 * MX.S, zS = -60 * MX.S, xW = 2 * MX.S, xE = 23 * MX.S;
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
                bn.position = c + new Vector3(1f + Mathf.Cos(a) * 9.5f, H - 2.6f, Mathf.Sin(a) * 9.5f);
                bn.rotation = Quaternion.LookRotation(new Vector3(-Mathf.Cos(a), 0, -Mathf.Sin(a))) * Quaternion.Euler(0, 180f, 0);
                Box(bn, Vector3.zero, new Vector3(1.6f, 3.6f, 0.04f), MX.Mat(MXData.KindColor(who[i]) * 0.9f, 0.2f));
                Box(bn, new Vector3(0, 1.85f, 0), new Vector3(1.8f, 0.1f, 0.1f), gold);
                Box(bn, new Vector3(0, 1.85f + 0.8f, 0), new Vector3(0.02f, 1.6f, 0.02f), black);
                foreach (float side in new[] { -1f, 1f })
                {
                    var t = MX.Text(bn, new Vector3(0, 0.2f, side * 0.03f), MXData.Name(who[i]).ToUpper().Replace(" ", "\n"), Color.white, 0.035f, 64);
                    if (side > 0) t.transform.localRotation = Quaternion.Euler(0, 180f, 0);
                }
            }
            var ch = new GameObject("lobby_chandelier").transform; ch.SetParent(lb, false); ch.position = T(39f, 25f, H - 1.6f);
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
