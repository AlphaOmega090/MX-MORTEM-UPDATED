// MX Mortem - the small things that make a place feel real:
//  * fluorescent ceiling panels in every normal room (some dead, some dangling on one chain)
//  * clutter on the floor: cardboard boxes, papers, books, backpacks, totes, fallen ceiling rubble
//  * power cables snaking along the floor of the industrial rooms
using System.Collections.Generic;
using UnityEngine;

namespace MXMortem
{
    public static class RoomDetail
    {
        static readonly HashSet<int> INDUSTRIAL = new HashSet<int> { 7, 8, 9, 14, 16, 24, 28, 29 };
        static readonly string[] CLUTTER = { "clutter_box", "clutter_paper", "clutter_books", "clutter_backpack", "clutter_tote", "clutter_paper", "clutter_box" };

        public static void Build(Level lv)
        {
            var root = new GameObject("RoomDetail").transform;
            root.SetParent(lv.transform, false);
            var rnd = new System.Random(1990);
            Panels(lv, root, rnd);
            Clutter(lv, root, rnd);
            Cables(lv, root, rnd);
            StaticBatchingUtility.Combine(root.gameObject);
        }

        static bool Plain(Level lv, Vector2Int t)
        {
            if (!lv.InB(t) || lv.IsWall(t) || lv.IsVent(t)) return false;
            int th = MXData.Theme[t.x, t.y];
            return !ProductionHall.IsTall(th) && th != 31;
        }

        // ---------------------------------------------------------------- fluorescent ceiling panels
        static void Panels(Level lv, Transform root, System.Random rnd)
        {
            var housing = MX.Mat(new Color(0.75f, 0.75f, 0.72f), 0.4f, 0f, 0.3f);
            var lit = MX.Mat(new Color(0.92f, 0.97f, 1f), 0.3f, 2.2f);
            var dead = MX.Mat(new Color(0.35f, 0.36f, 0.36f), 0.3f);
            var chain = MX.Mat(new Color(0.2f, 0.2f, 0.2f), 0.5f, 0f, 0.8f);
            for (int y = 1; y < lv.H; y += 3)
                for (int x = 1; x < lv.W; x += 3)
                {
                    var t = new Vector2Int(x, y);
                    if (!Plain(lv, t)) continue;
                    float h = lv.Ceil(t);
                    double r = rnd.NextDouble();
                    var p = new GameObject("ceiling_panel").transform;
                    p.SetParent(root, false);
                    p.position = MX.W(t, h - 0.03f);
                    bool dangling = r < 0.06;
                    if (dangling)
                    {
                        // one chain snapped: the fitting hangs down at an angle
                        p.position += Vector3.down * 0.45f;
                        p.rotation = Quaternion.Euler(0, 0, 28f);
                        MX.Prim(PrimitiveType.Cube, root, MX.W(t, h - 0.2f) + new Vector3(0.45f, 0, 0), new Vector3(0.02f, 0.4f, 0.02f), chain);
                    }
                    MX.Prim(PrimitiveType.Cube, p, Vector3.zero, new Vector3(1.25f, 0.06f, 0.42f), housing);
                    MX.Prim(PrimitiveType.Cube, p, new Vector3(0, -0.035f, 0), new Vector3(1.15f, 0.015f, 0.32f), r < 0.2 ? dead : lit);
                }
        }

        // ---------------------------------------------------------------- clutter
        static void Clutter(Level lv, Transform root, System.Random rnd)
        {
            var pf = new List<GameObject>();
            foreach (var n in CLUTTER) { var g = PropLinks.Get(n); if (g != null) pf.Add(g); }
            var rubble = PropLinks.Get("clutter_rubble");
            if (pf.Count == 0) return;
            for (int y = 1; y < lv.H - 1; y++)
                for (int x = 1; x < lv.W - 1; x++)
                {
                    var t = new Vector2Int(x, y);
                    if (!lv.InB(t) || lv.IsWall(t) || lv.IsVent(t) || lv.IsProp(t)) continue;
                    int g = MXData.Grid[x, y];
                    if (g == 3 || g == 4) continue;
                    // mostly against walls, where junk ends up
                    bool byWall = lv.IsWall(t + Vector2Int.up) || lv.IsWall(t + Vector2Int.down) || lv.IsWall(t + Vector2Int.left) || lv.IsWall(t + Vector2Int.right);
                    double chance = byWall ? 0.1 : 0.02;
                    if (rnd.NextDouble() > chance) continue;
                    bool ind = INDUSTRIAL.Contains(MXData.Theme[x, y]);
                    var src = ind && rubble != null && rnd.NextDouble() < 0.25 ? rubble : pf[rnd.Next(pf.Count)];
                    var o = Object.Instantiate(src, root);
                    o.name = "clutter";
                    foreach (var c in o.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
                    o.transform.position = MX.W(t) + new Vector3((float)(rnd.NextDouble() - 0.5) * 1.1f, 0.0f, (float)(rnd.NextDouble() - 0.5) * 1.1f);
                    o.transform.rotation = Quaternion.Euler(0, (float)rnd.NextDouble() * 360f, 0);
                    foreach (var r in o.GetComponentsInChildren<Renderer>()) r.gameObject.isStatic = true;
                }
        }

        // ---------------------------------------------------------------- floor cables in industrial rooms
        static void Cables(Level lv, Transform root, System.Random rnd)
        {
            var rubber = MX.Mat(new Color(0.05f, 0.05f, 0.06f), 0.35f);
            var orange = MX.Mat(new Color(0.75f, 0.32f, 0.05f), 0.35f);
            for (int y = 1; y < lv.H - 1; y++)
                for (int x = 1; x < lv.W - 1; x++)
                {
                    var t = new Vector2Int(x, y);
                    if (!lv.InB(t) || lv.IsWall(t) || !INDUSTRIAL.Contains(MXData.Theme[x, y]) || rnd.NextDouble() > 0.035) continue;
                    // a cable that wanders across a couple of tiles
                    Vector3 p = MX.W(t, 0.025f);
                    float heading = (float)rnd.NextDouble() * 360f;
                    var m = rnd.NextDouble() < 0.3 ? orange : rubber;
                    for (int i = 0; i < 14; i++)
                    {
                        heading += (float)(rnd.NextDouble() - 0.5) * 50f;
                        var next = p + Quaternion.Euler(0, heading, 0) * Vector3.forward * 0.32f;
                        var nt = MX.Tile(next);
                        if (!lv.InB(nt) || lv.IsWall(nt)) break;
                        var seg = MX.Prim(PrimitiveType.Cylinder, root, (p + next) * 0.5f, new Vector3(0.045f, 0.17f, 0.045f), m);
                        seg.transform.rotation = Quaternion.LookRotation(next - p) * Quaternion.Euler(90, 0, 0);
                        p = next;
                    }
                }
        }
    }
}
