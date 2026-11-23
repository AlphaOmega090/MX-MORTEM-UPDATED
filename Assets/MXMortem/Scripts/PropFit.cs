// MX Mortem - fits a downloaded 3D model (Resources/Props/<kind>) onto a 2 x 2 m tile:
// scales it to a sensible size for that kind of prop, stands it on the floor in the middle of the tile,
// and gives it URP materials (its own texture, <kind>_tex.png, or the Kenney colour palette).
using System.Collections.Generic;
using UnityEngine;

namespace MXMortem
{
    public static class PropFit
    {
        static Shader lit;
        static readonly HashSet<string> loggedFit = new HashSet<string>();
        static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { mats.Clear(); lit = null; }

        // height (m) and the most floor space it may take (m) for each kind of prop
        static void Size(string k, out float h, out float fp)
        {
            switch (k)
            {
                case "robotarm": h = 2.3f; fp = 1.8f; break;
                case "press": h = 2.4f; fp = 1.7f; break;
                case "generator": h = 1.7f; fp = 1.8f; break;
                case "boiler": h = 2.8f; fp = 1.8f; break;
                case "vat": h = 2.1f; fp = 1.8f; break;
                case "console": h = 1.3f; fp = 1.6f; break;
                case "crate": h = 1.35f; fp = 1.5f; break;
                case "arcade": h = 1.85f; fp = 1.0f; break;
                case "vending": h = 1.9f; fp = 1.1f; break;
                case "bookshelf": h = 2.9f; fp = 1.95f; break;
                case "shelf": h = 2.9f; fp = 1.95f; break;
                case "filecab": h = 2.0f; fp = 1.2f; break;
                case "cubby": h = 1.9f; fp = 1.95f; break;
                case "table": case "desk": case "workbench": h = 0.85f; fp = 1.7f; break;
                case "tree": h = 3.1f; fp = 1.95f; break;
                case "camcart": h = 0.95f; fp = 1.7f; break;
                case "barrel": h = 0.94f; fp = 1.6f; break;
                case "cabinet": h = 2.2f; fp = 1.9f; break;
                case "tvcart": h = 1.75f; fp = 1.9f; break;
                case "stretcher": h = 0.9f; fp = 1.96f; break;
                case "ivstand": h = 1.95f; fp = 1.9f; break;
                case "medcab": h = 1.8f; fp = 1.9f; break;
                case "fridge": h = 2.6f; fp = 1.98f; break;   // big commercial kitchen (built for a 9 ft chef)
                case "counter": h = 1.05f; fp = 1.99f; break;
                case "stove": h = 1.3f; fp = 1.98f; break;
                case "elecbox": h = 2.2f; fp = 1.9f; break;
                case "lever": h = 1.02f; fp = 1.9f; break;
                case "gasrack": h = 0.66f; fp = 1.9f; break;
                case "camstation": h = 1.25f; fp = 1.75f; break;
                case "plant": h = 1.6f; fp = 1.3f; break;
                case "planter": h = 1.15f; fp = 1.98f; break;
                case "flowers": h = 0.85f; fp = 1.6f; break;
                case "generator_puzzle": h = 1.15f; fp = 1.6f; break;
                default: h = 1.6f; fp = 1.7f; break;
            }
        }

        // Puts the model under parent. face = which way it should look. exactLength > 0 stretches it to that length instead.
        public static Transform Place(GameObject prefab, Transform parent, string kind, Quaternion face, float exactLength = 0f)
        {
            var holder = new GameObject("model_" + kind).transform;
            holder.SetParent(parent, false);
            var inst = Object.Instantiate(prefab, holder, false);
            inst.transform.localPosition = Vector3.zero;
            inst.transform.localRotation = prefab.transform.localRotation;   // keep the FBX axis fix (stops props lying on their backs)
            Materials(inst, kind);
            var b = Measure(inst, holder);
            if (b.size.sqrMagnitude > 1e-8f)
            {
                float h, fp;
                Size(kind, out h, out fp);
                float wide = Mathf.Max(0.001f, Mathf.Max(b.size.x, b.size.z));
                float k = exactLength > 0f ? exactLength / wide : Mathf.Min(h / Mathf.Max(0.001f, b.size.y), fp / wide);
                var raw = b.size;
                inst.transform.localScale *= k;
                b = Measure(inst, holder);
                if ((kind == "fridge" || kind == "stove") && !loggedFit.Contains(kind)) { loggedFit.Add(kind); Debug.Log("PROPFIT " + kind + " native " + raw + " -> " + b.size); }
                inst.transform.localPosition -= new Vector3(b.center.x, b.min.y, b.center.z);
                // kitchen lines: ranges are wide commercial units, counters run wall to wall
                if (exactLength <= 0f && (kind == "stove" || kind == "counter"))
                    holder.localScale = new Vector3((kind == "stove" ? 1.7f : 1.98f) / Mathf.Max(0.01f, b.size.x), 1f, kind == "stove" ? 1.35f : 1.1f);
            }
            holder.localRotation = (kind == "camcart" || kind == "camstation") ? face * Quaternion.Euler(0, 180f, 0) : face;   // these two were modelled facing the other way
            return holder;
        }

        // A ready-made prefab (real-world size, its own materials): keep its size unless it is too big for the tile.
        public static Transform PlaceNative(GameObject prefab, Transform parent, string kind, Quaternion face)
        {
            var holder = new GameObject("model_" + kind).transform;
            holder.SetParent(parent, false);
            var inst = Object.Instantiate(prefab, holder, false);
            inst.transform.localPosition = Vector3.zero;
            inst.transform.localRotation = prefab.transform.localRotation;   // keep the FBX axis fix (stops props lying on their backs)
            foreach (var c in inst.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c); // the game adds its own
            var b = Measure(inst, holder);
            if (b.size.sqrMagnitude > 1e-8f)
            {
                float wide = Mathf.Max(0.001f, Mathf.Max(b.size.x, b.size.z));
                float grow = 1f, minH = 0f;
                if (kind == "bookshelf" || kind == "shelf") minH = 2.9f;
                else if (kind == "filecab") minH = 2.0f;
                else if (kind == "cubby") minH = 1.9f;
                else if (kind == "desk" || kind == "sdesk") minH = 0.95f;
                // Kabob's kitchen is built for a 9 ft chef: big commercial appliances
                else if (kind == "fridge") minH = 2.6f;
                else if (kind == "stove") minH = 1.15f;
                else if (kind == "counter") minH = 1.05f;
                if (minH > 0f) grow = Mathf.Max(1f, minH / Mathf.Max(0.001f, b.size.y));
                float k = Mathf.Min(grow, Mathf.Min(1.95f / wide, (MX.WALL_H - 0.15f) / Mathf.Max(0.001f, b.size.y)));
                inst.transform.localScale *= k;
                b = Measure(inst, holder);
                inst.transform.localPosition -= new Vector3(b.center.x, b.min.y, b.center.z);
            }
            holder.localRotation = face;
            return holder;
        }

        public static Bounds Measure(GameObject g, Transform space)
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

        public static void Materials(GameObject g, string kind)
        {
            if (lit == null) lit = Shader.Find("Universal Render Pipeline/Lit");
            if (lit == null) lit = Shader.Find("Standard");
            var tex = Resources.Load<Texture2D>("Props/" + kind + "_tex");
            var nrm = Resources.Load<Texture2D>("Props/" + kind + "_nrm");
            var pal = Resources.Load<Texture2D>("Props/kenney_colormap");
            foreach (var r in g.GetComponentsInChildren<Renderer>())
            {
                var src = r.sharedMaterials;
                var dst = new Material[Mathf.Max(1, src.Length)];
                for (int i = 0; i < dst.Length; i++)
                {
                    var s = i < src.Length ? src[i] : null;
                    Texture t = tex;
                    if (t == null && s != null && s.HasProperty("_MainTex") && s.mainTexture != null) t = s.mainTexture;
                    if (t == null) t = pal;
                    string key = kind + "|" + (t != null ? t.name : "none") + "|" + (nrm != null);
                    Material m;
                    if (!mats.TryGetValue(key, out m) || m == null)
                    {
                        m = new Material(lit);
                        m.name = "prop_" + kind;
                        m.SetColor("_BaseColor", Color.white);
                        m.color = Color.white;
                        if (t != null) { m.SetTexture("_BaseMap", t); m.mainTexture = t; }
                        if (nrm != null) { m.SetTexture("_BumpMap", nrm); m.EnableKeyword("_NORMALMAP"); }
                        m.SetFloat("_Smoothness", 0.3f);
                        m.SetFloat("_Glossiness", 0.3f);
                        m.SetFloat("_Metallic", 0.15f);
                        mats[key] = m;
                    }
                    dst[i] = m;
                }
                r.sharedMaterials = dst;
            }
        }
    }
}
