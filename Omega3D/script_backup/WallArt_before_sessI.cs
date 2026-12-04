// MX Mortem - the park's own advertising, painted straight onto the walls of the Hall of MX, the Play Wing and Storage:
//  * mascot posters: bold colour-block faces, a headline and a Life Co. footer, at eye level
//  * a painted stripe band at 1 m, running the length of every wall
//  * direction arrows to the next wing, and room-number plates beside the doors
// Everything is flat decoration on the wall face: no colliders, nothing blocks a tile, every piece is static-batched.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace MXMortem
{
    public static class WallArt
    {
        static Material paper, film, ink, cream, lifeRed, lifeTeal, lifeGold, paint;

        // per room: what the wall says, and where the arrows point
        class Wing { public string area, plate, next, nextName; public Color ink; public bool factory; }
        static readonly Wing[] WINGS = {
            new Wing { area = "hall",     plate = "B-01  HALL OF MX", next = "THE PLAZA",      nextName = "PLAZA",     ink = new Color(0.42f, 0.0f, 0.62f) },
            new Wing { area = "playwing", plate = "B-07  PLAY WING",  next = "THE DAYCARE",    nextName = "DAYCARE",   ink = new Color(0.05f, 0.45f, 0.5f) },
            new Wing { area = "storage",  plate = "B-03  STORAGE",    next = "THE KITCHEN",    nextName = "KITCHEN",   ink = new Color(0.35f, 0.38f, 0.42f) },
            new Wing { area = "production", plate = "C-02  PRODUCTION", next = "GEN HALL",      nextName = "GEN HALL",  ink = new Color(0.62f, 0.42f, 0.08f), factory = true },
            new Wing { area = "genhall",  plate = "C-05  GENERATOR HALL", next = "COLD STORAGE", nextName = "COLD STORE", ink = new Color(0.5f, 0.32f, 0.1f), factory = true },
            new Wing { area = "coldstore", plate = "C-09  COLD STORAGE",  next = "THE VENTS",    nextName = "VENTS",     ink = new Color(0.2f, 0.42f, 0.55f), factory = true },
        };

        static readonly string[] HEADLINES = {
            "PLAY WITH OMEGA!", "SAFETY FIRST - LIFE CO.", "MX SAYS: STAY TOGETHER", "SMILE! YOU'RE ON CAMERA",
            "THE FUN NEVER STOPS", "HANDS INSIDE THE RIDE AT ALL TIMES", "EVERY CHILD GETS A FRIEND",
        };
        // the factory floor does not sell fun, it sells output
        static readonly string[] FACTORY = {
            "QUOTA FIRST", "MX: MADE WITH LOVE", "KEEP IT MOVING", "DO NOT LOOK UP",
            "EVERY UNIT COUNTS", "HANDS OFF THE PRESS", "NO SMILING",
        };
        static readonly string[] FACTORY_FOOT = {
            "LIFE CO. FACTORY", "SHIFT B", "REPORT FAULTS",
            "OUTPUT IS LOVE", "STAFF ONLY",
        };
        static readonly string[] WARN = { "WARNING", "KEEP CLEAR", "DANGER", "NO ENTRY" };

        static readonly string[] FOOTERS = {
            "LIFE CO. FAMILY FUN", "OMEGA 090", "OPEN ALL DAY", "NO RUNNING",
            "A FRIEND FOR ALL",
        };

        static float Hash(int x, int y, int s)
        {
            unchecked
            {
                int h = x * 73856093 ^ y * 19349663 ^ s * 83492791;
                h = (h ^ (h >> 13)) * 1274126177;
                h ^= h >> 16;
                return (h & 0x7fffffff) / 2147483647f;
            }
        }

        static GameObject Box(Transform p, Vector3 pos, Vector3 size, Material m)
        {
            var g = MX.Prim(PrimitiveType.Cube, p, pos, size, m);
            g.isStatic = true;
            return g;
        }

        static Vector3 centre;   // middle of the room being painted, in world space

        static void Label(Transform p, Vector3 pos, string s, Color c, float size)
        {
            var t = MX.Text(p, pos, s, c, size, 96).transform;
            t.position = p.TransformPoint(pos);
            // face the middle of the room: TextMesh is only readable from one side, and this keeps every
            // poster's readable face pointing inwards whichever wall it is on
            var look = centre - t.position;
            look.y = 0f;
            if (look.sqrMagnitude < 0.01f) look = p.forward;
            t.rotation = Quaternion.LookRotation(look.normalized, Vector3.up);    // readable face into the room
            t.position += look.normalized * 0.03f;
        }

        public static void Build(Level lv)
        {
            if (lv == null || MXData.Map == null) return;
            paper = MX.Mat(new Color(0.9f, 0.87f, 0.78f), 0.25f);
            film = MX.Mat(new Color(0.08f, 0.07f, 0.09f), 0.35f);
            ink = MX.Mat(new Color(0.05f, 0.05f, 0.06f), 0.3f);
            cream = MX.Mat(new Color(0.96f, 0.94f, 0.86f), 0.2f);
            lifeRed = MX.Mat(new Color(0.72f, 0.08f, 0.12f), 0.3f);
            lifeTeal = MX.Mat(new Color(0.05f, 0.5f, 0.55f), 0.3f);
            lifeGold = MX.Mat(new Color(0.9f, 0.7f, 0.22f), 0.5f, 0.03f, 0.5f);
            paint = MX.Mat(new Color(0.55f, 0.52f, 0.44f), 0.35f);

            var root = new GameObject("WallArt").transform;
            root.SetParent(lv.transform, false);
            int n = 0;
            // overlapping areas (production reaches into the play wing) must not paint the same wall face twice,
            // from opposite sides: the first wing to claim a tile keeps it
            var claimed = new HashSet<Vector2Int>();
            // the older WallDecor pass (WallDecor.cs) already papered some of these walls; painting the same
            // face again is what put two headlines on top of each other, so those tiles are left alone
            var decorSpots = new List<Vector3>();
            var decorRoot = GameObject.Find("WallDecor");
            if (decorRoot != null)
                foreach (var t2 in decorRoot.GetComponentsInChildren<Transform>(true))
                    if (t2.name == "decor" || t2.parent != null && t2.parent.name == "decor") decorSpots.Add(t2.position);

            // the big printed posters are hung first, so they get the best walls
            int posters = LifeCoPosters.Hang(lv, root, claimed);

            foreach (var w in WINGS)
            {
                var rect = MX.Area(w.area);
                if (rect.width <= 0) continue;
                var roomRoot = new GameObject("wallart_" + w.area).transform;
                roomRoot.SetParent(root, false);
                var tint = MX.Mat(w.ink, 0.3f);
                centre = MX.W(new Vector2(rect.x + rect.width * 0.5f, rect.y + rect.height * 0.5f));
                var done = claimed;
                foreach (var slot in lv.WallSlots)
                {
                    var t = slot.tile;
                    if (!MX.InRect(rect, t)) continue;
                    if (MXData.Theme[t.x, t.y] == 19) continue;
                    if (!done.Add(t)) continue;                 // one direction of a wall tile
                    bool overDecor = false;
                    foreach (var dp in decorSpots) if ((dp - slot.pos).sqrMagnitude < 1.1f) { overDecor = true; break; }
                    if (overDecor) continue;                       // genuinely overlapping a WallDecor piece
                    var toCentre = centre - slot.pos;
                    toCentre.y = 0f;
                    if (toCentre.sqrMagnitude > 0.01f && Vector3.Dot(slot.normal, toCentre.normalized) < 0.1f) continue;   // this face looks out of the room
                    var holder = new GameObject("wall_" + t.x + "_" + t.y).transform;
                    holder.SetParent(roomRoot, false);
                    holder.position = slot.pos;
                    holder.rotation = Quaternion.LookRotation(slot.normal);   // local +Z out into the room
                    var dirBits = (slot.dir.x + 2) * 7 + (slot.dir.y + 2);
                    float h = Hash(t.x, t.y, dirBits);

                    // a painted stripe along the bottom of every wall: 1 m up, two tone (hazard chevrons in the factory)
                    if (w.factory)
                    {
                        Box(holder, new Vector3(0, 1.02f, 0.012f), new Vector3(MX.S, 0.22f, 0.02f), ink);
                        for (int k = -2; k <= 2; k++)
                            Box(holder, new Vector3(k * 0.4f, 1.02f, 0.016f), new Vector3(0.2f, 0.19f, 0.02f), lifeGold);
                    }
                    else
                    {
                        Box(holder, new Vector3(0, 1.02f, 0.012f), new Vector3(MX.S, 0.2f, 0.02f), tint);
                        Box(holder, new Vector3(0, 0.76f, 0.012f), new Vector3(MX.S, 0.07f, 0.02f), paint);
                    }

                    bool byDoor = false;
                    foreach (var d in new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right })
                    {
                        var nb = t + d;
                        if (!lv.InB(nb)) continue;
                        if (MXData.Grid[nb.x, nb.y] == 3 || MXData.Grid[nb.x, nb.y] == 4) { byDoor = true; break; }
                    }
                    // about one piece every third wall tile
                    int every = (int)(h * 4f);
                    if (byDoor) { Plate(holder, w, tint); n++; continue; }
                    if (every != 0) continue;
                    if (h < 0.45f) { Poster(w, holder, t, h, tint); n++; }
                    else if (h < 0.75f) { Arrow(holder, w, t, h, tint); n++; }
                    else { Plain(w, holder, t, h, tint); n++; }
                }
                StaticBatchingUtility.Combine(roomRoot.gameObject);
            }
            Debug.Log("WALLART pieces=" + n + " posters=" + posters);
        }

        // ---------------- mascot poster: dark backing, a big colour-block face, a headline and a footer
        static void Poster(Wing w, Transform holder, Vector2Int t, float h, Material tint)
        {
            Box(holder, new Vector3(0, 2.5f, 0.03f), new Vector3(1.55f, 2.05f, 0.05f), film);
            Box(holder, new Vector3(0, 2.5f, 0.045f), new Vector3(1.42f, 1.92f, 0.04f), paper);
            // the mascot: a head, two blank eyes and a grin, built from blocks
            var faceCol = new[] { lifeRed, lifeTeal, lifeGold, tint }[(int)(h * 39f) % 4];
            Box(holder, new Vector3(0, 2.62f, 0.075f), new Vector3(1.05f, 0.95f, 0.03f), faceCol);
            Box(holder, new Vector3(-0.24f, 2.78f, 0.095f), new Vector3(0.2f, 0.26f, 0.02f), cream);
            Box(holder, new Vector3(0.24f, 2.78f, 0.095f), new Vector3(0.2f, 0.26f, 0.02f), cream);
            Box(holder, new Vector3(-0.24f, 2.8f, 0.11f), new Vector3(0.08f, 0.09f, 0.01f), ink);
            Box(holder, new Vector3(0.24f, 2.8f, 0.11f), new Vector3(0.08f, 0.09f, 0.01f), ink);
            Box(holder, new Vector3(0, 2.44f, 0.095f), new Vector3(0.62f, 0.1f, 0.02f), ink);
            // ears / antenna, so the silhouette is not just a box
            Box(holder, new Vector3(-0.62f, 3.0f, 0.075f), new Vector3(0.16f, 0.3f, 0.03f), faceCol);
            Box(holder, new Vector3(0.62f, 3.0f, 0.075f), new Vector3(0.16f, 0.3f, 0.03f), faceCol);
            var heads = w.factory ? FACTORY : HEADLINES;
            var foots = w.factory ? FACTORY_FOOT : FOOTERS;
            Label(holder, new Vector3(0, 3.32f, 0.07f), heads[(int)(h * 71f) % heads.Length], new Color(0.95f, 0.18f, 0.15f), 0.026f);
            Label(holder, new Vector3(0, 1.62f, 0.07f), foots[(int)(h * 53f) % foots.Length], new Color(0.1f, 0.35f, 0.4f), 0.02f);
            Box(holder, new Vector3(0, 1.42f, 0.03f), new Vector3(1.75f, 0.1f, 0.05f), tint);
        }

        // ---------------- direction arrow to the next wing
        static void Arrow(Transform holder, Wing w, Vector2Int t, float h, Material tint)
        {
            Box(holder, new Vector3(0, 2.05f, 0.03f), new Vector3(2.0f, 0.62f, 0.05f), film);
            Box(holder, new Vector3(0, 2.05f, 0.05f), new Vector3(1.88f, 0.5f, 0.04f), tint);
            bool right = h > 0.6f;
            float s = right ? 1f : -1f;
            Box(holder, new Vector3(-0.34f * s, 2.05f, 0.075f), new Vector3(0.62f, 0.09f, 0.03f), cream);
            Box(holder, new Vector3(0.0f * s, 2.05f, 0.075f), new Vector3(0.5f, 0.34f, 0.03f), cream).transform.localRotation = Quaternion.Euler(0, 0, 42f * s);
            Box(holder, new Vector3(0.16f * s, 2.05f, 0.075f), new Vector3(0.5f, 0.34f, 0.03f), cream).transform.localRotation = Quaternion.Euler(0, 0, -42f * s);
            Label(holder, new Vector3(-0.55f * s, 2.42f, 0.07f), "TO " + w.next, new Color(0.95f, 0.85f, 0.4f), 0.05f);
            Label(holder, new Vector3(-0.55f * s, 1.72f, 0.07f), w.nextName, new Color(0.9f, 0.9f, 0.88f), 0.032f);
        }

        // ---------------- room-number plate beside a door
        static void Plate(Transform holder, Wing w, Material tint)
        {
            Box(holder, new Vector3(0, 2.3f, 0.03f), new Vector3(0.95f, 0.42f, 0.05f), film);
            Box(holder, new Vector3(0, 2.3f, 0.05f), new Vector3(0.86f, 0.34f, 0.04f), tint);
            Label(holder, new Vector3(0, 2.3f, 0.08f), w.plate, new Color(0.95f, 0.9f, 0.72f), 0.032f);
        }

        // ---------------- filler: a supply notice / stencil, so the wall is never left blank
        static void Plain(Wing w, Transform holder, Vector2Int t, float h, Material tint)
        {
            Box(holder, new Vector3(0, 2.35f, 0.03f), new Vector3(0.85f, 0.55f, 0.05f), paper);
            Box(holder, new Vector3(0, 2.35f, 0.05f), new Vector3(0.74f, 0.44f, 0.04f), film);
            string txt = w.factory ? WARN[(int)(h * 31f) % WARN.Length] : (h < 0.5f ? "STAFF ONLY" : "MIND THE DOORS");
            Label(holder, new Vector3(0, 2.35f, 0.08f), txt, w.factory ? new Color(0.98f, 0.72f, 0.15f) : new Color(0.95f, 0.9f, 0.7f), 0.028f);
        }
    }
}
