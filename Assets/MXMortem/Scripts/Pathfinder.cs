// MX Mortem - A* for the MX units over the tile grid, on two floors: the ground and the raised decks.
// A path is a list of (x, y, floor). Stairs link the tile at the foot of a flight to the tile at its head.
using System.Collections.Generic;
using UnityEngine;

namespace MXMortem
{
    public static class Pathfinder
    {
        static readonly Vector2Int[] N8 = {
            new Vector2Int(1, 0), new Vector2Int(-1, 0), new Vector2Int(0, 1), new Vector2Int(0, -1),
            new Vector2Int(1, 1), new Vector2Int(1, -1), new Vector2Int(-1, 1), new Vector2Int(-1, -1) };

        static float[] g;
        static int[] from;
        static int[] stamp;
        static int cur;
        static Dictionary<int, List<KeyValuePair<int, float>>> links;
        static int linkCount = -1;

        class Heap
        {
            readonly List<KeyValuePair<float, int>> a = new List<KeyValuePair<float, int>>();
            public int Count { get { return a.Count; } }
            public void Clear() { a.Clear(); }
            public void Push(float k, int v)
            {
                a.Add(new KeyValuePair<float, int>(k, v));
                int i = a.Count - 1;
                while (i > 0)
                {
                    int p = (i - 1) / 2;
                    if (a[p].Key <= a[i].Key) break;
                    var t = a[p]; a[p] = a[i]; a[i] = t;
                    i = p;
                }
            }
            public int Pop()
            {
                int r = a[0].Value;
                a[0] = a[a.Count - 1];
                a.RemoveAt(a.Count - 1);
                int i = 0;
                while (true)
                {
                    int l = i * 2 + 1, rr = l + 1, m = i;
                    if (l < a.Count && a[l].Key < a[m].Key) m = l;
                    if (rr < a.Count && a[rr].Key < a[m].Key) m = rr;
                    if (m == i) break;
                    var t = a[m]; a[m] = a[i]; a[i] = t;
                    i = m;
                }
                return r;
            }
        }
        static readonly Heap open = new Heap();

        // SESSION QF: enemies treat prop tiles as solid furniture. Off by default so the player's own
        // routes and everything else keep working exactly as before.
        public static bool avoidProps;

        static void Links(Level lv)
        {
            if (links != null && linkCount == lv.stairs.Count) return;
            links = new Dictionary<int, List<KeyValuePair<int, float>>>();
            int WH = lv.W * lv.H;
            foreach (var s in lv.stairs)
            {
                int lo = s.bottom.y * lv.W + s.bottom.x, hi = WH + s.top.y * lv.W + s.top.x;
                Add(lo, hi, s.len); Add(hi, lo, s.len);
            }
            linkCount = lv.stairs.Count;
        }
        static void Add(int a, int b, float c)
        {
            if (!links.TryGetValue(a, out var l)) links[a] = l = new List<KeyValuePair<int, float>>();
            l.Add(new KeyValuePair<int, float>(b, c));
        }

        // the old one-floor call, kept for anything that still walks the ground only
        public static List<Vector2Int> Find(Vector2Int a, Vector2Int b, int maxNodes = 6000)
        {
            var r = new List<Vector2Int>();
            foreach (var p in Find(a, 0, b, 0, maxNodes)) r.Add(new Vector2Int(p.x, p.y));
            return r;
        }

        public static List<Vector3Int> Find(Vector2Int a, int aL, Vector2Int b, int bL, int maxNodes = 9000)
        {
            var lv = Level.I;
            int W = lv.W, H = lv.H, WH = W * H;
            if (g == null || g.Length != WH * 2)
            {
                g = new float[WH * 2];
                from = new int[WH * 2];
                stamp = new int[WH * 2];
            }
            Links(lv);
            if (!lv.Walk(b, bL)) { b = NearestWalk(b, bL); if (!lv.Walk(b, bL)) { bL = 0; b = NearestWalkable(b); } }
            if (!lv.Walk(a, aL)) { a = NearestWalk(a, aL); if (!lv.Walk(a, aL)) { aL = 0; a = NearestWalkable(a); } }
            cur++;
            open.Clear();
            int si = aL * WH + a.y * W + a.x, gi = bL * WH + b.y * W + b.x;
            g[si] = 0f; from[si] = -1; stamp[si] = cur;
            open.Push(Vector2Int.Distance(a, b), si);
            int expanded = 0;
            bool found = false;
            while (open.Count > 0 && expanded < maxNodes)
            {
                int ci = open.Pop();
                if (ci == gi) { found = true; break; }
                expanded++;
                int L = ci / WH, cc = ci % WH;
                var c = new Vector2Int(cc % W, cc / W);
                for (int k = 0; k < 8; k++)
                {
                    var d = N8[k];
                    var n = c + d;
                    if (!lv.Walk(n, L)) continue;
                    if (avoidProps && lv.IsProp(n)) continue;
                    if (k >= 4 && (!lv.Walk(new Vector2Int(c.x + d.x, c.y), L) || !lv.Walk(new Vector2Int(c.x, c.y + d.y), L))) continue;
                    Relax(ci, L * WH + n.y * W + n.x, g[ci] + (k >= 4 ? 1.414f : 1f), n, b);
                }
                if (links.TryGetValue(ci, out var ls))
                    foreach (var kv in ls)
                    {
                        int nc = kv.Key % WH;
                        Relax(ci, kv.Key, g[ci] + kv.Value, new Vector2Int(nc % W, nc / W), b);
                    }
            }
            var path = new List<Vector3Int>();
            if (!found) return path;
            int x = gi;
            while (x != -1 && x != si)
            {
                int xc = x % WH;
                path.Add(new Vector3Int(xc % W, xc / W, x / WH));
                x = from[x];
            }
            path.Reverse();
            return path;
        }

        static void Relax(int ci, int ni, float ng, Vector2Int n, Vector2Int b)
        {
            if (stamp[ni] == cur && ng >= g[ni]) return;
            stamp[ni] = cur;
            g[ni] = ng;
            from[ni] = ci;
            open.Push(ng + Vector2Int.Distance(n, b), ni);
        }

        public static Vector2Int NearestWalkable(Vector2Int t) { return NearestWalk(t, 0); }

        public static Vector2Int NearestWalk(Vector2Int t, int L)
        {
            var lv = Level.I;
            for (int r = 0; r < 6; r++)
                for (int dy = -r; dy <= r; dy++)
                    for (int dx = -r; dx <= r; dx++)
                    {
                        var n = new Vector2Int(t.x + dx, t.y + dy);
                        if (lv.Walk(n, L) && !(avoidProps && lv.IsProp(n))) return n;
                    }
            return t;
        }

        public static Vector2Int RandomIn(RectInt r)
        {
            var lv = Level.I;
            for (int i = 0; i < 40; i++)
            {
                var t = new Vector2Int(Random.Range(r.x, r.x + r.width), Random.Range(r.y, r.y + r.height));
                if (lv.Walkable(t)) return t;
            }
            return NearestWalkable(new Vector2Int(r.x + r.width / 2, r.y + r.height / 2));
        }
    }
}
