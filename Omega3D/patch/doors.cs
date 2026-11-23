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
                    float width = n * MX.S, doorH = n > 1 ? 3.0f : 2.7f;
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
