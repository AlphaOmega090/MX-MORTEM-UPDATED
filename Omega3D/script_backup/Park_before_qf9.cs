// MX Mortem - the park layer (World & Concept Brief, sections 15-16): Life Co. ran the factory as an attraction.
// Gift shop storefront, tickets & wristbands at the gate, park map boards, three photo-ops, queue lines for the
// Theater and the MX Express, a painted parade route down the Plaza, restrooms. All decoration: nothing here has a
// collider or blocks a tile, so no route, puzzle or MX path changes.
using System.Collections.Generic;
using UnityEngine;

namespace MXMortem
{
    public static class Park
    {
        static Material gold, black, white, rope, purple, teal, bulb;
        static GameObject Box(Transform p, Vector3 pos, Vector3 size, Material m) { return MX.Prim(PrimitiveType.Cube, p, pos, size, m); }
        static GameObject Cyl(Transform p, Vector3 pos, Vector3 size, Material m) { return MX.Prim(PrimitiveType.Cylinder, p, pos, size, m); }
        static GameObject Ball(Transform p, Vector3 pos, Vector3 size, Material m) { return MX.Prim(PrimitiveType.Sphere, p, pos, size, m); }
        static Material C(float r, float g, float b, float s = 0.35f, float e = 0f) { return MX.Mat(new Color(r, g, b), s, e); }
        static Vector3 T(float x, float y, float h = 0f) { return MX.W(new Vector2(x, y), h); }
        // a frame on a wall: origin on the wall face, +Z out into the room
        static Transform OnWall(Transform root, string name, Vector3 pos, Vector3 outward)
        {
            var t = new GameObject(name).transform; t.SetParent(root, false); t.position = pos; t.rotation = Quaternion.LookRotation(outward); return t;
        }
        static void Label(Transform t, Vector3 p, string s, Color c, float size, int font = 96)
        {
            MX.Text(t, p, s, c, size, font).transform.localRotation = Quaternion.Euler(0, 180f, 0);   // readable from +Z
        }

        public static void Build(Level lv)
        {
            gold = MX.Mat(new Color(0.95f, 0.72f, 0.25f), 0.75f, 0.12f, 0.75f);
            black = C(0.05f, 0.05f, 0.06f, 0.4f); white = C(0.92f, 0.92f, 0.9f);
            rope = C(0.6f, 0.04f, 0.08f, 0.3f); purple = C(0.38f, 0.08f, 0.52f); teal = C(0.05f, 0.5f, 0.55f, 0.45f);
            bulb = MX.Mat(new Color(1f, 0.86f, 0.55f), 0.5f, 3.2f);
            var root = new GameObject("Park").transform; root.SetParent(lv.transform, false);
            GiftShop(root);
            Tickets(root);
            MapBoard(lv, root, T(31f, 32.5f) + new Vector3(0, 0, 0.05f), Vector3.forward, new Vector2Int(31, 31));   // MX Center, south wall
            MapBoard(lv, root, T(84f, 25f) + new Vector3(-0.95f, 0, 0), Vector3.right, new Vector2Int(85, 25));        // Plaza, west wall
            PhotoCutout(root);
            Throne(root);
            PlushPit(root);
            Queue(root, new Vector2(65.5f, 32.2f), 5, 1, "THEATER  -  LINE STARTS HERE");
            Queue(root, new Vector2(72.5f, 60.5f), 6, 2, "MX EXPRESS  -  QUEUE HERE");
            Parade(root);
            Restrooms(root);
            StaticBatchingUtility.Combine(root.gameObject);
        }

        // ---------------- the gift shop: a storefront over the plush shelves along Production's south side
        static void GiftShop(Transform root)
        {
            var g = new GameObject("gift_shop").transform; g.SetParent(root, false);
            float y = 31.6f, x0 = 32f, x1 = 49f, xc = (x0 + x1) * 0.5f;
            Vector3 c = T(xc, y);
            Material[] stripe = { C(0.85f, 0.2f, 0.45f), white };
            int n = 18;
            for (int i = 0; i < n; i++)   // striped awning, tilted out over the shelves
            {
                float x = Mathf.Lerp(x0 - 0.5f, x1 + 0.5f, (i + 0.5f) / n);
                var a = Box(g, T(x, y, 3.6f), new Vector3((x1 - x0 + 1f) * MX.S / n, 0.06f, 1.6f), stripe[i % 2]);
                a.transform.rotation = Quaternion.Euler(-18f, 0, 0);
            }
            var sg = new GameObject("gift_sign").transform; sg.SetParent(g, false); sg.position = T(xc, y, 4.6f); sg.rotation = Quaternion.Euler(0, 180f, 0);   // readable from the north, the MX Center side
            Box(sg, Vector3.zero, new Vector3(12f, 1.3f, 0.15f), purple);
            Box(sg, new Vector3(0, 0, 0.04f), new Vector3(12.3f, 1.5f, 0.1f), gold);
            MX.Text(sg, new Vector3(0, 0.05f, -0.1f), "LIFE CO.  GIFT  SHOP", new Color(1f, 0.86f, 0.4f), 0.11f, 128);
            var bl = new List<Vector3>();
            for (int i = 0; i <= 26; i++) { float x = Mathf.Lerp(-6f, 6f, i / 26f); bl.Add(new Vector3(x, 0.7f, -0.1f)); bl.Add(new Vector3(x, -0.7f, -0.1f)); }
            GrandUp.ChaseBulbs(sg, bl, 0.13f);
            for (int i = 0; i < 6; i++)
            {
                var l = new GameObject("shop_light").AddComponent<Light>(); l.transform.SetParent(g, false); l.transform.position = T(Mathf.Lerp(x0 + 1, x1 - 1, i / 5f), y - 0.6f, 3.2f);
                l.type = LightType.Point; l.range = 5f; l.intensity = 1.3f; l.color = new Color(1f, 0.85f, 0.65f); l.shadows = LightShadows.None;
            }
        }

        // ---------------- tickets & wristbands over the booth at the gate
        static void Tickets(Transform root)
        {
            var t = OnWall(root, "tickets", T(33.5f, 58.5f) + new Vector3(0, 3.1f, 0.05f), Vector3.forward);   // south wall of the Entrance, facing in
            Box(t, Vector3.zero, new Vector3(4.6f, 1.2f, 0.1f), teal);
            Box(t, new Vector3(0, 0, -0.04f), new Vector3(4.8f, 1.4f, 0.08f), gold);
            Label(t, new Vector3(0, 0.2f, 0.08f), "TICKETS  &  WRISTBANDS", new Color(1f, 0.92f, 0.6f), 0.045f);
            Label(t, new Vector3(0, -0.28f, 0.08f), "ADULT $12  -  CHILD $8  -  MX FAN CLUB FREE", new Color(0.8f, 0.95f, 1f), 0.022f);
            // a rack of wristbands
            Material[] wb = { C(1f, 0.3f, 0.5f, 0.4f, 0.4f), C(0.3f, 0.8f, 1f, 0.4f, 0.4f), C(1f, 0.85f, 0.2f, 0.4f, 0.4f), C(0.5f, 1f, 0.4f, 0.4f, 0.4f) };
            Box(t, new Vector3(0, -1.1f, 0.15f), new Vector3(2.4f, 0.05f, 0.05f), gold);
            for (int i = 0; i < 12; i++)
            {
                var r = Cyl(t, new Vector3(-1.1f + i * 0.2f, -1.28f, 0.15f), new Vector3(0.16f, 0.02f, 0.16f), wb[i % 4]);
                r.transform.localRotation = Quaternion.Euler(90, 0, 0);
            }
        }

        // ---------------- park map board: the real facility map, lit, with a YOU ARE HERE pin
        static void MapBoard(Level lv, Transform root, Vector3 pos, Vector3 outward, Vector2Int here)
        {
            var t = OnWall(root, "park_map", pos + Vector3.up * 2.4f, outward);
            float w = 4.6f, h = w * lv.H / (float)lv.W;
            Box(t, new Vector3(0, 0, 0.02f), new Vector3(w + 0.5f, h + 1.1f, 0.08f), purple);
            Box(t, new Vector3(0, 0, 0.0f), new Vector3(w + 0.7f, h + 1.3f, 0.06f), gold);
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad); Object.DestroyImmediate(q.GetComponent<Collider>());
            q.transform.SetParent(t, false); q.transform.localPosition = new Vector3(0, -0.2f, 0.07f); q.transform.localScale = new Vector3(w, h, 1f);
            q.transform.localRotation = Quaternion.Euler(0, 180f, 0);
            var sh = Shader.Find("Universal Render Pipeline/Unlit");
            var m = new Material(sh != null ? sh : Shader.Find("Unlit/Texture"));
            if (lv.mapTex != null) { m.SetTexture("_BaseMap", lv.mapTex); m.mainTexture = lv.mapTex; }
            q.GetComponent<Renderer>().sharedMaterial = m;
            Label(t, new Vector3(0, h * 0.5f + 0.25f, 0.08f), "LIFE CO.  PARK  MAP", new Color(1f, 0.88f, 0.45f), 0.05f);
            // the pin, on the map where the board stands (the quad is mirrored by its 180 turn, so x flips)
            float u = (here.x + 0.5f) / lv.W, v = (here.y + 0.5f) / lv.H;
            Ball(t, new Vector3((u - 0.5f) * w * -1f, -0.2f + (0.5f - v) * h, 0.12f), Vector3.one * 0.16f, C(1f, 0.15f, 0.15f, 0.4f, 2.5f));
            Label(t, new Vector3(0, -h * 0.5f - 0.45f, 0.08f), "YOU ARE HERE", new Color(1f, 0.35f, 0.3f), 0.03f);
        }

        // ---------------- photo-op 1: a face-in-the-hole board in the Entrance
        static void PhotoCutout(Transform root)
        {
            var t = OnWall(root, "photo_cutout", T(45.5f, 58.5f) + new Vector3(0, 0, 0.05f), Vector3.forward);
            Box(t, new Vector3(0, 1.5f, 0.06f), new Vector3(3.4f, 2.6f, 0.08f), C(0.95f, 0.8f, 0.35f));
            // painted bodies: Omega 090 (purple, TV head) and Omega 030 (teal), holes where their faces go
            Box(t, new Vector3(-0.8f, 1.15f, 0.11f), new Vector3(1.0f, 1.4f, 0.02f), purple);
            Box(t, new Vector3(0.8f, 1.15f, 0.11f), new Vector3(1.0f, 1.4f, 0.02f), teal);
            Box(t, new Vector3(-0.8f, 2.25f, 0.11f), new Vector3(0.9f, 0.7f, 0.02f), C(0.15f, 0.12f, 0.2f));
            Box(t, new Vector3(0.8f, 2.25f, 0.11f), new Vector3(0.8f, 0.7f, 0.02f), C(0.1f, 0.25f, 0.28f));
            foreach (float x in new[] { -0.8f, 0.8f }) Cyl(t, new Vector3(x, 2.25f, 0.13f), new Vector3(0.42f, 0.01f, 0.42f), black).transform.localRotation = Quaternion.Euler(90, 0, 0);
            Label(t, new Vector3(0, 3.05f, 0.12f), "SMILE WITH THE OMEGAS!", new Color(0.35f, 0.08f, 0.45f), 0.032f);
            Label(t, new Vector3(0, 0.3f, 0.12f), "PHOTO OP", new Color(0.35f, 0.08f, 0.45f), 0.03f);
        }

        // ---------------- photo-op 2: the throne, Plaza east wall
        static void Throne(Transform root)
        {
            var t = OnWall(root, "photo_throne", T(107f, 25f) + new Vector3(0.95f, 0, 0), Vector3.left);
            var vel = C(0.55f, 0.03f, 0.08f, 0.25f);
            Box(t, new Vector3(0, 0.15f, 1.3f), new Vector3(3.2f, 0.3f, 2.4f), purple);
            Box(t, new Vector3(0, 0.75f, 1.2f), new Vector3(1.4f, 0.6f, 1.0f), gold);
            Box(t, new Vector3(0, 1.1f, 1.25f), new Vector3(1.2f, 0.15f, 0.9f), vel);
            Box(t, new Vector3(0, 2.2f, 0.75f), new Vector3(1.4f, 2.4f, 0.2f), gold);
            Box(t, new Vector3(0, 2.1f, 0.87f), new Vector3(1.1f, 1.9f, 0.05f), vel);
            foreach (float x in new[] { -0.75f, 0.75f }) { Box(t, new Vector3(x, 1.4f, 1.25f), new Vector3(0.18f, 0.6f, 0.9f), gold); Ball(t, new Vector3(x, 1.75f, 1.65f), Vector3.one * 0.25f, gold); }
            for (int i = 0; i < 5; i++) Box(t, new Vector3(-0.5f + i * 0.25f, 3.55f + (i % 2) * 0.15f, 0.75f), new Vector3(0.15f, 0.45f, 0.15f), gold);   // crown
            Label(t, new Vector3(0, 4.3f, 0.3f), "SIT WITH OMEGA  -  PHOTO OP", new Color(1f, 0.86f, 0.4f), 0.035f);
            var l = new GameObject("throne_light").AddComponent<Light>(); l.transform.SetParent(t, false); l.transform.localPosition = new Vector3(0, 4f, 3f);
            l.type = LightType.Point; l.range = 7f; l.intensity = 2f; l.color = new Color(1f, 0.85f, 0.6f); l.shadows = LightShadows.None;
        }

        // ---------------- photo-op 3: a plush pit you can stand in, Plaza north wall
        static void PlushPit(Transform root)
        {
            var t = OnWall(root, "photo_plushpit", T(106f, 24f) + new Vector3(0, 0, 0.95f), Vector3.back);
            Cyl(t, new Vector3(0, 0.25f, 1.6f), new Vector3(3.4f, 0.25f, 3.4f), C(0.35f, 0.55f, 0.9f));
            Material[] pl = { C(1f, 0.5f, 0.7f, 0.1f), C(0.5f, 0.85f, 1f, 0.1f), C(1f, 0.9f, 0.4f, 0.1f), C(0.6f, 1f, 0.5f, 0.1f), C(0.8f, 0.5f, 1f, 0.1f) };
            var rnd = new System.Random(77);
            for (int i = 0; i < 46; i++)
            {
                float a = (float)rnd.NextDouble() * Mathf.PI * 2f, r = Mathf.Sqrt((float)rnd.NextDouble()) * 1.5f;
                float sz = 0.35f + (float)rnd.NextDouble() * 0.3f;
                Ball(t, new Vector3(Mathf.Cos(a) * r, 0.5f + (float)rnd.NextDouble() * 0.3f, 1.6f + Mathf.Sin(a) * r), new Vector3(sz, sz * 0.85f, sz), pl[i % pl.Length]);
            }
            Box(t, new Vector3(0, 2.8f, 0.08f), new Vector3(3.2f, 0.9f, 0.08f), C(0.35f, 0.55f, 0.9f));
            Label(t, new Vector3(0, 2.8f, 0.14f), "JUMP IN!  PLUSH PIT PHOTO OP", Color.white, 0.03f);
        }

        // ---------------- queue lines: stanchions and rope in switchbacks (decoration - you can walk through them)
        static void Queue(Transform root, Vector2 at, int len, int rows, string sign)
        {
            var t = new GameObject("queue").transform; t.SetParent(root, false);
            for (int r = 0; r <= rows; r++)
            {
                Vector3 a = T(at.x, at.y + r * 0.8f), b = T(at.x + len, at.y + r * 0.8f);
                bool leftGap = r % 2 == 1;
                for (int i = 0; i <= len; i++)
                {
                    Vector3 p = Vector3.Lerp(a, b, i / (float)len);
                    Cyl(t, p + Vector3.up * 0.5f, new Vector3(0.09f, 0.5f, 0.09f), gold);
                    Ball(t, p + Vector3.up * 1.02f, Vector3.one * 0.13f, gold);
                    if (i == len) break;
                    if ((leftGap && i == 0) || (!leftGap && i == len - 1 && r > 0 && r < rows)) continue;   // the turn of the switchback
                    Vector3 q = Vector3.Lerp(a, b, (i + 1f) / len);
                    for (int k = 1; k < 6; k++)
                    {
                        float f = k / 6f;
                        Ball(t, Vector3.Lerp(p, q, f) + Vector3.up * (0.9f - Mathf.Sin(f * Mathf.PI) * 0.15f), Vector3.one * 0.08f, rope);
                    }
                }
            }
            var s = new GameObject("queue_sign").transform; s.SetParent(t, false); s.position = T(at.x, at.y - 0.4f, 1.6f);
            Cyl(s, new Vector3(0, -0.8f, 0), new Vector3(0.06f, 0.8f, 0.06f), gold);
            Box(s, new Vector3(0, 0.15f, 0), new Vector3(2.4f, 0.5f, 0.06f), purple);
            MX.Text(s, new Vector3(0, 0.15f, -0.04f), sign, new Color(1f, 0.88f, 0.5f), 0.018f, 96);
            var s2 = MX.Text(s, new Vector3(0, 0.15f, 0.04f), sign, new Color(1f, 0.88f, 0.5f), 0.018f, 96); s2.transform.localRotation = Quaternion.Euler(0, 180f, 0);
        }

        // ---------------- the parade route: a 6 m painted path down the Plaza's main axis
        static void Parade(Transform root)
        {
            var t = new GameObject("parade_route").transform; t.SetParent(root, false);
            float x = 95.5f, y0 = 24f, y1 = 37f;
            var paint = C(0.55f, 0.12f, 0.55f, 0.2f); var yel = C(1f, 0.82f, 0.2f, 0.3f, 0.3f);
            Box(t, T(x, (y0 + y1) * 0.5f, 0.012f), new Vector3(6f, 0.01f, (y1 - y0 + 1) * MX.S), paint);
            for (float y = y0; y <= y1; y += 0.75f)
                foreach (float dx in new[] { -1.45f, 1.45f })
                    Box(t, T(x + dx, y, 0.018f), new Vector3(0.18f, 0.01f, 0.8f), yel);
            for (float y = y0 + 1.5f; y < y1; y += 4f)
            {
                var tx = MX.Text(t, T(x, y, 0.03f), "PARADE ROUTE", new Color(1f, 0.85f, 0.3f), 0.04f, 96);
                tx.transform.rotation = Quaternion.Euler(90, 0, 0);
            }
        }

        // ---------------- restrooms next to the gate
        static void Restrooms(Transform root)
        {
            var t = OnWall(root, "restrooms", T(45.5f, 52f) + new Vector3(0, 0, 0.95f), Vector3.back);   // north wall of the Entrance
            foreach (var d in new[] { new { x = -0.9f, s = "MX BOYS", c = new Color(0.3f, 0.55f, 0.95f) }, new { x = 0.9f, s = "MX GIRLS", c = new Color(0.95f, 0.4f, 0.65f) } })
            {
                Box(t, new Vector3(d.x, 1.1f, 0.04f), new Vector3(1.1f, 2.2f, 0.06f), C(0.35f, 0.3f, 0.28f));
                Box(t, new Vector3(d.x, 1.1f, 0.06f), new Vector3(0.9f, 2.0f, 0.04f), MX.Mat(d.c * 0.6f, 0.4f));
                Ball(t, new Vector3(d.x + 0.3f, 1.05f, 0.1f), Vector3.one * 0.08f, gold);
                Label(t, new Vector3(d.x, 2.45f, 0.1f), d.s, d.c, 0.02f);
            }
            Label(t, new Vector3(0, 2.85f, 0.1f), "RESTROOMS", Color.white, 0.03f);
        }
    }
}
