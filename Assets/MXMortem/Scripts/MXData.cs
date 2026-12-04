// MX Mortem - data loading (map, chapters and story text exported from the 2D Godot version)
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace MXMortem
{
    // A tiny JSON reader: objects -> Dictionary<string, object>, arrays -> List<object>,
    // numbers -> double, strings -> string, true/false -> bool, null -> null.
    public static class MiniJson
    {
        public static object Parse(string json)
        {
            int i = 0;
            return ParseValue(json, ref i);
        }

        static void Skip(string s, ref int i)
        {
            while (i < s.Length && char.IsWhiteSpace(s[i])) i++;
        }

        static object ParseValue(string s, ref int i)
        {
            Skip(s, ref i);
            char c = s[i];
            if (c == '{') return ParseObject(s, ref i);
            if (c == '[') return ParseArray(s, ref i);
            if (c == '"') return ParseString(s, ref i);
            if (s.Length - i >= 4 && s.Substring(i, 4) == "true") { i += 4; return true; }
            if (s.Length - i >= 5 && s.Substring(i, 5) == "false") { i += 5; return false; }
            if (s.Length - i >= 4 && s.Substring(i, 4) == "null") { i += 4; return null; }
            int st = i;
            while (i < s.Length && "+-0123456789.eE".IndexOf(s[i]) >= 0) i++;
            return double.Parse(s.Substring(st, i - st), CultureInfo.InvariantCulture);
        }

        static Dictionary<string, object> ParseObject(string s, ref int i)
        {
            var d = new Dictionary<string, object>();
            i++;
            while (true)
            {
                Skip(s, ref i);
                if (s[i] == '}') { i++; return d; }
                string k = ParseString(s, ref i);
                Skip(s, ref i);
                i++; // ':'
                d[k] = ParseValue(s, ref i);
                Skip(s, ref i);
                if (s[i] == ',') i++;
            }
        }

        static List<object> ParseArray(string s, ref int i)
        {
            var l = new List<object>();
            i++;
            while (true)
            {
                Skip(s, ref i);
                if (s[i] == ']') { i++; return l; }
                l.Add(ParseValue(s, ref i));
                Skip(s, ref i);
                if (s[i] == ',') i++;
            }
        }

        static string ParseString(string s, ref int i)
        {
            var sb = new StringBuilder();
            i++;
            while (s[i] != '"')
            {
                char c = s[i];
                if (c == '\\')
                {
                    i++;
                    char e = s[i];
                    switch (e)
                    {
                        case 'n': sb.Append('\n'); break;
                        case 't': sb.Append('\t'); break;
                        case 'r': break;
                        case 'u':
                            sb.Append((char)Convert.ToInt32(s.Substring(i + 1, 4), 16));
                            i += 4;
                            break;
                        default: sb.Append(e); break;
                    }
                }
                else sb.Append(c);
                i++;
            }
            i++;
            return sb.ToString();
        }
    }

    // Helpers for reading the loose JSON values
    public static class J
    {
        public static Dictionary<string, object> D(object o) { return o as Dictionary<string, object>; }
        public static List<object> L(object o) { return o as List<object> ?? new List<object>(); }
        public static int I(object o) { return o == null ? 0 : (int)Math.Round(Convert.ToDouble(o, CultureInfo.InvariantCulture)); }
        public static float F(object o) { return o == null ? 0f : (float)Convert.ToDouble(o, CultureInfo.InvariantCulture); }
        public static string S(object o) { return o == null ? "" : o.ToString(); }
        public static Vector2Int T(object o) { var l = L(o); return new Vector2Int(I(l[0]), I(l[1])); }
        public static Vector2 V(object o) { var l = L(o); return new Vector2(F(l[0]), F(l[1])); }
        public static Color C(object o) { var l = L(o); return new Color(F(l[0]), F(l[1]), F(l[2]), l.Count > 3 ? F(l[3]) : 1f); }
        public static bool Has(Dictionary<string, object> d, string k) { return d != null && d.ContainsKey(k) && d[k] != null; }
        public static object Get(Dictionary<string, object> d, string k) { return Has(d, k) ? d[k] : null; }
        public static string GS(Dictionary<string, object> d, string k, string def = "") { return Has(d, k) ? S(d[k]) : def; }
        public static float GF(Dictionary<string, object> d, string k, float def = 0f) { return Has(d, k) ? F(d[k]) : def; }
        public static int GI(Dictionary<string, object> d, string k, int def = 0) { return Has(d, k) ? I(d[k]) : def; }

        public static Dictionary<string, object> Copy(Dictionary<string, object> d)
        {
            var n = new Dictionary<string, object>();
            foreach (var kv in d) n[kv.Key] = kv.Value;
            return n;
        }
    }

    public static class MXData
    {
        public static Dictionary<string, object> Map, Story;
        public static List<object> Chapters;
        public static int W, H;
        public static int[,] Grid;    // [x, y]
        public static int[,] Theme;   // [x, y]
        public static Dictionary<Vector2Int, string> Props = new Dictionary<Vector2Int, string>();

        // Domain reload is off in the editor: drop cached JSON each time Play starts so edits are picked up.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetCache() { Map = null; Story = null; Chapters = null; Grid = null; Theme = null; Props.Clear(); }

        public static void Load()
        {
            if (Map != null && Story != null && Chapters != null && Grid != null && Theme != null) return;
            Map = J.D(MiniJson.Parse(Resources.Load<TextAsset>("mx_map").text));
            Chapters = J.L(MiniJson.Parse(Resources.Load<TextAsset>("mx_chapters").text));
            Story = J.D(MiniJson.Parse(Resources.Load<TextAsset>("mx_story").text));
            W = J.I(Map["W"]);
            H = J.I(Map["H"]);
            Grid = new int[W, H];
            Theme = new int[W, H];
            var g = J.L(Map["grid"]);
            var th = J.L(Map["theme"]);
            for (int y = 0; y < H; y++)
            {
                var row = J.L(g[y]);
                var trow = J.L(th[y]);
                for (int x = 0; x < W; x++)
                {
                    Grid[x, y] = J.I(row[x]);
                    Theme[x, y] = J.I(trow[x]);
                }
            }
            Props.Clear();
            foreach (var kv in J.D(Map["props"]))
                Props[Key(kv.Key)] = J.S(kv.Value);
        }

        public static Vector2Int Key(string k)
        {
            var p = k.Split(',');
            return new Vector2Int(int.Parse(p[0]), int.Parse(p[1]));
        }

        public static string Name(string kind)
        {
            var n = J.D(Story["NAMES"]);
            return J.Has(n, kind) ? J.S(n[kind]) : kind.ToUpper();
        }

        public static Color KindColor(string kind)
        {
            var c = J.D(Story["COLORS"]);
            return J.Has(c, kind) ? J.C(c[kind]) : new Color(1f, 0.8f, 0.4f);
        }

        public static string Line(string kind, string type)
        {
            var lines = J.D(Story["LINES"]);
            if (!J.Has(lines, kind)) return "";
            var l = J.L(J.Get(J.D(lines[kind]), type));
            return l.Count == 0 ? "" : J.S(l[UnityEngine.Random.Range(0, l.Count)]);
        }
    }

    public static class MX
    {
        public const float S = 2f;          // metres per map tile
        public const float WALL_H = 9.6f;   // room height (tall factory: the MXs and Omega stand upright)
        public const float VENT_H = 1.45f;   // crawl vent height

        public static readonly string[] SEE_THROUGH_MASKS = { "omega", "teacher", "exceller", "echo" };

        public static readonly Dictionary<string, string> HOME_OF = new Dictionary<string, string> {
            {"kabob", "kitchen"}, {"aagar", "hall"}, {"tick", "theater"}, {"snicker", "storage"},
            {"x", "production"}, {"exceller", "playwing"}, {"echo", "plaza"}, {"sudden", "express"}, {"vellum", "daycare"} };
        // Hush, Omega 090, Omega 030, the Pups, guards and corrupted Allas roam everywhere

        public static readonly Dictionary<string, string> PART_NAMES = new Dictionary<string, string> {
            {"head", "Toy head"}, {"body", "Toy body"}, {"battery", "Toy battery"}, {"gear", "Gear"}, {"spring", "Spring"}, {"core", "Power core"} };

        // room colours, indexed by the map's theme numbers (same palette as the 2D game)
        public static readonly Color[] THEME = {
            C(0.42f, 0.44f, 0.48f), C(0.40f, 0.45f, 0.55f), C(0.38f, 0.50f, 0.46f), C(0.34f, 0.34f, 0.48f), C(0.50f, 0.44f, 0.34f),
            C(0.52f, 0.40f, 0.30f), C(0.48f, 0.34f, 0.34f), C(0.30f, 0.32f, 0.38f), C(0.34f, 0.50f, 0.40f), C(0.40f, 0.40f, 0.42f),
            C(0.30f, 0.16f, 0.42f), C(0.52f, 0.34f, 0.20f), C(0.30f, 0.30f, 0.38f), C(0.50f, 0.22f, 0.26f), C(0.36f, 0.38f, 0.40f),
            C(0.42f, 0.30f, 0.24f), C(0.28f, 0.30f, 0.30f), C(0.22f, 0.42f, 0.18f), C(0.86f, 0.86f, 0.84f), C(0.22f, 0.24f, 0.26f),
            C(0.62f, 0.58f, 0.50f), C(0.50f, 0.40f, 0.28f), C(0.36f, 0.08f, 0.12f), C(0.55f, 0.45f, 0.32f), C(0.38f, 0.40f, 0.48f),
            C(0.66f, 0.58f, 0.36f), C(0.22f, 0.46f, 0.50f), C(0.46f, 0.30f, 0.52f), C(0.40f, 0.42f, 0.46f), C(0.16f, 0.18f, 0.30f),
            C(0.16f, 0.18f, 0.30f), C(0.16f, 0.18f, 0.30f), C(0.16f, 0.18f, 0.30f),                                                  // 30-32 (unchanged look)
            C(0.46f, 0.30f, 0.20f), C(0.34f, 0.36f, 0.40f), C(0.26f, 0.24f, 0.30f), C(0.55f, 0.66f, 0.76f) };   // 36 Cold Storage                                                 // 33 Power Plant, 34 Freight Depot, 35 Hook Yard

        static Color C(float r, float g, float b) { return new Color(r, g, b); }

        public static Vector3 W(Vector2Int t, float y = 0f) { return new Vector3(t.x * S + S * 0.5f, y, -(t.y * S + S * 0.5f)); }
        public static Vector3 W(Vector2 t, float y = 0f) { return new Vector3(t.x * S + S * 0.5f, y, -(t.y * S + S * 0.5f)); }
        public static Vector2Int Tile(Vector3 p) { return new Vector2Int(Mathf.FloorToInt(p.x / S), Mathf.FloorToInt(-p.z / S)); }
        public static float Flat(Vector3 a, Vector3 b) { a.y = 0; b.y = 0; return Vector3.Distance(a, b); }

        public static RectInt Area(string name)
        {
            // the HUD can ask for an area before the first part has loaded its data (cold play, a
            // domain reload while a tour is running): load on demand instead of throwing every frame
            if (MXData.Map == null) MXData.Load();
            if (MXData.Map == null) return new RectInt(0, 0, 0, 0);
            var a = J.D(MXData.Map["areas"]);
            if (!J.Has(a, name)) return new RectInt(0, 0, 0, 0);
            var l = J.L(a[name]);
            return new RectInt(J.I(l[0]), J.I(l[1]), J.I(l[2]), J.I(l[3]));
        }

        public static bool InRect(RectInt r, Vector2Int t, int grow = 0)
        {
            return t.x >= r.x - grow && t.y >= r.y - grow && t.x < r.x + r.width + grow && t.y < r.y + r.height + grow;
        }

        // ---------------------------------------------------------------- materials
        static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();

        // Unity 6 can keep static data between Play presses (no domain reload), but the materials
        // made during the last session are gone: start every session with a clean cache.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            mats.Clear();
            lit = null;
        }
        static Shader lit;

        // A player build may strip a shader that is only looked up by name at runtime.
        // Never pass null to the Material constructor: keep the fallback visible and
        // leave a clear log line for the platform build, instead of aborting Awake.
        static Shader LitShader()
        {
            if (lit != null) return lit;
            lit = Shader.Find("Universal Render Pipeline/Lit");
            if (lit == null) lit = Shader.Find("Universal Render Pipeline/Unlit");
            if (lit == null) lit = Shader.Find("Standard");
            if (lit == null) lit = Shader.Find("Hidden/InternalErrorShader");
            if (lit == null) Debug.LogError("MXData: no usable material shader in this player build");
            return lit;
        }

        public static Material Mat(Color c, float smooth = 0.15f, float emit = 0f, float metal = 0f)
        {
            string key = ColorUtility.ToHtmlStringRGBA(c) + smooth.ToString("0.00") + emit.ToString("0.00") + metal.ToString("0.00");
            Material m;
            if (mats.TryGetValue(key, out m) && m != null) return m;
            Shader shader = LitShader();
            m = new Material(shader);
            m.SetColor("_BaseColor", c);
            m.color = c;
            m.SetFloat("_Smoothness", smooth);
            m.SetFloat("_Glossiness", smooth);
            m.SetFloat("_Metallic", metal);
            Realism.Upgrade(m, c, smooth, emit, metal);
            if (emit > 0f)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", c * emit);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            }
            m.enableInstancing = true;
            mats[key] = m;
            return m;
        }

        // see-through glass (pods, domes): URP Lit set to transparent, double-sided
        public static Material Glass(Color c, float alpha)
        {
            string key = "glass" + ColorUtility.ToHtmlStringRGB(c) + alpha.ToString("0.00");
            Material m;
            if (mats.TryGetValue(key, out m) && m != null) return m;
            Shader shader = LitShader();
            m = new Material(shader);
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetFloat("_Cull", 0f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetInt("_ZWrite", 0);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = 3000;
            var cc = new Color(c.r, c.g, c.b, alpha);
            m.SetColor("_BaseColor", cc);
            m.color = cc;
            m.SetFloat("_Smoothness", 0.95f);
            mats[key] = m;
            return m;
        }

        public static GameObject Prim(PrimitiveType t, Transform parent, Vector3 localPos, Vector3 scale, Material m, bool keepCollider = false)
        {
            var g = GameObject.CreatePrimitive(t);
            if (!keepCollider) UnityEngine.Object.DestroyImmediate(g.GetComponent<Collider>());
            if (t == PrimitiveType.Cube && Realism.enabled)
            {
                var mf = g.GetComponent<MeshFilter>();
                if (mf != null) mf.sharedMesh = Realism.Bevel;   // chamfered edges catch light instead of reading as a block
            }
            g.transform.SetParent(parent, false);
            g.transform.localPosition = localPos;
            g.transform.localScale = scale;
            var r = g.GetComponent<Renderer>();
            r.sharedMaterial = m;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return g;
        }

        public static void SetLayer(GameObject g, int layer)
        {
            g.layer = layer;
            foreach (Transform c in g.transform) SetLayer(c.gameObject, layer);
        }

        static Font font;
        public static Font GetFont()
        {
            if (font == null) font = Resources.Load<Font>("Fonts/Poppins-Bold");
            if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            return font;
        }

        public static TextMesh Text(Transform parent, Vector3 pos, string text, Color col, float size = 0.05f, int fontSize = 64)
        {
            var g = new GameObject("Text");
            g.transform.SetParent(parent, false);
            g.transform.localPosition = pos;
            var tm = g.AddComponent<TextMesh>();
            tm.font = GetFont();
            tm.text = text;
            tm.fontSize = fontSize;
            tm.characterSize = size;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = col;
            g.GetComponent<MeshRenderer>().sharedMaterial = TextMat(tm.font);
            return tm;
        }

        // text that is hidden by walls like everything else (the built-in text shader draws on top of the world)
        static Material textMat;
        static Font textMatFont;
        static Material TextMat(Font f)
        {
            if (textMat != null && textMatFont == f) return textMat;
            var sh = Shader.Find("MX/TextDepth");
            if (sh == null) return f.material;
            textMat = new Material(sh) { mainTexture = f.material.mainTexture };
            textMatFont = f;
            Font.textureRebuilt += fnt => { if (textMat != null && fnt == textMatFont) textMat.mainTexture = fnt.material.mainTexture; };
            return textMat;
        }
    }

    // keeps signs and labels turned toward the camera
    public class Billboard : MonoBehaviour
    {
        void LateUpdate()
        {
            var cam = Camera.main;
            if (cam == null) return;
            Vector3 d = transform.position - cam.transform.position;
            d.y = 0f;
            if (d.sqrMagnitude > 0.001f) transform.rotation = Quaternion.LookRotation(d);
        }
    }
}
