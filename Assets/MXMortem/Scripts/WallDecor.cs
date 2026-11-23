// MX Mortem - Poppy Playtime-style wall decoration: painted wall bands, mascot posters, safety signs,
// clocks, framed MX portraits, crayon drawings, bulletin boards, pipes, fire extinguishers and vent grates.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace MXMortem
{
    public static class WallDecor
    {
        // rooms that get industrial decoration instead of the cheerful kind
        static readonly HashSet<int> INDUSTRIAL = new HashSet<int> { 7, 8, 9, 14, 16, 19, 24, 28, 29 };
        static readonly Color[] BAND = {
            new Color(0.85f, 0.2f, 0.25f), new Color(0.2f, 0.45f, 0.9f), new Color(0.98f, 0.78f, 0.15f),
            new Color(0.25f, 0.7f, 0.35f), new Color(0.6f, 0.3f, 0.8f), new Color(0.95f, 0.5f, 0.15f) };
        static readonly string[] KID = { "MC ADVENTURES!", "SMILE! LIFE CO. LOVES YOU", "PLAYTIME IS EVERY TIME!", "BE KIND TO YOUR MX!",
            "NAP TIME IS SAFE TIME", "MEET OMEGA 090!", "ALLAS SAYS HI!", "HAVE YOU SEEN ME?", "SHARING IS CARING!", "LIFE CO. - TOYS THAT LOVE YOU BACK" };
        static readonly string[] SAFETY = { "SAFETY FIRST!", "MXM - DO NOT TOUCH", "WEAR YOUR GLOVES", "0 DAYS WITHOUT AN INCIDENT",
            "KEEP CALM AND CLOCK IN", "REPORT ALL MALFUNCTIONS", "HARD HATS REQUIRED", "NO RUNNING NEAR THE PRESS" };
        // staff posters: "REMEMBER, WORKERS!" header + message (| = line break)
        static readonly string[] WORKER = {
            "SMILE AT EVERY|CHILD. EVERY TIME.", "NEVER WAKE A|SLEEPING MX.", "THERE WAS|NO FIRE.",
            "THE MXS ARE|YOUR FRIENDS.", "WHAT HAPPENS IN THE LAB|STAYS IN THE LAB.", "CLOCK IN. CLOCK OUT.|DON'T LOOK BACK.",
            "IF YOU HEAR A HEARTBEAT,|STAND STILL.", "VENTS ARE FOR|MAINTENANCE ONLY.", "REPORT MISSING|COWORKERS TO MR. LY.",
            "LIGHTS OUT MEANS|LIGHTS OUT.", "YOU ARE FAMILY.|FAMILY NEVER LEAVES.", "HANDS OFF THE|MXM TANKS.",
            "A HAPPY WORKER|IS A SAFE WORKER.", "THE CAMERAS SEE|EVERYTHING.", "ALWAYS WEAR|YOUR BADGE." };
        static readonly string[] VANDAL = { "LIAR", "RUN", "HE LIED", "THEY WAKE UP", "DON'T TRUST ALLAS?" };
        static readonly Color[] WHEAD = { new Color(0.78f, 0.12f, 0.15f), new Color(0.12f, 0.25f, 0.6f), new Color(0.1f, 0.45f, 0.3f), new Color(0.2f, 0.18f, 0.22f) };

        static readonly string[] KINDS = { "omega", "allas", "kabob", "teacher", "pup", "aagar", "tick", "snicker" };

        static Texture2D[] mascot, hazard, crayons;

        static int Hash(Vector2Int t, Vector2Int d, int salt)
        {
            int h = t.x * 92837111 ^ t.y * 689287499 ^ (d.x + 3) * 283923481 ^ (d.y + 7) * 1301 ^ salt * 7919;
            h ^= h >> 15; h *= -2048144777; h ^= h >> 13;
            return h & 0x7fffffff;
        }

        public static void Build(Transform parent, List<Level.WallSlot> slots, Level lv)
        {
            MakeTextures();
            var root = new GameObject("WallDecor").transform;
            root.SetParent(parent, false);
            BuildBands(root, slots);
            var used = new HashSet<Vector2Int>();
            foreach (var s in slots)
            {
                if (s.theme == 19 || s.theme == 30 || s.theme == 17) continue;   // vents, the MX Center and the greenhouse glass stay bare
                int h = Hash(s.tile, s.dir, 1);
                if (h % 4 != 0) continue;
                // keep decorations apart from each other and away from doorways
                bool nearDoor = false;
                var side = new Vector2Int(s.dir.y, s.dir.x);
                foreach (var n in new[] { s.tile + side, s.tile - side })
                {
                    int g = lv.G(n);
                    if (g == 3 || g == 4 || g == 2) nearDoor = true;
                    if (used.Contains(n)) nearDoor = true;
                }
                if (nearDoor) continue;
                used.Add(s.tile);
                var d = new GameObject("decor").transform;
                d.SetParent(root, false);
                d.position = s.pos + s.normal * 0.03f;
                d.rotation = Quaternion.LookRotation(-s.normal);
                bool ind = INDUSTRIAL.Contains(s.theme);
                int pick = (h / 4) % (ind ? 9 : 10);
                if (ind)
                {
                    switch (pick)
                    {
                        case 0: case 1: SafetyPoster(d, h); break;
                        case 2: case 3: case 4: WorkerPoster(d, h); break;
                        case 5: Pipes(d, h); break;
                        case 6: Extinguisher(d); break;
                        case 7: VentGrate(d); break;
                        default: if (((h >> 5) & 1) == 0 && Decor.Get("wall_cables_a") != null) Pipes(d, h + 74); else Clock(d, h); break;
                    }
                }
                else
                {
                    switch (pick)
                    {
                        case 0: case 1: case 2: MascotPoster(d, h); break;
                        case 3: case 4: case 5: WorkerPoster(d, h); break;
                        case 6: Clock(d, h); break;
                        case 7: Portrait(d, h); break;
                        case 8: CrayonDrawings(d, h); break;
                        default: Bulletin(d, h); break;
                    }
                }
            }
            StaticBatchingUtility.Combine(root.gameObject);
        }

        // ---------------------------------------------------------------- painted lower wall band + trim (like Playtime Co.)
        static void BuildBands(Transform root, List<Level.WallSlot> slots)
        {
            var groups = new Dictionary<int, List<Level.WallSlot>>();
            foreach (var s in slots)
            {
                if (s.theme == 19 || s.theme == 17) continue;
                int key = INDUSTRIAL.Contains(s.theme) ? -1 : s.theme % BAND.Length;
                if (!groups.ContainsKey(key)) groups[key] = new List<Level.WallSlot>();
                groups[key].Add(s);
            }
            foreach (var kv in groups)
            {
                bool ind = kv.Key < 0;
                var verts = new List<Vector3>(); var norms = new List<Vector3>(); var uvs = new List<Vector2>(); var tris = new List<int>();
                var trimV = new List<Vector3>(); var trimN = new List<Vector3>(); var trimT = new List<int>();
                foreach (var s in kv.Value)
                {
                    Vector3 side = new Vector3(s.dir.y, 0, s.dir.x) * MX.S * 0.5f;
                    Vector3 o = s.pos + s.normal * 0.015f;
                    float top = ind ? 0.35f : 1.05f;
                    AddQuad(verts, norms, uvs, tris, o - side, o + side, o + side + Vector3.up * top, o - side + Vector3.up * top, s.normal, ind);
                    Vector3 o2 = s.pos + s.normal * 0.03f;
                    AddQuad(trimV, trimN, null, trimT, o2 - side + Vector3.up * top, o2 + side + Vector3.up * top, o2 + side + Vector3.up * (top + 0.08f), o2 - side + Vector3.up * (top + 0.08f), s.normal, false);
                }
                Material bandM;
                if (ind)
                {
                    bandM = new Material(MX.Mat(Color.white, 0.3f));
                    bandM.SetTexture("_BaseMap", hazard[0]);
                    bandM.mainTexture = hazard[0];
                }
                else bandM = MX.Mat(BAND[kv.Key] * 0.85f, 0.35f);
                MakeMesh(root, "Band", verts, norms, uvs, tris, bandM);
                MakeMesh(root, "Trim", trimV, trimN, null, trimT, ind ? MX.Mat(new Color(0.15f, 0.15f, 0.17f), 0.4f) : MX.Mat(new Color(0.95f, 0.92f, 0.85f), 0.4f));
            }
        }

        static void AddQuad(List<Vector3> v, List<Vector3> n, List<Vector2> uv, List<int> t, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 nrm, bool stripes)
        {
            if (Vector3.Dot(Vector3.Cross(b - a, c - a), nrm) < 0f) { var tmp = b; b = d; d = tmp; }
            int i = v.Count;
            v.Add(a); v.Add(b); v.Add(c); v.Add(d);
            for (int k = 0; k < 4; k++) n.Add(nrm);
            if (uv != null)
            {
                float u = stripes ? 2f : 1f;
                uv.Add(new Vector2(0, 0)); uv.Add(new Vector2(u, 0)); uv.Add(new Vector2(u, 1)); uv.Add(new Vector2(0, 1));
            }
            t.Add(i); t.Add(i + 1); t.Add(i + 2); t.Add(i); t.Add(i + 2); t.Add(i + 3);
        }

        static void MakeMesh(Transform root, string name, List<Vector3> v, List<Vector3> n, List<Vector2> uv, List<int> t, Material m)
        {
            if (v.Count == 0) return;
            var mesh = new Mesh();
            mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(v);
            mesh.SetNormals(n);
            if (uv != null) mesh.SetUVs(0, uv);
            mesh.SetTriangles(t, 0);
            mesh.RecalculateBounds();
            var g = new GameObject(name);
            g.transform.SetParent(root, false);
            g.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = g.AddComponent<MeshRenderer>();
            r.sharedMaterial = m;
            r.shadowCastingMode = ShadowCastingMode.Off;
        }

        // ---------------------------------------------------------------- decorations (front faces -Z, toward the room)
        static GameObject Panel(Transform d, Vector3 pos, Vector2 size, Material m)
        {
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.DestroyImmediate(q.GetComponent<Collider>());
            q.transform.SetParent(d, false);
            q.transform.localPosition = pos;
            q.transform.localScale = new Vector3(size.x, size.y, 1f);
            var r = q.GetComponent<Renderer>();
            r.sharedMaterial = m;
            r.shadowCastingMode = ShadowCastingMode.Off;
            return q;
        }

        static Material TexMat(Texture2D tex, float glow)
        {
            var m = new Material(MX.Mat(Color.white, 0.15f));
            m.SetTexture("_BaseMap", tex);
            m.mainTexture = tex;
            m.EnableKeyword("_EMISSION");
            m.SetTexture("_EmissionMap", tex);
            m.SetColor("_EmissionColor", Color.white * glow);
            return m;
        }

        static readonly Dictionary<Texture2D, Material> texMats = new Dictionary<Texture2D, Material>();
        static Material TM(Texture2D t, float glow)
        {
            Material m;
            if (texMats.TryGetValue(t, out m) && m != null) return m;
            m = TexMat(t, glow);
            texMats[t] = m;
            return m;
        }

        static void MascotPoster(Transform d, int h)
        {
            int i = h % mascot.Length;
            float y = 1.8f;
            MX.Prim(PrimitiveType.Cube, d, new Vector3(0, y, 0.005f), new Vector3(1.0f, 1.3f, 0.02f), MX.Mat(new Color(0.95f, 0.93f, 0.88f), 0.2f));
            Panel(d, new Vector3(0, y + 0.08f, -0.01f), new Vector2(0.9f, 1.0f), TM(mascot[i], 0.25f));
            var tm = MX.Text(d, new Vector3(0, y - 0.52f, -0.012f), KID[h % KID.Length], new Color(0.15f, 0.1f, 0.12f), 0.012f, 64);
            tm.transform.localRotation = Quaternion.identity;
            // torn corner on some
            if (h % 3 == 0) MX.Prim(PrimitiveType.Cube, d, new Vector3(0.42f, y + 0.55f, -0.015f), new Vector3(0.18f, 0.18f, 0.01f), MX.Mat(new Color(0.3f, 0.3f, 0.32f))).transform.localRotation = Quaternion.Euler(0, 0, 45);
        }

        static void SafetyPoster(Transform d, int h)
        {
            float y = 1.7f;
            MX.Prim(PrimitiveType.Cube, d, new Vector3(0, y, 0.005f), new Vector3(0.9f, 1.1f, 0.02f), MX.Mat(new Color(0.98f, 0.82f, 0.15f), 0.3f, 0.1f));
            Panel(d, new Vector3(0, y + 0.12f, -0.01f), new Vector2(0.6f, 0.6f), TM(hazard[1], 0.2f));
            MX.Text(d, new Vector3(0, y - 0.35f, -0.012f), SAFETY[h % SAFETY.Length], new Color(0.08f, 0.08f, 0.08f), 0.011f, 64);
        }

        // "REMEMBER, WORKERS!" staff poster: coloured header, smiling MX, message, management footer
        static void WorkerPoster(Transform d, int h)
        {
            float y = 1.8f;
            int k = (h / 13) % WORKER.Length;
            Color head = WHEAD[(h / 5) % WHEAD.Length];
            var paper = MX.Mat(new Color(0.96f, 0.93f, 0.84f), 0.15f);
            MX.Prim(PrimitiveType.Cube, d, new Vector3(0, y, 0.005f), new Vector3(1.05f, 1.45f, 0.02f), paper);
            MX.Prim(PrimitiveType.Cube, d, new Vector3(0, y + 0.56f, -0.008f), new Vector3(1.0f, 0.26f, 0.01f), MX.Mat(head, 0.3f));
            MX.Text(d, new Vector3(0, y + 0.56f, -0.016f), "REMEMBER, WORKERS!", Color.white, 0.0115f, 64);
            // smiling MX giving the message
            Panel(d, new Vector3(0, y + 0.13f, -0.01f), new Vector2(0.5f, 0.5f), TM(mascot[(h / 3) % KINDS.Length], 0.22f));
            // message
            MX.Text(d, new Vector3(0, y - 0.3f, -0.012f), WORKER[k].Replace("|", "\n"), new Color(0.12f, 0.08f, 0.1f), 0.0105f, 64);
            MX.Prim(PrimitiveType.Cube, d, new Vector3(0, y - 0.53f, -0.008f), new Vector3(0.9f, 0.012f, 0.005f), MX.Mat(head, 0.3f));
            MX.Text(d, new Vector3(0, y - 0.62f, -0.012f), "- LIFE CO. MANAGEMENT -", new Color(0.35f, 0.3f, 0.3f), 0.007f, 64);
            // tape on the corners
            var tape = MX.Mat(new Color(0.92f, 0.9f, 0.75f), 0.5f);
            foreach (var c in new[] { new Vector2(-0.5f, 0.7f), new Vector2(0.5f, 0.7f) })
                MX.Prim(PrimitiveType.Cube, d, new Vector3(c.x, y + c.y, -0.012f), new Vector3(0.16f, 0.05f, 0.004f), tape).transform.localRotation = Quaternion.Euler(0, 0, c.x < 0 ? 35 : -35);
            // some have been scribbled on by someone who knows the truth
            if (h % 5 == 0)
            {
                var v = MX.Text(d, new Vector3(0.05f, y - 0.05f, -0.02f), VANDAL[(h / 7) % VANDAL.Length], new Color(0.6f, 0.02f, 0.03f), 0.02f, 64);
                v.transform.localRotation = Quaternion.Euler(0, 0, -14);
            }
            else if (h % 7 == 0)   // peeling bottom corner
                MX.Prim(PrimitiveType.Cube, d, new Vector3(0.45f, y - 0.66f, -0.012f), new Vector3(0.2f, 0.2f, 0.01f), MX.Mat(new Color(0.3f, 0.3f, 0.32f))).transform.localRotation = Quaternion.Euler(0, 0, 45);
        }

        static void Clock(Transform d, int h)
        {
            if (Decor.WallNative(d, "wall_clock", 2.6f)) return;   // Horror School clock, if linked
            var c = new GameObject("clock").transform;
            c.SetParent(d, false);
            c.localPosition = new Vector3(0, 2.6f, -0.05f);
            MX.Prim(PrimitiveType.Cylinder, c, Vector3.zero, new Vector3(0.6f, 0.04f, 0.6f), MX.Mat(new Color(0.85f, 0.2f, 0.2f), 0.5f)).transform.localRotation = Quaternion.Euler(90, 0, 0);
            MX.Prim(PrimitiveType.Cylinder, c, new Vector3(0, 0, -0.03f), new Vector3(0.5f, 0.02f, 0.5f), MX.Mat(new Color(0.97f, 0.95f, 0.9f), 0.3f, 0.15f)).transform.localRotation = Quaternion.Euler(90, 0, 0);
            var dark = MX.Mat(new Color(0.08f, 0.08f, 0.08f));
            var hand1 = MX.Prim(PrimitiveType.Cube, c, new Vector3(0, 0, -0.06f), new Vector3(0.025f, 0.2f, 0.01f), dark);
            hand1.transform.localRotation = Quaternion.Euler(0, 0, -(h % 12) * 30f);
            hand1.transform.localPosition += hand1.transform.up * 0.09f;
            var hand2 = MX.Prim(PrimitiveType.Cube, c, new Vector3(0, 0, -0.065f), new Vector3(0.018f, 0.14f, 0.01f), dark);
            hand2.transform.localRotation = Quaternion.Euler(0, 0, -((h / 12) % 12) * 30f);
            hand2.transform.localPosition += hand2.transform.up * 0.06f;
            for (int i = 0; i < 12; i++)
            {
                float a = i * Mathf.PI / 6f;
                MX.Prim(PrimitiveType.Cube, c, new Vector3(Mathf.Sin(a) * 0.21f, Mathf.Cos(a) * 0.21f, -0.06f), new Vector3(0.02f, 0.04f, 0.01f), dark).transform.localRotation = Quaternion.Euler(0, 0, -i * 30f);
            }
        }

        static void Portrait(Transform d, int h)
        {
            float y = 1.9f;
            MX.Prim(PrimitiveType.Cube, d, new Vector3(0, y, 0), new Vector3(0.9f, 1.1f, 0.06f), MX.Mat(new Color(0.75f, 0.55f, 0.15f), 0.7f, 0f, 0.9f));
            Panel(d, new Vector3(0, y, -0.035f), new Vector2(0.74f, 0.94f), TM(mascot[(h / 7) % mascot.Length], 0.2f));
            MX.Prim(PrimitiveType.Cube, d, new Vector3(0, y - 0.62f, -0.02f), new Vector3(0.4f, 0.08f, 0.02f), MX.Mat(new Color(0.85f, 0.7f, 0.3f), 0.8f, 0f, 1f));
        }

        static void CrayonDrawings(Transform d, int h)
        {
            for (int i = 0; i < 3; i++)
            {
                var p = Panel(d, new Vector3(-0.55f + i * 0.55f, 1.3f + ((h >> i) % 3) * 0.08f, -0.01f - i * 0.002f), new Vector2(0.45f, 0.36f), TM(crayons[(h + i) % crayons.Length], 0.25f));
                p.transform.localRotation = Quaternion.Euler(0, 0, ((h >> (i + 2)) % 13) - 6);
                MX.Prim(PrimitiveType.Cube, d, p.transform.localPosition + new Vector3(0, 0.17f, -0.003f), new Vector3(0.12f, 0.04f, 0.005f), MX.Mat(new Color(0.9f, 0.88f, 0.7f, 1f), 0.6f));
            }
        }

        static void Bulletin(Transform d, int h)
        {
            if ((h / 11) % 3 != 2 && Decor.WallNative(d, "wall_corkboard", 1.6f)) return;   // Horror School cork board, if linked
            float y = 1.7f;
            MX.Prim(PrimitiveType.Cube, d, new Vector3(0, y, 0), new Vector3(1.5f, 1.0f, 0.05f), MX.Mat(new Color(0.55f, 0.4f, 0.25f), 0.1f));
            MX.Prim(PrimitiveType.Cube, d, new Vector3(0, y, 0.01f), new Vector3(1.6f, 1.1f, 0.04f), MX.Mat(new Color(0.3f, 0.2f, 0.12f), 0.3f));
            Color[] paper = { new Color(0.95f, 0.95f, 0.9f), new Color(1f, 0.95f, 0.5f), new Color(0.7f, 0.9f, 1f), new Color(1f, 0.75f, 0.8f) };
            for (int i = 0; i < 5; i++)
            {
                var p = MX.Prim(PrimitiveType.Cube, d, new Vector3(-0.55f + i * 0.27f, y + (((h >> i) & 3) - 1.5f) * 0.12f, -0.03f), new Vector3(0.24f, 0.3f, 0.005f), MX.Mat(paper[(h + i) % 4], 0.1f, 0.1f));
                p.transform.localRotation = Quaternion.Euler(0, 0, (((h >> (i + 3)) & 7) - 3.5f) * 2f);
                MX.Prim(PrimitiveType.Sphere, d, p.transform.localPosition + new Vector3(0, 0.12f, -0.005f), Vector3.one * 0.035f, MX.Mat(Color.red, 0.6f));
            }
            MX.Text(d, new Vector3(0, y + 0.42f, -0.04f), "NOTICES", new Color(0.95f, 0.9f, 0.8f), 0.012f, 64);
        }

        static readonly string[] REAL_PIPES = { "wall_pipes_a", "wall_pipes_b", "wall_pipes_c", "wall_pipes_d", "wall_cables_a", "wall_cables_b", "wall_cables_c", "wall_cables_d" };
        static void Pipes(Transform d, int h)
        {
            // a real pipe cluster or bundle of power cables, if the RenderCrate pieces are in Resources/Decor
            string pick = REAL_PIPES[(h / 37) % REAL_PIPES.Length];
            bool tall = pick.StartsWith("wall_pipes");
            if (Decor.Wall(d, pick, tall ? MX.WALL_H : 0f, MX.WALL_H - 0.3f)) return;
            Pipes(d);
        }

        static void Pipes(Transform d)
        {
            var pipe = MX.Mat(new Color(0.42f, 0.32f, 0.22f), 0.5f, 0f, 0.8f);
            var red = MX.Mat(new Color(0.75f, 0.12f, 0.1f), 0.5f, 0f, 0.6f);
            foreach (float x in new[] { -0.35f, 0.05f })
                MX.Prim(PrimitiveType.Cylinder, d, new Vector3(x, MX.WALL_H * 0.5f, -0.15f), new Vector3(0.16f, MX.WALL_H * 0.5f, 0.16f), x < 0 ? pipe : red);
            var wheel = MX.Prim(PrimitiveType.Cylinder, d, new Vector3(0.05f, 1.4f, -0.3f), new Vector3(0.35f, 0.02f, 0.35f), red);
            wheel.transform.localRotation = Quaternion.Euler(90, 0, 0);
            MX.Prim(PrimitiveType.Cylinder, d, new Vector3(-0.35f, 1.8f, -0.3f), new Vector3(0.2f, 0.03f, 0.2f), MX.Mat(new Color(0.95f, 0.95f, 0.9f), 0.5f, 0.2f)).transform.localRotation = Quaternion.Euler(90, 0, 0);
        }

        static void Extinguisher(Transform d)
        {
            if (Decor.WallNative(d, "wall_extinguisher", 1.15f)) { Decor.WallNative(d, "wall_alarm", 2.1f); return; }
            var red = MX.Mat(new Color(0.8f, 0.08f, 0.08f), 0.6f);
            MX.Prim(PrimitiveType.Cylinder, d, new Vector3(0, 0.95f, -0.15f), new Vector3(0.22f, 0.32f, 0.22f), red);
            MX.Prim(PrimitiveType.Cylinder, d, new Vector3(0, 1.32f, -0.15f), new Vector3(0.08f, 0.06f, 0.08f), MX.Mat(Color.black));
            MX.Prim(PrimitiveType.Cube, d, new Vector3(0, 1.0f, -0.02f), new Vector3(0.3f, 0.05f, 0.04f), MX.Mat(new Color(0.3f, 0.3f, 0.32f), 0.5f, 0f, 0.8f));
            MX.Prim(PrimitiveType.Cube, d, new Vector3(0, 1.75f, -0.01f), new Vector3(0.35f, 0.35f, 0.01f), red);
            MX.Text(d, new Vector3(0, 1.75f, -0.02f), "FIRE", Color.white, 0.012f, 64);
        }

        static void VentGrate(Transform d)
        {
            var dark = MX.Mat(new Color(0.12f, 0.12f, 0.13f), 0.5f, 0f, 0.8f);
            MX.Prim(PrimitiveType.Cube, d, new Vector3(0, 0.55f, -0.01f), new Vector3(0.9f, 0.6f, 0.03f), MX.Mat(new Color(0.02f, 0.02f, 0.02f)));
            for (int i = 0; i < 6; i++)
                MX.Prim(PrimitiveType.Cube, d, new Vector3(0, 0.32f + i * 0.09f, -0.03f), new Vector3(0.9f, 0.03f, 0.04f), dark);
        }

        // ---------------------------------------------------------------- generated poster art
        static void MakeTextures()
        {
            if (mascot != null && mascot[0] != null) return;
            mascot = new Texture2D[KINDS.Length + 1];
            for (int i = 0; i < KINDS.Length; i++) mascot[i] = MascotTex(MXData.KindColor(KINDS[i]), BAND[i % BAND.Length], i, false);
            mascot[KINDS.Length] = MascotTex(new Color(0.3f, 0.3f, 0.3f), new Color(0.9f, 0.9f, 0.85f), 99, true);   // "HAVE YOU SEEN ME?"
            hazard = new Texture2D[2];
            hazard[0] = new Texture2D(64, 64, TextureFormat.RGBA32, true);
            for (int y = 0; y < 64; y++)
                for (int x = 0; x < 64; x++)
                    hazard[0].SetPixel(x, y, ((x + y) / 16) % 2 == 0 ? new Color(0.95f, 0.75f, 0.1f) : new Color(0.08f, 0.08f, 0.08f));
            hazard[0].wrapMode = TextureWrapMode.Repeat;
            hazard[0].Apply();
            hazard[1] = new Texture2D(64, 64, TextureFormat.RGBA32, true);
            for (int y = 0; y < 64; y++)
                for (int x = 0; x < 64; x++)
                {
                    float half = (y - 4) * 0.55f;
                    bool tri = y > 4 && y < 58 && Mathf.Abs(x - 31.5f) < half;
                    bool edge = tri && Mathf.Abs(x - 31.5f) > half - 5f || (tri && y < 9);
                    bool bang = Mathf.Abs(x - 31.5f) < 3f && ((y > 22 && y < 46) || (y > 12 && y < 18));
                    hazard[1].SetPixel(x, y, tri ? (edge || bang ? Color.black : new Color(1f, 0.85f, 0.15f)) : new Color(0.98f, 0.82f, 0.15f));
                }
            hazard[1].Apply();
            crayons = new Texture2D[4];
            for (int k = 0; k < 4; k++)
            {
                var t = new Texture2D(64, 52, TextureFormat.RGBA32, true);
                for (int y = 0; y < 52; y++) for (int x = 0; x < 64; x++) t.SetPixel(x, y, new Color(0.98f, 0.97f, 0.93f));
                Color[] cr = { new Color(0.9f, 0.2f, 0.2f), new Color(0.2f, 0.4f, 0.95f), new Color(0.2f, 0.75f, 0.3f), new Color(0.6f, 0.3f, 0.8f), new Color(1f, 0.6f, 0.1f) };
                // a crayon house / sun / stick figure / MX face
                for (int s = 0; s < 4; s++)
                {
                    Color c = cr[(k + s) % cr.Length];
                    int cx = 10 + Random.Range(0, 44), cy = 8 + Random.Range(0, 34), r = 5 + Random.Range(0, 7);
                    for (int a = 0; a < 80; a++)
                    {
                        float an = a / 80f * Mathf.PI * 2f;
                        int px = cx + Mathf.RoundToInt(Mathf.Cos(an) * r + Random.Range(-1, 2)), py = cy + Mathf.RoundToInt(Mathf.Sin(an) * r);
                        if (px >= 0 && py >= 0 && px < 64 && py < 52) { t.SetPixel(px, py, c); if (px + 1 < 64) t.SetPixel(px + 1, py, c); }
                    }
                }
                t.Apply();
                crayons[k] = t;
            }
        }

        static Texture2D MascotTex(Color face, Color bg, int seed, bool missing)
        {
            int W = 96, H = 108;
            var t = new Texture2D(W, H, TextureFormat.RGBA32, true);
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    // background with sunburst rays
                    float a = Mathf.Atan2(y - H * 0.55f, x - W * 0.5f);
                    bool ray = !missing && Mathf.Repeat(a * 6f / Mathf.PI, 2f) < 1f;
                    Color c = missing ? bg : (ray ? bg : Color.Lerp(bg, Color.white, 0.35f));
                    if (x < 4 || y < 4 || x >= W - 4 || y >= H - 4) c = missing ? new Color(0.2f, 0.2f, 0.2f) : Color.white;
                    // head
                    float dx = (x - W * 0.5f) / 30f, dy = (y - H * 0.55f) / 28f;
                    if (dx * dx + dy * dy < 1f) c = face;
                    // ears
                    float ex1 = (x - W * 0.27f) / 9f, ey = (y - H * 0.8f) / 9f, ex2 = (x - W * 0.73f) / 9f;
                    if (ex1 * ex1 + ey * ey < 1f || ex2 * ex2 + ey * ey < 1f) c = face * 0.85f;
                    // eyes
                    foreach (float exx in new[] { 0.4f, 0.6f })
                    {
                        float ddx = (x - W * exx) / 6f, ddy = (y - H * 0.6f) / 7f;
                        if (ddx * ddx + ddy * ddy < 1f) c = Color.white;
                        float pdx = (x - W * exx) / 2.6f, pdy = (y - H * 0.59f) / 3f;
                        if (pdx * pdx + pdy * pdy < 1f) c = Color.black;
                    }
                    // big smile
                    float sx = (x - W * 0.5f) / 15f, sy = (y - H * 0.47f) / 8f;
                    if (sy < 0f && sx * sx + sy * sy < 1f && sx * sx + sy * sy > 0.45f) c = new Color(0.12f, 0.04f, 0.05f);
                    t.SetPixel(x, y, c);
                }
            if (missing)
                for (int y = 8; y < 22; y++) for (int x = 10; x < W - 10; x++) t.SetPixel(x, y, new Color(0.15f, 0.15f, 0.15f));
            t.Apply();
            return t;
        }
    }
}
