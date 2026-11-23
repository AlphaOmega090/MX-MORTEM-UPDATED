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
            MX.Prim(PrimitiveType.Cube, rec, new Vector3(0, 0.45f, -0.6f), new Vector3(3.2f, 0.4f, 0.03f), teal);
            MX.Text(rec, new Vector3(0, 0.45f, -0.63f), "RECEPTION", new Color(1f, 0.95f, 0.75f), 0.04f, 96);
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
            // the wall behind: a big lit Life Co. sign, a wave mural band and a wall TV
            float wallZ = MX.S * 1.5f - 0.08f;
            MX.Prim(PrimitiveType.Cube, rec, new Vector3(0, 1.3f, wallZ), new Vector3(n * MX.S - 0.2f, 2.6f, 0.04f), MX.Mat(new Color(0.12f, 0.35f, 0.75f), 0.4f));
            for (int i = 0; i < 12; i++)
            {
                float x = -n * MX.S * 0.5f + 0.4f + i * (n * MX.S - 0.8f) / 11f;
                MX.Prim(PrimitiveType.Sphere, rec, new Vector3(x, 2.6f + Mathf.Sin(i * 1.2f) * 0.12f, wallZ - 0.02f), new Vector3(0.9f, 0.45f, 0.04f), MX.Mat(new Color(0.95f, 0.95f, 1f), 0.4f));
            }
            MX.Prim(PrimitiveType.Cube, rec, new Vector3(0, 2.95f, wallZ - 0.06f), new Vector3(3.6f, 0.9f, 0.1f), purple);
            MX.Prim(PrimitiveType.Cube, rec, new Vector3(0, 2.95f, wallZ - 0.12f), new Vector3(3.75f, 1.0f, 0.02f), gold);
            MX.Prim(PrimitiveType.Cube, rec, new Vector3(0, 2.95f, wallZ - 0.13f), new Vector3(3.5f, 0.8f, 0.02f), purple);
            MX.Text(rec, new Vector3(0, 3.02f, wallZ - 0.16f), "LIFE CO.", new Color(1f, 0.88f, 0.4f), 0.045f, 128);
            MX.Text(rec, new Vector3(0, 2.68f, wallZ - 0.16f), "WELCOME, FRIEND!", new Color(0.85f, 0.95f, 1f), 0.016f, 96);
            var tv = new GameObject("wall_tv").transform;
            tv.SetParent(rec, false);
            tv.localPosition = new Vector3(-n * MX.S * 0.5f + 1.3f, 2.2f, wallZ - 0.1f);
            MX.Prim(PrimitiveType.Cube, tv, Vector3.zero, new Vector3(1.4f, 0.85f, 0.08f), black);
            MX.Prim(PrimitiveType.Cube, tv, new Vector3(0, 0, -0.045f), new Vector3(1.3f, 0.75f, 0.01f), MX.Mat(new Color(0.1f, 0.6f, 0.85f), 0.9f, 1.3f));
            MX.Text(tv, new Vector3(0, 0.08f, -0.055f), "MEET THE MXs!", new Color(1f, 1f, 1f), 0.016f, 96);
            MX.Text(tv, new Vector3(0, -0.15f, -0.055f), "SHOW TODAY IN PRODUCTION", new Color(1f, 0.9f, 0.4f), 0.009f, 64);
            // a desk lamp glow so the desk reads in the dark
            var l = new GameObject("reception_light").AddComponent<Light>();
            l.transform.SetParent(rec, false);
            l.transform.localPosition = new Vector3(0, 2.4f, -1.4f);
            l.type = LightType.Point; l.range = 6f; l.intensity = 1.6f; l.color = new Color(1f, 0.92f, 0.8f); l.shadows = LightShadows.None;
        }

