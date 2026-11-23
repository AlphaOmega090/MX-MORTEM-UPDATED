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
            return l.Count > 1 && J.S(l[1]) == "omega" ? 0.75f : 0.62f;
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
                MX.Prim(PrimitiveType.Cylinder, p, new Vector3(0, 0.42f, 0), new Vector3(3.42f, 0.025f, 3.42f), MX.Mat(new Color(0.2f, 0.9f, 1f), 0.5f, 2.2f));
                // a tall curtain wrapped round behind him, a gold crown valance and the show banner
                Curtain(p, 2.6f, 6.2f, 15f, 165f, 0f, velvet, gold);
                MX.Prim(PrimitiveType.Cube, p, new Vector3(0, 6.75f, 2.35f), new Vector3(4.6f, 0.75f, 0.12f), MX.Mat(new Color(0.42f, 0.0f, 0.62f), 0.5f));
                MX.Prim(PrimitiveType.Cube, p, new Vector3(0, 7.15f, 2.33f), new Vector3(4.8f, 0.08f, 0.16f), gold);
                MX.Prim(PrimitiveType.Cube, p, new Vector3(0, 6.35f, 2.33f), new Vector3(4.8f, 0.08f, 0.16f), gold);
                MX.Text(p, new Vector3(0, 6.75f, 2.27f), "LIFE CO. PRESENTS: THE MXs!", new Color(1f, 0.85f, 0.3f), 0.045f, 96).transform.localRotation = Quaternion.identity;
                // tie-back tassels
                foreach (float sx in new[] { -2.45f, 2.45f })
                    MX.Prim(PrimitiveType.Sphere, p, new Vector3(sx, 2.2f, 0.75f), new Vector3(0.22f, 0.4f, 0.22f), gold);
                var sl = new GameObject("omega_spot").AddComponent<Light>();
                sl.transform.SetParent(p, false);
                sl.transform.localPosition = new Vector3(0, 7.5f, -4.5f);
                sl.transform.LookAt(p.position + Vector3.up * 2.6f);
                sl.type = LightType.Spot; sl.spotAngle = 40f; sl.range = 15f; sl.intensity = 10f;
                sl.color = new Color(0.8f, 0.65f, 1f); sl.shadows = LightShadows.Soft;
            }
            else if (pkind != "")
            {
                // a small round podium in its own colour
                var col = POD_COLS[podIndex++ % POD_COLS.Length];
                MX.Prim(PrimitiveType.Cylinder, p, new Vector3(0, 0.08f, 0), new Vector3(1.8f, 0.08f, 1.8f), darkBase);
                MX.Prim(PrimitiveType.Cylinder, p, new Vector3(0, 0.38f, 0), new Vector3(1.5f, 0.22f, 1.5f), MX.Mat(col, 0.55f));
                MX.Prim(PrimitiveType.Cylinder, p, new Vector3(0, 0.61f, 0), new Vector3(1.56f, 0.015f, 1.56f), gold);
                MX.Prim(PrimitiveType.Cylinder, p, new Vector3(0, 0.17f, 0), new Vector3(1.82f, 0.02f, 1.82f), MX.Mat(col * 1.4f, 0.5f, 1.8f));
                // its own curtained booth behind it, with a little canopy
                Curtain(p, 1.3f, 3.9f, 10f, 170f, 0f, velvet, gold);
                var can = MX.Prim(PrimitiveType.Cylinder, p, new Vector3(0, 4.05f, 0.45f), new Vector3(2.9f, 0.06f, 1.9f), MX.Mat(col, 0.5f));
                MX.Prim(PrimitiveType.Cylinder, p, new Vector3(0, 4.0f, 0.45f), new Vector3(2.95f, 0.02f, 1.95f), gold);
                // marquee bulbs round the canopy edge
                var bulb = MX.Mat(new Color(1f, 0.85f, 0.5f), 0.5f, 2.5f);
                for (int i = 0; i < 9; i++)
                {
                    float a = Mathf.Deg2Rad * Mathf.Lerp(200f, 340f, i / 8f);
                    MX.Prim(PrimitiveType.Sphere, p, new Vector3(Mathf.Cos(a) * 1.45f, 3.95f, 0.45f + Mathf.Sin(a) * 0.95f), Vector3.one * 0.1f, bulb);
                }
                var sl = new GameObject("pod_spot").AddComponent<Light>();
                sl.transform.SetParent(p, false);
                sl.transform.localPosition = new Vector3(0, 3.8f, -0.6f);
                sl.transform.LookAt(p.position + Vector3.up * 1.3f);
                sl.type = LightType.Spot; sl.spotAngle = 70f; sl.range = 6f; sl.intensity = 4f;
                sl.color = Color.Lerp(new Color(1f, 0.9f, 0.75f), col, 0.25f); sl.shadows = LightShadows.None;
            }
            if (pkind != "")
            {
                var m = new GameObject("pod_" + pkind).transform;
                m.SetParent(p, false);
                m.localPosition = new Vector3(0, baseH, 0);
                m.rotation = Quaternion.LookRotation(Vector3.back);   // facing the visitors
                MXModel.Build(pkind, m, 1f, null);
                podModels[pkind] = m.gameObject;
            }
            if (pod != null)
            {
                // name plate on the front of the podium
                var plaque = new GameObject("plaque").transform;
                plaque.SetParent(p, false);
                plaque.localPosition = big ? new Vector3(0, 0.25f, -1.73f) : new Vector3(0, 0.38f, -0.78f);
                plaque.localRotation = Quaternion.identity;
                MX.Prim(PrimitiveType.Cube, plaque, Vector3.zero, new Vector3(big ? 1.3f : 1.0f, 0.22f, 0.04f), gold);
                MX.Text(plaque, new Vector3(0, 0, -0.03f), J.S(pod[0]), new Color(0.1f, 0.08f, 0.05f), 0.022f);
            }
        }

