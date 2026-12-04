// MX Mortem - builds the factory in 3D from the 2D map: floors, walls, ceilings, doors, props, lamps, lockers, signs
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace MXMortem
{
    public class Level : MonoBehaviour
    {
        public static Level I;

        public int W, H;
        [System.NonSerialized] public bool[,] dynBlock;            // puzzle doors, chase gates, the shut office door
        public readonly List<Light> lamps = new List<Light>();
        public static Vector3? lampFocus;
        public void RelightNow() { lampT = 0f; }
        public readonly List<Locker> lockers = new List<Locker>();
        public readonly List<AutoDoor> doors = new List<AutoDoor>();
        public readonly List<SteamVent> steams = new List<SteamVent>();
        public float lampMul = 1f;          // dimmed by blackouts and Exceller
        public bool blackout;
        public Texture2D mapTex;            // overhead map for the camera monitor
        public readonly Dictionary<string, GameObject> podModels = new Dictionary<string, GameObject>();
        public readonly Dictionary<string, GameObject> stageModels = new Dictionary<string, GameObject>();   // the MX figure on its own stage (Stages.cs)
        public struct WallSlot { public Vector3 pos, normal; public int theme; public Vector2Int tile, dir; }
        readonly List<WallSlot> wallSlots = new List<WallSlot>();

        // show the display model inside a pod (hidden while that MX is a real unit in this part of the story)
        public void ShowPodModel(string kind, bool show)
        {
            GameObject g;
            if (podModels.TryGetValue(kind, out g) && g != null) g.SetActive(show);
        }

        static Texture2D grime, tiles;

        // ---------------------------------------------------------------- map queries
        public bool InB(Vector2Int t) { return t.x >= 0 && t.y >= 0 && t.x < W && t.y < H; }
        public int G(Vector2Int t) { return InB(t) ? MXData.Grid[t.x, t.y] : 1; }
        public bool IsProp(Vector2Int t) { return MXData.Props.ContainsKey(t); }
        public bool IsWall(Vector2Int t) { return !InB(t) || (G(t) == 1 && !IsProp(t)); }
        public bool IsOpenFloor(Vector2Int t) { return InB(t) && !IsWall(t); }   // floor, doors, or a prop standing on floor
        public bool IsVent(Vector2Int t) { return InB(t) && MXData.Theme[t.x, t.y] == 19; }

        // ---------------------------------------------------------------- upper floors (Floors.cs)
        [System.NonSerialized] public int[,] deck;                 // deck index + 1 over each tile, 0 = none
        [System.NonSerialized] public bool[,] staticBlock;         // stair flights and deck posts: blocked for good (survives part resets)
        public readonly List<float> deckH = new List<float>();
        public struct Stair { public Vector2Int bottom, top; public int deck; public float len; }
        public readonly List<Stair> stairs = new List<Stair>();
        public bool OnDeck(Vector2Int t) { return InB(t) && deck != null && deck[t.x, t.y] > 0; }
        public bool Walk(Vector2Int t, int floor) { return floor == 0 ? Walkable(t) : (OnDeck(t) && !IsWall(t)); }
        public float FloorY(Vector2Int t, int floor) { return floor == 0 || !OnDeck(t) ? 0f : deckH[deck[t.x, t.y] - 1]; }
        // which floor a point in the world is on: up on a deck, or the ground (under a deck counts as ground)
        public int FloorAt(Vector3 p) { var t = MX.Tile(p); return OnDeck(t) && p.y > deckH[deck[t.x, t.y] - 1] - 1.6f ? 1 : 0; }
        public float Ceil(Vector2Int t)
        {
            if (IsVent(t)) return MX.VENT_H;
            float b = InB(t) && ProductionHall.IsTall(MXData.Theme[t.x, t.y]) ? ProductionHall.TallH(MXData.Theme[t.x, t.y]) : MX.WALL_H;
            // over an upper deck or a stair flight the ceiling stands DECK_CLEAR above the walkway, so a 5-6 m MX walking up there never pokes through it
            if (deckLift != null && InB(t) && deckLift[t.x, t.y] > 0f) b = Mathf.Max(b, deckLift[t.x, t.y] + DECK_CLEAR);
            return b;
        }
        public const float DECK_CLEAR = 8.0f;
        [System.NonSerialized] float[,] deckLift;
        // the deck / stair rectangles from the map, read before the geometry is built (Floors.Build runs after it)
        void PrepDeckLift()
        {
            deckLift = new float[W, H];
            if (!J.Has(MXData.Map, "decks")) return;
            var dl = new List<float>();
            foreach (var o in J.L(MXData.Map["decks"]))
            {
                var l = J.L(o);
                int x0 = Mathf.Min(J.I(l[0]), J.I(l[2])), y0 = Mathf.Min(J.I(l[1]), J.I(l[3])), x1 = Mathf.Max(J.I(l[0]), J.I(l[2])), y1 = Mathf.Max(J.I(l[1]), J.I(l[3]));
                float h = l.Count > 4 ? J.F(l[4]) : Floors.DECK_H; dl.Add(h);
                for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++) if (InB(new Vector2Int(x, y))) deckLift[x, y] = Mathf.Max(deckLift[x, y], h);
            }
            if (!J.Has(MXData.Map, "stairs")) return;
            foreach (var o in J.L(MXData.Map["stairs"]))
            {
                var l = J.L(o); int di = J.I(l[5]); if (di < 0 || di >= dl.Count) continue;
                int x0 = Mathf.Min(J.I(l[0]), J.I(l[2])), y0 = Mathf.Min(J.I(l[1]), J.I(l[3])), x1 = Mathf.Max(J.I(l[0]), J.I(l[2])), y1 = Mathf.Max(J.I(l[1]), J.I(l[3]));
                for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++) if (InB(new Vector2Int(x, y))) deckLift[x, y] = Mathf.Max(deckLift[x, y], dl[di]);
            }
        }
        public List<WallSlot> WallSlots { get { return wallSlots; } }

        public bool Walkable(Vector2Int t)
        {
            if (!InB(t)) return false;
            int g = MXData.Grid[t.x, t.y];
            if (g == 1) return false;
            if (IsVent(t)) return false;   // only the player fits in the crawl vents
            return !dynBlock[t.x, t.y];
        }

        // ---------------------------------------------------------------- building
        class MB
        {
            public List<Vector3> v = new List<Vector3>();
            public List<Vector3> n = new List<Vector3>();
            public List<Vector2> uv = new List<Vector2>();
            public List<int> t = new List<int>();

            public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 nrm, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud)
            {
                if (Vector3.Dot(Vector3.Cross(b - a, c - a), nrm) < 0f)
                {
                    var tmp = b; b = d; d = tmp;
                    var tu = ub; ub = ud; ud = tu;
                }
                int i = v.Count;
                v.Add(a); v.Add(b); v.Add(c); v.Add(d);
                n.Add(nrm); n.Add(nrm); n.Add(nrm); n.Add(nrm);
                uv.Add(ua); uv.Add(ub); uv.Add(uc); uv.Add(ud);
                t.Add(i); t.Add(i + 1); t.Add(i + 2);
                t.Add(i); t.Add(i + 2); t.Add(i + 3);
            }

            public GameObject Make(string name, Transform parent, Material m)
            {
                var mesh = new Mesh();
                mesh.indexFormat = IndexFormat.UInt32;
                mesh.SetVertices(v);
                mesh.SetNormals(n);
                mesh.SetUVs(0, uv);
                mesh.SetTriangles(t, 0);
                mesh.RecalculateBounds();
                var g = new GameObject(name);
                g.transform.SetParent(parent, false);
                g.AddComponent<MeshFilter>().sharedMesh = mesh;
                var r = g.AddComponent<MeshRenderer>();
                r.sharedMaterial = m;
                r.shadowCastingMode = ShadowCastingMode.Off;
                g.isStatic = true;
                return g;
            }
        }

        public static Texture2D Grime()
        {
            if (grime != null) return grime;
            grime = new Texture2D(128, 128, TextureFormat.RGBA32, true);
            for (int y = 0; y < 128; y++)
                for (int x = 0; x < 128; x++)
                {
                    float n = Mathf.PerlinNoise(x * 0.06f, y * 0.06f) * 0.5f + Mathf.PerlinNoise(x * 0.25f + 9f, y * 0.25f) * 0.3f + Random.value * 0.12f;
                    float v = Mathf.Lerp(0.68f, 1.05f, n);
                    if (y < 6) v *= 0.75f;   // baseboard stain
                    grime.SetPixel(x, y, new Color(v, v, v, 1f));
                }
            grime.wrapMode = TextureWrapMode.Repeat;
            grime.Apply();
            return grime;
        }

        public static Texture2D Tiles()
        {
            if (tiles != null) return tiles;
            tiles = new Texture2D(128, 128, TextureFormat.RGBA32, true);
            for (int y = 0; y < 128; y++)
                for (int x = 0; x < 128; x++)
                {
                    bool line = (x % 64) < 2 || (y % 64) < 2;
                    bool alt = ((x / 64) + (y / 64)) % 2 == 0;
                    float v = line ? 0.55f : (alt ? 1.0f : 0.9f);
                    v *= Mathf.Lerp(0.85f, 1.05f, Mathf.PerlinNoise(x * 0.08f, y * 0.08f)) + Random.value * 0.04f;
                    tiles.SetPixel(x, y, new Color(v, v, v, 1f));
                }
            tiles.wrapMode = TextureWrapMode.Repeat;
            tiles.Apply();
            return tiles;
        }

        // a realistic surface from the Horror School textures (worn vinyl floor, painted block wall, stained ceiling tiles), if linked
        static Material Surface(string kind, Color tint, Vector2 scale, float smooth)
        {
            var bc = PropLinks.Tex(kind + "_bc");
            if (bc == null) return null;
            var nm = PropLinks.Tex(kind + "_n");
            var m = new Material(MX.Mat(tint, smooth));
            m.SetTexture("_BaseMap", bc);
            m.mainTexture = bc;
            m.SetTextureScale("_BaseMap", scale);
            m.mainTextureScale = scale;
            if (nm != null) { m.SetTexture("_BumpMap", nm); m.EnableKeyword("_NORMALMAP"); m.SetFloat("_BumpScale", 1f); }
            return m;
        }

        static Material TexMat(Color c, Texture2D tex, float smooth)
        {
            var m = new Material(MX.Mat(c, smooth));
            m.SetTexture("_BaseMap", tex);
            m.mainTexture = tex;
            return m;
        }

        void OnDestroy() { Grand.Cleanup(); }

        public void Build()
        {
            I = this;
            MXData.Load();
            W = MXData.W;
            H = MXData.H;
            dynBlock = new bool[W, H];
            deck = new int[W, H];
            staticBlock = new bool[W, H];
            PrepDeckLift();

            var floors = new Dictionary<int, MB>();
            var walls = new Dictionary<int, MB>();
            var ceil = new MB();
            Vector2Int[] dirs = { new Vector2Int(1, 0), new Vector2Int(-1, 0), new Vector2Int(0, 1), new Vector2Int(0, -1) };
            float hs = MX.S * 0.5f;
            float WallHeight(int wx, int wy)
            {
                float wallHeight = MX.WALL_H;
                foreach (var dir in dirs)
                {
                    var adjacent = new Vector2Int(wx + dir.x, wy + dir.y);
                    if (!IsWall(adjacent)) wallHeight = Mathf.Max(wallHeight, Ceil(adjacent));
                }
                return wallHeight;
            }

            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    var t = new Vector2Int(x, y);
                    if (IsWall(t)) continue;
                    int th = MXData.Theme[x, y];
                    if (!floors.ContainsKey(th)) { floors[th] = new MB(); walls[th] = new MB(); }
                    Vector3 c = MX.W(t);
                    float h = Ceil(t);
                    Vector3 a = c + new Vector3(-hs, 0, -hs), b = c + new Vector3(hs, 0, -hs), cc = c + new Vector3(hs, 0, hs), d = c + new Vector3(-hs, 0, hs);
                    Vector2 u0 = new Vector2(x, y) * 0.5f;
                    floors[th].Quad(a, b, cc, d, Vector3.up, u0, u0 + new Vector2(0.5f, 0), u0 + new Vector2(0.5f, 0.5f), u0 + new Vector2(0, 0.5f));
                    Vector3 up = Vector3.up * h;
                    if (!ProductionHall.IsDomed(th)) ceil.Quad(a + up, b + up, cc + up, d + up, Vector3.down, u0, u0 + new Vector2(0.5f, 0), u0 + new Vector2(0.5f, 0.5f), u0 + new Vector2(0, 0.5f));
                    foreach (var dir in dirs)
                    {
                        var nb = t + dir;
                        float lo;
                        if (IsWall(nb)) lo = 0f;
                        else if (Ceil(nb) < h - 0.01f) lo = Ceil(nb);
                        else continue;
                        // edge between t and nb; the wall faces back into t
                        Vector3 nrm = new Vector3(-dir.x, 0, dir.y);
                        Vector3 ec = c + new Vector3(dir.x * hs, 0, -dir.y * hs);
                        Vector3 side = new Vector3(dir.y, 0, dir.x) * hs;
                        Vector3 p0 = ec - side + Vector3.up * lo, p1 = ec + side + Vector3.up * lo, p2 = ec + side + up, p3 = ec - side + up;
                        float along = (dir.x != 0 ? y : x) * 0.5f;
                        if (lo == 0f && h >= MX.WALL_H - 0.01f) wallSlots.Add(new WallSlot { pos = ec, normal = nrm, theme = th, tile = t, dir = dir });
                        walls[th].Quad(p0, p1, p2, p3, nrm, new Vector2(along, lo * 0.25f), new Vector2(along + 0.5f, lo * 0.25f), new Vector2(along + 0.5f, h * 0.25f), new Vector2(along, h * 0.25f));
                    }
                }

            var root = new GameObject("Geometry").transform;
            root.SetParent(transform, false);
            foreach (var kv in floors)
            {
                Color fc = MX.THEME[Mathf.Clamp(kv.Key, 0, MX.THEME.Length - 1)];
                kv.Value.Make("Floor_" + kv.Key, root, ProductionHall.IsHall(kv.Key) ? ProductionHall.FloorMat() : kv.Key == 32 ? TexMat(new Color(0.22f, 0.32f, 0.16f), Grime(), 0.05f) : Surface("floor", Color.Lerp(new Color(0.8f, 0.8f, 0.8f), fc, 0.3f), new Vector2(2f, 2f), 0.3f) ?? TexMat(fc * 0.85f, Tiles(), 0.35f));
                walls[kv.Key].Make("Walls_" + kv.Key, root, Surface("wall", Color.Lerp(new Color(0.85f, 0.85f, 0.85f), fc, 0.2f), new Vector2(2f, 1f), 0.15f) ?? TexMat(Color.Lerp(fc, new Color(0.3f, 0.3f, 0.34f), 0.45f), Grime(), 0.08f));
            }
            ceil.Make("Ceiling", root, Surface("ceil", new Color(0.55f, 0.55f, 0.55f), new Vector2(3f, 3f), 0.05f) ?? TexMat(new Color(0.12f, 0.12f, 0.14f), Grime(), 0f));

            // colliders: merged runs of wall tiles, low vent ceilings, and one floor slab
            var cols = new GameObject("Colliders").transform;
            cols.SetParent(transform, false);
            for (int y = 0; y < H; y++)
            {
                int x = 0;
                while (x < W)
                {
                    if (!IsWall(new Vector2Int(x, y))) { x++; continue; }
                    int x0 = x;
                    float wallHeight = WallHeight(x, y);
                    while (x < W && IsWall(new Vector2Int(x, y)) && Mathf.Abs(WallHeight(x, y) - wallHeight) < 0.01f) x++;
                    AddBox(cols, new Vector3((x0 + x) * 0.5f * MX.S, wallHeight * 0.5f, -(y + 0.5f) * MX.S), new Vector3((x - x0) * MX.S, wallHeight, MX.S));
                }
            }
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                    if (IsVent(new Vector2Int(x, y)) && !IsWall(new Vector2Int(x, y)))
                        AddBox(cols, MX.W(new Vector2Int(x, y), (MX.VENT_H + MX.WALL_H) * 0.5f), new Vector3(MX.S, MX.WALL_H - MX.VENT_H, MX.S));
            // a solid ceiling over every room, so a jump, a swing or a climbing MX can never get above it and see outside the map
            for (int y = 0; y < H; y++)
            {
                int x = 0;
                while (x < W)
                {
                    var tt = new Vector2Int(x, y);
                    if (IsWall(tt) || IsVent(tt)) { x++; continue; }
                    int x0 = x; float ch = Ceil(tt);
                    while (x < W && !IsWall(new Vector2Int(x, y)) && !IsVent(new Vector2Int(x, y)) && Mathf.Abs(Ceil(new Vector2Int(x, y)) - ch) < 0.01f) x++;
                    AddBox(cols, new Vector3((x0 + x) * 0.5f * MX.S, ch + 0.5f, -(y + 0.5f) * MX.S), new Vector3((x - x0) * MX.S, 1f, MX.S));
                }
            }
            AddBox(cols, new Vector3(W * MX.S * 0.5f, -2f, -H * MX.S * 0.5f), new Vector3(W * MX.S, 4f, H * MX.S));   // a thick slab: nothing falls through

            BuildDoors();
            BuildWallDecor();
            BuildProps();
            BuildVellumShowcase();
            BuildStage();
            ProductionHall.Build(this);
            AreaDressing.Build(this);
            Outdoors.Build(this);
            RoomDetail.Build(this);
            SetDressing.Build(this);
            Grand.Build(this);
            Floors.Build(this);
            Stages.Build(this);
            BuildLamps();
            BuildLockers();
            BuildVentMouths();
            BuildSigns();
            BuildMapTexture();
            Park.Build(this);   // after the map texture: the park map boards show it
            RoomDress.Build(this);   // downloaded model packs: the rooms filled with their own furniture
            WallArt.Build(this);     // posters, stripe bands, arrows and room plates (WallArt.cs)
            SecurityOffice.Build(this);   // the night guard's room: desk, monitors, fan, corkboard, plate, lamp
            FixDeckWalls();
        }

        // anything wall-like standing on a catwalk with no collider is a wall you could walk through: long thin boards
        // are taken down (they only blocked the view and the walkway), thick pillars and machines get a real collider
        void FixDeckWalls()
        {
            int hid = 0, solid = 0;
            foreach (var r in GetComponentsInChildren<MeshRenderer>())
            {
                if (r == null || r.GetComponent<TextMesh>() != null || r.GetComponent<Collider>() != null) continue;
                var b = r.bounds;
                if (b.size.y < 1.0f || Mathf.Max(b.size.x, b.size.z) < 1.2f || Mathf.Min(b.size.x, b.size.z) > 1.0f) continue;
                var tt = MX.Tile(b.center); if (!OnDeck(tt)) continue;
                float dh = FloorY(tt, 1);
                if (b.min.y > dh + 0.8f || b.max.y < dh + 0.8f) continue;
                bool wallDecor = false; for (var q = r.transform; q != null; q = q.parent) if (q.name == "WallDecor") { wallDecor = true; break; }
                if (wallDecor) continue;   // pipes and plates hugging a wall: flush, nothing to walk into
                float thin = Mathf.Min(b.size.x, b.size.z), longest = Mathf.Max(b.size.x, b.size.z);
                if (thin <= 0.25f && longest >= 4f) { r.gameObject.SetActive(false); hid++; }
                else { r.gameObject.AddComponent<BoxCollider>(); solid++; }
            }
            Debug.Log("DECKWALLS hid " + hid + " solid " + solid);
        }

        static void AddBox(Transform parent, Vector3 center, Vector3 size)
        {
            var g = new GameObject("Box");
            g.transform.SetParent(parent, false);
            g.transform.position = center;
            var b = g.AddComponent<BoxCollider>();
            b.size = size;
            g.isStatic = true;
        }

        // ---------------------------------------------------------------- doors: Life Co. double swing doors, one per doorway
        // painted steel leaves in the wing's colour, hazard kick bands, chrome porthole windows, push bars, a gold stripe,
        // a heavy frame with hazard-striped posts and a status light on top
        void BuildDoors()
        {
            var root = new GameObject("Doors").transform;
            root.SetParent(transform, false);
            var frameM = MX.Mat(new Color(0.16f, 0.16f, 0.18f), 0.45f, 0f, 0.7f);
            var chrome = MX.Mat(new Color(0.78f, 0.78f, 0.8f), 0.85f, 0f, 1f);
            var dark = MX.Mat(new Color(0.08f, 0.08f, 0.09f), 0.4f, 0f, 0.6f);
            var yellow = MX.Mat(new Color(0.95f, 0.75f, 0.1f), 0.45f);
            var gold = MX.Mat(new Color(0.85f, 0.65f, 0.2f), 0.7f, 0f, 0.9f);
            var glass = MX.Glass(new Color(0.55f, 0.75f, 0.85f), 0.3f);
            var lightOn = MX.Mat(new Color(0.3f, 1f, 0.5f), 0.4f, 2.5f);
            var seen = new HashSet<Vector2Int>();
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    var t = new Vector2Int(x, y);
                    if (!IsDoorTile(t) || seen.Contains(t)) continue;
                    // the run of door tiles that makes one doorway
                    bool runX = IsDoorTile(t + Vector2Int.right) || IsDoorTile(t + Vector2Int.left);
                    bool runY = IsDoorTile(t + Vector2Int.up) || IsDoorTile(t + Vector2Int.down);
                    bool alongX;
                    if (runX && !runY) alongX = true;
                    else if (runY && !runX) alongX = false;
                    else alongX = !IsOpenFloor(t + Vector2Int.left) || !IsOpenFloor(t + Vector2Int.right);
                    Vector2Int step = alongX ? Vector2Int.right : Vector2Int.up;
                    var run = new List<Vector2Int>();
                    for (var q = t; IsDoorTile(q) && !seen.Contains(q); q += step) { run.Add(q); seen.Add(q); }
                    int n = run.Count;
                    float width = n * MX.S, doorH = n > 1 ? 4.6f : 4.2f;   // big enough for the MXs to walk through
                    var go = new GameObject("Door");
                    go.transform.SetParent(root, false);
                    Vector3 c0 = MX.W(run[0]), c1 = MX.W(run[n - 1]);
                    go.transform.position = (c0 + c1) * 0.5f;
                    go.transform.rotation = Quaternion.Euler(0, alongX ? 0 : 90, 0);
                    int th = MXData.Theme[x, y];
                    Color wing = MX.THEME[Mathf.Clamp(th, 0, MX.THEME.Length - 1)];
                    var paint = MX.Mat(Color.Lerp(wing, new Color(0.55f, 0.55f, 0.6f), 0.35f) * 0.85f, 0.5f, 0f, 0.35f);
                    // wall above the doorway up to the ceiling
                    float topH = Ceil(t);
                    var hm = MX.Mat(Color.Lerp(wing, new Color(0.3f, 0.3f, 0.34f), 0.45f) * 0.9f, 0.08f);
                    float dkh = 0f; foreach (var rt in run) dkh = Mathf.Max(dkh, Floors.DeckHAt(this, rt));
                    if (dkh > 0f)
                    {
                        // a catwalk crosses this doorway: leave a walkable gap above the deck instead of a solid lintel
                        float lo0 = doorH + 0.25f, lo1 = dkh - 0.45f, hi0 = dkh + 2.8f;
                        if (lo1 > lo0) MX.Prim(PrimitiveType.Cube, go.transform, new Vector3(0, (lo0 + lo1) * 0.5f, 0), new Vector3(width, lo1 - lo0, MX.S * 0.98f), hm);
                        if (topH > hi0) MX.Prim(PrimitiveType.Cube, go.transform, new Vector3(0, (hi0 + topH) * 0.5f, 0), new Vector3(width, topH - hi0 + 0.02f, MX.S * 0.98f), hm);
                    }
                    else
                    MX.Prim(PrimitiveType.Cube, go.transform, new Vector3(0, (doorH + 0.25f + topH) * 0.5f, 0), new Vector3(width, topH - doorH - 0.25f + 0.02f, MX.S * 0.98f), hm);
                    // frame: header and two posts with hazard stripes, a status light above
                    MX.Prim(PrimitiveType.Cube, go.transform, new Vector3(0, doorH + 0.12f, 0), new Vector3(width + 0.1f, 0.25f, 0.34f), frameM);
                    foreach (float side in new[] { -1f, 1f })
                    {
                        MX.Prim(PrimitiveType.Cube, go.transform, new Vector3(side * width * 0.5f, doorH * 0.5f, 0), new Vector3(0.16f, doorH, 0.34f), frameM);
                        for (int i = 0; i < 5; i++)
                            foreach (float face in new[] { -0.175f, 0.175f })
                                MX.Prim(PrimitiveType.Cube, go.transform, new Vector3(side * width * 0.5f, 0.25f + i * 0.32f, face), new Vector3(0.17f, 0.13f, 0.01f), i % 2 == 0 ? yellow : dark)
                                    .transform.localRotation = Quaternion.Euler(0, 0, 35f);
                        MX.Prim(PrimitiveType.Sphere, go.transform, new Vector3(0, doorH + 0.32f, side * 0.18f), new Vector3(0.16f, 0.1f, 0.06f), lightOn);
                    }
                    // the two leaves, hinged at the frame posts, swinging opposite ways
                    float lw = width * 0.5f - 0.1f;
                    Transform MakeLeaf(float side, out Collider col)
                    {
                        var hinge = new GameObject("hinge").transform;
                        hinge.SetParent(go.transform, false);
                        hinge.localPosition = new Vector3(side * (width * 0.5f - 0.08f), 0, 0);
                        var leaf = new GameObject("leaf").transform;
                        leaf.SetParent(hinge, false);
                        leaf.localPosition = new Vector3(-side * lw * 0.5f, 0, 0);
                        var slab = MX.Prim(PrimitiveType.Cube, leaf, new Vector3(0, doorH * 0.5f, 0), new Vector3(lw - 0.01f, doorH - 0.02f, 0.08f), paint, true);
                        col = slab.GetComponent<Collider>();
                        foreach (float f in new[] { -1f, 1f })
                        {
                            float z = f * 0.045f;
                            MX.Prim(PrimitiveType.Cube, leaf, new Vector3(0, 0.2f, z), new Vector3(lw - 0.02f, 0.4f, 0.01f), dark);            // kick plate
                            int stripes = Mathf.Max(3, Mathf.RoundToInt(lw / 0.16f));
                            for (int i = 0; i < stripes; i++)                                                                                       // hazard band
                                MX.Prim(PrimitiveType.Cube, leaf, new Vector3(-lw * 0.5f + (i + 0.5f) * lw / stripes, 0.47f, z), new Vector3(lw / stripes, 0.12f, 0.012f), i % 2 == 0 ? yellow : dark);
                            MX.Prim(PrimitiveType.Cube, leaf, new Vector3(side * (lw * 0.5f - 0.09f), doorH * 0.55f, z), new Vector3(0.05f, doorH * 0.7f, 0.012f), gold);   // stripe at the hinge edge
                            // push bar
                            MX.Prim(PrimitiveType.Cylinder, leaf, new Vector3(0, 1.05f, f * 0.11f), new Vector3(0.05f, lw * 0.36f, 0.05f), chrome).transform.localRotation = Quaternion.Euler(0, 0, 90);
                            foreach (float bx in new[] { -lw * 0.3f, lw * 0.3f })
                                MX.Prim(PrimitiveType.Cube, leaf, new Vector3(bx, 1.05f, f * 0.075f), new Vector3(0.04f, 0.06f, 0.07f), chrome);
                            // round porthole with a chrome rim
                            var rim = MX.Prim(PrimitiveType.Cylinder, leaf, new Vector3(0, doorH * 0.68f, z), new Vector3(0.36f, 0.012f, 0.36f), chrome);
                            rim.transform.localRotation = Quaternion.Euler(90, 0, 0);
                        }
                        var win = MX.Prim(PrimitiveType.Cylinder, leaf, new Vector3(0, doorH * 0.68f, 0), new Vector3(0.29f, 0.05f, 0.29f), glass);
                        win.transform.localRotation = Quaternion.Euler(90, 0, 0);
                        return hinge;
                    }
                    Collider ca, cb;
                    var h1 = MakeLeaf(-1f, out ca);
                    var h2 = MakeLeaf(1f, out cb);
                    var ad = go.AddComponent<AutoDoor>();
                    ad.hinge = h1; ad.hinge2 = h2;
                    ad.col = ca; ad.col2 = cb;
                    ad.tile = run[n / 2];
                    ad.reach = width * 0.5f + 1.8f;
                    doors.Add(ad);
                }
        }

        bool IsDoorTile(Vector2Int t) { int g = G(t); return g == 3 || g == 4; }

        void BuildVellumShowcase()
        {
            var display = new GameObject("Vellum_Reception_Showcase").transform;
            display.SetParent(transform, false);
            display.position = MX.W(new Vector2(35.5f, 50f)) + Vector3.right * 0.08f;
            display.rotation = Quaternion.Euler(0, 90f, 0);

            var midnight = MX.Mat(new Color(0.035f, 0.055f, 0.16f), 0.48f);
            var vermilion = MX.Mat(new Color(0.62f, 0.065f, 0.045f), 0.42f);
            var ivory = MX.Mat(new Color(0.9f, 0.86f, 0.73f), 0.55f, 0f, 0.8f);
            var gold = MX.Mat(new Color(0.78f, 0.57f, 0.2f), 0.7f, 0f, 0.9f);
            var cyan = MX.Mat(new Color(0.12f, 0.88f, 1f), 0.45f, 2f);

            MX.Prim(PrimitiveType.Cube, display, new Vector3(0, 2.05f, -0.12f), new Vector3(3.65f, 4.1f, 0.18f), midnight);
            MX.Prim(PrimitiveType.Cube, display, new Vector3(-1.78f, 2.03f, 0.03f), new Vector3(0.14f, 4.05f, 0.22f), gold);
            MX.Prim(PrimitiveType.Cube, display, new Vector3(1.78f, 2.03f, 0.03f), new Vector3(0.14f, 4.05f, 0.22f), gold);
            MX.Prim(PrimitiveType.Cube, display, new Vector3(0, 4.05f, 0.03f), new Vector3(3.7f, 0.16f, 0.22f), gold);
            MX.Prim(PrimitiveType.Cube, display, new Vector3(0, 0.12f, 0.48f), new Vector3(2.7f, 0.24f, 1.4f), vermilion);
            MX.Prim(PrimitiveType.Cube, display, new Vector3(0, 0.26f, 0.48f), new Vector3(2.76f, 0.035f, 1.44f), gold);
            foreach (float sx in new[] { -1.53f, 1.53f })
                MX.Prim(PrimitiveType.Cube, display, new Vector3(sx, 2f, 0.05f), new Vector3(0.035f, 3.45f, 0.035f), cyan);

            MX.Prim(PrimitiveType.Cube, display, new Vector3(0, 3.58f, 0.17f), new Vector3(3.2f, 0.62f, 0.12f), vermilion);
            MX.Prim(PrimitiveType.Cube, display, new Vector3(0, 3.58f, 0.24f), new Vector3(3.05f, 0.5f, 0.025f), midnight);
            MX.Text(display, new Vector3(0, 3.67f, 0.27f), "MX VELLUM", ivory.color, 0.023f, 128).transform.localRotation = Quaternion.Euler(0, 180f, 0);
            MX.Text(display, new Vector3(0, 3.34f, 0.27f), "THE REHEARSAL", cyan.color, 0.018f, 96).transform.localRotation = Quaternion.Euler(0, 180f, 0);

            var counter = new GameObject("Vellum_Reception_Counter").transform;
            counter.SetParent(display, false);
            counter.localPosition = new Vector3(-2.7f, 0f, 0.9f);
            MX.Prim(PrimitiveType.Cube, counter, new Vector3(0, 0.55f, 0), new Vector3(1.5f, 1.1f, 0.82f), midnight);
            MX.Prim(PrimitiveType.Cube, counter, new Vector3(0, 1.13f, 0.02f), new Vector3(1.62f, 0.12f, 0.94f), ivory);
            MX.Prim(PrimitiveType.Cube, counter, new Vector3(0, 0.23f, 0.42f), new Vector3(1.35f, 0.045f, 0.025f), gold);
            MX.Text(counter, new Vector3(0, 0.67f, 0.42f), "RECEPTION", ivory.color, 0.016f, 96).transform.localRotation = Quaternion.Euler(0, 180f, 0);
            MX.Text(counter, new Vector3(0, 0.42f, 0.42f), "GUEST SERVICES", cyan.color, 0.009f, 72).transform.localRotation = Quaternion.Euler(0, 180f, 0);
            MX.Prim(PrimitiveType.Cylinder, counter, new Vector3(0.52f, 1.22f, 0.12f), new Vector3(0.09f, 0.035f, 0.09f), gold);
            MX.Prim(PrimitiveType.Sphere, counter, new Vector3(0.52f, 1.28f, 0.12f), Vector3.one * 0.07f, gold);

            var model = new GameObject("Vellum_Display_Pose").transform;
            model.SetParent(display, false);
            model.localPosition = new Vector3(0, 0.28f, 0.55f);
            var head = MXModel.Build("vellum", model, 0.76f, null);
            var rig = model.GetComponentInChildren<OmegaRig>();
            if (head == null || rig == null)
            {
                Debug.LogWarning("Vellum reception showcase was not built because no valid rigged Vellum model could be loaded.");
                Destroy(display.gameObject);
                return;
            }
            rig.friendly = true;
            rig.Express("stare");

            var spot = new GameObject("vellum_showcase_light").AddComponent<Light>();
            spot.transform.SetParent(display, false);
            spot.transform.localPosition = new Vector3(0, 3.3f, 1.7f);
            spot.transform.localRotation = Quaternion.Euler(12f, 0, 0);
            spot.type = LightType.Spot;
            spot.range = 7f;
            spot.spotAngle = 46f;
            spot.intensity = 4f;
            spot.color = new Color(0.45f, 0.85f, 1f);
            spot.shadows = LightShadows.None;
        }

        // ---------------------------------------------------------------- props
        void BuildProps()
        {
            var root = new GameObject("Props").transform;
            root.SetParent(transform, false);
            var pods = J.D(MXData.Map["pods"]);
            var statues = J.D(MXData.Map["statues"]);
            foreach (var kv in MXData.Props)
            {
                var t = kv.Key;
                var go = new GameObject(kv.Value);
                go.transform.SetParent(root, false);
                go.transform.position = MX.W(t);
                string pk = t.x + "," + t.y;
                // drop a prefab into Assets/MXMortem/Resources/Props/<kind> (e.g. Props/bookshelf) to replace the built-in model
                var prefab = (kv.Value == "pod" || kv.Value == "statue") ? null : Resources.Load<GameObject>("Props/" + kv.Value);
                var linked = (prefab == null && kv.Value != "pod" && kv.Value != "statue") ? PropLinks.Get(kv.Value) : null; // e.g. Horror School furniture
                if (prefab != null) PropFit.Place(prefab, go.transform, kv.Value, kv.Value == "planter" ? Quaternion.identity : (kv.Value == "tree" || kv.Value == "plant" || kv.Value == "flowers" ? Quaternion.Euler(0, (t.x * 73 + t.y * 37) % 360, 0) : FaceOpen(t))); // sized to the tile automatically
                else if (linked != null) PropFit.PlaceNative(linked, go.transform, kv.Value, FaceOpen(t));
                else BuildProp(kv.Value, go.transform, t, J.Has(pods, pk) ? J.L(pods[pk]) : null, J.Has(statues, pk) ? J.S(statues[pk]) : "");
                // storage furniture is built bigger, closer to real factory scale
                if (prefab == null && linked == null && (kv.Value == "bookshelf" || kv.Value == "shelf" || kv.Value == "filecab" || kv.Value == "cubby" || kv.Value == "plushshelf"))
                    go.transform.localScale = new Vector3(1.1f, 1.4f, 1.1f);
                if (MXData.Grid[t.x, t.y] == 1)
                {
                    var b = go.AddComponent<BoxCollider>();
                    b.center = new Vector3(0, 1.2f, 0);
                    b.size = new Vector3(MX.S * 0.9f, 2.4f, MX.S * 0.9f);
                }
            }
            // ball pit and conveyor strips
            var ballM = new[] { MX.Mat(new Color(0.9f, 0.2f, 0.2f), 0.6f), MX.Mat(new Color(0.2f, 0.5f, 0.95f), 0.6f), MX.Mat(new Color(0.95f, 0.85f, 0.2f), 0.6f), MX.Mat(new Color(0.3f, 0.85f, 0.4f), 0.6f) };
            foreach (var o in J.L(MXData.Map["ballpit"]))
            {
                var t = J.T(o);
                var c = MX.W(t);
                for (int i = 0; i < 6; i++)
                {
                    var b = MX.Prim(PrimitiveType.Sphere, root, c + new Vector3(Random.Range(-0.8f, 0.8f), 0.18f, Random.Range(-0.8f, 0.8f)), Vector3.one * 0.36f, ballM[Random.Range(0, 4)]);
                    b.isStatic = true;
                }
            }
            // conveyor belts: a frame, rollers, side rails and the belt itself
            var beltM = MX.Mat(new Color(0.1f, 0.1f, 0.11f), 0.5f);
            var frameM = MX.Mat(new Color(0.85f, 0.65f, 0.1f), 0.5f, 0f, 0.6f);
            var rollM = MX.Mat(new Color(0.55f, 0.56f, 0.6f), 0.7f, 0f, 1f);
            var cvPrefab = Resources.Load<GameObject>("Props/conveyor"); // a downloaded conveyor model, if there is one
            foreach (var kv in J.D(MXData.Map["conveyors"]))
            {
                var t = MXData.Key(kv.Key);
                var dir = J.L(kv.Value);
                bool alongX = J.I(dir[0]) != 0;
                var cv = new GameObject("Conveyor").transform;
                cv.SetParent(root, false);
                cv.position = MX.W(t);
                cv.rotation = Quaternion.Euler(0, alongX ? 0 : 90, 0);
                if (cvPrefab != null)
                {
                    PropFit.Place(cvPrefab, cv, "conveyor", Quaternion.identity, MX.S);
                    if ((t.x + t.y) % 4 == 0)
                        MX.Prim(PrimitiveType.Sphere, cv, new Vector3(0, 0.75f, 0), Vector3.one * 0.5f, MX.Mat(new Color(0.6f, 0.62f, 0.66f), 0.7f, 0f, 0.9f));
                    continue;
                }
                MX.Prim(PrimitiveType.Cube, cv, new Vector3(0, 0.62f, 0), new Vector3(MX.S, 0.06f, 1.1f), beltM);
                MX.Prim(PrimitiveType.Cube, cv, new Vector3(0, 0.66f, 0.6f), new Vector3(MX.S, 0.12f, 0.08f), frameM);
                MX.Prim(PrimitiveType.Cube, cv, new Vector3(0, 0.66f, -0.6f), new Vector3(MX.S, 0.12f, 0.08f), frameM);
                for (int i = 0; i < 4; i++)
                    MX.Prim(PrimitiveType.Cylinder, cv, new Vector3(-0.75f + i * 0.5f, 0.55f, 0), new Vector3(0.12f, 0.55f, 0.12f), rollM).transform.localRotation = Quaternion.Euler(90, 0, 0);
                foreach (var lx in new[] { -0.8f, 0.8f })
                    foreach (var lz in new[] { -0.55f, 0.55f })
                        MX.Prim(PrimitiveType.Cube, cv, new Vector3(lx, 0.3f, lz), new Vector3(0.08f, 0.6f, 0.08f), frameM);
                // a half-built MX head riding the belt now and then
                if ((t.x + t.y) % 4 == 0)
                    MX.Prim(PrimitiveType.Sphere, cv, new Vector3(0, 0.9f, 0), Vector3.one * 0.5f, MX.Mat(new Color(0.6f, 0.62f, 0.66f), 0.7f, 0f, 0.9f));
            }
            BuildPipes(root);
            // combine all the static prop meshes into a few big batches (much faster on a laptop GPU)
            StaticBatchingUtility.Combine(root.gameObject);
            foreach (var o in J.L(MXData.Map["steam"]))
            {
                var g = MX.Prim(PrimitiveType.Cylinder, root, MX.W(J.T(o), 0.05f), new Vector3(1.2f, 0.05f, 1.2f), MX.Mat(new Color(0.5f, 0.5f, 0.55f), 0.5f, 0f, 0.8f));
                steams.Add(g.AddComponent<SteamVent>());
            }
        }

        void BuildProp(string k, Transform p, Vector2Int t, List<object> pod, string statueKind)
        {
            float s = MX.S;
            if (Grand.Prop(k, p, t, statueKind)) { foreach (var r in p.GetComponentsInChildren<Renderer>()) if (!(r is SkinnedMeshRenderer)) r.gameObject.isStatic = true; return; }
            switch (k)
            {
                case "turnstile":
                    MX.Prim(PrimitiveType.Cube, p, new Vector3(0, 0.5f, 0), new Vector3(0.5f, 1f, 0.9f), MX.Mat(new Color(0.55f, 0.57f, 0.62f), 0.6f, 0f, 0.8f));
                    for (int i = 0; i < 3; i++)
                        MX.Prim(PrimitiveType.Cylinder, p, new Vector3(0.45f, 0.9f, 0), new Vector3(0.05f, 0.45f, 0.05f), MX.Mat(new Color(0.85f, 0.85f, 0.9f), 0.8f, 0f, 1f)).transform.localRotation = Quaternion.Euler(i * 120f, 0, 90);
                    MX.Prim(PrimitiveType.Sphere, p, new Vector3(0, 1.05f, -0.3f), Vector3.one * 0.1f, MX.Mat(new Color(0.2f, 1f, 0.3f), 0.5f, 2f));
                    break;
                case "ticketbooth":
                    MX.Prim(PrimitiveType.Cube, p, new Vector3(0, 1.2f, 0), new Vector3(s * 0.95f, 2.4f, 1.6f), MX.Mat(new Color(0.75f, 0.2f, 0.25f), 0.4f));
                    MX.Prim(PrimitiveType.Cube, p, new Vector3(0, 1.5f, -0.81f), new Vector3(1.3f, 0.8f, 0.02f), MX.Mat(new Color(0.2f, 0.35f, 0.45f), 0.95f, 0.3f));
                    for (int i = 0; i < 4; i++)
                        MX.Prim(PrimitiveType.Cube, p, new Vector3(-0.72f + i * 0.48f, 2.55f, -0.2f), new Vector3(0.24f, 0.3f, 2f), MX.Mat(i % 2 == 0 ? Color.white : new Color(0.75f, 0.2f, 0.25f), 0.4f));
                    break;
                case "standee":
                    {
                        // a giant cardboard cut-out of Omega 090: the park's old mascot
                        MX.Prim(PrimitiveType.Cube, p, new Vector3(0, 0.05f, 0), new Vector3(1.2f, 0.1f, 0.8f), MX.Mat(new Color(0.45f, 0.3f, 0.18f)));
                        var cut = new GameObject("omega_cutout").transform;
                        cut.SetParent(p, false);
                        cut.localScale = new Vector3(1f, 1f, 0.12f);
                        MXModel.Build("omega", cut, 1.05f, null);
                        var tm = MX.Text(p, new Vector3(0, 0.4f, -0.2f), "SAY HI TO OMEGA!", new Color(1f, 0.85f, 0.3f), 0.025f);
                        tm.transform.localRotation = Quaternion.Euler(0, 180, 0);
                    }
                    break;
                case "display":
                    MX.Prim(PrimitiveType.Cube, p, new Vector3(0, 0.5f, 0), new Vector3(1.4f, 1f, 1.4f), MX.Mat(new Color(0.3f, 0.25f, 0.2f)));
                    MX.Prim(PrimitiveType.Cube, p, new Vector3(0, 1.5f, 0), new Vector3(1.3f, 1f, 1.3f), MX.Mat(new Color(0.55f, 0.8f, 0.85f), 0.98f, 0.15f));
                    MX.Prim(PrimitiveType.Sphere, p, new Vector3(-0.3f, 1.25f, 0), Vector3.one * 0.4f, MX.Mat(new Color(0.6f, 0.3f, 0.8f)));
                    MX.Prim(PrimitiveType.Sphere, p, new Vector3(0.3f, 1.25f, 0), Vector3.one * 0.4f, MX.Mat(new Color(1f, 0.5f, 0.2f)));
                    break;
                case "vending":
                    MX.Prim(PrimitiveType.Cube, p, new Vector3(0, 1.1f, 0), new Vector3(1.4f, 2.2f, 1f), MX.Mat(new Color(0.15f, 0.4f, 0.75f), 0.5f));
                    MX.Prim(PrimitiveType.Cube, p, new Vector3(-0.15f, 1.3f, -0.51f), new Vector3(0.9f, 1.4f, 0.02f), MX.Mat(new Color(0.6f, 0.85f, 0.95f), 0.95f, 0.9f));
                    MX.Prim(PrimitiveType.Cube, p, new Vector3(0, 2.05f, -0.51f), new Vector3(1.2f, 0.2f, 0.02f), MX.Mat(new Color(1f, 0.3f, 0.2f), 0.5f, 1.5f));
                    break;
                case "mapboard":
                    MX.Prim(PrimitiveType.Cube, p, new Vector3(0, 0.8f, 0), new Vector3(0.12f, 1.6f, 0.12f), MX.Mat(new Color(0.3f, 0.3f, 0.32f)));
                    MX.Prim(PrimitiveType.Cube, p, new Vector3(0, 1.7f, 0), new Vector3(1.6f, 1.1f, 0.08f), MX.Mat(new Color(0.95f, 0.9f, 0.7f), 0.2f, 0.25f));
                    MX.Prim(PrimitiveType.Cube, p, new Vector3(-0.3f, 1.8f, -0.05f), new Vector3(0.4f, 0.3f, 0.01f), MX.Mat(new Color(0.3f, 0.7f, 0.4f)));
                    MX.Prim(PrimitiveType.Cube, p, new Vector3(0.3f, 1.55f, -0.05f), new Vector3(0.4f, 0.3f, 0.01f), MX.Mat(new Color(0.4f, 0.5f, 0.9f)));
                    MX.Text(p, new Vector3(0, 2.4f, -0.06f), "YOU ARE HERE", new Color(1f, 0.3f, 0.3f), 0.025f).transform.localRotation = Quaternion.identity;
                    break;
                case "photobooth":
                    MX.Prim(PrimitiveType.Cube, p, new Vector3(0, 1.2f, 0), new Vector3(1.6f, 2.4f, 1.6f), MX.Mat(new Color(0.85f, 0.75f, 0.2f), 0.4f));
                    MX.Prim(PrimitiveType.Cube, p, new Vector3(0, 1.1f, -0.81f), new Vector3(0.8f, 1.8f, 0.02f), MX.Mat(new Color(0.55f, 0.1f, 0.2f), 0.2f));
                    MX.Text(p, new Vector3(0, 2.2f, -0.83f), "PHOTOS", Color.white, 0.03f).transform.localRotation = Quaternion.identity;
                    break;
                case "trashcan":
                    MX.Prim(PrimitiveType.Cylinder, p, new Vector3(0, 0.5f, 0), new Vector3(0.7f, 0.5f, 0.7f), MX.Mat(new Color(0.25f, 0.45f, 0.3f), 0.4f));
                    MX.Prim(PrimitiveType.Cylinder, p, new Vector3(0, 1.02f, 0), new Vector3(0.75f, 0.03f, 0.75f), MX.Mat(new Color(0.15f, 0.25f, 0.18f)));
                    break;
                case "balloon":
                    {
                        Color[] bc2 = { new Color(1f, 0.3f, 0.35f), new Color(0.35f, 0.6f, 1f), new Color(1f, 0.85f, 0.3f), new Color(0.5f, 0.9f, 0.5f) };
                        for (int i = 0; i < 3; i++)
                        {
                            var bpos = new Vector3(-0.3f + i * 0.3f, 2.6f + (i % 2) * 0.3f, Random.Range(-0.2f, 0.2f));
                            MX.Prim(PrimitiveType.Sphere, p, bpos, new Vector3(0.45f, 0.55f, 0.45f), MX.Mat(bc2[(t.x + i) % 4], 0.8f, 0.2f));
                            MX.Prim(PrimitiveType.Cylinder, p, new Vector3(bpos.x * 0.5f, 1.2f, 0), new Vector3(0.01f, 1.2f, 0.01f), MX.Mat(Color.white));
                        }
                        MX.Prim(PrimitiveType.Cube, p, new Vector3(0, 0.05f, 0), new Vector3(0.2f, 0.1f, 0.2f), MX.Mat(new Color(0.3f, 0.3f, 0.3f)));
                    }
                    break;
                case "rope":
                    MX.Prim(PrimitiveType.Cylinder, p, new Vector3(-0.8f, 0.5f, 0), new Vector3(0.1f, 0.5f, 0.1f), MX.Mat(new Color(0.85f, 0.7f, 0.2f), 0.8f, 0f, 1f));
                    MX.Prim(PrimitiveType.Cylinder, p, new Vector3(0.8f, 0.5f, 0), new Vector3(0.1f, 0.5f, 0.1f), MX.Mat(new Color(0.85f, 0.7f, 0.2f), 0.8f, 0f, 1f));
                    MX.Prim(PrimitiveType.Cube, p, new Vector3(0, 0.85f, 0), new Vector3(1.6f, 0.06f, 0.06f), MX.Mat(new Color(0.75f, 0.1f, 0.15f), 0.3f));
                    break;
                case "tree":
                    MX.Prim(PrimitiveType.Cylinder, p, new Vector3(0, 1f, 0), new Vector3(0.35f, 1f, 0.35f), MX.Mat(new Color(0.35f, 0.22f, 0.12f)));
                    MX.Prim(PrimitiveType.Sphere, p, new Vector3(0, 2.6f, 0), new Vector3(1.9f, 1.6f, 1.9f), MX.Mat(new Color(0.15f, 0.4f, 0.15f)));
                    break;
                case "plant":
                    MX.Prim(PrimitiveType.Cylinder, p, new Vector3(0, 0.3f, 0), new Vector3(0.6f, 0.3f, 0.6f), MX.Mat(new Color(0.6f, 0.35f, 0.2f)));
                    MX.Prim(PrimitiveType.Sphere, p, new Vector3(0, 0.95f, 0), new Vector3(0.9f, 0.9f, 0.9f), MX.Mat(new Color(0.2f, 0.5f, 0.2f)));
                    break;
                case "planter":
                    MX.Prim(PrimitiveType.Cube, p, new Vector3(0, 0.3f, 0), new Vector3(s * 0.9f, 0.6f, s * 0.9f), MX.Mat(new Color(0.45f, 0.3f, 0.18f)));
                    MX.Prim(PrimitiveType.Cube, p, new Vector3(0, 0.62f, 0), new Vector3(s * 0.8f, 0.1f, s * 0.8f), MX.Mat(new Color(0.25f, 0.45f, 0.15f)));
                    break;
                case "flowers":
                    foreach (var c in new[] { new Color(1f, 0.4f, 0.6f), new Color(1f, 0.85f, 0.3f), new Color(0.7f, 0.5f, 1f) })
                        MX.Prim(PrimitiveType.Sphere, p, new Vector3(Random.Range(-0.6f, 0.6f), 0.15f, Random.Range(-0.6f, 0.6f)), Vector3.one * 0.3f, MX.Mat(c));
                    break;
                case "fountain":
                    Outdoors.Fountain(p, t);   // one tiered fountain per 2x2 cluster, with running water
                    break;
                case "statue":
                    MX.Prim(PrimitiveType.Cube, p, new Vector3(0, 0.4f, 0), new Vector3(1.4f, 0.8f, 1.4f), MX.Mat(new Color(0.3f, 0.28f, 0.25f)));
                    if (statueKind != "")
                    {
                        var st = new GameObject("statue_" + statueKind).transform;
                        st.SetParent(p, false);
                        st.localPosition = new Vector3(0, 0.8f, 0);
                        MXModel.Build(statueKind, st, 0.75f, MX.Mat(new Color(0.85f, 0.65f, 0.2f), 0.7f, 0f, 0.9f));
                    }
                    break;
                case "reception":
                    if (J.Has(MXData.Map, "reception") && t.x == J.I(J.L(MXData.Map["reception"])[0])) Reception(p);
                    break;
                case "mxstage":
                    break;   // the show stage is built in one piece by BuildStage
                case "pod":
                    if (J.Has(MXData.Map, "mx_stage") || J.Has(MXData.Map, "mx_podiums")) { DisplaySpot(p, t, pod); break; }
                    MX.Prim(PrimitiveType.Cylinder, p, new Vector3(0, 0.15f, 0), new Vector3(1.6f, 0.15f, 1.6f), MX.Mat(new Color(0.2f, 0.2f, 0.24f), 0.5f, 0f, 0.7f));
                    MX.Prim(PrimitiveType.Cylinder, p, new Vector3(0, 3.2f, 0), new Vector3(1.6f, 0.15f, 1.6f), MX.Mat(new Color(0.2f, 0.2f, 0.24f), 0.5f, 0f, 0.7f));
                    string pkind = pod != null && pod.Count > 1 ? J.S(pod[1]) : "";
                    // glass tube, cables up to the dome frame, a status light
                    MX.Prim(PrimitiveType.Cylinder, p, new Vector3(0, 1.7f, 0), new Vector3(1.45f, 1.4f, 1.45f), MX.Glass(new Color(0.55f, 0.9f, 1f), 0.22f));
                    for (int i = 0; i < 4; i++)
                    {
                        float a = i * Mathf.PI * 0.5f + 0.4f;
                        MX.Prim(PrimitiveType.Cylinder, p, new Vector3(Mathf.Cos(a) * 0.74f, 1.7f, Mathf.Sin(a) * 0.74f), new Vector3(0.07f, 1.45f, 0.07f), MX.Mat(new Color(0.3f, 0.31f, 0.35f), 0.6f, 0f, 0.9f));
                    }
                    MX.Prim(PrimitiveType.Cylinder, p, new Vector3(0.3f, 3.5f, 0.2f), new Vector3(0.12f, 0.4f, 0.12f), MX.Mat(new Color(0.1f, 0.1f, 0.12f)));
                    MX.Prim(PrimitiveType.Sphere, p, new Vector3(0, 0.35f, -0.82f), Vector3.one * 0.14f, MX.Mat(new Color(0.3f, 0.9f, 1f), 0.5f, 2.5f));
                    if (pkind != "")
                    {
                        var m = new GameObject("pod_" + pkind).transform;
                        m.SetParent(p, false);
                        m.localPosition = new Vector3(0, 0.3f, 0f);
                        m.localRotation = Quaternion.LookRotation(-FaceVec(t) * -1f);
                        if (!Grand.FinalExhibit(m, pkind, Grand.ExhibitHeight(pkind) * 0.8f)) MXModel.Build(pkind, m, 0.8f, null);
                        podModels[pkind] = m.gameObject;
                    }
                    if (pod != null)
                    {
                        var fv = FaceVec(t);
                        var plaque = new GameObject("plaque").transform;
                        plaque.SetParent(p, false);
                        plaque.localPosition = fv * 0.82f + Vector3.up * 0.18f;
                        plaque.localRotation = Quaternion.LookRotation(-fv);
                        MX.Prim(PrimitiveType.Cube, plaque, Vector3.zero, new Vector3(1.1f, 0.22f, 0.04f), MX.Mat(new Color(0.85f, 0.65f, 0.2f), 0.7f, 0f, 0.9f));
                        MX.Text(plaque, new Vector3(0, 0, -0.03f), J.S(pod[0]), new Color(0.1f, 0.08f, 0.05f), 0.022f);
                    }
                    break;
                case "rug":
                    MX.Prim(PrimitiveType.Cube, p, new Vector3(0, 0.01f, 0), new Vector3(s, 0.02f, s), MX.Mat(new Color(0.55f, 0.1f, 0.12f)));
                    break;
                case "abcmat":
                    {
                        Color[] mc = { new Color(0.95f, 0.4f, 0.4f), new Color(0.4f, 0.75f, 0.95f), new Color(0.95f, 0.85f, 0.35f), new Color(0.5f, 0.85f, 0.5f) };
                        MX.Prim(PrimitiveType.Cube, p, new Vector3(0, 0.01f, 0), new Vector3(s * 0.98f, 0.02f, s * 0.98f), MX.Mat(mc[(t.x + t.y) % 4]));
                        var tm = MX.Text(p, new Vector3(0, 0.03f, 0), ((char)('A' + (t.x * 7 + t.y) % 26)).ToString(), Color.white, 0.1f);
                        tm.transform.localRotation = Quaternion.Euler(90, 0, 0);
                    }
                    break;
                case "napmat":
                    MX.Prim(PrimitiveType.Cube, p, new Vector3(0, 0.05f, 0), new Vector3(s * 0.9f, 0.1f, s * 0.5f), MX.Mat(new Color(0.55f, 0.75f, 0.95f)));
                    MX.Prim(PrimitiveType.Cube, p, new Vector3(-0.6f, 0.12f, 0), new Vector3(0.4f, 0.12f, 0.6f), MX.Mat(Color.white));
                    break;
                case "track":
                    MX.Prim(PrimitiveType.Cube, p, new Vector3(0, 0.05f, 0.45f), new Vector3(s, 0.08f, 0.08f), MX.Mat(new Color(0.5f, 0.5f, 0.55f), 0.6f, 0f, 0.9f));
                    MX.Prim(PrimitiveType.Cube, p, new Vector3(0, 0.05f, -0.45f), new Vector3(s, 0.08f, 0.08f), MX.Mat(new Color(0.5f, 0.5f, 0.55f), 0.6f, 0f, 0.9f));
                    for (int i = 0; i < 3; i++)
                        MX.Prim(PrimitiveType.Cube, p, new Vector3(-0.66f + i * 0.66f, 0.02f, 0), new Vector3(0.2f, 0.04f, 1.2f), MX.Mat(new Color(0.3f, 0.2f, 0.12f)));
                    break;
                case "train":
                    MX.Prim(PrimitiveType.Cube, p, new Vector3(0, 0.8f, 0), new Vector3(s * 0.98f, 1.3f, 1.5f), MX.Mat(new Color(0.85f, 0.2f, 0.25f), 0.5f));
                    MX.Prim(PrimitiveType.Cube, p, new Vector3(0, 1.2f, 0), new Vector3(s * 0.7f, 0.5f, 1.52f), MX.Mat(new Color(0.15f, 0.15f, 0.2f), 0.9f));
                    break;
                case "blocks":
                    {
                        Color[] bc = { new Color(0.9f, 0.25f, 0.25f), new Color(0.25f, 0.5f, 0.95f), new Color(0.95f, 0.8f, 0.2f), new Color(0.3f, 0.8f, 0.4f) };
                        MX.Prim(PrimitiveType.Cube, p, new Vector3(0, 0.85f, 0), Vector3.one * 1.7f, MX.Mat(bc[(t.x * 3 + t.y) % 4], 0.3f));
                        var tm = MX.Text(p, new Vector3(0, 0.85f, -0.86f), new[] { "A", "B", "C", "M", "X" }[(t.x + t.y) % 5], Color.white, 0.14f);
                        tm.transform.localRotation = Quaternion.identity;
                    }
                    break;
                case "slide":
                    MX.Prim(PrimitiveType.Cube, p, new Vector3(0, 1f, 0), new Vector3(1.2f, 0.2f, s * 1.1f), MX.Mat(new Color(1f, 0.6f, 0.1f), 0.5f)).transform.localRotation = Quaternion.Euler(30, 0, 0);
                    MX.Prim(PrimitiveType.Cube, p, new Vector3(0, 1f, 0.8f), new Vector3(0.15f, 2f, 0.15f), MX.Mat(new Color(0.3f, 0.5f, 0.9f)));
                    break;
                case "toychest":
                    MX.Prim(PrimitiveType.Cube, p, new Vector3(0, 0.5f, 0), new Vector3(1.5f, 1f, 1f), MX.Mat(new Color(0.6f, 0.3f, 0.55f)));
                    MX.Prim(PrimitiveType.Cube, p, new Vector3(0, 1.05f, 0), new Vector3(1.6f, 0.15f, 1.1f), MX.Mat(new Color(0.85f, 0.5f, 0.75f)));
                    break;
                case "kiosk":
                    MX.Prim(PrimitiveType.Cube, p, new Vector3(0, 0.6f, 0), new Vector3(1.6f, 1.2f, 1.4f), MX.Mat(new Color(0.85f, 0.85f, 0.8f)));
                    for (int i = 0; i < 4; i++)
                        MX.Prim(PrimitiveType.Cube, p, new Vector3(-0.6f + i * 0.4f, 2.3f, 0), new Vector3(0.4f, 0.12f, 1.6f), MX.Mat(i % 2 == 0 ? new Color(0.1f, 0.55f, 0.65f) : new Color(0.95f, 0.95f, 0.9f)));
                    MX.Prim(PrimitiveType.Cylinder, p, new Vector3(0.7f, 1.2f, 0.6f), new Vector3(0.06f, 1.2f, 0.06f), MX.Mat(Color.gray));
                    MX.Prim(PrimitiveType.Cylinder, p, new Vector3(-0.7f, 1.2f, -0.6f), new Vector3(0.06f, 1.2f, 0.06f), MX.Mat(Color.gray));
                    break;
                case "lamppost":
                    MX.Prim(PrimitiveType.Cylinder, p, new Vector3(0, 1.4f, 0), new Vector3(0.15f, 1.4f, 0.15f), MX.Mat(new Color(0.15f, 0.3f, 0.3f), 0.4f, 0f, 0.6f));
                    MX.Prim(PrimitiveType.Sphere, p, new Vector3(0, 2.9f, 0), Vector3.one * 0.45f, MX.Mat(new Color(1f, 0.95f, 0.75f), 0.5f, 2f));
                    break;
                case "plushshelf":
                    {
                        MX.Prim(PrimitiveType.Cube, p, new Vector3(0, 1f, 0), new Vector3(s * 0.95f, 2f, 0.7f), MX.Mat(new Color(0.4f, 0.26f, 0.16f)));
                        Color[] pc = { new Color(0.6f, 0.3f, 0.8f), new Color(0.9f, 0.9f, 0.95f), new Color(1f, 0.5f, 0.2f), new Color(0.35f, 0.95f, 0.8f) };
                        for (int r = 0; r < 3; r++)
                            for (int i = 0; i < 3; i++)
                                MX.Prim(PrimitiveType.Sphere, p, new Vector3(-0.6f + i * 0.6f, 0.4f + r * 0.6f, -0.38f), Vector3.one * 0.35f, MX.Mat(pc[(t.x + i + r) % 4]));
                    }
                    break;
                case "elevator":
                    MX.Prim(PrimitiveType.Cube, p, new Vector3(0, 1.5f, 0), new Vector3(s * 0.9f, 3f, 0.4f), MX.Mat(new Color(0.6f, 0.62f, 0.66f), 0.7f, 0f, 0.9f));
                    MX.Prim(PrimitiveType.Cube, p, new Vector3(0, 1.4f, -0.22f), new Vector3(0.04f, 2.6f, 0.04f), MX.Mat(Color.black));
                    MX.Prim(PrimitiveType.Sphere, p, new Vector3(0.7f, 1.3f, -0.22f), Vector3.one * 0.12f, MX.Mat(new Color(1f, 0.3f, 0.2f), 0.5f, 2f));
                    break;
                case "seat":
                    MX.Prim(PrimitiveType.Cube, p, new Vector3(0, 0.45f, 0), new Vector3(s * 0.8f, 0.2f, 0.8f), MX.Mat(new Color(0.6f, 0.12f, 0.15f)));
                    MX.Prim(PrimitiveType.Cube, p, new Vector3(0, 0.85f, 0.35f), new Vector3(s * 0.8f, 0.8f, 0.15f), MX.Mat(new Color(0.6f, 0.12f, 0.15f)));
                    break;
                case "stage":
                    MX.Prim(PrimitiveType.Cube, p, new Vector3(0, 0.05f, 0), new Vector3(s, 0.1f, s), MX.Mat(new Color(0.4f, 0.25f, 0.15f), 0.4f));
                    break;
                case "chalkboard":
                    {
                        // hung flush on the wall behind it; only where there IS a wall (never across a doorway),
                        // joined into one long board with the neighbouring tiles, framed at the ends
                        Vector2Int bk = Vector2Int.zero;
                        foreach (var d in new[] { Vector2Int.down, Vector2Int.up, Vector2Int.left, Vector2Int.right })
                            if (IsWall(t + d)) { bk = d; break; }
                        if (bk == Vector2Int.zero) break;
                        Vector3 back = new Vector3(bk.x, 0, -bk.y);
                        var sd = new Vector2Int(bk.y, bk.x);
                        Vector3 sideW = new Vector3(sd.x, 0, -sd.y);
                        bool joinA = IsBoardTile(t + sd, bk), joinB = IsBoardTile(t - sd, bk);
                        float ea = joinA ? s * 0.5f + 0.005f : s * 0.5f - 0.25f;
                        float eb = joinB ? s * 0.5f + 0.005f : s * 0.5f - 0.25f;
                        float w = ea + eb;
                        Vector3 o = back * (s * 0.5f - 0.033f) + sideW * ((ea - eb) * 0.5f);
                        var rot = Quaternion.LookRotation(back);
                        var frame = MX.Mat(new Color(0.5f, 0.35f, 0.2f), 0.35f);
                        MX.Prim(PrimitiveType.Cube, p, o + Vector3.up * 1.7f, new Vector3(w, 1.2f, 0.06f), MX.Mat(new Color(0.1f, 0.22f, 0.15f), 0.15f)).transform.rotation = rot;
                        MX.Prim(PrimitiveType.Cube, p, o + Vector3.up * 1.08f - back * 0.05f, new Vector3(w, 0.05f, 0.12f), frame).transform.rotation = rot;     // chalk tray
                        MX.Prim(PrimitiveType.Cube, p, o + Vector3.up * 2.32f, new Vector3(w, 0.07f, 0.07f), frame).transform.rotation = rot;
                        MX.Prim(PrimitiveType.Cube, p, o + Vector3.up * 1.12f, new Vector3(w, 0.06f, 0.07f), frame).transform.rotation = rot;
                        foreach (var e in new[] { joinA ? 0f : ea, joinB ? 0f : -eb })
                            if (e != 0f) MX.Prim(PrimitiveType.Cube, p, back * (s * 0.5f - 0.033f) + sideW * e + Vector3.up * 1.72f, new Vector3(0.07f, 1.27f, 0.07f), frame).transform.rotation = rot;
                        // chalk dust and a scribble or two
                        if ((t.x + t.y) % 3 == 0)
                            MX.Prim(PrimitiveType.Cube, p, o + Vector3.up * 1.11f - back * 0.07f, new Vector3(0.09f, 0.02f, 0.02f), MX.Mat(Color.white)).transform.rotation = rot;
                    }
                    break;
                case "sdesk":
                case "desk":
                case "table":
                case "workbench":
                    {
                        Color tc = k == "workbench" ? new Color(0.45f, 0.42f, 0.38f) : (k == "sdesk" ? new Color(0.65f, 0.5f, 0.3f) : new Color(0.5f, 0.32f, 0.18f));
                        float tw = k == "sdesk" ? 1.1f : s * 0.9f;
                        MX.Prim(PrimitiveType.Cube, p, new Vector3(0, 0.78f, 0), new Vector3(tw, 0.08f, 1f), MX.Mat(tc, 0.3f));
                        foreach (var lx in new[] { -1f, 1f })
                            foreach (var lz in new[] { -1f, 1f })
                                MX.Prim(PrimitiveType.Cube, p, new Vector3(lx * (tw * 0.5f - 0.06f), 0.38f, lz * 0.44f), new Vector3(0.08f, 0.76f, 0.08f), MX.Mat(tc * 0.7f));
                        if (k == "desk") MX.Prim(PrimitiveType.Cube, p, new Vector3(0, 1.05f, 0.2f), new Vector3(0.6f, 0.45f, 0.08f), MX.Mat(new Color(0.15f, 0.35f, 0.4f), 0.9f, 0.6f));
                    }
                    break;
                case "monitor":   // removed: the monitor stands looked too much like another game
                    break;
                case "counter":
                case "stove":
                case "fridge":
                    {
                        float hh = k == "fridge" ? 2.2f : 1f;
                        Color cc = k == "stove" ? new Color(0.3f, 0.3f, 0.32f) : new Color(0.82f, 0.82f, 0.8f);
                        MX.Prim(PrimitiveType.Cube, p, new Vector3(0, hh * 0.5f, 0), new Vector3(s * 0.95f, hh, 1.2f), MX.Mat(cc, 0.5f, 0f, k == "fridge" ? 0.6f : 0f));
                        if (k == "stove")
                            for (int i = 0; i < 2; i++)
                                MX.Prim(PrimitiveType.Cylinder, p, new Vector3(-0.4f + i * 0.8f, 1.01f, 0), new Vector3(0.45f, 0.01f, 0.45f), MX.Mat(new Color(0.8f, 0.25f, 0.1f), 0.5f, 0.8f));
                    }
                    break;
                case "bookshelf":
                    PropDetail.Bookshelf(p, t, s);
                    break;
                case "filecab":
                    PropDetail.FilingCabinet(p, t);
                    p.localRotation = FaceOpen(t);
                    break;
                case "shelf":
                    PropDetail.MetalShelving(p, t, s);
                    break;
                case "cubby":
                    PropDetail.Cubby(p, t, s);
                    break;
                case "crate":
                    PropDetail.Crate(p, t);
                    break;
                case "barrel":
                    PropDetail.Barrel(p, t);
                    break;
                case "press":
                    PropDetail.Press(p);
                    break;
                case "robotarm":
                    PropDetail.RobotArm(p, t);
                    break;
                case "generator":
                    PropDetail.Generator(p);
                    break;
                case "boiler":
                    PropDetail.Boiler(p);
                    break;
                case "vat":
                    PropDetail.Vat(p);
                    break;
                case "console":
                    PropDetail.Console(p);
                    p.localRotation = FaceOpen(t);
                    break;
                case "kennel":
                    MX.Prim(PrimitiveType.Cube, p, new Vector3(0, 0.6f, 0), new Vector3(1.6f, 1.2f, 1.4f), MX.Mat(new Color(0.55f, 0.35f, 0.2f)));
                    MX.Prim(PrimitiveType.Cube, p, new Vector3(0, 0.45f, -0.71f), new Vector3(0.6f, 0.8f, 0.02f), MX.Mat(Color.black));
                    break;
                case "dogbed":
                    MX.Prim(PrimitiveType.Cylinder, p, new Vector3(0, 0.1f, 0), new Vector3(1.3f, 0.1f, 1f), MX.Mat(new Color(0.6f, 0.4f, 0.55f)));
                    break;
                case "bowl":
                    MX.Prim(PrimitiveType.Cylinder, p, new Vector3(0, 0.08f, 0), new Vector3(0.5f, 0.08f, 0.5f), MX.Mat(new Color(0.8f, 0.2f, 0.2f), 0.6f));
                    break;
                case "present":
                    MX.Prim(PrimitiveType.Cube, p, new Vector3(0, 0.5f, 0), Vector3.one * 1f, MX.Mat(new Color(0.85f, 0.25f, 0.6f)));
                    MX.Prim(PrimitiveType.Cube, p, new Vector3(0, 0.5f, 0), new Vector3(1.02f, 1.02f, 0.15f), MX.Mat(new Color(1f, 0.85f, 0.3f)));
                    break;
                case "bench":
                    MX.Prim(PrimitiveType.Cube, p, new Vector3(0, 0.45f, 0), new Vector3(s * 0.9f, 0.1f, 0.6f), MX.Mat(new Color(0.45f, 0.3f, 0.18f)));
                    MX.Prim(PrimitiveType.Cube, p, new Vector3(0, 0.22f, 0), new Vector3(s * 0.8f, 0.44f, 0.1f), MX.Mat(new Color(0.2f, 0.2f, 0.2f)));
                    break;
                case "arcade":
                case "speaker":
                    MX.Prim(PrimitiveType.Cube, p, new Vector3(0, 1f, 0), new Vector3(1f, 2f, 0.9f), MX.Mat(new Color(0.15f, 0.12f, 0.2f)));
                    MX.Prim(PrimitiveType.Cube, p, new Vector3(0, 1.4f, -0.46f), new Vector3(0.7f, 0.5f, 0.02f), MX.Mat(new Color(0.6f, 0.3f, 0.9f), 0.9f, 0.8f));
                    break;
                case "bed":
                case "rocker":
                    MX.Prim(PrimitiveType.Cube, p, new Vector3(0, 0.3f, 0), new Vector3(1.2f, 0.6f, s * 0.9f), MX.Mat(new Color(0.5f, 0.45f, 0.6f)));
                    break;
                default:
                    MX.Prim(PrimitiveType.Cube, p, new Vector3(0, 0.5f, 0), Vector3.one, MX.Mat(new Color(0.5f, 0.5f, 0.5f)));
                    break;
            }
            foreach (var r in p.GetComponentsInChildren<Renderer>()) r.gameObject.isStatic = true;
        }

        // ---------------------------------------------------------------- the MX show: every MX on its own podium with its own
        // little curtained booth and spotlight (FNAF-style performers), and Omega 090 towering on a big pedestal in the middle
        // with a tall curtain wrapped round behind him (like Huggy in the Poppy Playtime lobby)
        static readonly Color[] POD_COLS = {
            new Color(0.42f, 0.0f, 0.62f), new Color(0.05f, 0.45f, 0.5f), new Color(0.7f, 0.08f, 0.1f), new Color(0.85f, 0.55f, 0.05f), new Color(0.1f, 0.25f, 0.7f) };
        int podIndex;

        public float PodTop(Vector2Int t)
        {
            if (!J.Has(MXData.Map, "mx_podiums")) return 0.3f;
            var pods = J.D(MXData.Map["pods"]);
            string k = t.x + "," + t.y;
            if (!J.Has(pods, k)) return 0.3f;
            var l = J.L(pods[k]);
            return l.Count > 1 && J.S(l[1]) == "omega" ? 0.95f : 0.86f;
        }

        void Curtain(Transform p, float radius, float height, float a0, float a1, float y0, Material cloth, Material trim)
        {
            // pleated drape on an arc behind the podium (+Z is behind, -Z faces the visitors)
            int folds = Mathf.Max(6, Mathf.RoundToInt(radius * Mathf.Deg2Rad * (a1 - a0) / 0.3f));
            for (int i = 0; i <= folds; i++)
            {
                float a = Mathf.Deg2Rad * Mathf.Lerp(a0, a1, i / (float)folds);
                var pos = new Vector3(Mathf.Cos(a) * radius, y0 + height * 0.5f, Mathf.Sin(a) * radius);
                MX.Prim(PrimitiveType.Cylinder, p, pos, new Vector3(0.34f, height * 0.5f, 0.24f), cloth).transform.localRotation = Quaternion.Euler(0, 90f - Mathf.Rad2Deg * a, 0);
            }
            // gold rail with a scalloped valance along the top
            int segs = folds;
            for (int i = 0; i < segs; i++)
            {
                float a = Mathf.Deg2Rad * Mathf.Lerp(a0, a1, (i + 0.5f) / segs);
                float len = radius * Mathf.Deg2Rad * (a1 - a0) / segs + 0.04f;
                var pos = new Vector3(Mathf.Cos(a) * (radius - 0.05f), y0 + height + 0.05f, Mathf.Sin(a) * (radius - 0.05f));
                var rail = MX.Prim(PrimitiveType.Cube, p, pos, new Vector3(len, 0.12f, 0.08f), trim);
                rail.transform.localRotation = Quaternion.Euler(0, 90f - Mathf.Rad2Deg * a, 0);
                var sc = MX.Prim(PrimitiveType.Sphere, p, pos + Vector3.down * 0.22f, new Vector3(len, 0.35f, 0.12f), cloth);
                sc.transform.localRotation = rail.transform.localRotation;
            }
            // the curtain is solid: a few invisible blockers along the arc
            for (int i = 0; i < 5; i++)
            {
                float a = Mathf.Deg2Rad * Mathf.Lerp(a0, a1, (i + 0.5f) / 5f);
                var b = MX.Prim(PrimitiveType.Cube, p, new Vector3(Mathf.Cos(a) * radius, 1.2f, Mathf.Sin(a) * radius),
                    new Vector3(radius * Mathf.Deg2Rad * (a1 - a0) / 5f, 2.4f, 0.3f), trim, true);
                b.transform.localRotation = Quaternion.Euler(0, 90f - Mathf.Rad2Deg * a, 0);
                b.GetComponent<Renderer>().enabled = false;
            }
        }

        void DisplaySpot(Transform p, Vector2Int t, List<object> pod)
        {
            string pkind = pod != null && pod.Count > 1 ? J.S(pod[1]) : "";
            bool big = pkind == "omega";
            var gold = MX.Mat(new Color(0.85f, 0.65f, 0.2f), 0.7f, 0f, 0.9f);
            var velvet = MX.Mat(new Color(0.45f, 0.02f, 0.07f), 0.2f);
            var darkBase = MX.Mat(new Color(0.12f, 0.1f, 0.14f), 0.5f, 0f, 0.6f);
            p.rotation = Quaternion.identity;       // every booth faces the visitors (south)
            float baseH = PodTop(t);
            if (big)
            {
                // tiered round pedestal with a gold rim and a glowing ring
                MX.Prim(PrimitiveType.Cylinder, p, new Vector3(0, 0.2f, 0), new Vector3(3.4f, 0.2f, 3.4f), darkBase);
                MX.Prim(PrimitiveType.Cylinder, p, new Vector3(0, 0.55f, 0), new Vector3(2.7f, 0.17f, 2.7f), MX.Mat(new Color(0.42f, 0.0f, 0.62f), 0.6f));
                MX.Prim(PrimitiveType.Cylinder, p, new Vector3(0, 0.735f, 0), new Vector3(2.8f, 0.02f, 2.8f), gold);
                MX.Prim(PrimitiveType.Cylinder, p, new Vector3(0, 0.84f, 0), new Vector3(2.3f, 0.1f, 2.3f), MX.Mat(new Color(0.12f, 0.1f, 0.14f), 0.5f, 0f, 0.6f));   // top tier: Omega stands highest
                MX.Prim(PrimitiveType.Cylinder, p, new Vector3(0, 0.945f, 0), new Vector3(2.35f, 0.012f, 2.35f), gold);
                MX.Prim(PrimitiveType.Cylinder, p, new Vector3(0, 0.42f, 0), new Vector3(3.42f, 0.025f, 3.42f), MX.Mat(new Color(0.2f, 0.9f, 1f), 0.5f, 2.2f));
                // a tall curtain wrapped round behind him, a gold crown valance and the show banner
                Curtain(p, 2.9f, 7.0f, 15f, 165f, 0f, velvet, gold);
                MX.Prim(PrimitiveType.Cube, p, new Vector3(0, 7.55f, 2.6f), new Vector3(5.2f, 0.75f, 0.12f), MX.Mat(new Color(0.42f, 0.0f, 0.62f), 0.5f));
                MX.Prim(PrimitiveType.Cube, p, new Vector3(0, 7.95f, 2.58f), new Vector3(5.4f, 0.08f, 0.16f), gold);
                MX.Prim(PrimitiveType.Cube, p, new Vector3(0, 7.15f, 2.58f), new Vector3(5.4f, 0.08f, 0.16f), gold);
                MX.Text(p, new Vector3(0, 7.55f, 2.52f), "LIFE CO. PRESENTS: THE MXs!", new Color(1f, 0.85f, 0.3f), 0.045f, 96).transform.localRotation = Quaternion.identity;
                // tie-back tassels
                foreach (float sx in new[] { -2.45f, 2.45f })
                    MX.Prim(PrimitiveType.Sphere, p, new Vector3(sx, 2.2f, 0.75f), new Vector3(0.22f, 0.4f, 0.22f), gold);
                var sl = new GameObject("omega_spot").AddComponent<Light>();
                sl.transform.SetParent(p, false);
                sl.transform.localPosition = new Vector3(0, 8.3f, -5f);
                sl.transform.LookAt(p.position + Vector3.up * 3.2f);
                sl.type = LightType.Spot; sl.spotAngle = 40f; sl.range = 15f; sl.intensity = 10f;
                sl.color = new Color(0.8f, 0.65f, 1f); sl.shadows = LightShadows.Soft;
            }
            else if (pkind != "")
            {
                // a showroom stage: two tiers in its own colour, gold trim, a glowing underlight, little front steps,
                // a tall pleated booth with a scalloped marquee canopy, footlights and a lit name sign on top
                var col = POD_COLS[podIndex++ % POD_COLS.Length];
                var colM = MX.Mat(col, 0.55f);
                var glow = MX.Mat(col * 1.5f, 0.5f, 2.2f);
                var bulb = MX.Mat(new Color(1f, 0.85f, 0.5f), 0.5f, 2.5f);
                MX.Prim(PrimitiveType.Cylinder, p, new Vector3(0, 0.1f, 0), new Vector3(2.7f, 0.1f, 2.7f), darkBase, true);
                MX.Prim(PrimitiveType.Cylinder, p, new Vector3(0, 0.205f, 0), new Vector3(2.74f, 0.012f, 2.74f), gold);
                MX.Prim(PrimitiveType.Cylinder, p, new Vector3(0, 0.12f, 0), new Vector3(2.76f, 0.02f, 2.76f), glow);
                MX.Prim(PrimitiveType.Cylinder, p, new Vector3(0, 0.52f, 0), new Vector3(2.2f, 0.32f, 2.2f), colM, true);
                MX.Prim(PrimitiveType.Cylinder, p, new Vector3(0, 0.845f, 0), new Vector3(2.26f, 0.02f, 2.26f), gold);
                // studs round the drum
                for (int i = 0; i < 14; i++)
                {
                    float a = i / 14f * Mathf.PI * 2f;
                    MX.Prim(PrimitiveType.Sphere, p, new Vector3(Mathf.Cos(a) * 1.11f, 0.52f, Mathf.Sin(a) * 1.11f), Vector3.one * 0.07f, gold);
                }
                // front steps
                MX.Prim(PrimitiveType.Cube, p, new Vector3(0, 0.29f, -1.22f), new Vector3(1.1f, 0.18f, 0.4f), colM, true);
                MX.Prim(PrimitiveType.Cube, p, new Vector3(0, 0.385f, -1.22f), new Vector3(1.12f, 0.015f, 0.42f), gold);
                // tall booth: curtain, gold columns at its ends, marquee canopy
                Curtain(p, 1.75f, 5.0f, 8f, 172f, 0f, velvet, gold);
                foreach (float sx in new[] { -1f, 1f })
                {
                    var cp = new Vector3(sx * 1.78f, 0, -0.2f);
                    // QF13: gold end columns removed (they blocked the lobby)
                    MX.Prim(PrimitiveType.Sphere, p, new Vector3(sx * 1.55f, 2.4f, 0.5f), new Vector3(0.2f, 0.38f, 0.2f), gold);   // tie-back tassels
                }
                MX.Prim(PrimitiveType.Cylinder, p, new Vector3(0, 5.25f, 0.55f), new Vector3(3.9f, 0.08f, 2.6f), colM);
                MX.Prim(PrimitiveType.Cylinder, p, new Vector3(0, 5.18f, 0.55f), new Vector3(3.96f, 0.025f, 2.66f), gold);
                for (int i = 0; i < 13; i++)
                {
                    float a = Mathf.Deg2Rad * Mathf.Lerp(196f, 344f, i / 12f);
                    var sp = new Vector3(Mathf.Cos(a) * 1.95f, 5.02f, 0.55f + Mathf.Sin(a) * 1.3f);
                    MX.Prim(PrimitiveType.Sphere, p, sp, new Vector3(0.42f, 0.28f, 0.1f), colM).transform.localRotation = Quaternion.Euler(0, 90f - Mathf.Rad2Deg * a, 0);   // scallops
                    MX.Prim(PrimitiveType.Sphere, p, sp + Vector3.down * 0.18f, Vector3.one * 0.11f, bulb);
                }
                // footlights along the front edge
                for (int i = 0; i < 5; i++)
                {
                    float a = Mathf.Deg2Rad * Mathf.Lerp(235f, 305f, i / 4f);
                    MX.Prim(PrimitiveType.Sphere, p, new Vector3(Mathf.Cos(a) * 1.05f, 0.9f, Mathf.Sin(a) * 1.05f), new Vector3(0.12f, 0.07f, 0.12f), bulb);
                }
                // lit sign above the canopy with the MX's name
                var sign = MX.Prim(PrimitiveType.Cube, p, new Vector3(0, 5.75f, 0.1f), new Vector3(2.4f, 0.55f, 0.1f), MX.Mat(new Color(0.08f, 0.05f, 0.1f), 0.4f));
                MX.Prim(PrimitiveType.Cube, p, new Vector3(0, 5.75f, 0.13f), new Vector3(2.5f, 0.65f, 0.06f), gold);
                for (int i = 0; i < 8; i++)
                    foreach (float sy in new[] { 5.47f, 6.03f })
                        MX.Prim(PrimitiveType.Sphere, p, new Vector3(-1.05f + i * 0.3f, sy, 0.02f), Vector3.one * 0.07f, bulb);
                if (pod != null) MX.Text(p, new Vector3(0, 5.75f, 0.04f), J.S(pod[0]).ToUpper(), new Color(1f, 0.85f, 0.35f), 0.03f, 96).transform.localRotation = Quaternion.identity;
                // key light from the front, plus a coloured rim light from behind
                var sl = new GameObject("pod_spot").AddComponent<Light>();
                sl.transform.SetParent(p, false);
                sl.transform.localPosition = new Vector3(0, 5.0f, -2.2f);
                sl.transform.LookAt(p.position + Vector3.up * 2.2f);
                sl.type = LightType.Spot; sl.spotAngle = 60f; sl.range = 9f; sl.intensity = 4.2f;
                sl.color = Color.Lerp(new Color(1f, 0.92f, 0.8f), col, 0.2f); sl.shadows = LightShadows.None;
                var rim = new GameObject("pod_rim").AddComponent<Light>();
                rim.transform.SetParent(p, false);
                rim.transform.localPosition = new Vector3(0, 4.6f, 1.2f);
                rim.type = LightType.Point; rim.range = 4.5f; rim.intensity = 2.5f; rim.color = col * 1.3f; rim.shadows = LightShadows.None;
            }
            if (pkind != "")
            {
                var m = new GameObject("pod_" + pkind).transform;
                m.SetParent(p, false);
                m.localPosition = new Vector3(0, baseH, 0);
                m.rotation = Quaternion.LookRotation(Vector3.back);   // facing the visitors
                if (!Grand.FinalExhibit(m, pkind, Grand.ExhibitHeight(pkind))) MXModel.Build(pkind, m, 1f, null);
                podModels[pkind] = m.gameObject;
            }
            if (pod != null)
            {
                // name plate on the front of the podium
                var plaque = new GameObject("plaque").transform;
                plaque.SetParent(p, false);
                plaque.localPosition = big ? new Vector3(0, 0.25f, -1.73f) : new Vector3(0, 0.52f, -1.12f);
                plaque.localRotation = Quaternion.identity;
                MX.Prim(PrimitiveType.Cube, plaque, Vector3.zero, new Vector3(big ? 1.3f : 1.0f, 0.22f, 0.04f), gold);
                MX.Text(plaque, new Vector3(0, 0, -0.03f), J.S(pod[0]), new Color(0.1f, 0.08f, 0.05f), 0.022f);
            }
        }

        void BuildStage()
        {
            if (!J.Has(MXData.Map, "mx_stage") || J.Has(MXData.Map, "mx_podiums")) return;   // each MX now has its own podium
            var r = J.L(MXData.Map["mx_stage"]);
            Vector3 a = MX.W(new Vector2Int(J.I(r[0]), J.I(r[1]))), b = MX.W(new Vector2Int(J.I(r[2]), J.I(r[3])));
            float h = MX.S * 0.5f;
            float minX = Mathf.Min(a.x, b.x) - h, maxX = Mathf.Max(a.x, b.x) + h, minZ = Mathf.Min(a.z, b.z) - h, maxZ = Mathf.Max(a.z, b.z) + h;
            float w = maxX - minX, d = maxZ - minZ, cx = (minX + maxX) * 0.5f, cz = (minZ + maxZ) * 0.5f;
            const float H = 0.75f;
            var root = new GameObject("MX Stage").transform;
            root.SetParent(transform, false);
            var wood = MX.Mat(new Color(0.3f, 0.17f, 0.1f), 0.45f);
            var red = MX.Mat(new Color(0.5f, 0.03f, 0.08f), 0.25f);
            var gold = MX.Mat(new Color(0.85f, 0.65f, 0.2f), 0.7f, 0f, 0.9f);
            // the stage floor and its red skirt with a gold trim
            MX.Prim(PrimitiveType.Cube, root, new Vector3(cx, H * 0.5f, cz), new Vector3(w, H, d), wood);
            MX.Prim(PrimitiveType.Cube, root, new Vector3(cx, H * 0.5f, minZ - 0.03f), new Vector3(w, H, 0.05f), red);
            MX.Prim(PrimitiveType.Cube, root, new Vector3(cx, H, minZ - 0.05f), new Vector3(w + 0.1f, 0.07f, 0.08f), gold);
            // a pleated back curtain and two side drapes
            int folds = Mathf.RoundToInt(w / 0.4f);
            for (int i = 0; i <= folds; i++)
                MX.Prim(PrimitiveType.Cylinder, root, new Vector3(minX + i * w / folds, H + 2.6f, maxZ - 0.15f), new Vector3(0.42f, 2.6f, 0.3f), red);
            foreach (float sx in new[] { minX + 0.5f, maxX - 0.5f })
                for (int i = 0; i < 3; i++)
                    MX.Prim(PrimitiveType.Cylinder, root, new Vector3(sx + (sx < cx ? i : -i) * 0.35f, H + 2.6f, maxZ - 0.6f - i * 0.25f), new Vector3(0.45f, 2.6f, 0.35f), red);
            // a gold valance and the show banner
            MX.Prim(PrimitiveType.Cube, root, new Vector3(cx, H + 5.3f, maxZ - 0.4f), new Vector3(w + 0.4f, 0.5f, 0.15f), gold);
            var banner = MX.Prim(PrimitiveType.Cube, root, new Vector3(cx, H + 4.55f, maxZ - 0.45f), new Vector3(w * 0.55f, 0.75f, 0.06f), MX.Mat(new Color(0.42f, 0.0f, 0.62f), 0.5f));
            var tm = MX.Text(root, new Vector3(cx, H + 4.55f, maxZ - 0.5f), "LIFE CO. PRESENTS: THE MXs!", new Color(1f, 0.85f, 0.3f), 0.05f, 96);
            tm.transform.rotation = Quaternion.identity;
            // footlights along the front edge
            var bulb = MX.Mat(new Color(1f, 0.85f, 0.5f), 0.5f, 2.5f);
            for (float x = minX + 0.6f; x < maxX; x += 1.2f)
                MX.Prim(PrimitiveType.Sphere, root, new Vector3(x, H + 0.05f, minZ + 0.12f), Vector3.one * 0.16f, bulb);
            // three spotlights hanging in front of the stage
            for (int i = 0; i < 3; i++)
            {
                var sl = new GameObject("stage_spot").AddComponent<Light>();
                sl.transform.SetParent(root, false);
                sl.transform.position = new Vector3(minX + w * (0.18f + i * 0.32f), 6.8f, minZ - 5.5f);
                sl.transform.LookAt(new Vector3(minX + w * (0.18f + i * 0.32f), H + 1.6f, cz));
                sl.type = LightType.Spot; sl.spotAngle = 50f; sl.range = 16f; sl.intensity = 7f;
                sl.color = i == 1 ? new Color(1f, 0.85f, 0.65f) : new Color(1f, 0.55f, 0.75f);
                sl.shadows = i == 1 ? LightShadows.Soft : LightShadows.None;
            }
            // the stage itself is solid: you can't walk through it
            var col = root.gameObject.AddComponent<BoxCollider>();
            col.center = new Vector3(cx, 1.2f, cz) - root.position;
            col.size = new Vector3(w, 2.4f, d);
        }

        // ---------------------------------------------------------------- lamps
        void BuildLamps()
        {
            var root = new GameObject("Lamps").transform;
            root.SetParent(transform, false);
            var bulb = MX.Mat(new Color(1f, 0.92f, 0.75f), 0.5f, 2.5f);
            var housing = MX.Mat(new Color(0.15f, 0.15f, 0.16f), 0.3f, 0f, 0.6f);
            foreach (var o in J.L(MXData.Map["lamps"]))
            {
                var v = J.V(o);
                var t = new Vector2Int(Mathf.FloorToInt(v.x), Mathf.FloorToInt(v.y));
                bool dome = InB(t) && (MXData.Theme[t.x, t.y] == 30 || MXData.Theme[t.x, t.y] == 31);
                bool hall = InB(t) && MXData.Theme[t.x, t.y] == 14;
                float h = dome ? 2.9f : (hall ? 5.6f : Mathf.Min(Ceil(t), (InB(t) && ProductionHall.IsTall(MXData.Theme[t.x, t.y]) ? ProductionHall.TallH(MXData.Theme[t.x, t.y]) : MX.WALL_H)) - 0.15f);   // hall lamps hang low on long chains
                var g = new GameObject("Lamp");
                g.transform.SetParent(root, false);
                g.transform.position = MX.W(v, h);
                if (dome)
                {
                    MX.Prim(PrimitiveType.Cylinder, g.transform, new Vector3(0, -1.45f, 0), new Vector3(0.12f, 1.45f, 0.12f), housing);
                    MX.Prim(PrimitiveType.Cylinder, g.transform, new Vector3(0, -2.88f, 0), new Vector3(0.6f, 0.03f, 0.6f), housing);
                }
                else
                {
                    // chains up to the ceiling
                    float ch = Ceil(t) - h;
                    foreach (float cx in new[] { -0.35f, 0.35f })
                        MX.Prim(PrimitiveType.Cylinder, g.transform, new Vector3(cx, ch * 0.5f, 0), new Vector3(0.025f, ch * 0.5f, 0.025f), housing);
                }
                MX.Prim(PrimitiveType.Cube, g.transform, Vector3.zero, new Vector3(0.9f, 0.1f, 0.35f), housing);
                MX.Prim(PrimitiveType.Cube, g.transform, new Vector3(0, -0.06f, 0), new Vector3(0.8f, 0.04f, 0.25f), bulb);
                var l = g.AddComponent<Light>();
                l.type = LightType.Point;
                l.range = 11f;
                l.intensity = 2.2f;
                l.color = new Color(1f, 0.88f, 0.7f);
                l.shadows = LightShadows.None;
                l.enabled = false;
                lamps.Add(l);
            }
        }

        float lampT;
        void Update()
        {
            lampT -= Time.deltaTime;
            var cam = Camera.main;
            if (cam == null || lamps.Count == 0) return;
            if (lampT <= 0f)
            {
                lampT = 0.3f;
                // only the nearest lamps are switched on (keeps a MacBook Air happy)
                var p = lampFocus ?? cam.transform.position;   // the security cams light up the room they're watching
                lamps.Sort((a, b) => (a.transform.position - p).sqrMagnitude.CompareTo((b.transform.position - p).sqrMagnitude));
                for (int i = 0; i < lamps.Count; i++)
                {
                    lamps[i].enabled = i < 14 && !blackout;
                    lamps[i].shadows = i < 3 ? LightShadows.Soft : LightShadows.None;   // real shadows from the closest lamps
                }
            }
            float flick = Random.value < 0.02f ? Random.Range(0.3f, 0.8f) : 1f;
            for (int i = 0; i < Mathf.Min(14, lamps.Count); i++)
                lamps[i].intensity = (lamps[i].type == LightType.Spot ? 6f : 3f) * lampMul * (i == 0 ? flick : 1f);
        }

        // a tall steel staff locker: body, top and bottom vent louvres, a hinged door with a handle and a number plate,
        // and plain neighbours either side so it reads as a row of lockers
        void LockerModel(Transform g, Locker lk, Material m, Material slit, int num)
        {
            const float LW = 0.85f, LH = 2.15f, LD = 0.7f;
            var trim = MX.Mat(new Color(0.22f, 0.28f, 0.34f), 0.45f, 0f, 0.7f);
            var dented = MX.Mat(new Color(0.27f, 0.34f, 0.4f), 0.35f, 0f, 0.6f);
            MX.Prim(PrimitiveType.Cube, g, new Vector3(0, LH * 0.5f, -0.02f), new Vector3(LW, LH, LD - 0.04f), m, true);
            MX.Prim(PrimitiveType.Cube, g, new Vector3(0, LH + 0.02f, 0), new Vector3(LW + 0.04f, 0.04f, LD), trim);
            MX.Prim(PrimitiveType.Cube, g, new Vector3(0, 0.05f, 0), new Vector3(LW + 0.02f, 0.1f, LD), trim);
            // neighbours (closed, just for looks)
            foreach (float sx in new[] { -LW - 0.01f, LW + 0.01f })
            {
                MX.Prim(PrimitiveType.Cube, g, new Vector3(sx, LH * 0.5f, 0), new Vector3(LW, LH, LD), sx < 0 ? dented : m, true);
                for (int i = 0; i < 5; i++)
                    MX.Prim(PrimitiveType.Cube, g, new Vector3(sx, LH - 0.25f - i * 0.06f, LD * 0.5f + 0.005f), new Vector3(LW * 0.6f, 0.025f, 0.01f), slit);
                MX.Prim(PrimitiveType.Cube, g, new Vector3(sx + LW * 0.32f, 1.05f, LD * 0.5f + 0.02f), new Vector3(0.04f, 0.18f, 0.04f), trim);
            }
            // the usable door, hinged on its left edge
            var hinge = new GameObject("locker_hinge").transform;
            hinge.SetParent(g, false);
            hinge.localPosition = new Vector3(-LW * 0.5f, 0, LD * 0.5f);
            var door = new GameObject("door").transform;
            door.SetParent(hinge, false);
            door.localPosition = new Vector3(LW * 0.5f, 0, 0);
            MX.Prim(PrimitiveType.Cube, door, new Vector3(0, LH * 0.5f + 0.05f, 0), new Vector3(LW - 0.04f, LH - 0.12f, 0.03f), m);
            for (int i = 0; i < 6; i++)   // vent louvres you peek through when hiding
                MX.Prim(PrimitiveType.Cube, door, new Vector3(0, LH - 0.28f - i * 0.065f, 0.02f), new Vector3((LW - 0.04f) * 0.62f, 0.028f, 0.012f), slit);
            for (int i = 0; i < 3; i++)
                MX.Prim(PrimitiveType.Cube, door, new Vector3(0, 0.3f + i * 0.06f, 0.02f), new Vector3((LW - 0.04f) * 0.62f, 0.028f, 0.012f), slit);
            MX.Prim(PrimitiveType.Cube, door, new Vector3(LW * 0.34f, 1.05f, 0.045f), new Vector3(0.045f, 0.22f, 0.04f), MX.Mat(new Color(0.7f, 0.7f, 0.68f), 0.7f, 0f, 1f));
            MX.Prim(PrimitiveType.Cube, door, new Vector3(0, 1.55f, 0.02f), new Vector3(0.18f, 0.1f, 0.01f), MX.Mat(new Color(0.9f, 0.88f, 0.8f), 0.3f));
            MX.Text(door, new Vector3(0, 1.55f, 0.03f), (100 + num).ToString(), new Color(0.1f, 0.1f, 0.1f), 0.01f, 64).transform.localRotation = Quaternion.Euler(0, 180, 0);
            lk.door = hinge;
        }

        // ---------------------------------------------------------------- vent entrances: a metal frame narrowing the
        // opening to a real vent size, and a grate that flips up as you come running toward it
        void BuildVentMouths()
        {
            var root = new GameObject("VentMouths").transform;
            root.SetParent(transform, false);
            var steel = MX.Mat(new Color(0.32f, 0.33f, 0.35f), 0.55f, 0f, 0.9f);
            var bars = MX.Mat(new Color(0.18f, 0.18f, 0.2f), 0.5f, 0f, 0.9f);
            var hazard = MX.Mat(new Color(0.95f, 0.75f, 0.1f), 0.4f);
            Vector2Int[] dirs = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    var room = new Vector2Int(x, y);
                    if (IsWall(room) || IsVent(room)) continue;
                    foreach (var d in dirs)
                    {
                        var v = room + d;
                        if (!IsVent(v) || IsWall(v)) continue;
                        var g = new GameObject("VentMouth").transform;
                        g.SetParent(root, false);
                        Vector3 into = new Vector3(d.x, 0, -d.y);           // from the room into the vent
                        g.position = MX.W(room) + into * (MX.S * 0.5f);
                        g.rotation = Quaternion.LookRotation(into);
                        const float OW = 1.35f, OH = 1.32f;
                        float side = (MX.S - OW) * 0.5f;
                        // solid wall pieces either side and above the opening
                        foreach (float sx in new[] { -(OW + side) * 0.5f, (OW + side) * 0.5f })
                            MX.Prim(PrimitiveType.Cube, g, new Vector3(sx, MX.VENT_H * 0.5f, 0.05f), new Vector3(side, MX.VENT_H, 0.2f), steel);
                        MX.Prim(PrimitiveType.Cube, g, new Vector3(0, (OH + MX.VENT_H) * 0.5f, 0.05f), new Vector3(OW, MX.VENT_H - OH, 0.2f), steel);
                        // a thick frame with hazard stripes along the bottom
                        foreach (float sx in new[] { -OW * 0.5f, OW * 0.5f })
                            MX.Prim(PrimitiveType.Cube, g, new Vector3(sx, OH * 0.5f, -0.07f), new Vector3(0.08f, OH, 0.08f), bars);
                        MX.Prim(PrimitiveType.Cube, g, new Vector3(0, OH, -0.07f), new Vector3(OW + 0.08f, 0.08f, 0.08f), bars);
                        for (int i = 0; i < 4; i++)
                            MX.Prim(PrimitiveType.Cube, g, new Vector3(-OW * 0.5f + 0.14f + i * 0.29f, 0.03f, -0.07f), new Vector3(0.14f, 0.06f, 0.09f), i % 2 == 0 ? hazard : bars);
                        // the grate, hinged along the top edge
                        var hinge = new GameObject("grate_hinge").transform;
                        hinge.SetParent(g, false);
                        hinge.localPosition = new Vector3(0, OH, -0.04f);
                        var grate = new GameObject("grate").transform;
                        grate.SetParent(hinge, false);
                        MX.Prim(PrimitiveType.Cube, grate, new Vector3(0, -OH * 0.5f, 0), new Vector3(OW - 0.06f, OH - 0.04f, 0.02f), MX.Glass(new Color(0.1f, 0.1f, 0.12f), 0.15f));
                        for (int i = 0; i < 7; i++)
                            MX.Prim(PrimitiveType.Cube, grate, new Vector3(0, -0.1f - i * 0.15f, -0.01f), new Vector3(OW - 0.08f, 0.04f, 0.03f), bars);
                        foreach (float sx in new[] { -OW * 0.5f + 0.06f, OW * 0.5f - 0.06f })
                            MX.Prim(PrimitiveType.Cube, grate, new Vector3(sx, -OH * 0.5f, -0.01f), new Vector3(0.05f, OH - 0.04f, 0.04f), bars);
                        g.gameObject.AddComponent<VentGrate>().hinge = hinge;
                    }
                }
        }

        // ---------------------------------------------------------------- the lobby reception desk (built once, spans the desk tiles)
        void Reception(Transform p)
        {
            var r = J.L(MXData.Map["reception"]);
            int n = J.I(r[2]) - J.I(r[0]) + 1;
            var rec = new GameObject("Reception").transform;
            rec.SetParent(p, false);
            rec.localPosition = new Vector3((n - 1) * MX.S * 0.5f, 0, 0);
            rec.rotation = Quaternion.identity;                    // -Z (south) faces the visitors
            var purple = MX.Mat(new Color(0.42f, 0.0f, 0.62f), 0.45f);
            var teal = MX.Mat(new Color(0.05f, 0.5f, 0.55f), 0.5f);
            var yellow = MX.Mat(new Color(0.95f, 0.75f, 0.1f), 0.45f);
            var top = MX.Mat(new Color(0.93f, 0.93f, 0.9f), 0.85f);
            var gold = MX.Mat(new Color(0.85f, 0.65f, 0.2f), 0.7f, 0f, 0.9f);
            var black = MX.Mat(new Color(0.04f, 0.04f, 0.05f), 0.6f);
            var grey = MX.Mat(new Color(0.55f, 0.56f, 0.58f), 0.5f, 0f, 0.5f);
            float half = n * MX.S * 0.5f - 0.6f;
            // a gently curved counter: 9 panels on a wide arc
            const int SEG = 9;
            float R = half * 2.2f;
            float ang = Mathf.Asin(half / R);
            for (int i = 0; i < SEG; i++)
            {
                float a = Mathf.Lerp(-ang, ang, (i + 0.5f) / SEG);
                float len = 2f * R * Mathf.Sin(ang / SEG) + 0.03f;
                var seg = new GameObject("counter").transform;
                seg.SetParent(rec, false);
                seg.localPosition = new Vector3(Mathf.Sin(a) * R, 0, R - Mathf.Cos(a) * R - 0.2f);
                seg.localRotation = Quaternion.Euler(0, Mathf.Rad2Deg * a, 0);
                MX.Prim(PrimitiveType.Cube, seg, new Vector3(0, 0.55f, 0), new Vector3(len, 1.1f, 0.7f), purple);
                MX.Prim(PrimitiveType.Cube, seg, new Vector3(0, 0.75f, -0.36f), new Vector3(len, 0.12f, 0.02f), yellow);   // stripe
                MX.Prim(PrimitiveType.Cube, seg, new Vector3(0, 0.08f, -0.33f), new Vector3(len, 0.16f, 0.06f), black);    // kick plate
                MX.Prim(PrimitiveType.Cube, seg, new Vector3(0, 1.13f, -0.05f), new Vector3(len, 0.06f, 0.85f), top);      // counter top
                MX.Prim(PrimitiveType.Cube, seg, new Vector3(0, 1.17f, -0.46f), new Vector3(len, 0.03f, 0.04f), gold);
                MX.Prim(PrimitiveType.Cube, seg, new Vector3(0, 0.82f, 0.15f), new Vector3(len, 0.05f, 0.6f), top);       // work shelf behind
            }
            // glowing RECEPTION letters on the front
            MX.Prim(PrimitiveType.Cube, rec, new Vector3(0, 0.86f, -0.6f), new Vector3(3.2f, 0.4f, 0.03f), teal);
            MX.Text(rec, new Vector3(0, 0.86f, -0.63f), "RECEPTION", new Color(1f, 0.95f, 0.75f), 0.034f, 96);
            // on the desk: a computer, an old CRT playing an ad, a phone, a bell, papers and a name plate
            MX.Prim(PrimitiveType.Cube, rec, new Vector3(-1.4f, 1.42f, 0.05f), new Vector3(0.55f, 0.42f, 0.4f), grey);
            MX.Prim(PrimitiveType.Cube, rec, new Vector3(-1.4f, 1.44f, 0.27f), new Vector3(0.45f, 0.32f, 0.02f), MX.Mat(new Color(0.15f, 0.55f, 0.35f), 0.9f, 1.4f));
            MX.Prim(PrimitiveType.Cube, rec, new Vector3(-1.4f, 1.18f, -0.05f), new Vector3(0.5f, 0.03f, 0.18f), black);
            var crt = new GameObject("crt").transform;
            crt.SetParent(rec, false);
            crt.localPosition = new Vector3(1.3f, 1.16f, 0.0f);
            crt.localRotation = Quaternion.Euler(0, -20f, 0);
            MX.Prim(PrimitiveType.Cube, crt, new Vector3(0, 0.3f, 0.05f), new Vector3(0.7f, 0.58f, 0.6f), MX.Mat(new Color(0.35f, 0.3f, 0.25f), 0.4f));
            MX.Prim(PrimitiveType.Cube, crt, new Vector3(-0.05f, 0.32f, -0.26f), new Vector3(0.5f, 0.4f, 0.02f), MX.Mat(new Color(0.55f, 0.25f, 0.9f), 0.9f, 1.6f));
            MX.Text(crt, new Vector3(-0.05f, 0.32f, -0.28f), "MX\nTOYS THAT\nLOVE YOU BACK", new Color(1f, 0.9f, 0.4f), 0.01f, 64);
            MX.Prim(PrimitiveType.Cylinder, crt, new Vector3(0.27f, 0.42f, -0.26f), new Vector3(0.06f, 0.01f, 0.06f), black).transform.localRotation = Quaternion.Euler(90, 0, 0);
            MX.Prim(PrimitiveType.Cube, rec, new Vector3(0.35f, 1.2f, -0.15f), new Vector3(0.22f, 0.08f, 0.18f), MX.Mat(new Color(0.75f, 0.1f, 0.1f), 0.5f)); // phone
            MX.Prim(PrimitiveType.Cylinder, rec, new Vector3(0.35f, 1.27f, -0.15f), new Vector3(0.05f, 0.1f, 0.05f), MX.Mat(new Color(0.75f, 0.1f, 0.1f), 0.5f)).transform.localRotation = Quaternion.Euler(0, 0, 90);
            MX.Prim(PrimitiveType.Sphere, rec, new Vector3(-0.3f, 1.2f, -0.32f), new Vector3(0.14f, 0.08f, 0.14f), gold);  // service bell
            MX.Prim(PrimitiveType.Cube, rec, new Vector3(-0.75f, 1.17f, -0.2f), new Vector3(0.25f, 0.02f, 0.32f), MX.Mat(new Color(0.95f, 0.95f, 0.92f), 0.2f));
            var plate = MX.Prim(PrimitiveType.Cube, rec, new Vector3(0.0f, 1.22f, -0.4f), new Vector3(0.45f, 0.1f, 0.03f), gold);
            MX.Text(rec, new Vector3(0.0f, 1.22f, -0.42f), "ASK ME!", new Color(0.12f, 0.08f, 0.05f), 0.012f, 64);
            // an office chair behind the desk, pushed back like someone left in a hurry
            var chair = new GameObject("chair").transform;
            chair.SetParent(rec, false);
            chair.localPosition = new Vector3(0.6f, 0, 1.05f);
            chair.localRotation = Quaternion.Euler(0, 160f, 0);
            MX.Prim(PrimitiveType.Cylinder, chair, new Vector3(0, 0.25f, 0), new Vector3(0.06f, 0.25f, 0.06f), grey);
            MX.Prim(PrimitiveType.Cylinder, chair, new Vector3(0, 0.04f, 0), new Vector3(0.6f, 0.02f, 0.6f), black);
            MX.Prim(PrimitiveType.Cube, chair, new Vector3(0, 0.52f, 0), new Vector3(0.5f, 0.08f, 0.5f), black);
            MX.Prim(PrimitiveType.Cube, chair, new Vector3(0, 0.85f, 0.24f), new Vector3(0.48f, 0.6f, 0.07f), black);
            // the wall behind: panels fitted flush to whatever wall is actually behind each desk column (none across
            // an opening), then the big lit Life Co. sign, a wave mural band and a wall TV on the longest stretch
            int rx0 = J.I(r[0]), ry = J.I(r[1]);
            var depth = new int[n];
            for (int i = 0; i < n; i++)
            {
                depth[i] = 0;
                for (int k = 1; k <= 3; k++)
                {
                    var tt = new Vector2Int(rx0 + i, ry - k);
                    int g = G(tt);
                    if (g == 3 || g == 4) break;
                    if (IsWall(tt)) { depth[i] = k; break; }
                }
            }
            var backM = MX.Mat(new Color(0.12f, 0.35f, 0.75f), 0.4f);
            int bestA = -1, bestB = -1;
            for (int i = 0; i < n; )
            {
                if (depth[i] == 0) { i++; continue; }
                int j2 = i;
                while (j2 + 1 < n && depth[j2 + 1] == depth[i]) j2++;
                float z = (depth[i] - 0.5f) * MX.S - 0.022f;
                float xa = (i - (n - 1) * 0.5f) * MX.S - MX.S * 0.5f, xb = (j2 - (n - 1) * 0.5f) * MX.S + MX.S * 0.5f;
                // trim the ends a little where they meet an opening, and cap them with gold
                bool openA = i > 0 && depth[i - 1] != depth[i], openB = j2 < n - 1 && depth[j2 + 1] != depth[i];
                if (openA) xa += 0.12f; if (openB) xb -= 0.12f;
                MX.Prim(PrimitiveType.Cube, rec, new Vector3((xa + xb) * 0.5f, 1.3f, z), new Vector3(xb - xa, 2.6f, 0.04f), backM);
                MX.Prim(PrimitiveType.Cube, rec, new Vector3((xa + xb) * 0.5f, 2.62f, z - 0.02f), new Vector3(xb - xa, 0.06f, 0.04f), gold);
                foreach (float ex in new[] { xa, xb })
                    MX.Prim(PrimitiveType.Cube, rec, new Vector3(ex, 1.32f, z - 0.02f), new Vector3(0.05f, 2.64f, 0.05f), gold);
                if (bestA < 0 || j2 - i > bestB - bestA) { bestA = i; bestB = j2; }
                i = j2 + 1;
            }
            if (bestA >= 0)
            {
                float z = (depth[bestA] - 0.5f) * MX.S - 0.042f;
                float xa = (bestA - (n - 1) * 0.5f) * MX.S - MX.S * 0.5f + 0.15f, xb = (bestB - (n - 1) * 0.5f) * MX.S + MX.S * 0.5f - 0.15f;
                float cx = (xa + xb) * 0.5f, runW = xb - xa;
                int clouds = Mathf.Max(3, Mathf.RoundToInt(runW / 0.65f));
                for (int i = 0; i < clouds; i++)
                {
                    float x = xa + 0.35f + i * (runW - 0.7f) / (clouds - 1);
                    MX.Prim(PrimitiveType.Sphere, rec, new Vector3(x, 2.25f + Mathf.Sin(i * 1.2f) * 0.1f, z), new Vector3(0.8f, 0.4f, 0.03f), MX.Mat(new Color(0.95f, 0.95f, 1f), 0.4f));
                }
                float sw = Mathf.Min(3.75f, runW - 0.2f);
                MX.Prim(PrimitiveType.Cube, rec, new Vector3(cx, 2.95f, z - 0.03f), new Vector3(sw - 0.15f, 0.9f, 0.1f), purple);
                MX.Prim(PrimitiveType.Cube, rec, new Vector3(cx, 2.95f, z - 0.09f), new Vector3(sw, 1.0f, 0.02f), gold);
                MX.Prim(PrimitiveType.Cube, rec, new Vector3(cx, 2.95f, z - 0.1f), new Vector3(sw - 0.25f, 0.8f, 0.02f), purple);
                MX.Text(rec, new Vector3(cx, 3.02f, z - 0.13f), "LIFE CO.", new Color(1f, 0.88f, 0.4f), 0.045f * Mathf.Min(1f, sw / 3.75f), 128);
                MX.Text(rec, new Vector3(cx, 2.68f, z - 0.13f), "WELCOME, FRIEND!", new Color(0.85f, 0.95f, 1f), 0.016f * Mathf.Min(1f, sw / 3.75f), 96);
                if (runW >= 5.5f)
                {
                    var tv = new GameObject("wall_tv").transform;
                    tv.SetParent(rec, false);
                    tv.localPosition = new Vector3(xa + 0.9f, 1.85f, z - 0.05f);
                    MX.Prim(PrimitiveType.Cube, tv, Vector3.zero, new Vector3(1.4f, 0.85f, 0.08f), black);
                    MX.Prim(PrimitiveType.Cube, tv, new Vector3(0, 0, -0.045f), new Vector3(1.3f, 0.75f, 0.01f), MX.Mat(new Color(0.1f, 0.6f, 0.85f), 0.9f, 1.3f));
                    MX.Text(tv, new Vector3(0, 0.08f, -0.055f), "MEET THE MXs!", new Color(1f, 1f, 1f), 0.016f, 96);
                    MX.Text(tv, new Vector3(0, -0.15f, -0.055f), "SHOW TODAY IN PRODUCTION", new Color(1f, 0.9f, 0.4f), 0.009f, 64);
                }
            }
            // a desk lamp glow so the desk reads in the dark
            var l = new GameObject("reception_light").AddComponent<Light>();
            l.transform.SetParent(rec, false);
            l.transform.localPosition = new Vector3(0, 2.4f, -1.4f);
            l.type = LightType.Point; l.range = 6f; l.intensity = 1.6f; l.color = new Color(1f, 0.92f, 0.8f); l.shadows = LightShadows.None;
        }

        // ---------------------------------------------------------------- lockers
        void BuildLockers()
        {
            var root = new GameObject("Lockers").transform;
            root.SetParent(transform, false);
            var m = MX.Mat(new Color(0.3f, 0.38f, 0.45f), 0.4f, 0f, 0.6f);
            var slit = MX.Mat(new Color(0.05f, 0.05f, 0.05f));
            foreach (var o in J.L(MXData.Map["lockers"]))
            {
                var t = J.T(o);
                var g = new GameObject("Locker");
                g.transform.SetParent(root, false);
                g.transform.position = MX.W(t);
                // face the open side of the tile
                Vector3 face = Vector3.back;
                foreach (var d in new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right })
                    if (IsWall(t - d) && !IsWall(t + d)) { face = new Vector3(d.x, 0, -d.y); break; }
                g.transform.rotation = Quaternion.LookRotation(face);
                g.transform.position += -face * 0.5f;
                var lk = g.AddComponent<Locker>();
                lk.tile = t;
                LockerModel(g.transform, lk, m, slit, lockers.Count);
                lockers.Add(lk);
            }
        }

        // ---------------------------------------------------------------- signs
        void BuildSigns()
        {
            var root = new GameObject("Signs").transform;
            root.SetParent(transform, false);
            foreach (var o in J.L(MXData.Map["signs"]))
            {
                var l = J.L(o);
                var v = new Vector2(J.F(l[0]), J.F(l[1]));
                // SESSION QF11: every sign hangs flush on a real wall face, facing the room, instead of
                // floating across the corridor with its ends buried in the walls. Pick the nearest
                // full-height wall slot to the sign's map position and mount there.
                Vector3 at = MX.W(v);
                WallSlot best = default(WallSlot); float bestD = 99f; bool got = false;
                float bestScore = 999f;
                foreach (var s in wallSlots)
                {
                    float d = Vector2.Distance(new Vector2(at.x, at.z), new Vector2(s.pos.x, s.pos.z));
                    if (d > 10f) continue;
                    Vector3 sn = s.normal; sn.y = 0f; if (sn.sqrMagnitude < 0.01f) continue; sn.Normalize();
                    // prefer a face with clear air in front of it: a pillar or a cabinet right under the
                    // board hides the words even though the board itself is flush (QF11 sign sweep).
                    float clear = 9f;
                    RaycastHit ch;
                    if (Physics.Raycast(new Vector3(s.pos.x, 5.05f, s.pos.z) + sn * 0.12f, sn, out ch, 5f, ~(1 << 2), QueryTriggerInteraction.Ignore)) clear = ch.distance;
                    bool onDoor = Physics.CheckSphere(new Vector3(s.pos.x, 5.05f, s.pos.z) + sn * 0.07f, 0.04f, ~(1 << 2), QueryTriggerInteraction.Ignore);
                    float score = d + (onDoor ? 60f : 0f) + (clear < 1.3f ? 50f : 0f) + (d > 4f ? (d - 4f) * 0.6f : 0f);
                    if (score < bestScore) { bestScore = score; bestD = d; best = s; got = true; }
                }
                if (!got) continue;
                Vector3 n = best.normal; n.y = 0f;
                if (n.sqrMagnitude < 0.01f) continue;
                n.Normalize();
                var sg = new GameObject("Sign");
                sg.transform.SetParent(root, false);
                string txt = J.S(l[2]);
                // root forward points INTO the wall, so the readable side of the text (TextMesh's local
                // -Z) faces the room. The board's back sits on the paint; the text 7 cm proud of it.
                sg.transform.rotation = Quaternion.LookRotation(-n, Vector3.up);
                // QF13: tallest free height first (above door leaves, below deck slabs)
                float y = 5.05f;
                foreach (float cy in new[] { 5.05f, 4.75f, 3.9f, 3.2f, 2.45f })
                {
                    y = cy;
                    if (!Physics.CheckSphere(new Vector3(best.pos.x, cy, best.pos.z) + n * 0.35f, 0.3f, ~(1 << 2), QueryTriggerInteraction.Ignore)) break;
                }
                // fit the board between the nearest corners on both sides
                Vector3 tan = Vector3.Cross(Vector3.up, n).normalized;
                float half = 2.2f;
                foreach (float sd in new[] { -1f, 1f })
                {
                    RaycastHit h;
                    if (Physics.Raycast(new Vector3(best.pos.x, y, best.pos.z), tan * sd, out h, 6f, ~(1 << 2), QueryTriggerInteraction.Ignore))
                        half = Mathf.Min(half, Mathf.Max(0.45f, h.distance - 0.1f));
                }
                float bw = Mathf.Min(0.4f + txt.Length * 0.17f, half * 2f);
                sg.transform.position = new Vector3(best.pos.x + n.x * 0.09f, y, best.pos.z + n.z * 0.09f);
                var board = MX.Prim(PrimitiveType.Cube, sg.transform, new Vector3(0, 0, 0.06f), new Vector3(bw, 0.46f, 0.06f), MX.Mat(new Color(0.12f, 0.1f, 0.16f), 0.4f));
                MX.Prim(PrimitiveType.Cube, sg.transform, new Vector3(0, 0, 0.075f), new Vector3(bw + 0.1f, 0.56f, 0.035f), MX.Mat(new Color(0.85f, 0.65f, 0.15f), 0.6f, 0f, 0.8f));
                var tm = MX.Text(sg.transform, new Vector3(0, 0, 0.02f), txt, new Color(1f, 0.82f, 0.45f), 0.042f);
                // squeeze the line into the board instead of letting it run off both ends
                float nat = txt.Length * 0.042f * 64f / 10f * 0.5f;
                if (nat > bw * 0.9f) tm.transform.localScale = new Vector3(bw * 0.9f / nat, 1f, 1f);
            }
        }

        // ---------------------------------------------------------------- overhead map for the camera monitor
        void BuildMapTexture()
        {
            mapTex = new Texture2D(W, H, TextureFormat.RGBA32, false);
            mapTex.filterMode = FilterMode.Point;
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    var t = new Vector2Int(x, y);
                    Color c = IsWall(t) ? new Color(0.05f, 0.06f, 0.07f) : MX.THEME[Mathf.Clamp(MXData.Theme[x, y], 0, MX.THEME.Length - 1)] * 0.7f;
                    if (IsProp(t) && MXData.Grid[x, y] == 1) c *= 0.6f;
                    c.a = 1f;
                    mapTex.SetPixel(x, H - 1 - y, c);
                }
            mapTex.Apply();
        }

        void BuildWallDecor()
        {
            // keep posters, bands and wall boxes off walls that something else is mounted on
            wallSlots.RemoveAll(ReservedSlot);
            WallDecor.Build(transform, wallSlots, this);
        }

        bool ReservedSlot(WallSlot s)
        {
            string k;
            if (MXData.Props.TryGetValue(s.tile, out k) && k == "chalkboard") return true;
            if (Outdoors.IsEntranceSlot(this, s)) return true;
            if (MXData.Map.ContainsKey("reception") && s.dir == Vector2Int.down)
            {
                var r = J.L(MXData.Map["reception"]);
                int rx0 = J.I(r[0]), rx1 = J.I(r[2]), ry = J.I(r[1]);
                if (s.tile.x >= rx0 && s.tile.x <= rx1 && s.tile.y < ry && s.tile.y >= ry - 3) return true;
            }
            return false;
        }

        bool IsBoardTile(Vector2Int n, Vector2Int back)
        {
            string k;
            return MXData.Props.TryGetValue(n, out k) && k == "chalkboard" && IsWall(n + back);
        }

        // which way a prop against a wall should face (toward the open floor)
        public Vector3 FaceVec(Vector2Int t)
        {
            foreach (var d in new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right })
                if (IsWall(t - d) && IsOpenFloor(t + d) && !IsProp(t + d)) return new Vector3(d.x, 0, -d.y);
            foreach (var d in new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right })
                if (IsOpenFloor(t + d) && !IsProp(t + d)) return new Vector3(d.x, 0, -d.y);
            return Vector3.back;
        }

        public Quaternion FaceOpen(Vector2Int t) { return Quaternion.LookRotation(-FaceVec(t)); }

        // ---------------------------------------------------------------- glass domes over the MX Center and the Hall of MX
        void BuildDomes()
        {
            var root = new GameObject("Domes").transform;
            root.SetParent(transform, false);
            foreach (int th in new[] { 30, 31, 17, 32 })
            {
                // A theme can be reused by distant rooms. A single theme-wide bounding box
                // stretched one glass dome across all of them, creating giant blue/black
                // sheets through otherwise unrelated areas. Build bounds per connected room.
                var visited = new HashSet<Vector2Int>();
                for (int sy = 0; sy < H; sy++)
                    for (int sx = 0; sx < W; sx++)
                    {
                        var start = new Vector2Int(sx, sy);
                        if (visited.Contains(start) || MXData.Theme[sx, sy] != th || IsWall(start)) continue;
                        var cells = new Queue<Vector2Int>();
                        var region = new HashSet<Vector2Int>();   // the cells this dome may cover
                        cells.Enqueue(start);
                        visited.Add(start);
                        region.Add(start);
                        int x0 = sx, x1 = sx, y0 = sy, y1 = sy, count = 0;
                        while (cells.Count > 0)
                        {
                            var cell = cells.Dequeue();
                            count++;
                            x0 = Mathf.Min(x0, cell.x); x1 = Mathf.Max(x1, cell.x);
                            y0 = Mathf.Min(y0, cell.y); y1 = Mathf.Max(y1, cell.y);
                            foreach (var d in new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right })
                            {
                                var next = cell + d;
                                if (!InB(next) || visited.Contains(next) || MXData.Theme[next.x, next.y] != th || IsWall(next)) continue;
                                visited.Add(next);
                                region.Add(next);
                                cells.Enqueue(next);
                            }
                        }
                        // A rectangular dome over an L-shaped or broken-up room reaches across
                        // walls and exhibits that are not part of it. Only cap regions that
                        // actually fill their own footprint.
                        int boxCells = (x1 - x0 + 1) * (y1 - y0 + 1);
                        if (count < 24 || x1 - x0 < 4 || y1 - y0 < 4) continue;
                        if (count / (float)boxCells < 0.6f) continue;
                        // The main Hall dome spans the entire Hall, with a trim at its north edge.
                        if (th == 30 && x1 - x0 > 4 && y1 - y0 > 4) { x0 += 1; x1 -= 1; y1 -= 1; }
                        Vector3 c = MX.W(new Vector2((x0 + x1) * 0.5f, (y0 + y1) * 0.5f), ProductionHall.IsTall(th) ? ProductionHall.TallH(th) : MX.WALL_H);
                        // the rim sits just inside the walls instead of a little way into them
                        float rx = (x1 - x0 + 1) * MX.S * 0.5f - 0.15f, rz = (y1 - y0 + 1) * MX.S * 0.5f - 0.15f;
                        float hgt = Mathf.Min(rx, rz) * 0.75f;
                        Dome(root, c, rx, rz, hgt, th == 30 ? new Color(0.55f, 0.85f, 1f) : (th == 17 || th == 32) ? new Color(0.7f, 1f, 0.75f) : new Color(1f, 0.9f, 0.65f), region);
                    }
            }
        }

        static Texture2D stars;

        void Dome(Transform root, Vector3 c, float rx, float rz, float hgt, Color tint, HashSet<Vector2Int> region)
        {
            // A dome is an ellipsoid, but a room is not. Anything that would hang over a
            // wall, a neighbouring room or a lower ceiling is dropped, so the glass and its
            // ribs stop at the room they belong to instead of slicing through the gallery.
            bool Over(Vector3 local)
            {
                if (region == null) return true;
                var w = c + local;
                return region.Contains(new Vector2Int(Mathf.FloorToInt(w.x / MX.S), Mathf.FloorToInt(-w.z / MX.S)));
            }
            int lat = 10, lon = 40;
            var verts = new List<Vector3>();
            var tris = new List<int>();
            for (int i = 0; i <= lat; i++)
            {
                float phi = Mathf.PI * 0.5f * i / lat;
                for (int j = 0; j <= lon; j++)
                {
                    float a = Mathf.PI * 2f * j / lon;
                    verts.Add(new Vector3(Mathf.Cos(phi) * Mathf.Cos(a) * rx, Mathf.Sin(phi) * hgt, Mathf.Cos(phi) * Mathf.Sin(a) * rz));
                }
            }
            for (int i = 0; i < lat; i++)
                for (int j = 0; j < lon; j++)
                {
                    int a = i * (lon + 1) + j, b = a + lon + 1;
                    if (!Over(verts[a]) || !Over(verts[a + 1]) || !Over(verts[b]) || !Over(verts[b + 1])) continue;
                    tris.Add(a); tris.Add(b); tris.Add(a + 1);
                    tris.Add(a + 1); tris.Add(b); tris.Add(b + 1);
                }
            var mesh = new Mesh();
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            var g = new GameObject("GlassDome");
            g.transform.SetParent(root, false);
            g.transform.position = c;
            g.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = g.AddComponent<MeshRenderer>();
            var glass = MX.Glass(tint, 0.12f);
            // the night sky belongs on the glass itself; a separate star sheet hovering above
            // the roof is what used to read as a black slab across the hall ceiling
            if (stars == null)
            {
                stars = new Texture2D(256, 256, TextureFormat.RGBA32, true);
                for (int y = 0; y < 256; y++)
                    for (int x = 0; x < 256; x++)
                    {
                        float v = Random.value > 0.996f ? Random.Range(0.6f, 1f) : 0f;
                        var col = new Color(0.02f + v, 0.03f + v, 0.08f + v, 1f);
                        stars.SetPixel(x, y, col);
                    }
                stars.Apply();
            }
            glass.EnableKeyword("_EMISSION");
            glass.SetTexture("_EmissionMap", stars);
            glass.SetColor("_EmissionColor", new Color(0.5f, 0.6f, 0.85f));
            glass.mainTextureScale = new Vector2(3f, 3f);
            mr.sharedMaterial = glass;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            // iron ribs: meridians and rings
            var iron = MX.Mat(new Color(0.12f, 0.13f, 0.15f), 0.6f, 0f, 0.9f);
            System.Func<float, float, Vector3> P = (phi, a) => c + new Vector3(Mathf.Cos(phi) * Mathf.Cos(a) * rx, Mathf.Sin(phi) * hgt, Mathf.Cos(phi) * Mathf.Sin(a) * rz);
            for (int m = 0; m < 12; m++)
            {
                float a = Mathf.PI * 2f * m / 12f;
                for (int k = 0; k < 8; k++)
                {
                    var p0 = P(Mathf.PI * 0.5f * k / 8f, a); var p1 = P(Mathf.PI * 0.5f * (k + 1) / 8f, a);
                    if (Over(p0 - c) && Over(p1 - c)) Rib(root, p0, p1, iron);
                }
            }
            foreach (float ring in new[] { 0f, 0.3f, 0.6f })
                for (int k = 0; k < 24; k++)
                {
                    var p0 = P(ring * Mathf.PI * 0.5f, Mathf.PI * 2f * k / 24f); var p1 = P(ring * Mathf.PI * 0.5f, Mathf.PI * 2f * (k + 1) / 24f);
                    if (Over(p0 - c) && Over(p1 - c)) Rib(root, p0, p1, iron);
                }
            // moonlight coming down through the glass
            var moon = new GameObject("Moonlight");
            moon.transform.SetParent(root, false);
            moon.transform.position = c + Vector3.up * (hgt + 2f);
            moon.transform.rotation = Quaternion.Euler(90f, 0, 0);
            var ml = moon.AddComponent<Light>();
            ml.type = LightType.Spot;
            ml.spotAngle = 120f;
            ml.range = hgt + MX.WALL_H + 6f;
            ml.intensity = 3.5f;
            ml.color = new Color(0.55f, 0.7f, 1f);
            ml.shadows = LightShadows.Hard;
        }

        static void Rib(Transform root, Vector3 a, Vector3 b, Material m)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
            DestroyImmediate(g.GetComponent<Collider>());
            g.transform.SetParent(root, false);
            g.transform.position = (a + b) * 0.5f;
            g.transform.rotation = Quaternion.LookRotation(b - a);
            g.transform.localScale = new Vector3(0.12f, 0.12f, (b - a).magnitude + 0.05f);
            g.GetComponent<Renderer>().sharedMaterial = m;
            g.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            g.isStatic = true;
        }

        // overhead pipes running across Production's ceiling
        void BuildPipes(Transform root)
        {
            var pipeM = MX.Mat(new Color(0.42f, 0.32f, 0.22f), 0.5f, 0f, 0.8f);
            var redM = MX.Mat(new Color(0.55f, 0.15f, 0.12f), 0.5f, 0f, 0.6f);
            foreach (var row in new[] { 17, 31 })
            {
                float z = -(row + 0.5f) * MX.S;
                float ph = Ceil(new Vector2Int(24, row));
                for (int seg = 0; seg < 2; seg++)
                {
                    float xa = seg == 0 ? 22 * MX.S : 47 * MX.S, xb = seg == 0 ? 33 * MX.S : 58 * MX.S;
                    // a real ventilation duct along the ceiling (RenderCrate), plus a red pipe beside it
                    bool duct = Decor.Duct(root, new Vector3(xa, ph - 0.45f, z), new Vector3(xb, ph - 0.45f, z));
                    for (int k = duct ? 1 : 0; k < 2; k++)
                    {
                        var g = MX.Prim(PrimitiveType.Cylinder, root, new Vector3((xa + xb) * 0.5f, ph - 0.35f - k * 0.4f, z + k * 0.5f), new Vector3(0.28f, (xb - xa) * 0.5f, 0.28f), k == 0 ? pipeM : redM);
                        g.transform.rotation = Quaternion.Euler(0, 0, 90);
                    }
                }
            }
        }
    }

    // a sliding door that opens for the player and for MXs
    public class AutoDoor : MonoBehaviour
    {
        public Transform hinge, hinge2;
        public Collider col, col2;
        public Vector2Int tile;
        public float reach = 2.8f;
        public bool held;            // opened by the player (E); closes again once you've walked away
        float awayT;
        float open, swing = 1f;

        public void Toggle(Vector3 from)
        {
            held = !(held && open > 0.5f);
            awayT = 0f;
            if (held) swing = Vector3.Dot(from - transform.position, transform.forward) > 0f ? -1f : 1f;
        }

        void Update()
        {
            Vector3 c = transform.position;
            bool want = false;
            Vector3 opener = c;
            if (Game.I != null)
            {
                if (held && Game.I.LockedByPDoor(this)) held = false;
                if (held && Game.I.player != null)
                {
                    want = true;
                    if (MX.Flat(Game.I.player.transform.position, c) > reach + 1.5f) { awayT += Time.deltaTime; if (awayT > 2.5f) { held = false; want = false; } }
                    else awayT = 0f;
                }
                foreach (var e in Game.I.enemies)
                    if (e != null && e.kind != "sudden" && !e.sleeping && MX.Flat(e.transform.position, c) < reach + 0.2f) { want = true; opener = e.transform.position; break; }
            }
            float prev = open;
            // the door swings away from whoever pushes it, like a real door
            if (prev <= 0.001f && want && !held) swing = Vector3.Dot(opener - c, transform.forward) > 0f ? -1f : 1f;
            open = Mathf.MoveTowards(open, want ? 1f : 0f, Time.deltaTime * (want ? 3f : 1.1f));
            if (prev == 0f && open > 0f && Game.I != null) Sfx.At("door", c, 0.3f);
            float eased = open * open * (3f - 2f * open);
            // stop just short of square so the leaf lies along the frame instead of cutting into the wall
            if (hinge != null) hinge.localRotation = Quaternion.Euler(0, eased * 84f * swing, 0);
            if (hinge2 != null) hinge2.localRotation = Quaternion.Euler(0, -eased * 84f * swing, 0);   // the second leaf swings the same way, mirrored
            if (col != null) col.enabled = open < 0.08f;
            if (col2 != null) col2.enabled = open < 0.08f;
        }
    }

    public class Locker : MonoBehaviour
    {
        public Vector2Int tile;
        public Transform door;
        float openT, ang;
        // swing the door open for a moment (going in or coming out)
        public void Pulse() { openT = 0.7f; }
        void Update()
        {
            if (door == null) return;
            openT -= Time.deltaTime;
            ang = Mathf.MoveTowards(ang, openT > 0f ? 105f : 0f, Time.deltaTime * (openT > 0f ? 420f : 260f));
            door.localRotation = Quaternion.Euler(0, -ang, 0);
        }
    }

    // a vent grate that flips up when the player comes close (fast when you're running), and falls shut behind you
    public class VentGrate : MonoBehaviour
    {
        public Transform hinge;
        float ang;
        void Update()
        {
            if (hinge == null || Game.I == null || Game.I.player == null) return;
            var p = Game.I.player;
            float d = MX.Flat(p.transform.position, transform.position);
            bool near = d < (p.sprinting ? 3.2f : 2.2f);
            float prev = ang;
            ang = Mathf.MoveTowards(ang, near ? 85f : 0f, Time.deltaTime * (near ? (p.sprinting ? 520f : 300f) : 160f));
            if (prev < 1f && ang >= 1f) Sfx.At("creak", transform.position, 0.35f);
            if (prev > 1f && ang <= 1f) Sfx.At("step", transform.position, 0.4f);
            hinge.localRotation = Quaternion.Euler(-ang, 0, 0);   // swings up and into the vent
        }
    }

    public class SteamVent : MonoBehaviour
    {
        float t;
        ParticleSystem ps;
        static Material steamMat;

        // soft, see-through steam puffs (not a solid ball)
        void Start()
        {
            var go = new GameObject("steam_puffs");
            go.transform.SetParent(transform.parent, false);
            go.transform.position = transform.position + Vector3.up * 0.1f;
            go.transform.rotation = Quaternion.Euler(-90f, 0f, 0f);
            ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.8f, 2.8f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(2.2f, 3.4f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.7f, 1.3f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = new Color(0.85f, 0.87f, 0.9f, 0.22f);
            main.maxParticles = 140;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = -0.05f;
            var em = ps.emission; em.rateOverTime = 0f;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 9f; sh.radius = 0.35f;
            var sz = ps.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 2.6f));
            var col = ps.colorOverLifetime; col.enabled = true;
            var gr = new Gradient();
            gr.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                       new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0.6f, 0.6f), new GradientAlphaKey(0f, 1f) });
            col.color = gr;
            var vel = ps.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(-0.3f, 0.3f); vel.y = new ParticleSystem.MinMaxCurve(0f, 0f); vel.z = new ParticleSystem.MinMaxCurve(-0.3f, 0.3f);
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.material = SteamMat();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            ps.Play();
        }

        public static Material SteamMat()
        {
            if (steamMat != null) return steamMat;
            const int N = 64;
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, false);
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float dx = (x - N * 0.5f) / (N * 0.5f), dy = (y - N * 0.5f) / (N * 0.5f);
                    float a = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                    a = a * a * (0.75f + 0.25f * Mathf.PerlinNoise(x * 0.15f, y * 0.15f));
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            tex.Apply();
            var sh = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (sh != null)
            {
                steamMat = new Material(sh);
                steamMat.SetFloat("_Surface", 1f); steamMat.SetFloat("_Blend", 0f);
                steamMat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                steamMat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                steamMat.SetFloat("_ZWrite", 0f);
                steamMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                steamMat.renderQueue = 3000;
                steamMat.SetTexture("_BaseMap", tex);
                steamMat.SetColor("_BaseColor", Color.white);
            }
            else steamMat = new Material(Shader.Find("Sprites/Default")) { mainTexture = tex };
            return steamMat;
        }

        void Update()
        {
            t += Time.deltaTime;
            if (ps == null) return;
            var em = ps.emission;
            em.rateOverTime = Active() ? 38f : 0f;
        }

        public bool Active() { return (t % 6f) < 2.2f; }
    }
}
