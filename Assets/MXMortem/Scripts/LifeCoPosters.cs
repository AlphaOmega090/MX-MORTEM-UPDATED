// MX Mortem - the Life Co. printed posters, straight onto the walls.
//  * every sheet is a single framed poster: 2.5 m tall, bottom edge 1.2 m off the floor, the jpg's own aspect
//  * where a wall runs long, 2-4 sheets hang side by side with a 0.3 m gap, like a poster wall
//  * entertainment areas only hang entertainment sheets, industrial areas only industrial ones, never the same
//    image twice in one room, and the sheets are dealt round-robin so every one of them is used somewhere
//  * the wall facing the way in is hung first, and every area gets at least 4 sheets
//  * thin dark frame, one shared material per image, unlit and slightly darkened so they read in the gloom
//  * same rules as WallArt: one claim per wall face, nothing over the older WallDecor pieces, nothing within
//    2 tiles of a door, puzzle, sign or stage
using System.Collections.Generic;
using UnityEngine;

namespace MXMortem
{
    public static class LifeCoPosters
    {
        const float HEIGHT = 2.5f;       // big: every sheet is 2.5 m tall
        const float BOTTOM = 1.2f;       // the bottom edge sits this far off the floor
        const float GAP = 0.3f;          // the gap between sheets hung side by side
        const int MIN_PER_AREA = 6;      // every area gets at least this many sheets
        const int MAX_PER_WALL = 5;      // a poster wall is 2-5 sheets

        static readonly HashSet<string> INDUSTRIAL = new HashSet<string>
        {
            "production", "powerplant", "genhall", "coldstore", "depot", "innovation", "storage", "hookyard",
            "security", "securityoffice"
        };

        // Everything one build needs. Nothing is kept in statics, so no material or texture from an earlier play
        // session can survive into this one (a destroyed material is what used to render a poster solid magenta).
        class Scene
        {
            public Level lv;
            public Dictionary<Vector2Int, Level.WallSlot> slots = new Dictionary<Vector2Int, Level.WallSlot>();
            public HashSet<Vector2Int> claimed, blocked;
            public List<Vector3> decor;
            public Dictionary<string, Material> mats = new Dictionary<string, Material>();
            public Dictionary<string, Transform> roots = new Dictionary<string, Transform>();
            public float overhang;                       // the worst past-the-wall overhang, reported once per build
            Material frame;

            public Transform Root(Transform parent, string area)
            {
                Transform t;
                if (roots.TryGetValue(area, out t) && t != null) return t;
                t = new GameObject("posters_" + area).transform;
                t.SetParent(parent, false);
                roots[area] = t;
                return t;
            }

            public bool Usable(Level.WallSlot s, RectInt rect, Vector3 centre)
            {
                if (!MX.InRect(rect, s.tile)) return false;
                if (MXData.Theme[s.tile.x, s.tile.y] == 19) return false;
                if (claimed.Contains(s.tile)) return false;
                var toCentre = centre - s.pos;
                toCentre.y = 0f;
                if (toCentre.sqrMagnitude > 0.01f && Vector3.Dot(s.normal, toCentre.normalized) < 0.15f) return false;   // this face looks out of the room
                foreach (var b in blocked) if (Mathf.Abs(b.x - s.tile.x) <= 2 && Mathf.Abs(b.y - s.tile.y) <= 2) return false;
                foreach (var d in decor) if ((d - s.pos).sqrMagnitude < 1.1f) return false;   // genuinely overlapping, not merely near
                return true;
            }

            public Material Sheet(Texture2D t)
            {
                Material m;
                if (mats.TryGetValue(t.name, out m) && m != null) return m;
                var sh = Shader.Find("Universal Render Pipeline/Unlit");    // unlit: a printed sheet still reads in a dark wing
                if (sh == null) sh = Shader.Find("Unlit/Texture");
                if (sh == null) sh = Shader.Find("Standard");
                m = new Material(sh);
                var tint = new Color(0.86f, 0.86f, 0.84f);
                m.color = tint;
                m.SetColor("_BaseColor", tint);
                m.mainTexture = t;
                m.SetTexture("_BaseMap", t);
                mats[t.name] = m;
                return m;
            }

            public Material FrameMat()
            {
                if (frame == null) frame = MX.Mat(new Color(0.07f, 0.06f, 0.07f), 0.35f);
                return frame;
            }
        }

        // a straight run of usable wall faces
        class Wall
        {
            public Level.WallSlot face;
            public List<Vector2Int> tiles = new List<Vector2Int>();
            public Vector3 at;              // centre of the run, on the wall plane
            public Vector3 along;           // unit direction along the wall
            public float Length { get { return tiles.Count * MX.S; } }
        }

        public static int Hang(Level lv, Transform root, HashSet<Vector2Int> claimed)
        {
            if (lv == null || MXData.Map == null) return 0;
            var sc = new Scene { lv = lv, claimed = claimed, blocked = BlockedTiles(), decor = DecorSpots() };
            foreach (var s in lv.WallSlots) if (!sc.slots.ContainsKey(s.tile)) sc.slots[s.tile] = s;

            var ent = new List<Texture2D>();
            var ind = new List<Texture2D>();
            Load(ent, ind);

            var areas = J.D(MXData.Map["areas"]);
            var entRooms = new List<string>();
            var indRooms = new List<string>();
            foreach (var kv in areas)
            {
                if (kv.Key == "office_out" || MX.Area(kv.Key).width <= 0) continue;
                if (INDUSTRIAL.Contains(kv.Key)) indRooms.Add(kv.Key); else entRooms.Add(kv.Key);
            }

            var usedAnywhere = new HashSet<string>();      // every sheet that hangs somewhere, for the coverage proof below
            int nEnt = 0, nInd = 0, total = 0;
            foreach (var kv in areas)
            {
                string area = kv.Key;
                if (area == "office_out") continue;                 // the outdoor strip is not a room
                var rect = MX.Area(area);
                if (rect.width <= 0) continue;
                bool industrial = INDUSTRIAL.Contains(area);
                var pool = industrial ? ind : ent;
                int count = Mathf.Max(1, industrial ? indRooms.Count : entRooms.Count);
                int target = Mathf.Max(MIN_PER_AREA, Mathf.CeilToInt(pool.Count / (float)count));   // enough walls for every image
                int cursor = industrial ? nInd : nEnt;
                int n = Dress(sc, area, root, rect, pool, target, ref cursor, usedAnywhere);
                if (industrial) nInd = cursor; else nEnt = cursor;
                Debug.Log("POSTERS " + area + " n=" + n);
                total += n;
            }
            // anything the deal passed over gets one more chance on a wall of its own kind, so no image is wasted
            total += Sweep(sc, root, ent, entRooms, usedAnywhere);
            total += Sweep(sc, root, ind, indRooms, usedAnywhere);

            var unused = new List<string>();
            foreach (var t in ent) if (t != null && !usedAnywhere.Contains(t.name)) unused.Add(t.name);
            foreach (var t in ind) if (t != null && !usedAnywhere.Contains(t.name)) unused.Add(t.name);
            int entUsed = 0, indUsed = 0;
            foreach (var t in ent) if (t != null && usedAnywhere.Contains(t.name)) entUsed++;
            foreach (var t in ind) if (t != null && usedAnywhere.Contains(t.name)) indUsed++;
            Debug.Log("POSTERFIT maxOverhang=" + Mathf.Max(0f, sc.overhang).ToString("0.00") + "m");
            Debug.Log("POSTERUSE ent=" + entUsed + "/" + ent.Count + " ind=" + indUsed + "/" + ind.Count
                + " sheets=" + total + " unused=" + (unused.Count == 0 ? "none" : string.Join(",", unused.ToArray())));
            Debug.Log("POSTERPACK ent=" + ent.Count + " ind=" + ind.Count + " sheets=" + total);
            return total;
        }

        // hang the walls of one area
        static int Dress(Scene sc, string area, Transform root, RectInt rect, List<Texture2D> pool, int target, ref int cursor, HashSet<string> usedAnywhere)
        {
            if (pool.Count == 0) return 0;
            var walls = Walls(sc, rect, MX.W(new Vector2(rect.x + rect.width * 0.5f, rect.y + rect.height * 0.5f)));
            if (walls.Count == 0) return 0;

            var areaRoot = sc.Root(root, area);
            var used = new HashSet<string>();
            int placed = 0;

            foreach (var wall in walls)
            {
                if (placed >= target) break;
                int want = Mathf.Min(MAX_PER_WALL, target - placed);
                var sheets = Pick(pool, ref cursor, used, usedAnywhere, wall, want);
                if (sheets.Count == 0) continue;
                HangSet(sc, areaRoot, wall, sheets);
                placed += sheets.Count;
                foreach (var t in wall.tiles) sc.claimed.Add(t);     // one claim per wall face, gaps included
            }
            return placed;
        }

        // take the next sheets from the round-robin pool that fit this wall, never one already in this room
        static List<Texture2D> Pick(List<Texture2D> pool, ref int cursor, HashSet<string> used, HashSet<string> usedAnywhere, Wall wall, int want)
        {
            var take = new List<Texture2D>();
            float width = 0f;
            for (int pass = 0; pass < 2 && take.Count < want; pass++)      // pass 0: only sheets nobody has hung yet
                for (int guard = 0; guard < pool.Count && take.Count < want; guard++)
                {
                    var t = pool[cursor % pool.Count];
                    cursor++;
                    if (t == null || used.Contains(t.name)) continue;
                    if (pass == 0 && usedAnywhere.Contains(t.name)) continue;
                    float sw = HEIGHT * Aspect(t);
                    float need = width + (take.Count > 0 ? GAP : 0f) + sw;
                    if (need > wall.Length) continue;                       // it has to fit the wall: a 2.5 m sheet may not hang past the last tile into a doorway
                    take.Add(t);
                    used.Add(t.name);
                    usedAnywhere.Add(t.name);
                    width = need;
                }
            return take;
        }

        // one last chance for a sheet the deal skipped: any wall of its own kind with room to spare
        static int Sweep(Scene sc, Transform root, List<Texture2D> pool, List<string> rooms, HashSet<string> usedAnywhere)
        {
            int placed = 0;
            foreach (var t in pool)
            {
                if (t == null || usedAnywhere.Contains(t.name)) continue;
                foreach (var area in rooms)
                {
                    var rect = MX.Area(area);
                    if (rect.width <= 0) continue;
                    var walls = Walls(sc, rect, MX.W(new Vector2(rect.x + rect.width * 0.5f, rect.y + rect.height * 0.5f)));
                    Wall onto = null;
                    foreach (var w in walls) if (HEIGHT * Aspect(t) <= w.Length) { onto = w; break; }
                    if (onto == null) continue;
                    HangSet(sc, sc.Root(root, area), onto, new List<Texture2D> { t });
                    foreach (var tt in onto.tiles) sc.claimed.Add(tt);
                    usedAnywhere.Add(t.name);
                    placed++;
                    break;
                }
            }
            return placed;
        }

        static void HangSet(Scene sc, Transform areaRoot, Wall wall, List<Texture2D> sheets)
        {
            float width = GAP * (sheets.Count - 1);
            foreach (var t in sheets) width += HEIGHT * Aspect(t);
            if (width - wall.Length > sc.overhang) sc.overhang = width - wall.Length;   // must stay at 0: nothing may hang past the wall
            float x = -width * 0.5f;                                        // centred on the run
            foreach (var t in sheets)
            {
                float sw = HEIGHT * Aspect(t);
                var at = wall.at + wall.along * (x + sw * 0.5f);
                var holder = new GameObject("poster_" + t.name).transform;
                holder.SetParent(areaRoot, false);
                holder.position = new Vector3(at.x, BOTTOM + HEIGHT * 0.5f, at.z);
                holder.rotation = Quaternion.LookRotation(wall.face.normal);   // local +Z into the room
                Frame(sc, holder, sw + 0.1f, HEIGHT + 0.1f);
                var quad = MX.Prim(PrimitiveType.Quad, holder, new Vector3(0f, 0f, 0.035f), new Vector3(sw, HEIGHT, 1f), sc.Sheet(t));
                quad.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);   // Unity's quad shows its -Z face: turn it into the room
                quad.isStatic = true;
                x += sw + GAP;
            }
        }

        static void Frame(Scene sc, Transform holder, float w, float h)
        {
            var g = MX.Prim(PrimitiveType.Cube, holder, new Vector3(0, 0, 0.012f), new Vector3(w, h, 0.02f), sc.FrameMat());
            g.isStatic = true;
        }

        // every run of usable faces in the area, the one nearest the way in first, then the longest walls
        static List<Wall> Walls(Scene sc, RectInt rect, Vector3 centre)
        {
            var list = new List<Wall>();
            var seen = new HashSet<Vector2Int>();
            foreach (var s in sc.lv.WallSlots)
            {
                if (seen.Contains(s.tile) || !sc.Usable(s, rect, centre)) continue;
                var step = Mathf.Abs(s.normal.x) > 0.5f ? new Vector2Int(0, 1) : new Vector2Int(1, 0);
                var run = new List<Level.WallSlot> { s };
                seen.Add(s.tile);
                for (int dir = -1; dir <= 1; dir += 2)
                    for (int k = 1; k <= 8; k++)
                    {
                        Level.WallSlot o;
                        if (!sc.slots.TryGetValue(s.tile + step * (k * dir), out o)) break;
                        if (seen.Contains(o.tile) || !SameFace(s, o) || !sc.Usable(o, rect, centre)) break;
                        run.Add(o);
                        seen.Add(o.tile);
                    }
                var axis = step.x != 0 ? Vector3.right : Vector3.forward;
                run.Sort((a, b) => Vector3.Dot(a.pos, axis).CompareTo(Vector3.Dot(b.pos, axis)));
                var wall = new Wall { face = s, at = (run[0].pos + run[run.Count - 1].pos) * 0.5f, along = axis };
                foreach (var o in run) wall.tiles.Add(o.tile);
                list.Add(wall);
            }
            if (list.Count == 0) return list;

            int first = 0;
            float best = float.MaxValue;
            var entrances = Entrances(rect);
            for (int i = 0; i < list.Count; i++)
                foreach (var e in entrances)
                {
                    float d = MX.Flat(list[i].at, MX.W(e));
                    if (d < best) { best = d; first = i; }
                }
            var head = list[first];
            list.RemoveAt(first);
            list.Sort((a, b) => b.Length.CompareTo(a.Length));
            list.Insert(0, head);
            return list;
        }

        static bool SameFace(Level.WallSlot a, Level.WallSlot b)
        {
            return Vector3.Dot(a.normal, b.normal) > 0.95f && Mathf.Abs(a.pos.x - b.pos.x) < 2.6f && Mathf.Abs(a.pos.z - b.pos.z) < 2.6f;
        }

        // the cut sheets, sorted the way they are named: ent_* is for the cheerful wings, ind_* for the rest
        static void Load(List<Texture2D> ent, List<Texture2D> ind)
        {
            var cut = Resources.LoadAll<Texture2D>("Posters/Cut");
            System.Array.Sort(cut, (a, b) => string.CompareOrdinal(a.name, b.name));
            foreach (var t in cut)
                if (t.name.Contains("_ind_")) ind.Add(t);
                else if (t.name.Contains("_ent_")) ent.Add(t);
            // the whole printed sheets (the Omega 090 / 030 ones) go first so they always get a wall
            var full = new List<Texture2D>();
            full.AddRange(Resources.LoadAll<Texture2D>("Posters"));
            full.AddRange(Resources.LoadAll<Texture2D>("Posters/Full"));
            var seen = new HashSet<string>();
            var front = new List<Texture2D>();
            foreach (var t in full)
                if (t != null && (t.name.StartsWith("lifeco_poster_") || t.name.StartsWith("lifeco_single_")) && seen.Add(t.name)) front.Add(t);
            front.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
            ent.InsertRange(0, front);
        }

        static float Aspect(Texture2D t)
        {
            return (t != null && t.height > 0) ? (float)t.width / t.height : 0.914f;
        }

        // where the older WallDecor pass already hung something (its per-slot holder is called "decor")
        static List<Vector3> DecorSpots()
        {
            var list = new List<Vector3>();
            var root = GameObject.Find("WallDecor");
            if (root == null) return list;
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                if (t.name == "decor" || t.parent != null && t.parent.name == "decor") list.Add(t.position);
            return list;
        }

        // doors, puzzles, signs and stages: no poster within 2 tiles of any of them
        static HashSet<Vector2Int> BlockedTiles()
        {
            var set = new HashSet<Vector2Int>();
            if (MXData.Chapters != null)
                foreach (var c in MXData.Chapters)
                {
                    foreach (var d in J.L(J.Get(J.D(c), "doors")))
                        foreach (var t in J.L(J.Get(J.D(d), "tiles"))) { var p = J.L(t); set.Add(new Vector2Int(J.I(p[0]), J.I(p[1]))); }
                    foreach (var p in J.L(J.Get(J.D(c), "puzzles"))) { var q = J.L(J.Get(J.D(p), "tile")); set.Add(new Vector2Int(J.I(q[0]), J.I(q[1]))); }
                }
            foreach (var s in J.L(MXData.Map["signs"])) { var p = J.L(s); set.Add(new Vector2Int(Mathf.FloorToInt(J.F(p[0])), Mathf.FloorToInt(J.F(p[1])))); }
            if (J.Has(MXData.Map, "stages"))
                foreach (var so in J.L(MXData.Map["stages"]))
                {
                    var sl = J.L(so);
                    for (int y = J.I(sl[2]); y <= J.I(sl[4]); y++) for (int x = J.I(sl[1]); x <= J.I(sl[3]); x++) set.Add(new Vector2Int(x, y));
                }
            return set;
        }

        // the tiles people come in through: the door tiles on the area's edge
        static List<Vector2Int> Entrances(RectInt rect)
        {
            var list = new List<Vector2Int>();
            for (int y = rect.y - 1; y <= rect.y + rect.height; y++)
                for (int x = rect.x - 1; x <= rect.x + rect.width; x++)
                {
                    if (x < 0 || y < 0 || x >= MXData.W || y >= MXData.H) continue;
                    int g = MXData.Grid[x, y];
                    if (g == 3 || g == 4) list.Add(new Vector2Int(x, y));
                }
            return list;
        }
    }
}
