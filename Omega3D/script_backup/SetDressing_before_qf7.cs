// MX Mortem - architectural set dressing.
// Adds the small layered details that make a procedural room read as a real place:
// skirting boards, panel seams, conduit, ceiling pipe runs, floor grime and light strips.
// Everything is accumulated into a handful of meshes so it stays cheap on WebGL.
using System.Collections.Generic;
using UnityEngine;

namespace MXMortem
{
    public static class SetDressing
    {
        static float Hash(int x, int y, int s)
        {
            unchecked
            {
                int h = x * 92837111 ^ y * 689287499 ^ s * 283923481;
                h ^= h >> 15; h *= -2048144777; h ^= h >> 13;
                return (h & 0x7fffffff) / 2147483647f;
            }
        }

        class Batch
        {
            readonly List<Vector3> v = new List<Vector3>();
            readonly List<Vector3> n = new List<Vector3>();
            readonly List<Vector2> uv = new List<Vector2>();
            readonly List<int> t = new List<int>();

            void Vert(Vector3 p, Vector3 nn, Vector2 q)
            {
                v.Add(p); n.Add(nn); uv.Add(q);
            }

            public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 nn, Vector2 q0, Vector2 q1)
            {
                if (Vector3.Dot(Vector3.Cross(b - a, c - a), nn) < 0f) { var z = b; b = d; d = z; }
                int i = v.Count;
                Vert(a, nn, q0); Vert(b, nn, new Vector2(q1.x, q0.y));
                Vert(c, nn, q1); Vert(d, nn, new Vector2(q0.x, q1.y));
                t.Add(i); t.Add(i + 1); t.Add(i + 2);
                t.Add(i); t.Add(i + 2); t.Add(i + 3);
            }

            public void Box(Vector3 c, Vector3 s, Vector2 tile)
            {
                Vector3 h = s * 0.5f;
                Vector3 dx = Vector3.right * h.x, dy = Vector3.up * h.y, dz = Vector3.forward * h.z;
                Quad(c - dx - dy + dz, c + dx - dy + dz, c + dx + dy + dz, c - dx + dy + dz, Vector3.forward, Vector2.zero, tile);
                Quad(c + dx - dy - dz, c - dx - dy - dz, c - dx + dy - dz, c + dx + dy - dz, Vector3.back, Vector2.zero, tile);
                Quad(c + dx - dy + dz, c + dx - dy - dz, c + dx + dy - dz, c + dx + dy + dz, Vector3.right, Vector2.zero, tile);
                Quad(c - dx - dy - dz, c - dx - dy + dz, c - dx + dy + dz, c - dx + dy - dz, Vector3.left, Vector2.zero, tile);
                Quad(c - dx + dy + dz, c + dx + dy + dz, c + dx + dy - dz, c - dx + dy - dz, Vector3.up, Vector2.zero, tile);
                Quad(c - dx - dy - dz, c + dx - dy - dz, c + dx - dy + dz, c - dx - dy + dz, Vector3.down, Vector2.zero, tile);
            }

            public void Make(string name, Transform parent, Material mat)
            {
                if (t.Count == 0) return;
                var mesh = new Mesh { name = name };
                mesh.SetVertices(v); mesh.SetNormals(n); mesh.SetUVs(0, uv); mesh.SetTriangles(t, 0);
                mesh.RecalculateBounds();
                var go = new GameObject(name);
                go.transform.SetParent(parent, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                go.AddComponent<MeshRenderer>().sharedMaterial = mat;
                MX.SetLayer(go, 0);
            }
        }

        public static void Build(Level lv)
        {
            if (lv == null) return;
            var root = new GameObject("SetDressing").transform;
            root.SetParent(lv.transform, false);

            var trim = new Batch();     // skirting, panel seams, conduit boxes
            var grime = new Batch();    // scuffs and stains on the floor
            var pipes = new Batch();    // overhead pipe runs and hangers
            var neonGreen = new Batch();
            var neonRed = new Batch();
            var neonCyan = new Batch();  // emissive light strips, grouped by colour
            float hs = MX.S * 0.5f;
            Vector2Int[] dirs = { new Vector2Int(1, 0), new Vector2Int(-1, 0), new Vector2Int(0, 1), new Vector2Int(0, -1) };

            for (int y = 0; y < lv.H; y++)
                for (int x = 0; x < lv.W; x++)
                {
                    var tile = new Vector2Int(x, y);
                    if (lv.IsWall(tile) || lv.IsVent(tile)) continue;
                    int th = MXData.Theme[x, y];
                    Vector3 c = MX.W(tile);
                    float ceil = lv.Ceil(tile);
                    float h = Hash(x, y, 1);

                    // floor wear: a subtle dark patch, never on every tile
                    if (h < 0.11f)
                    {
                        float w = MX.S * (0.42f + h * 1.6f);
                        Vector3 o = new Vector3((Hash(x, y, 5) - 0.5f) * 0.5f, 0f, (Hash(x, y, 9) - 0.5f) * 0.5f);
                        grime.Quad(c + o + new Vector3(-w, 0.014f, -w), c + o + new Vector3(w, 0.014f, -w),
                                   c + o + new Vector3(w, 0.014f, w), c + o + new Vector3(-w, 0.014f, w),
                                   Vector3.up, Vector2.zero, Vector2.one);
                    }

                    // overhead conduit: a pair of thin pipes with a hanger, running along the tile
                    if (h > 0.83f && !ProductionHall.IsHall(th))
                    {
                        bool alongX = Hash(x, y, 12) > 0.5f;
                        Vector3 size = alongX ? new Vector3(MX.S, 0.07f, 0.07f) : new Vector3(0.07f, 0.07f, MX.S);
                        Vector3 pp = c + Vector3.up * (ceil - 0.42f) + new Vector3(0f, 0f, (Hash(x, y, 13) - 0.5f) * 1.6f);
                        pipes.Box(pp, size, new Vector2(2f, 1f));
                        pipes.Box(pp + new Vector3(alongX ? 0f : 0.22f, 0.14f, alongX ? 0.22f : 0f),
                                  new Vector3(0.05f, 0.28f, 0.05f), Vector2.one);
                        if (Hash(x, y, 17) > 0.6f) pipes.Box(pp + Vector3.right * (alongX ? 0.28f : 0f) + Vector3.forward * (alongX ? 0f : 0.28f),
                                  new Vector3(0.12f, 0.14f, 0.12f), Vector2.one);
                    }

                    // emissive strip above the wall line in themed interiors
                    if (h > 0.93f && !ProductionHall.IsHall(th))
                    {
                        Batch neon = th == 32 ? neonGreen : (th == 19 ? neonRed : neonCyan);
                        neon.Quad(c + new Vector3(-hs * 0.8f, ceil - 0.16f, hs - 0.03f),
                                  c + new Vector3(hs * 0.8f, ceil - 0.16f, hs - 0.03f),
                                  c + new Vector3(hs * 0.8f, ceil - 0.08f, hs - 0.03f),
                                  c + new Vector3(-hs * 0.8f, ceil - 0.08f, hs - 0.03f),
                                  Vector3.back, Vector2.zero, new Vector2(2f, 0.4f));
                    }

                    // edges onto a wall: skirting board, a vertical panel seam, and the odd conduit box
                    foreach (var dir in dirs)
                    {
                        var nb = tile + dir;
                        if (!lv.IsWall(nb)) continue;
                        Vector3 nrm = new Vector3(-dir.x, 0f, dir.y);
                        Vector3 ec = c + new Vector3(dir.x * hs, 0f, -dir.y * hs);
                        Vector3 side = new Vector3(dir.y, 0f, dir.x) * hs;
                        Vector3 a = ec - side, b = ec + side;
                        trim.Quad(a + Vector3.up * 0.015f, b + Vector3.up * 0.015f,
                                  b + Vector3.up * 0.16f, a + Vector3.up * 0.16f,
                                  nrm, Vector2.zero, new Vector2(1f, 0.3f));
                        // dark reveal line where the wall meets the skirting
                        trim.Quad(a + Vector3.up * 0.16f, b + Vector3.up * 0.16f,
                                  b + Vector3.up * 0.185f, a + Vector3.up * 0.185f,
                                  nrm, Vector2.zero, new Vector2(1f, 0.05f));
                        float eh = Hash(x, y, dir.x * 7 + dir.y * 11 + 20);
                        if (eh > 0.72f)
                        {
                            Vector3 mid = ec + Vector3.up * (1.1f + eh * 0.6f) + nrm * 0.035f;
                            Vector3 across = side.normalized * 0.22f;
                            trim.Quad(mid - across - Vector3.up * 0.18f, mid + across - Vector3.up * 0.18f,
                                      mid + across + Vector3.up * 0.18f, mid - across + Vector3.up * 0.18f,
                                      nrm, Vector2.zero, Vector2.one);
                        }
                    }
                }

            trim.Make("Trim", root, MX.Mat(new Color(0.16f, 0.16f, 0.18f), 0.45f, 0f, 0.15f));
            grime.Make("Grime", root, MX.Mat(new Color(0.13f, 0.12f, 0.11f), 0.9f));
            pipes.Make("Conduit", root, MX.Mat(new Color(0.34f, 0.36f, 0.39f), 0.35f, 0f, 0.7f));
            neonGreen.Make("LightStripsGreen", root, MX.Mat(new Color(0.2f, 1f, 0.45f), 0.5f, 2.4f));
            neonRed.Make("LightStripsRed", root, MX.Mat(new Color(1f, 0.25f, 0.12f), 0.5f, 2.4f));
            neonCyan.Make("LightStripsCyan", root, MX.Mat(new Color(0.5f, 0.85f, 1f), 0.5f, 2.2f));
        }
    }
}
