// MX Mortem - the Life Co. printed posters, straight onto the walls.
//  * singles are 2.5 m tall with their bottom edge 1.2 m off the floor, aspect kept from the jpg
//  * the collage murals (01, 02, 03, 13) go up 5-6 m wide on a flat run of wall, one per entertainment wing
//  * every listed area gets its own set, with one piece facing the way in, and never the same image twice
//  * entertainment areas only get 01-05/07-10/13/14, industrial areas only 06/11/12
//  * thin dark frame, one shared material per image, slightly darkened and a little self-lit so they read in the gloom
//  * same rules as WallArt: one claim per wall face, nothing painted over the older WallDecor pieces, nothing
//    within 2 tiles of a door, puzzle, sign or stage
using System.Collections.Generic;
using UnityEngine;

namespace MXMortem
{
    public static class LifeCoPosters
    {
        // area -> the images that hang there (the first one faces the main entrance)
        static readonly Dictionary<string, int[]> AREA = new Dictionary<string, int[]>
        {
            // ---- entertainment wings: collages and the cheerful sheets
            { "lobby",      new[] { 1, 4, 9 } },
            { "plaza",      new[] { 2, 9, 4 } },
            { "hall",       new[] { 3, 7, 13 } },
            { "theater",    new[] { 13, 2, 10 } },
            { "playwing",   new[] { 8, 7, 14 } },
            { "daycare",    new[] { 4, 10, 5 } },
            { "kitchen",    new[] { 14, 8, 9 } },
            { "greenhouse", new[] { 4, 9, 7 } },
            { "classrooms", new[] { 5, 8, 13 } },
            { "express",    new[] { 7, 14, 10 } },
            // ---- industrial: the ones nobody was meant to read twice
            { "production", new[] { 6, 11, 12 } },
            { "powerplant", new[] { 11, 6, 12 } },
            { "genhall",    new[] { 6, 12, 11 } },
            { "coldstore",  new[] { 12, 11, 6 } },
            { "depot",      new[] { 11, 12, 6 } },
            { "innovation", new[] { 6, 11, 12 } },
            { "storage",    new[] { 12, 6, 11 } },   // the security office sits inside storage
            { "hookyard",   new[] { 11, 12, 6 } },
        };
        static readonly HashSet<int> MURALS = new HashSet<int> { 1, 2, 3, 13 };
        // measured from the source jpgs: the importer rescales NPOT textures, so the texture size can't be trusted
        static readonly float[] ASPECT = { 0f, 1.000f, 0.936f, 0.938f, 0.914f, 1.094f, 0.914f, 0.914f,
                                           0.914f, 0.938f, 0.750f, 1.094f, 0.914f, 0.936f, 0.914f };
        static readonly Dictionary<int, Material> mats = new Dictionary<int, Material>();
        static readonly Dictionary<int, float> aspects = new Dictionary<int, float>();
        static readonly Dictionary<Vector2Int, Level.WallSlot> slots = new Dictionary<Vector2Int, Level.WallSlot>();
        static List<Vector3> decor = new List<Vector3>();
        static HashSet<Vector2Int> blocked;

        const float BOTTOM = 1.2f;

        public static int Hang(Level lv, Transform root, HashSet<Vector2Int> claimed)
        {
            if (lv == null || MXData.Map == null) return 0;
            mats.Clear();    // a material cached by an earlier play session is already destroyed: it would render magenta
            slots.Clear();
            foreach (var s in lv.WallSlots) if (!slots.ContainsKey(s.tile)) slots[s.tile] = s;
            decor = DecorSpots();
            blocked = BlockedTiles();

            int total = 0;
            foreach (var kv in AREA)
            {
                var rect = MX.Area(kv.Key);
                if (rect.width <= 0) continue;
                var centre = MX.W(new Vector2(rect.x + rect.width * 0.5f, rect.y + rect.height * 0.5f));
                var areaRoot = new GameObject("posters_" + kv.Key).transform;
                areaRoot.SetParent(root, false);
                var entrances = Entrances(rect);
                var spots = new List<Vector3>();
                int n = 0;

                for (int idx = 0; idx < kv.Value.Length; idx++)
                {
                    int img = kv.Value[idx];
                    if (idx > 0 && System.Array.IndexOf(kv.Value, img) != idx) continue;   // never twice in one room
                    bool mural = MURALS.Contains(img);
                    if (!Place(kv.Key, lv, areaRoot, rect, centre, claimed, entrances, spots, img, mural)) continue;
                    n++;
                }
                Debug.Log("POSTERS " + kv.Key + " n=" + n);
                total += n;
            }
            return total;
        }

        static bool Place(string area, Level lv, Transform areaRoot, RectInt rect, Vector3 centre, HashSet<Vector2Int> claimed,
                          List<Vector2Int> entrances, List<Vector3> spots, int img, bool mural)
        {
            Level.WallSlot best = default(Level.WallSlot);
            Vector3 bestAt = Vector3.zero;
            int bestRun = 1;
            float bestScore = float.NegativeInfinity;
            bool first = spots.Count == 0;

            foreach (var s in lv.WallSlots)
            {
                if (!Usable(lv, s, rect, centre, claimed)) continue;
                var step = Mathf.Abs(s.normal.x) > 0.5f ? new Vector2Int(0, 1) : new Vector2Int(1, 0);
                int run = 1;
                if (mural)
                {
                    for (int k = 1; k < 4; k++)
                    {
                        Level.WallSlot o;
                        if (!slots.TryGetValue(s.tile + step * k, out o) || !SameFace(s, o) || !Usable(lv, o, rect, centre, claimed)) break;
                        run++;
                    }
                    for (int k = 1; k < 4; k++)
                    {
                        Level.WallSlot o;
                        if (!slots.TryGetValue(s.tile - step * k, out o) || !SameFace(s, o) || !Usable(lv, o, rect, centre, claimed)) break;
                        run++;
                    }
                    if (run < 3) continue;                        // a mural needs 6 m of flat wall
                }
                var at = s.pos;
                if (mural) at = new Vector3(s.pos.x + s.normal.x * 0f, s.pos.y, s.pos.z);
                float score;
                if (first)
                {
                    score = 0f;
                    if (entrances.Count > 0)
                    {
                        float d = float.MaxValue;
                        foreach (var e in entrances) d = Mathf.Min(d, MX.Flat(at, MX.W(e)));
                        score = -d;                               // closest face to the way in wins
                    }
                }
                else
                {
                    score = float.MaxValue;
                    foreach (var p in spots) score = Mathf.Min(score, MX.Flat(at, p));
                }
                if (score > bestScore) { bestScore = score; best = s; bestAt = at; bestRun = run; }
            }
            if (bestScore == float.NegativeInfinity) return false;

            float aspect = Aspect(img);
            float w, h;
            if (mural)
            {
                w = Mathf.Min(6f, bestRun * MX.S);
                h = w / aspect;
                if (h > 5.6f) { h = 5.6f; w = h * aspect; }
            }
            else { h = 2.5f; w = h * aspect; }

            var holder = new GameObject("poster_" + img).transform;
            holder.SetParent(areaRoot, false);
            holder.position = new Vector3(bestAt.x, BOTTOM + h * 0.5f, bestAt.z);
            holder.rotation = Quaternion.LookRotation(best.normal);   // local +Z into the room
            // thin dark frame, then the sheet itself
            Frame(holder, w + 0.1f, h + 0.1f);
            var quad = MX.Prim(PrimitiveType.Quad, holder, new Vector3(0, 0, 0.035f), new Vector3(w, h, 1f), Material(img));
            quad.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);   // Unity's quad shows its -Z face: turn it into the room
            quad.isStatic = true;

            // claim the wall (and, for a mural, the whole run it covers)
            var step2 = Mathf.Abs(best.normal.x) > 0.5f ? new Vector2Int(0, 1) : new Vector2Int(1, 0);
            int half = Mathf.Max(0, Mathf.RoundToInt(w / MX.S) / 2);
            for (int k = -half; k <= half; k++) claimed.Add(best.tile + step2 * k);
            spots.Add(bestAt);
            return true;
        }

        static void Frame(Transform holder, float w, float h)
        {
            var m = MX.Mat(new Color(0.07f, 0.06f, 0.07f), 0.35f);
            var g = MX.Prim(PrimitiveType.Cube, holder, new Vector3(0, 0, 0.012f), new Vector3(w, h, 0.02f), m);
            g.isStatic = true;
        }

        static bool SameFace(Level.WallSlot a, Level.WallSlot b)
        {
            return Vector3.Dot(a.normal, b.normal) > 0.95f && Mathf.Abs(a.pos.x - b.pos.x) < 2.6f && Mathf.Abs(a.pos.z - b.pos.z) < 2.6f;
        }

        static bool Usable(Level lv, Level.WallSlot s, RectInt rect, Vector3 centre, HashSet<Vector2Int> claimed)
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

        static Material Material(int img)
        {
            UnityEngine.Material m;
            if (mats.TryGetValue(img, out m) && m != null) return m;
            // unlit, so a printed sheet still reads in a dark wing, with a slight darkening of its own
            var sh = Shader.Find("Universal Render Pipeline/Unlit");
            if (sh == null) sh = Shader.Find("Unlit/Texture");
            if (sh == null) sh = Shader.Find("Standard");
            m = new UnityEngine.Material(sh);
            var tint = new Color(0.86f, 0.86f, 0.84f);
            m.color = tint;
            m.SetColor("_BaseColor", tint);
            var tex = Resources.Load<Texture2D>("Posters/lifeco_poster_" + img.ToString("00"));
            if (tex != null) { m.mainTexture = tex; m.SetTexture("_BaseMap", tex); }
            else Debug.Log("POSTERMISS " + img);
            mats[img] = m;
            return m;
        }

        static float Aspect(int img)
        {
            return (img > 0 && img < ASPECT.Length) ? ASPECT[img] : 0.914f;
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

        // the tiles people come in through: the door tiles inside the area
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
