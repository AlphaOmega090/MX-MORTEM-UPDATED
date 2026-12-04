// MX Mortem - one stage per MX (World & Concept Brief, section 18). Every room is built around a character's
// stage; the machinery is only the set behind it. Common kit: a low deck, a backdrop, a lit plinth with the MX
// figure (hidden while that MX is out roaming - Level.stageModels), a floor medallion, a rope line, a marquee
// sign with chasing bulbs and a spotlight. Each MX then gets its own set dressing.
using System.Collections.Generic;
using UnityEngine;

namespace MXMortem
{
    public static class Stages
    {
        // kind, title, tile rect (x, y, width along the wall, depth), the side the back wall is on, height of the floor
        struct Spec { public string kind, title; public int x, y, w, d; public char side; public float floor; public Color col; }

        static readonly Spec[] SPECS = {
            new Spec { kind = "teacher",  title = "CLASS IS IN SESSION",   x = 64,  y = 19, w = 4, d = 2, side = 'S', col = new Color(0.25f, 0.6f, 0.3f) },
            new Spec { kind = "exceller", title = "THE GREENHOUSE GALA",   x = 24,  y = 4,  w = 4, d = 2, side = 'W', col = new Color(0.85f, 0.35f, 0.6f) },
            new Spec { kind = "snicker",  title = "STORAGE SHENANIGANS",   x = 4,   y = 30, w = 4, d = 2, side = 'N', col = new Color(0.95f, 0.65f, 0.15f) },
            new Spec { kind = "hush",     title = "HUSH'S QUIET CORNER",   x = 3,   y = 34, w = 3, d = 2, side = 'S', col = new Color(0.35f, 0.3f, 0.6f) },
            new Spec { kind = "pup",      title = "PUPPY PLAYTIME",        x = 68,  y = 36, w = 4, d = 2, side = 'N', col = new Color(0.3f, 0.6f, 0.95f) },
            new Spec { kind = "vellum",   title = "VELLUM'S STORYTIME",    x = 90,  y = 18, w = 4, d = 2, side = 'S', col = new Color(0.75f, 0.12f, 0.1f) },
            new Spec { kind = "echo",     title = "THE ECHO CHAMBER",      x = 140, y = 8,  w = 4, d = 2, side = 'W', col = new Color(0.2f, 0.75f, 0.75f) },
            new Spec { kind = "sudden",   title = "SUDDEN'S SURPRISE",     x = 65,  y = 62, w = 3, d = 2, side = 'N', col = new Color(0.9f, 0.2f, 0.25f) },
            new Spec { kind = "tick",     title = "TICK'S THEATRE",        x = 72,  y = 36, w = 4, d = 2, side = 'N', floor = 5.6f, col = new Color(0.55f, 0.05f, 0.1f) },
        };

        static Material gold, rope, black, white, wood, bulb;
        static GameObject Box(Transform p, Vector3 pos, Vector3 size, Material m) { return MX.Prim(PrimitiveType.Cube, p, pos, size, m); }
        static GameObject Cyl(Transform p, Vector3 pos, Vector3 size, Material m) { return MX.Prim(PrimitiveType.Cylinder, p, pos, size, m); }
        static GameObject Ball(Transform p, Vector3 pos, Vector3 size, Material m) { return MX.Prim(PrimitiveType.Sphere, p, pos, size, m); }
        static Material C(float r, float g, float b, float s = 0.35f, float e = 0f) { return MX.Mat(new Color(r, g, b), s, e); }

        public static void Build(Level lv)
        {
            lv.stageModels.Clear();
            gold = MX.Mat(new Color(0.95f, 0.72f, 0.25f), 0.75f, 0.12f, 0.75f);
            rope = C(0.6f, 0.04f, 0.08f, 0.3f);
            black = C(0.05f, 0.05f, 0.06f, 0.4f);
            white = C(0.92f, 0.92f, 0.9f, 0.4f);
            wood = C(0.45f, 0.27f, 0.13f, 0.5f);
            bulb = MX.Mat(new Color(1f, 0.86f, 0.55f), 0.5f, 3.2f);
            var root = new GameObject("Stages").transform; root.SetParent(lv.transform, false);
            foreach (var s in SPECS)
            {
                var st = Kit(lv, root, s);
                switch (s.kind)
                {
                    case "teacher": Teacher(st, s); break;
                    case "exceller": Exceller(st, s); break;
                    case "snicker": Snickee(st, s); break;
                    case "hush": Hush(st, s); break;
                    case "pup": Pup(st, s); break;
                    case "vellum": Vellum(st, s); break;
                    case "echo": Echo(st, s); break;
                    case "sudden": Sudden(st, s); break;
                    case "tick": Tick(st, s); break;
                }
            }
            OmegaMain(lv, root);
            KabobLive(lv, root);
            AagarHall(lv, root);
            XMarks(lv, root);
        }

        // ---------------------------------------------------------------- the common kit
        // returns the stage frame: origin at the deck centre, +Z toward the guests, X along the wall
        static Transform Kit(Level lv, Transform root, Spec s)
        {
            Vector3 face = s.side == 'N' ? Vector3.back : s.side == 'S' ? Vector3.forward : s.side == 'W' ? Vector3.right : Vector3.left;
            bool alongX = s.side == 'N' || s.side == 'S';
            int tw = alongX ? s.w : s.d, td = alongX ? s.d : s.w;
            Vector3 c = MX.W(new Vector2(s.x + (tw - 1) * 0.5f, s.y + (td - 1) * 0.5f), s.floor);
            var st = new GameObject("stage_" + s.kind).transform; st.SetParent(root, false);
            st.position = c; st.rotation = Quaternion.LookRotation(face);
            float W = s.w * MX.S, D = s.d * MX.S;
            var col = MX.Mat(s.col, 0.35f); var colDk = MX.Mat(s.col * 0.45f, 0.3f);
            // deck (0.3 m: you can step onto it) with a gold nosing
            Box(st, new Vector3(0, 0.15f, 0), new Vector3(W - 0.1f, 0.3f, D - 0.1f), colDk).AddComponent<BoxCollider>();
            Box(st, new Vector3(0, 0.29f, D * 0.5f - 0.08f), new Vector3(W - 0.1f, 0.04f, 0.12f), gold);
            // backdrop flat against the wall, framed in gold
            float bh = 4.4f;
            Box(st, new Vector3(0, bh * 0.5f + 0.3f, -D * 0.5f + 0.06f), new Vector3(W - 0.2f, bh, 0.08f), col);
            Box(st, new Vector3(0, bh + 0.35f, -D * 0.5f + 0.08f), new Vector3(W, 0.12f, 0.12f), gold);
            foreach (float sx in new[] { -W * 0.5f + 0.1f, W * 0.5f - 0.1f }) Box(st, new Vector3(sx, bh * 0.5f + 0.3f, -D * 0.5f + 0.08f), new Vector3(0.12f, bh, 0.12f), gold);
            // marquee over it with chasing bulbs
            var mq = new GameObject("marquee").transform; mq.SetParent(st, false); mq.localPosition = new Vector3(0, bh + 1.05f, -D * 0.5f + 0.15f);
            float mw = Mathf.Min(W + 0.6f, 8.5f);
            Box(mq, Vector3.zero, new Vector3(mw, 1.1f, 0.12f), black);
            Box(mq, new Vector3(0, 0, -0.03f), new Vector3(mw + 0.2f, 1.3f, 0.06f), gold);
            MX.Text(mq, new Vector3(0, 0, 0.08f), s.title, new Color(1f, 0.85f, 0.4f), Mathf.Min(0.07f, mw / (s.title.Length * 0.62f) * 0.1f), 96).transform.localRotation = Quaternion.Euler(0, 180f, 0);
            var bl = new List<Vector3>();
            int nb = Mathf.RoundToInt(mw / 0.45f);
            for (int i = 0; i <= nb; i++) { float x = Mathf.Lerp(-mw * 0.5f, mw * 0.5f, i / (float)nb); bl.Add(new Vector3(x, 0.6f, 0.08f)); bl.Add(new Vector3(x, -0.6f, 0.08f)); }
            GrandUp.ChaseBulbs(mq, bl, 0.12f);
            // the lit plinth with the MX on it
            var pl = new GameObject("plinth").transform; pl.SetParent(st, false); pl.localPosition = new Vector3(0, 0.3f, -D * 0.5f + 1.1f);
            Cyl(pl, new Vector3(0, 0.25f, 0), new Vector3(1.5f, 0.25f, 1.5f), black);
            Cyl(pl, new Vector3(0, 0.51f, 0), new Vector3(1.56f, 0.02f, 1.56f), MX.Mat(s.col, 0.4f, 2.4f));
            var fig = new GameObject("figure_" + s.kind).transform; fig.SetParent(pl, false); fig.localPosition = new Vector3(0, 0.52f, 0);
            fig.localRotation = Quaternion.identity;
            float fh = Mathf.Min(Grand.ExhibitHeight(s.kind) * 0.85f, bh - 0.9f);
            if (!Grand.FinalExhibit(fig, s.kind, fh)) MXModel.Build(s.kind, fig, 0.75f, null);
            lv.stageModels[s.kind] = fig.gameObject;
            // floor medallion in front and a rope line along the front edge
            var med = Cyl(st, new Vector3(0, -s.floor + s.floor + 0.012f, D * 0.5f + 1.3f), new Vector3(2.4f, 0.01f, 2.4f), col);
            Cyl(st, new Vector3(0, 0.016f, D * 0.5f + 1.3f), new Vector3(1.7f, 0.01f, 1.7f), gold);
            float rz = D * 0.5f + 0.45f;
            for (int i = 0; i <= 4; i++)
            {
                float x = Mathf.Lerp(-W * 0.5f, W * 0.5f, i / 4f);
                Cyl(st, new Vector3(x, 0.5f, rz), new Vector3(0.09f, 0.5f, 0.09f), gold);
                Ball(st, new Vector3(x, 1.02f, rz), Vector3.one * 0.14f, gold);
                if (i < 4)
                {
                    float x1 = Mathf.Lerp(-W * 0.5f, W * 0.5f, (i + 1) / 4f);
                    for (int k = 1; k < 6; k++)
                    {
                        float f = k / 6f, sag = Mathf.Sin(f * Mathf.PI) * 0.18f;
                        Ball(st, new Vector3(Mathf.Lerp(x, x1, f), 0.9f - sag, rz), new Vector3(0.09f, 0.09f, 0.09f), rope);
                    }
                }
            }
            // a spotlight on the figure from in front and above
            var lt = new GameObject("stage_spot").AddComponent<Light>(); lt.transform.SetParent(st, false);
            lt.transform.localPosition = new Vector3(0, 4.6f, D * 0.5f + 2.5f);
            lt.transform.LookAt(pl.position + Vector3.up * 1.6f);
            lt.type = LightType.Spot; lt.spotAngle = 42f; lt.range = 12f; lt.intensity = 7f; lt.color = new Color(1f, 0.9f, 0.75f); lt.shadows = LightShadows.None;
            Cyl(st, new Vector3(0, 4.75f, D * 0.5f + 2.6f), new Vector3(0.3f, 0.2f, 0.3f), black);
            return st;
        }

        // ---------------------------------------------------------------- per-MX sets (local to the stage frame)
        static void Teacher(Transform st, Spec s)
        {
            float D = s.d * MX.S;
            var board = Box(st, new Vector3(0, 2.6f, -D * 0.5f + 0.13f), new Vector3(3.8f, 1.8f, 0.05f), C(0.08f, 0.2f, 0.12f, 0.2f));
            MX.Text(st, new Vector3(0, 2.9f, -D * 0.5f + 0.17f), "EYES ON THE BOARD", new Color(0.92f, 0.95f, 0.9f), 0.03f, 96).transform.localRotation = Quaternion.Euler(0, 180f, 0);
            MX.Text(st, new Vector3(0, 2.3f, -D * 0.5f + 0.17f), "1 + 1 = YOU", new Color(0.92f, 0.95f, 0.9f), 0.025f, 96).transform.localRotation = Quaternion.Euler(0, 180f, 0);
            // the school bell on a bracket, a stool, and little desks facing her
            Box(st, new Vector3(2.4f, 3.6f, -D * 0.5f + 0.25f), new Vector3(0.1f, 0.1f, 0.4f), black);
            Ball(st, new Vector3(2.4f, 3.45f, -D * 0.5f + 0.45f), new Vector3(0.45f, 0.35f, 0.45f), gold);
            Cyl(st, new Vector3(-1.9f, 0.7f, 0.2f), new Vector3(0.45f, 0.04f, 0.45f), wood);
            foreach (float sx in new[] { -0.15f, 0.15f }) Cyl(st, new Vector3(-1.9f + sx, 0.5f, 0.2f), new Vector3(0.05f, 0.2f, 0.05f), wood);
            for (int i = 0; i < 3; i++)
            {
                float x = -2.2f + i * 2.2f, z = D * 0.5f + 2.6f;
                Box(st, new Vector3(x, 0.55f, z), new Vector3(0.9f, 0.06f, 0.6f), wood);
                Box(st, new Vector3(x, 0.27f, z), new Vector3(0.08f, 0.54f, 0.5f), black);
                Box(st, new Vector3(x, 0.35f, z + 0.55f), new Vector3(0.5f, 0.05f, 0.45f), wood);
            }
        }

        static void Exceller(Transform st, Spec s)
        {
            float D = s.d * MX.S;
            // flower arch over the plinth
            var leaf = C(0.15f, 0.5f, 0.2f); Material[] fl = { C(1f, 0.4f, 0.7f, 0.3f, 0.3f), C(1f, 0.9f, 0.3f, 0.3f, 0.3f), C(1f, 1f, 1f, 0.3f, 0.2f) };
            for (int i = 0; i <= 16; i++)
            {
                float a = Mathf.PI * i / 16f;
                var p = new Vector3(Mathf.Cos(a) * 1.9f, 0.3f + Mathf.Sin(a) * 3.3f, -D * 0.5f + 1.1f);
                Ball(st, p, Vector3.one * 0.55f, leaf);
                Ball(st, p + new Vector3(0, 0, 0.25f), Vector3.one * 0.25f, fl[i % 3]);
            }
            // watering cans and a prize ribbon
            foreach (float sx in new[] { -2.6f, 2.4f })
            {
                Cyl(st, new Vector3(sx, 0.55f, 0.6f), new Vector3(0.4f, 0.25f, 0.4f), C(0.3f, 0.55f, 0.75f, 0.6f));
                var sp = Cyl(st, new Vector3(sx + 0.35f, 0.7f, 0.6f), new Vector3(0.06f, 0.3f, 0.06f), C(0.3f, 0.55f, 0.75f, 0.6f)); sp.transform.localRotation = Quaternion.Euler(0, 0, -55f);
            }
            var rib = Cyl(st, new Vector3(2.6f, 3.4f, -D * 0.5f + 0.15f), new Vector3(0.7f, 0.03f, 0.7f), C(0.2f, 0.35f, 0.9f)); rib.transform.localRotation = Quaternion.Euler(90, 0, 0);
            Box(st, new Vector3(2.45f, 2.75f, -D * 0.5f + 0.15f), new Vector3(0.25f, 0.8f, 0.03f), C(0.2f, 0.35f, 0.9f));
            Box(st, new Vector3(2.75f, 2.75f, -D * 0.5f + 0.15f), new Vector3(0.25f, 0.8f, 0.03f), C(0.2f, 0.35f, 0.9f));
            MX.Text(st, new Vector3(2.6f, 3.4f, -D * 0.5f + 0.2f), "1ST", Color.white, 0.03f, 64).transform.localRotation = Quaternion.Euler(0, 180f, 0);
        }

        static void Snickee(Transform st, Spec s)
        {
            float D = s.d * MX.S;
            var crate = C(0.55f, 0.38f, 0.2f, 0.4f);
            // stacked crates as the backdrop, a spotlight hung from a rack pipe, a banana peel
            int[] stack = { 3, 2, 1 };
            for (int c = 0; c < 3; c++)
                for (int h = 0; h < stack[c]; h++)
                    foreach (float sd in new[] { -1f, 1f })
                        Box(st, new Vector3(sd * (2.6f - c * 0.9f), 0.75f + h * 0.92f, -D * 0.5f + 0.7f), new Vector3(0.88f, 0.88f, 0.88f), crate);
            Box(st, new Vector3(0, 4.2f, 0.2f), new Vector3(s.w * MX.S, 0.1f, 0.1f), C(0.2f, 0.4f, 0.8f, 0.5f));
            var can = Cyl(st, new Vector3(0, 3.85f, 0.2f), new Vector3(0.4f, 0.3f, 0.4f), black); can.transform.localRotation = Quaternion.Euler(-35, 0, 0);
            var peel = C(1f, 0.88f, 0.2f, 0.4f);
            for (int i = 0; i < 3; i++) { var p = Box(st, new Vector3(0.9f, 0.34f, 1.0f), new Vector3(0.12f, 0.04f, 0.5f), peel); p.transform.localRotation = Quaternion.Euler(0, i * 60f, 0); }
        }

        static void Hush(Transform st, Spec s)
        {
            float D = s.d * MX.S;
            Cyl(st, new Vector3(0, 0.31f, 0.3f), new Vector3(3.2f, 0.01f, 2.4f), C(0.45f, 0.15f, 0.2f, 0.1f));   // rug
            // armchair
            var fab = C(0.35f, 0.25f, 0.55f, 0.15f);
            Box(st, new Vector3(-1.9f, 0.6f, 0.0f), new Vector3(1.1f, 0.5f, 1.0f), fab);
            Box(st, new Vector3(-1.9f, 1.15f, -0.45f), new Vector3(1.1f, 0.9f, 0.2f), fab);
            foreach (float sx in new[] { -0.5f, 0.5f }) Box(st, new Vector3(-1.9f + sx, 0.95f, 0f), new Vector3(0.18f, 0.35f, 1.0f), fab);
            // floor lamp with a warm pool of light
            Cyl(st, new Vector3(2.0f, 1.3f, -0.2f), new Vector3(0.05f, 1.0f, 0.05f), black);
            Cyl(st, new Vector3(2.0f, 2.35f, -0.2f), new Vector3(0.6f, 0.25f, 0.6f), C(1f, 0.8f, 0.5f, 0.3f, 1.2f));
            var l = new GameObject("reading_lamp").AddComponent<Light>(); l.transform.SetParent(st, false); l.transform.localPosition = new Vector3(2.0f, 2.1f, 0f);
            l.type = LightType.Point; l.range = 6f; l.intensity = 2f; l.color = new Color(1f, 0.78f, 0.5f); l.shadows = LightShadows.None;
            GiantBook(st, new Vector3(0, 0.32f, 1.1f), 1.0f);
        }

        static void GiantBook(Transform st, Vector3 at, float k)
        {
            var page = C(0.95f, 0.92f, 0.82f, 0.2f); var cover = C(0.5f, 0.1f, 0.12f, 0.3f);
            foreach (float sd in new[] { -1f, 1f })
            {
                var c = Box(st, at + new Vector3(sd * 0.62f * k, 0.12f * k, 0), new Vector3(1.25f * k, 0.06f, 1.6f * k), cover); c.transform.localRotation = Quaternion.Euler(0, 0, sd * -12f);
                var p = Box(st, at + new Vector3(sd * 0.6f * k, 0.18f * k, 0), new Vector3(1.15f * k, 0.08f, 1.5f * k), page); p.transform.localRotation = Quaternion.Euler(0, 0, sd * -12f);
            }
        }

        static void Pup(Transform st, Spec s)
        {
            float D = s.d * MX.S;
            // kennel facade on the backdrop, a ramp, hoops, a paddling pool
            var red = C(0.8f, 0.2f, 0.2f);
            Box(st, new Vector3(-2.3f, 1.2f, -D * 0.5f + 0.6f), new Vector3(1.6f, 1.6f, 1.0f), red);
            var roof = Box(st, new Vector3(-2.3f, 2.15f, -D * 0.5f + 0.6f), new Vector3(1.9f, 0.15f, 1.2f), C(0.3f, 0.15f, 0.1f)); roof.transform.localRotation = Quaternion.Euler(0, 0, 0);
            Box(st, new Vector3(-2.3f, 0.95f, -D * 0.5f + 1.11f), new Vector3(0.7f, 0.9f, 0.02f), black);
            var ramp = Box(st, new Vector3(2.0f, 0.55f, 0.2f), new Vector3(1.0f, 0.06f, 1.6f), C(0.95f, 0.75f, 0.2f)); ramp.transform.localRotation = Quaternion.Euler(-14f, 0, 0);
            Hoop(st, new Vector3(0.9f, 1.25f, 0.9f), 0.65f, C(1f, 0.4f, 0.7f, 0.4f, 0.4f));
            Hoop(st, new Vector3(-0.9f, 1.25f, 0.9f), 0.65f, C(0.3f, 0.8f, 1f, 0.4f, 0.4f));
            Cyl(st, new Vector3(0, 0.12f, s.d * MX.S * 0.5f + 2.4f), new Vector3(1.6f, 0.12f, 1.6f), C(0.2f, 0.5f, 0.9f, 0.5f));
            Cyl(st, new Vector3(0, 0.2f, s.d * MX.S * 0.5f + 2.4f), new Vector3(1.4f, 0.02f, 1.4f), C(0.3f, 0.75f, 1f, 0.9f, 0.3f));
        }

        static void Hoop(Transform st, Vector3 c, float r, Material m)
        {
            for (int i = 0; i < 18; i++) { float a = i / 18f * Mathf.PI * 2f; Ball(st, c + new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0), Vector3.one * 0.13f, m); }
            Cyl(st, c + new Vector3(0, -r - 0.4f + 0.0f, 0), new Vector3(0.05f, (c.y - r - 0.3f) * 0.5f, 0.05f), black);
        }

        static void Vellum(Transform st, Spec s)
        {
            Cyl(st, new Vector3(0, 0.31f, 0.4f), new Vector3(3.6f, 0.01f, 2.6f), C(0.75f, 0.55f, 0.3f, 0.1f));
            Material[] cush = { C(0.9f, 0.4f, 0.4f, 0.1f), C(0.4f, 0.6f, 0.9f, 0.1f), C(0.95f, 0.85f, 0.4f, 0.1f) };
            for (int i = 0; i < 5; i++) Ball(st, new Vector3(-2.4f + i * 1.2f, 0.12f, s.d * MX.S * 0.5f + 1.2f), new Vector3(0.9f, 0.3f, 0.9f), cush[i % 3]);
            GiantBook(st, new Vector3(-2.2f, 0.32f, 0.7f), 0.9f);
            MX.Text(st, new Vector3(0, 3.6f, -s.d * MX.S * 0.5f + 0.12f), "ONCE UPON A TIME, THERE WAS NO FIRE", new Color(1f, 0.9f, 0.6f), 0.02f, 96).transform.localRotation = Quaternion.Euler(0, 180f, 0);
        }

        static void Echo(Transform st, Spec s)
        {
            float D = s.d * MX.S;
            var dish = C(0.8f, 0.82f, 0.85f, 0.85f);
            foreach (float sx in new[] { -2.4f, 2.4f })
            {
                Cyl(st, new Vector3(sx, 1.0f, 0.3f), new Vector3(0.05f, 0.7f, 0.05f), black);
                var d = Ball(st, new Vector3(sx, 1.9f, 0.3f), new Vector3(1.2f, 1.2f, 0.35f), dish); d.transform.localRotation = Quaternion.Euler(0, sx < 0 ? 35f : -35f, 0);
            }
            // hanging bells and a glass recording booth
            for (int i = 0; i < 6; i++)
            {
                float x = -2.2f + i * 0.88f;
                Cyl(st, new Vector3(x, 4.2f, 0.9f), new Vector3(0.015f, 0.5f, 0.015f), black);
                Ball(st, new Vector3(x, 3.6f, 0.9f), new Vector3(0.3f, 0.35f, 0.3f), gold);
            }
            var glass = MX.Glass(new Color(0.6f, 0.85f, 0.9f), 0.2f);
            Box(st, new Vector3(1.6f, 1.5f, -D * 0.5f + 0.8f), new Vector3(1.2f, 2.4f, 1.2f), glass);
            MX.Text(st, new Vector3(1.6f, 2.95f, -D * 0.5f + 1.45f), "ON AIR", new Color(1f, 0.25f, 0.2f), 0.025f, 64).transform.localRotation = Quaternion.Euler(0, 180f, 0);
        }

        static void Sudden(Transform st, Spec s)
        {
            float D = s.d * MX.S;
            // the giant jack-in-the-box behind the plinth, lid flung open, crank on the side, streamers
            Material[] sides = { C(0.9f, 0.2f, 0.25f), C(0.95f, 0.8f, 0.2f), C(0.2f, 0.5f, 0.9f) };
            Box(st, new Vector3(0, 1.1f, -D * 0.5f + 0.9f), new Vector3(2.2f, 1.6f, 1.4f), sides[0]);
            Box(st, new Vector3(0, 1.1f, -D * 0.5f + 1.61f), new Vector3(1.6f, 1.0f, 0.02f), sides[1]);
            var lid = Box(st, new Vector3(0, 2.3f, -D * 0.5f + 0.25f), new Vector3(2.2f, 0.1f, 1.4f), sides[2]); lid.transform.localRotation = Quaternion.Euler(70f, 0, 0);
            Cyl(st, new Vector3(1.25f, 1.2f, -D * 0.5f + 0.9f), new Vector3(0.12f, 0.15f, 0.12f), gold).transform.localRotation = Quaternion.Euler(0, 0, 90);
            Box(st, new Vector3(1.45f, 1.45f, -D * 0.5f + 0.9f), new Vector3(0.08f, 0.5f, 0.08f), gold);
            for (int i = 0; i < 10; i++)
            {
                float x = -2f + i * 0.45f;
                Box(st, new Vector3(x, 4.0f - (i % 3) * 0.2f, 0.4f), new Vector3(0.12f, 1.2f + (i % 2) * 0.4f, 0.01f), sides[i % 3]);
            }
        }

        static void Tick(Transform st, Spec s)
        {
            float D = s.d * MX.S;
            // a miniature proscenium inside the big house, with a clock face for a backdrop
            var vel = C(0.55f, 0.03f, 0.08f, 0.25f);
            foreach (float sx in new[] { -2.9f, 2.9f })
            {
                Box(st, new Vector3(sx, 2.4f, -D * 0.5f + 1.4f), new Vector3(0.5f, 4.2f, 0.4f), vel);
                Box(st, new Vector3(sx * 0.85f, 2.2f, -D * 0.5f + 1.3f), new Vector3(0.7f, 3.8f, 0.2f), C(0.7f, 0.05f, 0.1f, 0.25f));
            }
            Box(st, new Vector3(0, 4.5f, -D * 0.5f + 1.4f), new Vector3(6.3f, 0.6f, 0.4f), vel);
            var face = Cyl(st, new Vector3(0, 2.9f, -D * 0.5f + 0.13f), new Vector3(2.6f, 0.02f, 2.6f), C(0.95f, 0.92f, 0.82f, 0.3f)); face.transform.localRotation = Quaternion.Euler(90, 0, 0);
            for (int h = 0; h < 12; h++)
            {
                float a = h / 12f * Mathf.PI * 2f;
                Box(st, new Vector3(Mathf.Sin(a) * 1.1f, 2.9f + Mathf.Cos(a) * 1.1f, -D * 0.5f + 0.16f), new Vector3(0.08f, 0.22f, 0.02f), black).transform.localRotation = Quaternion.Euler(0, 0, -a * Mathf.Rad2Deg);
            }
            Box(st, new Vector3(0, 3.25f, -D * 0.5f + 0.17f), new Vector3(0.07f, 0.75f, 0.02f), black);
            var mh = Box(st, new Vector3(0.3f, 2.9f, -D * 0.5f + 0.18f), new Vector3(0.6f, 0.06f, 0.02f), black); mh.transform.localRotation = Quaternion.Euler(0, 0, 0);
        }

        // ---------------------------------------------------------------- the four that stand on existing features
        // Omega 090: a full proscenium round the MX Center's stage band (x34-45, y19-21), facing the guests
        static void OmegaMain(Level lv, Transform root)
        {
            var r = MX.Area("lobby"); if (r.width == 0) return;
            var st = new GameObject("stage_omega").transform; st.SetParent(root, false);
            float H = lv.Ceil(new Vector2Int(39, 20));
            float x0 = 34 * MX.S, x1 = 46 * MX.S, zf = -22 * MX.S, xc = (x0 + x1) * 0.5f;
            var vel = C(0.45f, 0.03f, 0.07f, 0.25f); var velL = C(0.65f, 0.05f, 0.1f, 0.25f);
            float top = Mathf.Min(H - 3.5f, 8.8f);
            foreach (float x in new[] { x0 - 0.4f, x1 + 0.4f })
            {
                Box(st, new Vector3(x, top * 0.5f, zf), new Vector3(1.0f, top, 1.0f), vel);
                Cyl(st, new Vector3(x - (x < xc ? -0.55f : 0.55f), top * 0.5f, zf), new Vector3(0.35f, top * 0.5f, 0.35f), gold);
                // curtain bunched at the side
                for (int i = 0; i < 5; i++)
                    Cyl(st, new Vector3(x + (x < xc ? 1f : -1f) * (0.8f + i * 0.3f), (top - 0.8f) * 0.5f, zf + 0.6f), new Vector3(0.32f, (top - 0.8f) * 0.5f, 0.26f), i % 2 == 0 ? velL : vel);
            }
            Box(st, new Vector3(xc, top + 0.6f, zf), new Vector3(x1 - x0 + 1.8f, 1.4f, 1.0f), vel);
            Box(st, new Vector3(xc, top - 0.05f, zf - 0.52f), new Vector3(x1 - x0 + 1.8f, 0.12f, 0.06f), gold);
            Box(st, new Vector3(xc, top + 1.3f, zf - 0.52f), new Vector3(x1 - x0 + 1.8f, 0.12f, 0.06f), gold);
            for (int i = 0; i < 16; i++) Ball(st, new Vector3(Mathf.Lerp(x0, x1, i / 15f), top - 0.5f, zf - 0.3f), new Vector3(0.3f, 0.8f, 1.4f), velL);   // valance
            var mq = new GameObject("marquee").transform; mq.SetParent(st, false); mq.position = new Vector3(xc, top + 0.6f, zf - 0.6f);
            MX.Text(mq, Vector3.zero, "THE MAIN STAGE  ~  THE GOODBYE SHOW", new Color(1f, 0.85f, 0.4f), 0.06f, 128);
            var bl = new List<Vector3>();
            for (int i = 0; i <= 40; i++) { float x = Mathf.Lerp(-(x1 - x0) * 0.5f - 0.8f, (x1 - x0) * 0.5f + 0.8f, i / 40f); bl.Add(new Vector3(x, 0.55f, -0.02f)); bl.Add(new Vector3(x, -0.55f, -0.02f)); }
            GrandUp.ChaseBulbs(mq, bl, 0.14f);
            // the rotating plinth under Omega's display in the middle of the MX Center
            var rot = new GameObject("rotating_plinth").transform; rot.SetParent(st, false); rot.position = MX.W(new Vector2Int(39, 25), 0.02f);
            Cyl(rot, new Vector3(0, 0.03f, 0), new Vector3(7.2f, 0.03f, 7.2f), gold);
            for (int i = 0; i < 24; i++) { float a = i / 24f * Mathf.PI * 2f; Ball(rot, new Vector3(Mathf.Cos(a) * 3.45f, 0.1f, Mathf.Sin(a) * 3.45f), Vector3.one * 0.16f, bulb); }
            rot.gameObject.AddComponent<Spin>().speed = 6f;
            // twin follow-spots on the stage band
            foreach (float x in new[] { x0 + 2f, x1 - 2f })
            {
                var l = new GameObject("main_spot").AddComponent<Light>(); l.transform.SetParent(st, false);
                l.transform.position = new Vector3(x, top - 0.5f, zf - 1.5f); l.transform.LookAt(new Vector3(xc, 1.5f, -20 * MX.S));
                l.type = LightType.Spot; l.spotAngle = 48f; l.range = 16f; l.intensity = 6f; l.color = new Color(1f, 0.85f, 0.7f); l.shadows = LightShadows.None;
            }
        }

        // Kabob: the island row is the counter of a cooking show
        static void KabobLive(Level lv, Transform root)
        {
            var st = new GameObject("stage_kabob").transform; st.SetParent(root, false);
            Vector3 isl = MX.W(new Vector2(15.5f, 53f));
            var steel = MX.Mat(new Color(0.6f, 0.62f, 0.65f), 0.75f, 0f, 0.85f);
            // hanging pans on a rail over the island
            Box(st, isl + new Vector3(0, 3.6f, 0), new Vector3(8.4f, 0.08f, 0.08f), steel);
            for (int i = 0; i < 7; i++)
            {
                float x = -3.6f + i * 1.2f;
                Cyl(st, isl + new Vector3(x, 3.2f, 0), new Vector3(0.015f, 0.4f, 0.015f), black);
                var pan = Cyl(st, isl + new Vector3(x, 2.65f, 0), new Vector3(0.6f - (i % 3) * 0.1f, 0.05f, 0.6f - (i % 3) * 0.1f), black); pan.transform.localRotation = Quaternion.Euler(90, 0, 0);
            }
            // APPLAUSE sign hanging above
            var ap = new GameObject("applause").transform; ap.SetParent(st, false); ap.position = isl + new Vector3(0, 4.8f, 0);
            Box(ap, Vector3.zero, new Vector3(4.4f, 1.0f, 0.2f), black);
            Box(ap, new Vector3(0, 0, -0.02f), new Vector3(4.6f, 1.2f, 0.18f), C(0.9f, 0.2f, 0.2f));
            MX.Text(ap, new Vector3(0, 0, -0.12f), "APPLAUSE", new Color(1f, 0.3f, 0.25f), 0.08f, 96);
            var ap2 = MX.Text(ap, new Vector3(0, 0, 0.12f), "APPLAUSE", new Color(1f, 0.3f, 0.25f), 0.08f, 96); ap2.transform.localRotation = Quaternion.Euler(0, 180f, 0);
            MX.Text(st, isl + new Vector3(0, 5.8f, 0), "KABOB'S KITCHEN LIVE", new Color(1f, 0.85f, 0.4f), 0.07f, 96);
            // a camera crane and audience benches south of the island
            Vector3 cr = MX.W(new Vector2Int(12, 56));
            Cyl(st, cr + new Vector3(0, 0.6f, 0), new Vector3(0.3f, 0.6f, 0.3f), black);
            var arm = Box(st, cr + new Vector3(0.6f, 1.9f, 0.4f), new Vector3(0.18f, 0.18f, 3.6f), steel); arm.transform.localRotation = Quaternion.Euler(-28f, 25f, 0);
            Box(st, cr + new Vector3(1.4f, 2.7f, 1.9f), new Vector3(0.5f, 0.45f, 0.8f), black);
            for (int i = 0; i < 2; i++) Box(st, MX.W(new Vector2(9.5f, 56.5f + i)) + new Vector3(0, 0.45f, 0), new Vector3(6.5f, 0.12f, 0.7f), C(0.45f, 0.27f, 0.13f));
            // the show cameras, numbers painted on them (the pantry puzzle reads them)
            ShowCam(st, isl + new Vector3(1.2f, 3.25f, 0.3f), Quaternion.Euler(35f, 180f, 0), "2");                      // over the island
            ShowCam(st, new Vector3(12.5f * MX.S + 1f, 4.4f, -41 * MX.S - 0.35f), Quaternion.Euler(30f, 0f, 0), "3");   // above the stoves
            ShowCam(st, cr + new Vector3(1.4f, 3.25f, 1.9f), Quaternion.identity, "1");                                    // on the crane
            var l = new GameObject("kabob_spot").AddComponent<Light>(); l.transform.SetParent(st, false); l.transform.position = isl + new Vector3(0, 4.2f, 3f);
            l.transform.LookAt(isl + Vector3.up); l.type = LightType.Spot; l.spotAngle = 60f; l.range = 12f; l.intensity = 6f; l.color = new Color(1f, 0.88f, 0.7f); l.shadows = LightShadows.None;
        }

        static void ShowCam(Transform st, Vector3 at, Quaternion rot, string num)
        {
            var c = new GameObject("show_cam_" + num).transform; c.SetParent(st, false); c.position = at; c.rotation = rot;
            Box(c, Vector3.zero, new Vector3(0.45f, 0.4f, 0.7f), black);
            Cyl(c, new Vector3(0, 0, 0.45f), new Vector3(0.22f, 0.12f, 0.22f), black).transform.localRotation = Quaternion.Euler(90, 0, 0);
            Ball(c, new Vector3(0.15f, 0.25f, 0.2f), Vector3.one * 0.08f, C(1f, 0.1f, 0.1f, 0.4f, 3f));
            var n = MX.Text(st, at + Vector3.up * 0.55f, "CAM " + num, new Color(1f, 0.9f, 0.3f), 0.04f, 96);
            n.gameObject.AddComponent<Billboard>();
        }

        // Aagar: his statue in the Hall of MX gets a rotating base, a rope ring, a plaque and a spotlight
        static void AagarHall(Level lv, Transform root)
        {
            var st = new GameObject("stage_aagar").transform; st.SetParent(root, false);
            Vector3 c = MX.W(new Vector2Int(41, 40));
            var rot = new GameObject("aagar_turntable").transform; rot.SetParent(st, false); rot.position = c + Vector3.up * 0.01f;
            Cyl(rot, new Vector3(0, 0.02f, 0), new Vector3(3.4f, 0.02f, 3.4f), gold);
            for (int i = 0; i < 12; i++) { float a = i / 12f * Mathf.PI * 2f; Ball(rot, new Vector3(Mathf.Cos(a) * 1.6f, 0.06f, Mathf.Sin(a) * 1.6f), Vector3.one * 0.12f, bulb); }
            rot.gameObject.AddComponent<Spin>().speed = 4f;
            for (int i = 0; i < 8; i++)
            {
                float a = i / 8f * Mathf.PI * 2f;
                Vector3 p = c + new Vector3(Mathf.Cos(a) * 2.1f, 0, Mathf.Sin(a) * 2.1f);
                if (Mathf.Sin(a) > 0.6f) continue;   // the gap in the rope faces the plaque side
                Cyl(st, p + Vector3.up * 0.5f, new Vector3(0.08f, 0.5f, 0.08f), gold);
                Ball(st, p + Vector3.up * 1.02f, Vector3.one * 0.13f, gold);
            }
            MX.Text(st, c + new Vector3(0, 4.6f, 0), "THE HALL OF AAGAR", new Color(1f, 0.85f, 0.4f), 0.05f, 96).gameObject.AddComponent<Billboard>();
            var l = new GameObject("aagar_spot").AddComponent<Light>(); l.transform.SetParent(st, false); l.transform.position = c + new Vector3(0, 6f, 2.5f);
            l.transform.LookAt(c + Vector3.up * 1.5f); l.type = LightType.Spot; l.spotAngle = 35f; l.range = 10f; l.intensity = 7f; l.color = new Color(1f, 0.88f, 0.7f); l.shadows = LightShadows.None;
        }

        // X: the Plaza kiosk becomes a pirate ship on a treasure island
        static void XMarks(Level lv, Transform root)
        {
            var st = new GameObject("stage_x").transform; st.SetParent(root, false);
            Vector3 k = MX.W(new Vector2Int(88, 27));
            Cyl(st, k + new Vector3(0, 0.03f, 0), new Vector3(5.6f, 0.03f, 5.6f), C(0.9f, 0.78f, 0.5f, 0.1f));   // sand
            var sail = Box(st, k + new Vector3(0, 4.3f, 0), new Vector3(0.05f, 2.2f, 2.2f), white); sail.transform.localRotation = Quaternion.Euler(0, 0, 0);
            Cyl(st, k + new Vector3(0, 4.3f, 0), new Vector3(0.08f, 1.5f, 0.08f), wood);
            MX.Text(st, k + new Vector3(0.05f, 4.3f, 0), "X", new Color(0.1f, 0.1f, 0.1f), 0.12f, 96).transform.localRotation = Quaternion.Euler(0, -90f, 0);
            // treasure chest, a palm, a skull-and-crossbones sign
            Vector3 ch = k + new Vector3(-2.2f, 0, 1.4f);
            Box(st, ch + new Vector3(0, 0.35f, 0), new Vector3(1.0f, 0.6f, 0.7f), wood);
            Cyl(st, ch + new Vector3(0, 0.68f, 0), new Vector3(0.7f, 0.5f, 0.7f), wood).transform.localRotation = Quaternion.Euler(0, 0, 90);
            Ball(st, ch + new Vector3(0, 0.75f, 0), new Vector3(0.8f, 0.2f, 0.5f), MX.Mat(new Color(1f, 0.82f, 0.3f), 0.8f, 0.8f, 0.8f));
            Vector3 pm = k + new Vector3(2.2f, 0, -1.6f);
            for (int i = 0; i < 6; i++) Cyl(st, pm + new Vector3(i * 0.08f, 0.35f + i * 0.6f, 0), new Vector3(0.32f - i * 0.02f, 0.3f, 0.32f - i * 0.02f), C(0.5f, 0.35f, 0.2f));
            for (int i = 0; i < 6; i++)
            {
                var lf = Box(st, pm + new Vector3(0.5f, 3.8f, 0), new Vector3(0.35f, 0.05f, 2.2f), C(0.15f, 0.55f, 0.2f));
                lf.transform.RotateAround(pm + new Vector3(0.5f, 3.8f, 0), Vector3.up, i * 60f);
                lf.transform.RotateAround(pm + new Vector3(0.5f, 3.8f, 0), lf.transform.right, 20f);
            }
            MX.Text(st, k + new Vector3(0, 6.1f, 0), "X MARKS THE SPOT", new Color(1f, 0.85f, 0.4f), 0.06f, 96).gameObject.AddComponent<Billboard>();
            var l = new GameObject("x_spot").AddComponent<Light>(); l.transform.SetParent(st, false); l.transform.position = k + new Vector3(0, 6.5f, 3f);
            l.transform.LookAt(k + Vector3.up); l.type = LightType.Spot; l.spotAngle = 55f; l.range = 12f; l.intensity = 5f; l.color = new Color(1f, 0.9f, 0.7f); l.shadows = LightShadows.None;
        }
    }

    // turntables
    public class Spin : MonoBehaviour
    {
        public float speed = 6f;
        void Update() { transform.Rotate(0, speed * Time.deltaTime, 0, Space.World); }
    }
}
