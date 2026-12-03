// MX Mortem - set dressing that gives every wing its own identity:
//  * show-style arches with a banner over every doorway, naming the wing on the other side
//  * the Lobby: a patterned Life Co. carpet medallion and a grand purple-and-teal entrance gate with globe lamps
//  * the Hall of MX: a medallion carpet under the dome
//  * the Daycare and Play Wing: string lights, hanging fabric, blanket tents and a painted floor path
using System.Collections.Generic;
using UnityEngine;

namespace MXMortem
{
    public static class AreaDressing
    {
        public static readonly Dictionary<string, string> NAMES = new Dictionary<string, string> {
            { "kitchen", "KITCHEN" }, { "storage", "STORAGE" }, { "hall", "HALL OF MX" }, { "theater", "THEATER" },
            { "innovation", "INNOVATION LAB" }, { "production", "PRODUCTION" }, { "classrooms", "CLASSROOMS" },
            { "greenhouse", "GREENHOUSE" }, { "playwing", "PLAY WING" }, { "express", "MX EXPRESS" },
            { "plaza", "THE PLAZA" }, { "daycare", "DAYCARE" }, { "greendome", "GREENHOUSE DOME" } };
        const int LOBBY = 24;

        static Material gold, purple, teal, red, cream, dark;

        static void Mats()
        {
            gold = MX.Mat(new Color(0.85f, 0.65f, 0.2f), 0.7f, 0f, 0.9f);
            purple = MX.Mat(new Color(0.42f, 0.0f, 0.62f), 0.45f);
            teal = MX.Mat(new Color(0.05f, 0.45f, 0.5f), 0.45f);
            red = MX.Mat(new Color(0.7f, 0.08f, 0.1f), 0.4f);
            cream = MX.Mat(new Color(0.95f, 0.92f, 0.85f), 0.4f);
            dark = MX.Mat(new Color(0.08f, 0.07f, 0.09f), 0.4f, 0f, 0.6f);
        }

        public static string AreaAt(Vector2Int t)
        {
            if (MXData.Map == null || MXData.Theme == null || t.x < 0 || t.y < 0 || t.x >= MXData.Theme.GetLength(0) || t.y >= MXData.Theme.GetLength(1)) return "";
            if (MXData.Theme[t.x, t.y] == LOBBY) return "entrance";
            if (!MXData.Map.ContainsKey("areas") || MXData.Map["areas"] == null) return "";
            foreach (var kv in J.D(MXData.Map["areas"]))
            {
                if (kv.Key == "office_out") continue;
                var r = MX.Area(kv.Key);
                if (MX.InRect(r, t)) return kv.Key;
            }
            return "";
        }

        public static void Build(Level lv)
        {
            Mats();
            var root = new GameObject("AreaDressing").transform;
            root.SetParent(lv.transform, false);
            DoorArches(lv, root);
            Lobby(lv, root);
            HallCarpet(lv, root);
            Playcare(lv, root, "daycare");
            Playcare(lv, root, "playwing");
            Greenhouse(lv, root);
            Rainforest(lv, root);
            StaticBatchingUtility.Combine(root.gameObject);
        }

        // ---------------------------------------------------------------- arches over doorways
        static bool IsDoor(Level lv, Vector2Int t) { return lv.InB(t) && (MXData.Grid[t.x, t.y] == 3 || MXData.Grid[t.x, t.y] == 4); }

        // one lit sign above each doorway (a run of door tiles counts as one doorway), on both sides
        static void DoorArches(Level lv, Transform root)
        {
            Vector2Int[] dirs = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };
            for (int y = 0; y < lv.H; y++)
                for (int x = 0; x < lv.W; x++)
                {
                    var t = new Vector2Int(x, y);
                    if (!IsDoor(lv, t)) continue;
                    foreach (var d in dirs)
                    {
                        Vector2Int front = t + d, back = t - d;
                        if (!lv.InB(front) || !lv.InB(back) || lv.IsWall(front) || lv.IsWall(back) || IsDoor(lv, front)) continue;
                        if (MXData.Theme[front.x, front.y] == 19) continue;
                        var perp = new Vector2Int(d.y, d.x);
                        if (IsDoor(lv, t - perp)) continue;   // only the first tile of a wide doorway
                        int n = 1;
                        while (IsDoor(lv, t + perp * n) && n < 6) n++;
                        string dest = AreaAt(back), here = AreaAt(front);
                        if (dest == here || dest == "") continue;
                        string label = dest == "entrance" ? "ENTRANCE  -  EXIT" : (NAMES.ContainsKey(dest) ? NAMES[dest] : "");
                        if (label == "") continue;
                        Vector3 centre = (MX.W(t) + MX.W(t + perp * (n - 1))) * 0.5f;
                        Sign(root, centre, d, n * MX.S, label, lv.Ceil(front));
                    }
                }
        }

        // a steel sign box with a back-lit face and a little hooded lamp, like the wing signs in an old toy factory
        static void Sign(Transform root, Vector3 doorCentre, Vector2Int toViewer, float width, string label, float ceil)
        {
            var a = new GameObject("sign_" + label).transform;
            a.SetParent(root, false);
            Vector3 v = new Vector3(toViewer.x, 0, -toViewer.y);
            a.position = doorCentre + v * (MX.S * 0.5f + 0.09f);
            a.rotation = Quaternion.LookRotation(-v);
            float sw = Mathf.Min(width - 0.2f, 0.35f + label.Length * 0.17f);
            float y = Mathf.Min(3.12f, ceil - 0.42f);
            var steel = MX.Mat(new Color(0.16f, 0.16f, 0.18f), 0.45f, 0f, 0.8f);
            var face = MX.Mat(new Color(0.93f, 0.9f, 0.82f), 0.3f, 0.45f);
            MX.Prim(PrimitiveType.Cube, a, new Vector3(0, y, 0.0f), new Vector3(sw + 0.1f, 0.5f, 0.16f), steel);
            MX.Prim(PrimitiveType.Cube, a, new Vector3(0, y, -0.081f), new Vector3(sw - 0.04f, 0.38f, 0.01f), face);
            MX.Prim(PrimitiveType.Cube, a, new Vector3(0, y - 0.15f, -0.088f), new Vector3(sw - 0.04f, 0.05f, 0.005f), MX.Mat(new Color(0.42f, 0.0f, 0.62f), 0.4f));
            MX.Text(a, new Vector3(0, y + 0.02f, -0.09f), label, new Color(0.12f, 0.1f, 0.14f), 0.021f, 96);
            // hooded lamp on an arm above the sign
            MX.Prim(PrimitiveType.Cube, a, new Vector3(0, y + 0.33f, -0.12f), new Vector3(0.03f, 0.03f, 0.26f), steel);
            MX.Prim(PrimitiveType.Cylinder, a, new Vector3(0, y + 0.31f, -0.25f), new Vector3(0.16f, 0.04f, 0.16f), steel);
            MX.Prim(PrimitiveType.Sphere, a, new Vector3(0, y + 0.27f, -0.25f), new Vector3(0.11f, 0.04f, 0.11f), MX.Mat(new Color(1f, 0.92f, 0.75f), 0.5f, 2.5f));
        }

        // ---------------------------------------------------------------- the Lobby
        static Texture2D medallion;

        static Texture2D Medallion()
        {
            if (medallion != null) return medallion;
            const int N = 512;
            medallion = new Texture2D(N, N, TextureFormat.RGBA32, true);
            Color dred = new Color(0.42f, 0.05f, 0.08f), gld = new Color(0.82f, 0.62f, 0.22f), pur = new Color(0.3f, 0.05f, 0.42f), crm = new Color(0.88f, 0.8f, 0.62f);
            var px = new Color[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float dx = (x - N / 2f) / (N / 2f), dy = (y - N / 2f) / (N / 2f);
                    float r = Mathf.Sqrt(dx * dx + dy * dy), ang = Mathf.Atan2(dy, dx);
                    Color c;
                    if (r < 0.16f) c = gld;
                    else if (r < 0.2f) c = pur;
                    else if (r < 0.48f) c = (Mathf.Sin(ang * 8f) > Mathf.Lerp(0.9f, -0.3f, (r - 0.2f) / 0.28f)) ? gld : dred;   // star rays
                    else if (r < 0.53f) c = crm;
                    else if (r < 0.75f) c = (Mathf.Repeat(ang * 24f / 6.2832f + r * 6f, 1f) < 0.5f) ? pur : dred;           // diamond band
                    else if (r < 0.8f) c = gld;
                    else c = Mathf.Repeat(ang * 48f / 6.2832f, 1f) < 0.5f ? dred : new Color(0.32f, 0.04f, 0.06f);
                    float n = Mathf.Lerp(0.8f, 1.05f, Mathf.PerlinNoise(x * 0.03f, y * 0.03f));   // worn
                    px[y * N + x] = c * n;
                }
            medallion.SetPixels(px);
            medallion.Apply();
            return medallion;
        }

        public static void CarpetAt(Transform root, Vector3 c, float diameter) { Mats(); Carpet(root, c, diameter); }
        static void Carpet(Transform root, Vector3 c, float diameter)
        {
            var m = new Material(MX.Mat(Color.white, 0.05f));
            m.SetTexture("_BaseMap", Medallion());
            m.mainTexture = Medallion();
            var g = MX.Prim(PrimitiveType.Cylinder, root, c + Vector3.up * 0.012f, new Vector3(diameter, 0.005f, diameter), m);
            g.name = "medallion_carpet";
        }

        static void Lobby(Level lv, Transform root)
        {
            int x0 = lv.W, y0 = lv.H, x1 = -1, y1 = -1;
            for (int y = 0; y < lv.H; y++)
                for (int x = 0; x < lv.W; x++)
                    if (MXData.Theme[x, y] == LOBBY && !lv.IsWall(new Vector2Int(x, y)))
                    { x0 = Mathf.Min(x0, x); y0 = Mathf.Min(y0, y); x1 = Mathf.Max(x1, x); y1 = Mathf.Max(y1, y); }
            if (x1 < 0) return;
            var centre = MX.W(new Vector2((x0 + x1) * 0.5f, (y0 + y1) * 0.5f));
            Carpet(root, centre, Mathf.Min(x1 - x0, y1 - y0) * MX.S * 0.8f);

            // the grand entrance gate, just inside the factory exit
            var ex = J.T(MXData.Map["exit"]);
            var gate = new GameObject("EntranceGate").transform;
            gate.SetParent(root, false);
            gate.position = MX.W(ex) + Vector3.forward * (MX.S * 0.5f);
            gate.rotation = Quaternion.Euler(0, 180, 0);   // facing into the lobby
            float span = MX.S * 1.6f;
            foreach (float sx in new[] { -span, span })
            {
                MX.Prim(PrimitiveType.Cube, gate, new Vector3(sx, 1.6f, 0), new Vector3(0.7f, 3.2f, 0.7f), purple);
                MX.Prim(PrimitiveType.Cube, gate, new Vector3(sx, 1.6f, -0.36f), new Vector3(0.5f, 2.9f, 0.04f), teal);
                MX.Prim(PrimitiveType.Cube, gate, new Vector3(sx, 3.25f, 0), new Vector3(0.82f, 0.12f, 0.82f), gold);
                // stepped teal spire
                for (int i = 0; i < 4; i++)
                    MX.Prim(PrimitiveType.Cylinder, gate, new Vector3(sx, 3.4f + i * 0.14f, 0), new Vector3(0.6f - i * 0.13f, 0.07f, 0.6f - i * 0.13f), i % 2 == 0 ? teal : gold);
            }
            // arch sign
            MX.Prim(PrimitiveType.Cube, gate, new Vector3(0, 3.0f, 0), new Vector3(span * 2f, 0.7f, 0.3f), purple);
            MX.Prim(PrimitiveType.Cube, gate, new Vector3(0, 3.0f, -0.16f), new Vector3(span * 2f - 0.3f, 0.5f, 0.02f), teal);
            MX.Prim(PrimitiveType.Cube, gate, new Vector3(0, 3.36f, 0), new Vector3(span * 2f + 0.2f, 0.06f, 0.34f), gold);
            MX.Text(gate, new Vector3(0, 3.0f, -0.18f), "LIFE CO.", new Color(1f, 0.88f, 0.4f), 0.05f, 128);
            MX.Text(gate, new Vector3(0, 2.55f, -0.18f), "TOYS THAT LOVE YOU BACK", new Color(0.85f, 0.95f, 1f), 0.018f, 96);
            // globe street lamps either side
            var globe = MX.Mat(new Color(1f, 0.97f, 0.9f), 0.6f, 2.2f);
            foreach (float sx in new[] { -span - 1.3f, span + 1.3f })
            {
                MX.Prim(PrimitiveType.Cylinder, gate, new Vector3(sx, 1.4f, -0.8f), new Vector3(0.09f, 1.4f, 0.09f), dark);
                MX.Prim(PrimitiveType.Cube, gate, new Vector3(sx, 2.7f, -0.8f), new Vector3(0.9f, 0.05f, 0.05f), dark);
                foreach (var o in new[] { new Vector3(0, 2.95f, 0), new Vector3(-0.42f, 2.82f, 0), new Vector3(0.42f, 2.82f, 0) })
                    MX.Prim(PrimitiveType.Sphere, gate, new Vector3(sx, 0, -0.8f) + o, Vector3.one * 0.3f, globe);
                var l = new GameObject("globe_light").AddComponent<Light>();
                l.transform.SetParent(gate, false);
                l.transform.localPosition = new Vector3(sx, 2.8f, -1.0f);
                l.type = LightType.Point; l.range = 7f; l.intensity = 1.6f; l.color = new Color(1f, 0.93f, 0.8f); l.shadows = LightShadows.None;
            }
        }

        static void HallCarpet(Level lv, Transform root)
        {
            int x0 = lv.W, y0 = lv.H, x1 = -1, y1 = -1;
            for (int y = 0; y < lv.H; y++)
                for (int x = 0; x < lv.W; x++)
                    if (MXData.Theme[x, y] == 31 && !lv.IsWall(new Vector2Int(x, y)))
                    { x0 = Mathf.Min(x0, x); y0 = Mathf.Min(y0, y); x1 = Mathf.Max(x1, x); y1 = Mathf.Max(y1, y); }
            if (x1 < 0) return;
            Carpet(root, MX.W(new Vector2((x0 + x1) * 0.5f, (y0 + y1) * 0.5f)), Mathf.Min(x1 - x0, y1 - y0) * MX.S * 0.55f);
        }

        // ---------------------------------------------------------------- Greenhouse: glass walls in white iron frames, ivy, grow lamps
        static void Greenhouse(Level lv, Transform root)
        {
            var frameM = MX.Mat(new Color(0.88f, 0.9f, 0.88f), 0.5f, 0f, 0.3f);
            var glassM = MX.Glass(new Color(0.6f, 0.8f, 0.75f), 0.14f);
            var ivy = MX.Mat(new Color(0.12f, 0.32f, 0.1f), 0.3f);
            var ivy2 = MX.Mat(new Color(0.2f, 0.45f, 0.15f), 0.3f);
            var lamp = MX.Mat(new Color(1f, 0.45f, 0.85f), 0.4f, 3.2f);
            var housing = MX.Mat(new Color(0.15f, 0.15f, 0.17f), 0.5f, 0f, 0.7f);
            var rnd = new System.Random(17);
            float H = ProductionHall.HALL_H;
            foreach (var s in lv.WallSlots)
            {
                if (s.theme != 17) continue;
                var g = new GameObject("gh_window").transform;
                g.SetParent(root, false);
                g.position = s.pos + s.normal * 0.03f;
                g.rotation = Quaternion.LookRotation(-s.normal);   // +Z into the wall
                // tall glass panes with white iron mullions, a solid knee wall below
                MX.Prim(PrimitiveType.Cube, g, new Vector3(0, 0.45f, 0.01f), new Vector3(MX.S, 0.9f, 0.04f), MX.Mat(new Color(0.55f, 0.53f, 0.5f), 0.3f));
                // the night garden outside, then real see-through glass in front of it
                Vector3 rgt = g.rotation * Vector3.right;
                float u0 = (Vector3.Dot(s.pos, rgt) - MX.S * 0.5f) / 16f;
                Outdoors.ViewQuad(g, new Vector3(0, 0, 0.025f), Vector3.right, MX.S * 0.5f, 0.9f, H, new Vector2(u0, 0.27f), new Vector2(u0 + MX.S / 16f, 1f), Outdoors.ViewMat("greenhouse_view"));
                MX.Prim(PrimitiveType.Cube, g, new Vector3(0, (H + 0.9f) * 0.5f, 0.0f), new Vector3(MX.S, H - 0.9f, 0.01f), glassM);
                foreach (float x in new[] { -MX.S * 0.5f + 0.04f, 0f, MX.S * 0.5f - 0.04f })
                    MX.Prim(PrimitiveType.Cube, g, new Vector3(x, H * 0.5f, -0.01f), new Vector3(0.07f, H, 0.07f), frameM);
                for (float y = 0.9f; y < H; y += 1.25f)
                    MX.Prim(PrimitiveType.Cube, g, new Vector3(0, y, -0.01f), new Vector3(MX.S, 0.06f, 0.07f), frameM);
                // ivy creeping down from the top on some panels
                if (rnd.NextDouble() < 0.55)
                {
                    float x0 = (float)(rnd.NextDouble() - 0.5) * 1.4f;
                    int n = 6 + rnd.Next(10);
                    for (int i = 0; i < n; i++)
                    {
                        float y = H - 0.2f - i * 0.28f;
                        var lf = MX.Prim(PrimitiveType.Sphere, g, new Vector3(x0 + Mathf.Sin(i * 1.7f) * 0.18f, y, -0.06f), new Vector3(0.22f, 0.14f, 0.05f), i % 3 == 0 ? ivy2 : ivy);
                        lf.transform.localRotation = Quaternion.Euler(0, 0, (float)rnd.NextDouble() * 180f);
                    }
                }
            }
            // pink grow-lamp bars hanging over the planter beds
            int lights = 0;
            foreach (var kv in MXData.Props)
            {
                if (kv.Value != "planter") continue;
                var t = kv.Key;
                if (t.x % 2 != 0) continue;
                var p = MX.W(t, 3.4f);
                MX.Prim(PrimitiveType.Cube, root, p, new Vector3(1.6f, 0.08f, 0.22f), housing);
                MX.Prim(PrimitiveType.Cube, root, p + Vector3.down * 0.05f, new Vector3(1.5f, 0.03f, 0.16f), lamp);
                foreach (float sx in new[] { -0.7f, 0.7f })
                    MX.Prim(PrimitiveType.Cube, root, p + new Vector3(sx, (ProductionHall.HALL_H - 3.4f) * 0.5f, 0), new Vector3(0.015f, ProductionHall.HALL_H - 3.4f, 0.015f), housing);
                if (lights++ % 3 == 0)
                {
                    var l = new GameObject("grow_light").AddComponent<Light>();
                    l.transform.SetParent(root, false);
                    l.transform.position = p + Vector3.down * 0.3f;
                    l.type = LightType.Point; l.range = 5f; l.intensity = 1.3f; l.color = new Color(1f, 0.5f, 0.85f); l.shadows = LightShadows.None;
                }
            }
        }


        // ---------------------------------------------------------------- Rainforest: the greenhouse overgrown (decor only, no colliders)
        static void Rainforest(Level lv, Transform root)
        {
            var r = MX.Area("greenhouse");
            if (r.width <= 0) return;
            var rnd = new System.Random(2026);
            float H = ProductionHall.HALL_H;
            var rf = new GameObject("Rainforest").transform; rf.SetParent(root, false);
            var bark = MX.Mat(new Color(0.24f, 0.16f, 0.1f), 0.2f);
            Material[] leaf = { MX.Mat(new Color(0.06f, 0.3f, 0.08f), 0.3f), MX.Mat(new Color(0.1f, 0.42f, 0.12f), 0.3f), MX.Mat(new Color(0.16f, 0.52f, 0.14f), 0.3f), MX.Mat(new Color(0.04f, 0.22f, 0.1f), 0.3f) };
            var moss = MX.Mat(new Color(0.05f, 0.2f, 0.06f), 0.1f);
            var vine = MX.Mat(new Color(0.08f, 0.26f, 0.07f), 0.2f);
            Material[] bloom = { MX.Mat(new Color(0.9f, 0.15f, 0.2f), 0.4f, 0.6f), MX.Mat(new Color(1f, 0.55f, 0.1f), 0.4f, 0.6f), MX.Mat(new Color(0.85f, 0.3f, 0.9f), 0.4f, 0.6f) };
            var open = new List<Vector2Int>();
            for (int y = r.y; y < r.y + r.height; y++)
                for (int x = r.x; x < r.x + r.width; x++)
                {
                    var t = new Vector2Int(x, y);
                    if (lv.InB(t) && !lv.IsWall(t) && !lv.IsProp(t)) open.Add(t);
                }
            foreach (var t in open)
            {
                double d = rnd.NextDouble();
                Vector3 c = MX.W(t, 0f) + new Vector3((float)(rnd.NextDouble() - 0.5) * 1.2f, 0, (float)(rnd.NextDouble() - 0.5) * 1.2f);
                if (rnd.NextDouble() < 0.5)
                {
                    var m = MX.Prim(PrimitiveType.Cylinder, rf, c + Vector3.up * 0.006f, new Vector3(1.1f + (float)rnd.NextDouble(), 0.006f, 1.1f + (float)rnd.NextDouble()), moss);
                }
                if (d < 0.10)   // tree: buttressed trunk, layered canopy, hanging vines
                {
                    float th = H * 0.92f;
                    MX.Prim(PrimitiveType.Cylinder, rf, c + Vector3.up * th * 0.5f, new Vector3(0.38f, th * 0.5f, 0.38f), bark);
                    for (int b = 0; b < 3; b++)
                    {
                        var bt = MX.Prim(PrimitiveType.Cube, rf, c + new Vector3(Mathf.Cos(b * 2.1f) * 0.28f, 0.5f, Mathf.Sin(b * 2.1f) * 0.28f), new Vector3(0.1f, 1f, 0.5f), bark);
                        bt.transform.localRotation = Quaternion.Euler(0, -b * 120f, 0);
                    }
                    for (int k = 0; k < 5; k++)
                    {
                        var cp = c + new Vector3((float)(rnd.NextDouble() - 0.5) * 2.2f, th - 0.2f + (float)rnd.NextDouble() * 0.9f, (float)(rnd.NextDouble() - 0.5) * 2.2f);
                        MX.Prim(PrimitiveType.Sphere, rf, cp, new Vector3(2.4f, 0.9f, 2.4f), leaf[rnd.Next(leaf.Length)]);
                    }
                    for (int v = 0; v < 4; v++)
                    {
                        float vl = 1.5f + (float)rnd.NextDouble() * 3f;
                        var vp = c + new Vector3((float)(rnd.NextDouble() - 0.5) * 2f, th - vl * 0.5f, (float)(rnd.NextDouble() - 0.5) * 2f);
                        MX.Prim(PrimitiveType.Cylinder, rf, vp, new Vector3(0.03f, vl * 0.5f, 0.03f), vine);
                        MX.Prim(PrimitiveType.Sphere, rf, vp + Vector3.down * vl * 0.5f, new Vector3(0.22f, 0.12f, 0.22f), leaf[1]);
                    }
                }
                else if (d < 0.35)   // fern: a rosette of arching fronds
                {
                    int n = 6;
                    for (int f = 0; f < n; f++)
                    {
                        float a = f * (360f / n) + (float)rnd.NextDouble() * 20f;
                        var fr = MX.Prim(PrimitiveType.Sphere, rf, c + Quaternion.Euler(0, a, 0) * new Vector3(0, 0.45f, 0.45f), new Vector3(0.16f, 0.04f, 0.95f), leaf[rnd.Next(3)]);
                        fr.transform.localRotation = Quaternion.Euler(-35f, a, 0);
                    }
                }
                else if (d < 0.43)   // big-leaf plant on a stalk, sometimes in flower
                {
                    MX.Prim(PrimitiveType.Cylinder, rf, c + Vector3.up * 0.7f, new Vector3(0.05f, 0.7f, 0.05f), vine);
                    for (int f = 0; f < 4; f++)
                    {
                        float a = f * 90f + (float)rnd.NextDouble() * 40f;
                        var lf = MX.Prim(PrimitiveType.Sphere, rf, c + Quaternion.Euler(0, a, 0) * new Vector3(0, 1.1f + f * 0.1f, 0.4f), new Vector3(0.6f, 0.04f, 0.8f), leaf[rnd.Next(leaf.Length)]);
                        lf.transform.localRotation = Quaternion.Euler(-20f, a, 0);
                    }
                    if (rnd.NextDouble() < 0.5) MX.Prim(PrimitiveType.Sphere, rf, c + Vector3.up * 1.5f, Vector3.one * 0.16f, bloom[rnd.Next(bloom.Length)]);
                }
                else if (d < 0.5)   // vine hanging from the roof
                {
                    float vl = 2f + (float)rnd.NextDouble() * 3f;
                    MX.Prim(PrimitiveType.Cylinder, rf, c + new Vector3(0, H - vl * 0.5f, 0), new Vector3(0.04f, vl * 0.5f, 0.04f), vine);
                    for (int i = 0; i < 4; i++)
                        MX.Prim(PrimitiveType.Sphere, rf, c + new Vector3(Mathf.Sin(i * 2f) * 0.1f, H - 0.4f - i * vl / 4.5f, 0), new Vector3(0.28f, 0.1f, 0.2f), leaf[rnd.Next(3)]);
                }
            }
            // humid green haze: a few soft lights tinted rain-forest green
            for (int i = 0; i < open.Count; i += Mathf.Max(8, open.Count / 8))
            {
                var l = new GameObject("rf_light").AddComponent<Light>();
                l.transform.SetParent(rf, false);
                l.transform.position = MX.W(open[i], 3.8f);
                l.type = LightType.Point; l.range = 7f; l.intensity = 1.1f; l.color = new Color(0.55f, 1f, 0.5f); l.shadows = LightShadows.None;
            }
        }

        // ---------------------------------------------------------------- Daycare / Play Wing: a kids' world gone quiet
        static void Playcare(Level lv, Transform root, string area)
        {
            var r = MX.Area(area);
            if (r.width <= 0) return;
            var open = new List<Vector2Int>();
            for (int y = r.y; y < r.y + r.height; y++)
                for (int x = r.x; x < r.x + r.width; x++)
                {
                    var t = new Vector2Int(x, y);
                    if (lv.InB(t) && !lv.IsWall(t) && !lv.IsProp(t) && MXData.Theme[x, y] != 19) open.Add(t);
                }
            if (open.Count < 20) return;
            var rnd = new System.Random(area.GetHashCode());
            var room = new GameObject("Playcare_" + area).transform;
            room.SetParent(root, false);
            float ceil = MX.WALL_H;
            var wire = MX.Mat(new Color(0.05f, 0.05f, 0.05f));
            var bulb = MX.Mat(new Color(1f, 0.82f, 0.45f), 0.5f, 3f);
            Color[] fabric = { new Color(0.75f, 0.2f, 0.25f), new Color(0.25f, 0.5f, 0.75f), new Color(0.95f, 0.75f, 0.3f), new Color(0.45f, 0.75f, 0.85f), new Color(0.7f, 0.4f, 0.75f) };

            // string lights: sagging strands across the room
            int strands = Mathf.Clamp(open.Count / 45, 3, 8);
            for (int s = 0; s < strands; s++)
            {
                var a = open[rnd.Next(open.Count)];
                var b = open[rnd.Next(open.Count)];
                Vector3 pa = MX.W(a, ceil - 0.25f), pb = MX.W(b, ceil - 0.25f);
                float len = Vector3.Distance(pa, pb);
                if (len < 6f) continue;
                int n = Mathf.CeilToInt(len / 0.55f);
                Vector3 prev = pa;
                for (int i = 1; i <= n; i++)
                {
                    float u = i / (float)n;
                    var p = Vector3.Lerp(pa, pb, u) + Vector3.down * (Mathf.Sin(u * Mathf.PI) * Mathf.Min(1.1f, len * 0.08f));
                    var seg = MX.Prim(PrimitiveType.Cylinder, room, (prev + p) * 0.5f, new Vector3(0.015f, Vector3.Distance(prev, p) * 0.5f, 0.015f), wire);
                    seg.transform.rotation = Quaternion.FromToRotation(Vector3.up, (p - prev).normalized);
                    MX.Prim(PrimitiveType.Sphere, room, p + Vector3.down * 0.06f, Vector3.one * 0.08f, bulb);
                    prev = p;
                }
            }
            // a couple of warm glows so the lights actually light the room
            for (int i = 0; i < 2; i++)
            {
                var t = open[rnd.Next(open.Count)];
                var l = new GameObject("string_glow").AddComponent<Light>();
                l.transform.SetParent(room, false);
                l.transform.position = MX.W(t, ceil - 0.8f);
                l.type = LightType.Point; l.range = 9f; l.intensity = 1.3f; l.color = new Color(1f, 0.75f, 0.45f); l.shadows = LightShadows.None;
            }
            // fabric sheets sagging from the ceiling
            for (int i = 0; i < Mathf.Clamp(open.Count / 60, 2, 6); i++)
            {
                var t = open[rnd.Next(open.Count)];
                var c = MX.W(t, ceil - 0.45f);
                var m = MX.Mat(fabric[rnd.Next(fabric.Length)], 0.05f);
                float yaw = rnd.Next(4) * 45f, w = 3.2f;
                var holder = new GameObject("fabric").transform;
                holder.SetParent(room, false);
                holder.position = c;
                holder.rotation = Quaternion.Euler(0, yaw, 0);
                foreach (int sgn in new[] { -1, 1 })
                {
                    var half = MX.Prim(PrimitiveType.Cube, holder, new Vector3(sgn * w * 0.25f, -0.25f, 0), new Vector3(w * 0.52f, 0.02f, 1.8f), m);
                    half.transform.localRotation = Quaternion.Euler(0, 0, sgn * 16f);
                }
            }
            // blanket tents on open floor (only where there's room around them)
            int tents = 0;
            for (int tries = 0; tries < 200 && tents < 3; tries++)
            {
                var t = open[rnd.Next(open.Count)];
                bool clear = true;
                for (int dy = -1; dy <= 1 && clear; dy++)
                    for (int dx = -1; dx <= 1 && clear; dx++)
                    {
                        var n = t + new Vector2Int(dx, dy);
                        if (!lv.InB(n) || lv.IsWall(n) || lv.IsProp(n) || MXData.Grid[n.x, n.y] == 3 || MXData.Grid[n.x, n.y] == 4) clear = false;
                    }
                if (!clear) continue;
                tents++;
                var tent = new GameObject("tent").transform;
                tent.SetParent(room, false);
                tent.position = MX.W(t);
                tent.rotation = Quaternion.Euler(0, rnd.Next(4) * 90f + 15f, 0);
                var cloth = MX.Mat(fabric[rnd.Next(fabric.Length)], 0.05f);
                foreach (int sgn in new[] { -1, 1 })
                {
                    var side = MX.Prim(PrimitiveType.Cube, tent, new Vector3(sgn * 0.42f, 0.62f, 0), new Vector3(0.03f, 1.45f, 1.7f), cloth);
                    side.transform.localRotation = Quaternion.Euler(0, 0, sgn * 33f);
                }
                MX.Prim(PrimitiveType.Cube, tent, new Vector3(0, 0.015f, 0), new Vector3(1.8f, 0.03f, 2.1f), MX.Mat(fabric[rnd.Next(fabric.Length)] * 0.7f, 0.05f));
                MX.Prim(PrimitiveType.Sphere, tent, new Vector3(0, 0.12f, 0.2f), new Vector3(0.35f, 0.18f, 0.35f), MX.Mat(new Color(0.85f, 0.85f, 0.8f), 0.05f));   // a pillow
            }
            // a painted path winding across the floor
            var paint = MX.Mat(new Color(0.85f, 0.88f, 0.7f) * 0.8f, 0.2f);
            var a0 = open[rnd.Next(open.Count)];
            Vector3 cur = MX.W(a0, 0.013f);
            float heading = (float)rnd.NextDouble() * 360f;
            for (int i = 0; i < 40; i++)
            {
                heading += ((float)rnd.NextDouble() - 0.5f) * 40f;
                var step = Quaternion.Euler(0, heading, 0) * Vector3.forward * 0.9f;
                var next = cur + step;
                var tile = MX.Tile(next);
                if (!lv.InB(tile) || lv.IsWall(tile) || !MX.InRect(r, tile)) { heading += 150f; continue; }
                var dab = MX.Prim(PrimitiveType.Cube, room, (cur + next) * 0.5f, new Vector3(0.95f, 0.004f, 1.05f), paint);
                dab.transform.rotation = Quaternion.Euler(0, heading, 0);
                cur = next;
            }
        }
    }
}
