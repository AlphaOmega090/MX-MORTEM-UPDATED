// MX Mortem - grid A* for the MX units (the map is a 112 x 72 tile grid)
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

        public static List<Vector2Int> Find(Vector2Int a, Vector2Int b, int maxNodes = 6000)
        {
            var lv = Level.I;
            int W = lv.W, H = lv.H;
            if (g == null || g.Length != W * H)
            {
                g = new float[W * H];
                from = new int[W * H];
                stamp = new int[W * H];
            }
            if (!lv.Walkable(b)) b = NearestWalkable(b);
            if (!lv.Walkable(a)) a = NearestWalkable(a);
            cur++;
            open.Clear();
            int si = a.y * W + a.x, gi = b.y * W + b.x;
            g[si] = 0f; from[si] = -1; stamp[si] = cur;
            open.Push(Vector2Int.Distance(a, b), si);
            int expanded = 0;
            bool found = false;
            while (open.Count > 0 && expanded < maxNodes)
            {
                int ci = open.Pop();
                if (ci == gi) { found = true; break; }
                expanded++;
                var c = new Vector2Int(ci % W, ci / W);
                for (int k = 0; k < 8; k++)
                {
                    var d = N8[k];
                    var n = c + d;
                    if (!lv.Walkable(n)) continue;
                    if (k >= 4 && (!lv.Walkable(new Vector2Int(c.x + d.x, c.y)) || !lv.Walkable(new Vector2Int(c.x, c.y + d.y)))) continue;
                    int ni = n.y * W + n.x;
                    float ng = g[ci] + (k >= 4 ? 1.414f : 1f);
                    if (stamp[ni] == cur && ng >= g[ni]) continue;
                    stamp[ni] = cur;
                    g[ni] = ng;
                    from[ni] = ci;
                    open.Push(ng + Vector2Int.Distance(n, b), ni);
                }
            }
            var path = new List<Vector2Int>();
            if (!found) return path;
            int x = gi;
            while (x != -1 && x != si)
            {
                path.Add(new Vector2Int(x % W, x / W));
                x = from[x];
            }
            path.Reverse();
            return path;
        }

        public static Vector2Int NearestWalkable(Vector2Int t)
        {
            var lv = Level.I;
            for (int r = 0; r < 6; r++)
                for (int dy = -r; dy <= r; dy++)
                    for (int dx = -r; dx <= r; dx++)
                    {
                        var n = new Vector2Int(t.x + dx, t.y + dy);
                        if (lv.Walkable(n)) return n;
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
