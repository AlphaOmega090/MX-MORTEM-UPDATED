// MX Mortem - real 3D decoration pieces (RenderCrate Modern Industrial Pack) from Resources/Decor:
// wall pipe clusters, copper pipes, wall power cables and ceiling ducts. Falls back to the built-in shapes when missing.
using System.Collections.Generic;
using UnityEngine;

namespace MXMortem
{
    public static class Decor
    {
        static readonly Dictionary<string, GameObject> cache = new Dictionary<string, GameObject>();
        static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();
        static Shader lit;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { cache.Clear(); mats.Clear(); lit = null; }

        public static GameObject Get(string name)
        {
            GameObject g;
            if (!cache.TryGetValue(name, out g)) { g = Resources.Load<GameObject>("Decor/" + name); cache[name] = g; }
            return g;
        }

        static Vector3 Axis(int i) { return i == 0 ? Vector3.right : i == 1 ? Vector3.up : Vector3.forward; }
        static float Comp(Vector3 v, int i) { return i == 0 ? v.x : i == 1 ? v.y : v.z; }

        // rotation that turns the model's axis 'toY' upright and its axis 'toZ' into the wall
        static Quaternion Orient(int toY, int toZ)
        {
            return Quaternion.Inverse(Quaternion.LookRotation(Axis(toZ), Axis(toY)));
        }

        static Bounds Measure(Transform g, Transform space)
        {
            var b = new Bounds();
            bool any = false;
            foreach (var r in g.GetComponentsInChildren<Renderer>())
            {
                var wb = r.bounds;
                Vector3 c = wb.center, e = wb.extents;
                for (int i = 0; i < 8; i++)
                {
                    var p = space.InverseTransformPoint(c + new Vector3((i & 1) == 0 ? -e.x : e.x, (i & 2) == 0 ? -e.y : e.y, (i & 4) == 0 ? -e.z : e.z));
                    if (!any) { b = new Bounds(p, Vector3.zero); any = true; } else b.Encapsulate(p);
                }
            }
            return b;
        }

        static void Materials(GameObject g)
        {
            if (lit == null) lit = Shader.Find("Universal Render Pipeline/Lit");
            if (lit == null) lit = Shader.Find("Standard");
            foreach (var r in g.GetComponentsInChildren<Renderer>())
            {
                var src = r.sharedMaterials;
                var dst = new Material[src.Length];
                for (int i = 0; i < src.Length; i++)
                {
                    string n = src[i] != null ? src[i].name.Replace(" (Instance)", "") : "Pipes_M";
                    int dot = n.IndexOf('.');
                    if (dot > 0) n = n.Substring(0, dot);
                    Material m;
                    if (!mats.TryGetValue(n, out m) || m == null)
                    {
                        m = new Material(lit) { name = "decor_" + n };
                        var bc = Resources.Load<Texture2D>("Decor/Textures/" + n + "_BaseColor");
                        var nm = Resources.Load<Texture2D>("Decor/Textures/" + n + "_Normal");
                        var em = Resources.Load<Texture2D>("Decor/Textures/" + n + "_Emissive");
                        m.SetColor("_BaseColor", Color.white);
                        if (bc != null) { m.SetTexture("_BaseMap", bc); m.mainTexture = bc; }
                        if (nm != null) { m.SetTexture("_BumpMap", nm); m.EnableKeyword("_NORMALMAP"); }
                        if (em != null) { m.SetTexture("_EmissionMap", em); m.SetColor("_EmissionColor", Color.white * 1.5f); m.EnableKeyword("_EMISSION"); }
                        m.SetFloat("_Smoothness", 0.45f);
                        m.SetFloat("_Metallic", 0.6f);
                        mats[n] = m;
                    }
                    dst[i] = m;
                }
                r.sharedMaterials = dst;
            }
        }

        // A piece mounted on a wall. d = the wall slot (its +Z points into the wall, floor at y = 0).
        // stretchTo > 0: long pipes run straight up to that height.
        public static bool Wall(Transform d, string name, float stretchTo, float maxH)
        {
            var pf = Get(name);
            if (pf == null) return false;
            var holder = new GameObject("decor_" + name).transform;
            holder.SetParent(d, false);
            var rot = new GameObject("rot").transform;
            rot.SetParent(holder, false);
            var inst = Object.Instantiate(pf, rot, false);
            inst.transform.localPosition = Vector3.zero;
            inst.transform.localRotation = Quaternion.identity;
            Materials(inst);

            // work out which way the piece should stand: its thinnest side goes against the wall
            var b0 = Measure(inst.transform, rot);
            Vector3 s = b0.size;
            int thin = s.x <= s.y && s.x <= s.z ? 0 : (s.y <= s.z ? 1 : 2);
            int up;
            if (stretchTo > 0f) { up = 0; for (int i = 1; i < 3; i++) if (Comp(s, i) > Comp(s, up)) up = i; if (up == thin) up = (thin + 1) % 3; }
            else up = thin == 1 ? 2 : 1;
            rot.localRotation = Orient(up, thin);

            var b = Measure(holder, d);
            if (stretchTo > 0f && b.size.y > 0.01f) holder.localScale = new Vector3(1f, stretchTo / b.size.y, 1f);
            else if (b.size.y > maxH && b.size.y > 0.01f) holder.localScale = Vector3.one * (maxH / b.size.y);
            b = Measure(holder, d);
            holder.localPosition -= new Vector3(b.center.x, b.min.y, b.max.z);
            return true;
        }

        // A ready-made wall fixture (clock, cork board, fire extinguisher...) hung with its middle at height y.
        // These prefabs face +Z, so they are turned around to face out of the wall.
        public static bool WallNative(Transform d, string name, float y)
        {
            var pf = PropLinks.Get(name);
            if (pf == null) return false;
            var holder = new GameObject("fixture_" + name).transform;
            holder.SetParent(d, false);
            holder.localRotation = Quaternion.Euler(0, 180, 0);
            var inst = Object.Instantiate(pf, holder, false);
            inst.transform.localPosition = Vector3.zero;
            inst.transform.localRotation = Quaternion.identity;
            foreach (var c in inst.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
            var b = Measure(holder, d);
            holder.localPosition -= new Vector3(b.center.x, b.center.y - y, b.max.z);
            return true;
        }

        // A straight run of ceiling ducts from a to b (world space) with hangers.
        public static bool Duct(Transform root, Vector3 a, Vector3 b)
        {
            var pf = Get("duct");
            if (pf == null) return false;
            Vector3 dir = b - a;
            float len = dir.magnitude;
            if (len < 0.5f) return false;
            // measure one piece
            var probe = Object.Instantiate(pf);
            var pb = Measure(probe.transform, probe.transform);
            Object.DestroyImmediate(probe);
            int longAx = pb.size.x >= pb.size.y && pb.size.x >= pb.size.z ? 0 : (pb.size.y >= pb.size.z ? 1 : 2);
            float pieceL = Comp(pb.size, longAx);
            int n = Mathf.Max(1, Mathf.RoundToInt(len / pieceL));
            float seg = len / n;
            var face = Quaternion.LookRotation(dir.normalized, Vector3.up);
            for (int i = 0; i < n; i++)
            {
                var piece = new GameObject("duct").transform;
                piece.SetParent(root, false);
                piece.position = a + dir.normalized * (seg * (i + 0.5f));
                piece.rotation = face;
                var rot = new GameObject("rot").transform;
                rot.SetParent(piece, false);
                // long axis along the run (local +Z of 'piece')
                rot.localRotation = Quaternion.Inverse(Quaternion.LookRotation(Axis(longAx), Axis(longAx == 1 ? 2 : 1)));
                var inst = Object.Instantiate(pf, rot, false);
                Materials(inst);
                var bb = Measure(rot, piece);
                piece.localScale = new Vector3(1f, 1f, seg / Mathf.Max(0.01f, bb.size.z));
                bb = Measure(rot, piece);
                rot.localPosition -= bb.center;
            }
            return true;
        }
    }
}
