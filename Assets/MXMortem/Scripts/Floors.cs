// MX Mortem - upper floors (Project Playtime style): walkable decks high over the rooms, reached by stairs.
// Map keys:
//   "decks":  [x0, y0, x1, y1, height]                  a raised floor over those tiles (walls cut through it)
//   "stairs": [x0, y0, x1, y1, "+x"|"-x"|"+y"|"-y", deck] a flight rising in that direction, from the floor at
//                                                         its low end up to the deck at its high end
// The MXs path over both floors (Pathfinder links the foot and the head of every flight), so climbing never
// shakes them off - but a grapple hook up to a deck does buy you time while they run round to the stairs.
using System.Collections.Generic;
using UnityEngine;

namespace MXMortem
{
    public static class Floors
    {
        public const float DECK_H = 5.6f;   // high enough for the tallest MX to walk underneath

        // height of the deck over tile t from the map data (0 = none); usable before Build runs
        public static float DeckHAt(Level lv, Vector2Int t)
        {
            if (!J.Has(MXData.Map, "decks") || lv.IsWall(t)) return 0f;
            float best = 0f; var decks = J.L(MXData.Map["decks"]);
            for (int i = 0; i < decks.Count; i++)
            {
                var l = J.L(decks[i]);
                int x0 = Mathf.Min(J.I(l[0]), J.I(l[2])), y0 = Mathf.Min(J.I(l[1]), J.I(l[3])), x1 = Mathf.Max(J.I(l[0]), J.I(l[2])), y1 = Mathf.Max(J.I(l[1]), J.I(l[3]));
                if (t.x >= x0 && t.x <= x1 && t.y >= y0 && t.y <= y1) best = l.Count > 4 ? J.F(l[4]) : DECK_H;
            }
            return best;
        }

        public static void Build(Level lv)
        {
            lv.deck = new int[lv.W, lv.H];
            lv.deckH.Clear(); lv.stairs.Clear();
            if (!J.Has(MXData.Map, "decks")) return;
            var root = new GameObject("Floors").transform; root.SetParent(lv.transform, false);
            var grate = MX.Mat(new Color(0.26f, 0.27f, 0.29f), 0.45f, 0f, 0.8f);
            var under = MX.Mat(new Color(0.16f, 0.16f, 0.18f), 0.4f, 0f, 0.6f);
            var rail = MX.Mat(new Color(0.85f, 0.72f, 0.12f), 0.55f, 0f, 0.5f);
            var steel = MX.Mat(new Color(0.35f, 0.36f, 0.38f), 0.5f, 0f, 0.9f);
            var stepM = MX.Mat(new Color(0.3f, 0.31f, 0.33f), 0.45f, 0f, 0.8f);
            var yel = MX.Mat(new Color(0.95f, 0.75f, 0.1f), 0.45f);
            var lamp = MX.Mat(new Color(1f, 0.85f, 0.55f), 0.4f, 2.6f);

            // ---------------- decks
            var decks = J.L(MXData.Map["decks"]);
            var rects = new List<RectInt>();
            for (int i = 0; i < decks.Count; i++)
            {
                var l = J.L(decks[i]);
                int x0 = Mathf.Min(J.I(l[0]), J.I(l[2])), y0 = Mathf.Min(J.I(l[1]), J.I(l[3])), x1 = Mathf.Max(J.I(l[0]), J.I(l[2])), y1 = Mathf.Max(J.I(l[1]), J.I(l[3]));
                float h = l.Count > 4 ? J.F(l[4]) : DECK_H;
                lv.deckH.Add(h);
                rects.Add(new RectInt(x0, y0, x1 - x0 + 1, y1 - y0 + 1));
                for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++)
                    { var t = new Vector2Int(x, y); if (lv.InB(t) && !lv.IsWall(t)) lv.deck[x, y] = i + 1; }
            }
            // ---------------- stairs (registered first so the deck railings leave their heads open)
            var stairHeads = new HashSet<Vector2Int>();
            var stairFoot = new HashSet<Vector2Int>();
            if (J.Has(MXData.Map, "stairs"))
                foreach (var o in J.L(MXData.Map["stairs"]))
                {
                    var l = J.L(o);
                    int x0 = Mathf.Min(J.I(l[0]), J.I(l[2])), y0 = Mathf.Min(J.I(l[1]), J.I(l[3])), x1 = Mathf.Max(J.I(l[0]), J.I(l[2])), y1 = Mathf.Max(J.I(l[1]), J.I(l[3]));
                    string dir = J.S(l[4]); int di = J.I(l[5]);
                    if (di < 0 || di >= lv.deckH.Count) continue;
                    float h = lv.deckH[di];
                    Vector2Int up = dir == "+x" ? Vector2Int.right : dir == "-x" ? Vector2Int.left : dir == "+y" ? Vector2Int.up : Vector2Int.down;
                    bool alongX = up.x != 0;
                    int len = alongX ? x1 - x0 + 1 : y1 - y0 + 1;
                    int wid = alongX ? y1 - y0 + 1 : x1 - x0 + 1;
                    // the low end and high end tiles of the flight, in the middle of its width
                    Vector2Int mid = new Vector2Int(alongX ? 0 : (x0 + x1) / 2, alongX ? (y0 + y1) / 2 : 0);
                    Vector2Int lowT, highT;
                    if (dir == "+x") { lowT = new Vector2Int(x0, mid.y); highT = new Vector2Int(x1, mid.y); }
                    else if (dir == "-x") { lowT = new Vector2Int(x1, mid.y); highT = new Vector2Int(x0, mid.y); }
                    else if (dir == "+y") { lowT = new Vector2Int(mid.x, y0); highT = new Vector2Int(mid.x, y1); }
                    else { lowT = new Vector2Int(mid.x, y1); highT = new Vector2Int(mid.x, y0); }
                    var st = new Level.Stair { bottom = lowT - up, top = highT + up, deck = di, len = len + 1 };
                    lv.stairs.Add(st);
                    for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++) { var t = new Vector2Int(x, y); if (lv.InB(t)) { lv.dynBlock[x, y] = true; lv.staticBlock[x, y] = true; stairFoot.Add(t); } }
                    for (int k = -wid; k <= wid; k++) stairHeads.Add(st.top + (alongX ? new Vector2Int(0, k) : new Vector2Int(k, 0)) - up * 0);
                    // geometry: a hidden ramp to walk on, steps and stringers to look at
                    Vector3 lowEdge = (MX.W(lowT) - new Vector3(up.x, 0, -up.y) * MX.S * 0.5f);
                    Vector3 highEdge = (MX.W(highT) + new Vector3(up.x, 0, -up.y) * MX.S * 0.5f);
                    Vector3 fwd = new Vector3(up.x, 0, -up.y);
                    Vector3 side = new Vector3(fwd.z, 0, -fwd.x);
                    Vector3 centreW = alongX ? new Vector3(0, 0, MX.W(new Vector2((x0 + x1) * 0.5f, (y0 + y1) * 0.5f)).z) : new Vector3(MX.W(new Vector2((x0 + x1) * 0.5f, (y0 + y1) * 0.5f)).x, 0, 0);
                    Vector3 a = lowEdge, b = highEdge;
                    if (alongX) { a.z = centreW.z; b.z = centreW.z; } else { a.x = centreW.x; b.x = centreW.x; }
                    b.y = h;
                    float run = len * MX.S, width = wid * MX.S - 0.1f;
                    var ramp = new GameObject("stair_ramp").transform; ramp.SetParent(root, false);
                    // the walkable ramp runs on past the foot underground, so there is no lip to jump over, and it is thick
                    Vector3 rdir = (b - a).normalized;
                    Vector3 ra = a - rdir * 1.4f;
                    ramp.position = (ra + b) * 0.5f;
                    ramp.rotation = Quaternion.LookRotation(b - ra);
                    var rc = ramp.gameObject.AddComponent<BoxCollider>();
                    rc.size = new Vector3(width, 0.4f, Vector3.Distance(ra, b)); rc.center = new Vector3(0, -0.2f, 0);
                    int steps = Mathf.CeilToInt(h / 0.28f);
                    for (int s = 0; s < steps; s++)
                    {
                        float f0 = s / (float)steps, f1 = (s + 1f) / steps;
                        float sy = h * f1;
                        Vector3 c = Vector3.Lerp(a, b, (f0 + f1) * 0.5f); c.y = sy - 0.14f;
                        var g = MX.Prim(PrimitiveType.Cube, root, c, Vector3.one, stepM);
                        g.transform.rotation = Quaternion.LookRotation(fwd);
                        g.transform.localScale = new Vector3(width, 0.28f, run / steps + 0.02f);
                        if (s % 3 == 0)
                        {
                            var n = MX.Prim(PrimitiveType.Cube, root, c + Vector3.up * 0.145f + fwd * (run / steps * 0.45f), Vector3.one, yel);
                            n.transform.rotation = Quaternion.LookRotation(fwd); n.transform.localScale = new Vector3(width, 0.01f, 0.06f);
                        }
                    }
                    foreach (float sd in new[] { -1f, 1f })
                    {
                        Vector3 so = side * (width * 0.5f + 0.06f) * sd;
                        var str = MX.Prim(PrimitiveType.Cube, root, (a + b) * 0.5f + so + Vector3.down * 0.25f, Vector3.one, steel);
                        str.transform.rotation = Quaternion.LookRotation(b - a); str.transform.localScale = new Vector3(0.12f, 0.6f, Vector3.Distance(a, b));
                        var hr = MX.Prim(PrimitiveType.Cube, root, (a + b) * 0.5f + so + Vector3.up * 1.0f, Vector3.one, rail, true);
                        hr.transform.rotation = Quaternion.LookRotation(b - a); hr.transform.localScale = new Vector3(0.07f, 0.07f, Vector3.Distance(a, b));
                        var guard = new GameObject("stair_guard").transform; guard.SetParent(root, false);
                        guard.position = (a + b) * 0.5f + so + Vector3.up * 0.55f; guard.rotation = Quaternion.LookRotation(b - a);
                        var gc = guard.gameObject.AddComponent<BoxCollider>(); gc.size = new Vector3(0.1f, 1.1f, Vector3.Distance(a, b));
                        for (int s = 1; s < 6; s++)
                        {
                            Vector3 pp = Vector3.Lerp(a, b, s / 6f) + so;
                            MX.Prim(PrimitiveType.Cylinder, root, pp + Vector3.up * 0.5f, new Vector3(0.05f, 0.5f, 0.05f), rail);
                        }
                    }
                }

            // ---------------- stairwells: no deck over a flight, so there is a real hole to climb up through
            foreach (var t in stairFoot) if (lv.InB(t)) lv.deck[t.x, t.y] = 0;
            // a crawl vent that opens inside a deck is a drop hole too: step on it and you fall into the vent below
            for (int y = 0; y < lv.H; y++)
                for (int x = 0; x < lv.W; x++)
                    if (lv.deck[x, y] != 0 && lv.IsVent(new Vector2Int(x, y))) lv.deck[x, y] = 0;

            // ---------------- deck slabs, railings, posts and lamps underneath
            for (int i = 0; i < rects.Count; i++)
            {
                var r = rects[i]; float h = lv.deckH[i];
                Vector3 c0 = MX.W(new Vector2(r.xMin, r.yMin)), c1 = MX.W(new Vector2(r.xMax - 1, r.yMax - 1));
                Vector3 c = (c0 + c1) * 0.5f; float sx = r.width * MX.S, sz = r.height * MX.S;
                // slab built row by row from runs of deck tiles, leaving the stairwell holes open
                for (int y = r.yMin; y < r.yMax; y++)
                    for (int x = r.xMin; x < r.xMax; )
                    {
                        if (lv.deck[x, y] != i + 1) { x++; continue; }
                        int xe = x; while (xe + 1 < r.xMax && lv.deck[xe + 1, y] == i + 1) xe++;
                        Vector3 a0 = MX.W(new Vector2Int(x, y)), a1 = MX.W(new Vector2Int(xe, y));
                        Vector3 m = (a0 + a1) * 0.5f; float w = (xe - x + 1) * MX.S;
                        MX.Prim(PrimitiveType.Cube, root, new Vector3(m.x, h - 0.12f, m.z), new Vector3(w, 0.24f, MX.S), grate, true);
                        MX.Prim(PrimitiveType.Cube, root, new Vector3(m.x, h - 0.42f, m.z), new Vector3(Mathf.Max(0.2f, w - 0.2f), 0.36f, MX.S - 0.04f), under);
                        x = xe + 1;
                    }
                for (int y = r.yMin; y < r.yMax; y++)
                    for (int x = r.xMin; x < r.xMax; x++)
                    {
                        var t = new Vector2Int(x, y);
                        if (lv.deck[x, y] != i + 1) continue;
                        foreach (var d in new[] { Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down })
                        {
                            var n = t + d;
                            if (!lv.InB(n) || lv.IsWall(n) || lv.deck[n.x, n.y] != 0) continue;   // wall or more deck: no rail
                            if (stairFoot.Contains(n)) continue;                                   // the head of a flight stays open
                            Vector3 e = MX.W(t) + new Vector3(d.x, 0, -d.y) * MX.S * 0.5f; e.y = h;
                            Vector3 along = new Vector3(d.y, 0, d.x);
                            var seg = new GameObject("deck_rail").transform; seg.SetParent(root, false);
                            seg.position = e; seg.rotation = Quaternion.LookRotation(new Vector3(d.x, 0, -d.y));
                            MX.Prim(PrimitiveType.Cube, seg, new Vector3(0, 1.05f, -0.05f), new Vector3(MX.S + 0.04f, 0.07f, 0.07f), rail);
                            MX.Prim(PrimitiveType.Cube, seg, new Vector3(0, 0.55f, -0.05f), new Vector3(MX.S + 0.04f, 0.05f, 0.05f), rail);
                            MX.Prim(PrimitiveType.Cube, seg, new Vector3(0, 0.08f, -0.05f), new Vector3(MX.S + 0.04f, 0.16f, 0.03f), yel);
                            MX.Prim(PrimitiveType.Cube, seg, new Vector3(-MX.S * 0.5f, 0.55f, -0.05f), new Vector3(0.06f, 1.1f, 0.06f), rail);
                            var bc = seg.gameObject.AddComponent<BoxCollider>(); bc.center = new Vector3(0, 0.6f, -0.05f); bc.size = new Vector3(MX.S, 1.2f, 0.12f);
                            string pv; if (MXData.Props.TryGetValue(n, out pv) && pv == "seat") { bc.center = new Vector3(0, 1.3f, -0.05f); bc.size = new Vector3(MX.S, 2.6f, 0.12f); }   // theater: nobody hops from the balcony onto the seats
                            seg.gameObject.layer = 2;   // a railing stops your body, but it is not a wall: casts (and the grapple) skip layer 2
                            // a post down to the floor every third edge tile (blocks that floor tile for the MXs)
                            if (((x + y) % 3) == 0)
                            {
                                var pt = new GameObject("deck_post").transform; pt.SetParent(root, false); pt.position = MX.W(t);
                                MX.Prim(PrimitiveType.Cylinder, pt, new Vector3(0, (h - 0.3f) * 0.5f, 0), new Vector3(0.36f, (h - 0.3f) * 0.5f, 0.36f), steel, true);
                                lv.dynBlock[x, y] = true; lv.staticBlock[x, y] = true;
                            }
                        }
                        if (((x * 7 + y * 3) % 9) == 0)
                            MX.Prim(PrimitiveType.Cube, root, MX.W(t, h - 0.65f), new Vector3(0.9f, 0.06f, 0.25f), lamp);   // strip lights under the deck
                    }
                var ul = new GameObject("deck_light").AddComponent<Light>(); ul.transform.SetParent(root, false);
                ul.transform.position = new Vector3(c.x, h - 1.2f, c.z); ul.type = LightType.Point; ul.range = Mathf.Max(sx, sz) * 0.6f; ul.intensity = 1.1f;
                ul.color = new Color(1f, 0.85f, 0.6f); ul.shadows = LightShadows.None;
            }
        }
    }
}
