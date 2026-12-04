// MX Mortem - HUD and puzzle screens (keypad, memory board, wiring), notes, tapes, cameras, title/death/cutscene screens
using System.Collections.Generic;
using UnityEngine;

namespace MXMortem
{
    public partial class Game
    {
        // ---------------------------------------------------------------- puzzle-screen state
        Puzzle uiPuzzle;
        string noteTitle = "", noteText = "", keyEntry = "";
        int tapeId;
        float keyErr, keyOk;
        // memory board (simon)
        readonly List<int> simonSeq = new List<int>();
        int simonRound, simonI, simonPos, simonLit = -1;
        float simonT, simonLitT;
        string simonPhase = "", simonMsg = "";
        // wiring
        int wn, wsr, wer;
        int[,] wtiles;
        readonly Dictionary<Vector2Int, int> wireSolve = new Dictionary<Vector2Int, int>();   // QF10 test: the rotation each path tile needs
        readonly HashSet<Vector2Int> wlit = new HashSet<Vector2Int>();
        float wwon = -1f;
        // camera monitor
        float camSnapT;
        readonly List<KeyValuePair<string, Vector3>> camSnap = new List<KeyValuePair<string, Vector3>>();

        void OpenUI(string name) { ui = name; }

        void CloseUI()
        {
            ui = "";
            uiPuzzle = null;
        }

        void Alert(float radius)
        {
            // a wrong answer makes noise: nearby MXs come running
            foreach (var e in enemies)
                if (e != null && e.kind != "sudden" && e.Dist() < radius) { e.state = "chase"; e.target = player.transform.position; e.lost = 2.5f; }
        }

        void UpdateUI(float dt)
        {
            switch (ui)
            {
                case "note":
                case "tape":
                    if (Inp.Down(K.E) || Inp.Down(K.Enter) || Inp.Down(K.Space)) CloseUI();
                    break;
                case "keypad":
                    keyErr -= dt;
                    for (int i = 0; i < 10; i++)
                        if (Inp.Down(i == 0 ? K.N0 : K.N1 + (i - 1))) KeypadPress(i.ToString());
                    if (Inp.Down(K.Back)) KeypadPress("C");
                    if (Inp.Down(K.Enter)) KeypadPress("OK");
                    break;
                case "simon":
                    for (int i = 0; i < 4; i++) if (Inp.Down(K.N1 + i)) SimonPress(i);
                    SimonTick(dt);
                    break;
                case "vellum":
                    VellumRhythmTick(dt);
                    break;
                case "wires":
                    if (vwE != null) { VellumWiresTick(dt); break; }
                    if (wwon >= 0f)
                    {
                        wwon -= dt;
                        if (wwon < 0f) { SetFlag(J.GS(uiPuzzle.d, "flag")); Say("The wiring hums. Power is flowing!", 2.5f); CloseUI(); }
                    }
                    break;
            }
            VellumCooldownTick(dt);
            CamsTick(dt);
            camSnapT -= dt;
            if (ui == "cams" && camSnapT <= 0f)
            {
                camSnapT = 1.5f;
                camSnap.Clear();
                foreach (var e in enemies)
                    if (e != null && e.kind != "omega" && e.kind != "sudden") camSnap.Add(new KeyValuePair<string, Vector3>(e.kind, e.transform.position));
            }
        }

        void KeypadPress(string b)
        {
            var p = uiPuzzle;
            if (p == null) return;
            Sfx.Play("tone0", 0.3f);
            if (b == "C") keyEntry = "";
            else if (b == "OK")
            {
                if (keyEntry == J.GS(p.d, "code"))
                {
                    Sfx.Play("chime", 1f);
                    string kf = J.GS(p.d, "flag");
                    if (!string.IsNullOrEmpty(kf)) { SetFlag(kf); Say("Correct! The panel unlocks.", 2.5f); }
                    else { SetFlag("door_" + J.GS(p.d, "door")); Say("Correct! The door unlocks.", 2.5f); }
                    CloseUI();
                    return;
                }
                keyErr = 0.8f;
                Sfx.Play("buzz", 1f);
                Alert(16f);
                keyEntry = "";
            }
            else if (keyEntry.Length < 4) keyEntry += b;
        }

        void SimonNew()
        {
            simonRound = 0;
            simonSeq.Clear();
            SimonRound();
        }

        void SimonRound()
        {
            var rounds = J.L(J.Get(uiPuzzle.d, "rounds"));
            int len = rounds.Count > simonRound ? J.I(rounds[simonRound]) : 3 + simonRound;
            simonSeq.Clear();
            for (int i = 0; i < len; i++) simonSeq.Add(Random.Range(0, 4));
            simonPhase = "show";
            simonI = 0;
            simonT = 0.8f;
            simonMsg = "Watch the lights... (round " + (simonRound + 1) + " of " + Mathf.Max(1, rounds.Count) + ")";
        }

        void SimonTick(float dt)
        {
            simonLitT -= dt;
            if (simonLitT <= 0f) simonLit = -1;
            simonT -= dt;
            switch (simonPhase)
            {
                case "show":
                    if (simonT <= 0f)
                    {
                        if (simonI < simonSeq.Count)
                        {
                            simonLit = simonSeq[simonI];
                            simonLitT = 0.45f;
                            Sfx.Play("tone" + simonLit, 0.6f);
                            simonI++;
                            simonT = 0.65f;
                        }
                        else { simonPhase = "input"; simonPos = 0; simonMsg = "Your turn! Click the pads or press 1-4."; }
                    }
                    break;
                case "next":
                    if (simonT <= 0f) SimonRound();
                    break;
                case "fail":
                    if (simonT <= 0f) SimonNew();
                    break;
                case "won":
                    if (simonT <= 0f)
                    {
                        SetFlag(J.GS(uiPuzzle.d, "flag"));
                        AllasLine(6);
            // QF12: winning the memory game switches the whole cast on: unfreeze, wake, and hunt
                        foreach (var en in enemies)
                        {
                            if (en == null || en.kind == "sudden") continue;
                            en.frozen = false; en.Wake(true); en.grace = 0f;
                            if (player != null && MX.Flat(en.transform.position, player.transform.position) < 45f) { en.state = "chase"; en.target = player.transform.position; en.lost = 4f; }
                        }
                        CloseUI();
                    }
                    break;
            }
        }

        void SimonPress(int i)
        {
            // QF10: Puzzles3D clears uiPuzzle every frame after ticking the board; the board itself
            // stays in simonP. Reading uiPuzzle here crashed on the frame a round completed.
            if (simonPhase != "input" || simonP == null) return;
            simonLit = i;
            simonLitT = 0.25f;
            Sfx.Play("tone" + i, 0.6f);
            if (simonSeq[simonPos] != i)
            {
                Sfx.Play("buzz", 1f);
                Shake(0.3f);
                Alert(20f);
                simonMsg = "WRONG! The board blares. Something heard that...";
                simonPhase = "fail";
                simonT = 1.2f;
                return;
            }
            simonPos++;
            if (simonPos >= simonSeq.Count)
            {
                simonRound++;
                var rounds = J.L(J.Get(simonP.d, "rounds"));
                if (simonRound >= Mathf.Max(1, rounds.Count)) { simonPhase = "won"; simonT = 0.9f; simonMsg = "PERFECT!"; Sfx.Play("chime", 1f); }
                else { simonPhase = "next"; simonT = 0.8f; simonMsg = "Nice!"; }
            }
        }

        // ---------------------------------------------------------------- wiring puzzle (rotate tiles to connect left to right)
        static readonly Vector2Int[] SIDE = { new Vector2Int(0, -1), new Vector2Int(1, 0), new Vector2Int(0, 1), new Vector2Int(-1, 0) };

        static int[] WireConns(int tp, int rot)
        {
            if (tp == 0) return new[] { (3 + rot) % 4, (1 + rot) % 4 };   // straight
            return new[] { (0 + rot) % 4, (1 + rot) % 4 };                 // corner
        }

        void WiresNew(int n)
        {
            wn = n;
            wwon = -1f;
            wsr = Random.Range(0, n);
            var path = new List<Vector2Int>();
            for (int attempt = 0; attempt < 200; attempt++)
            {
                path.Clear();
                path.Add(new Vector2Int(0, wsr));
                var seen = new HashSet<Vector2Int> { path[0] };
                bool ok = false;
                for (int s = 0; s < n * n; s++)
                {
                    var cur = path[path.Count - 1];
                    if (cur.x == n - 1 && Random.value < 0.6f) { ok = true; break; }
                    var opts = new List<Vector2Int>();
                    for (int k = 0; k < 3; k++)
                    {
                        var nx = cur + SIDE[k];
                        if (nx.x >= 0 && nx.y >= 0 && nx.x < n && nx.y < n && !seen.Contains(nx)) opts.Add(nx);
                    }
                    if (opts.Count == 0) break;
                    var nxt = opts[Random.Range(0, opts.Count)];
                    seen.Add(nxt);
                    path.Add(nxt);
                }
                if (ok && path.Count >= n + 1) break;
            }
            if (path[path.Count - 1].x != n - 1)
            {
                path.Clear();
                for (int x = 0; x < n; x++) path.Add(new Vector2Int(x, wsr));
            }
            wtiles = new int[n * n, 2];
            wireSolve.Clear();
            for (int i = 0; i < n * n; i++) { wtiles[i, 0] = Random.Range(0, 2); wtiles[i, 1] = Random.Range(0, 4); }
            for (int i = 0; i < path.Count; i++)
            {
                var c = path[i];
                int sin = 3;
                if (i > 0) sin = System.Array.IndexOf(SIDE, path[i - 1] - c);
                int sout = 1;
                if (i < path.Count - 1) sout = System.Array.IndexOf(SIDE, path[i + 1] - c);
                int tp = (sin + 2) % 4 == sout ? 0 : 1;
                int solve = 0;
                for (int r = 0; r < 4; r++)
                {
                    var cn = WireConns(tp, r);
                    if ((cn[0] == sin || cn[1] == sin) && (cn[0] == sout || cn[1] == sout)) solve = r;
                }
                wtiles[c.y * n + c.x, 0] = tp;
                wtiles[c.y * n + c.x, 1] = (solve + Random.Range(1, 4)) % 4;
                wireSolve[c] = solve;
            }
            wer = path[path.Count - 1].y;
            WiresTrace();
        }

        bool WiresTrace()
        {
            wlit.Clear();
            var pos = new Vector2Int(0, wsr);
            int came = 3;
            for (int i = 0; i <= wn * wn; i++)
            {
                if (pos.x < 0 || pos.y < 0 || pos.x >= wn || pos.y >= wn) break;
                var cn = WireConns(wtiles[pos.y * wn + pos.x, 0], wtiles[pos.y * wn + pos.x, 1]);
                if (cn[0] != came && cn[1] != came) break;
                wlit.Add(pos);
                int outS = cn[1] == came ? cn[0] : cn[1];
                if (pos.x == wn - 1 && outS == 1 && pos.y == wer) return true;
                pos += SIDE[outS];
                came = (outS + 2) % 4;
            }
            return false;
        }

        void WiresRotate(int x, int y)
        {
            if (wwon >= 0f) return;
            wtiles[y * wn + x, 1] = (wtiles[y * wn + x, 1] + 1) % 4;
            Sfx.Play("creak", 0.3f, 1.5f);
            if (WiresTrace()) { wwon = 0.9f; Sfx.Play("zap", 1f); }
        }

        // ---------------------------------------------------------------- drawing
        static Texture2D white, tri;
        GUIStyle sWarn;
        GUIStyle sBig, sMid, sText, sSmall, sCenter, sBtn;
        float uiScale = 1f;
        float VW { get { return Screen.width / uiScale; } }
        float VH { get { return Screen.height / uiScale; } }

        void Styles()
        {
            if (white == null) { white = new Texture2D(1, 1); white.SetPixel(0, 0, Color.white); white.Apply(); }
            if (tri == null)
            {
                tri = new Texture2D(64, 64, TextureFormat.RGBA32, false);
                for (int y = 0; y < 64; y++)
                    for (int x = 0; x < 64; x++)
                    {
                        float half = y * 0.5f;
                        bool inside = Mathf.Abs(x - 31.5f) <= half && y > 2;
                        bool bang = Mathf.Abs(x - 31.5f) < 3.5f && ((y > 22 && y < 46) || (y > 8 && y < 16));
                        tri.SetPixel(x, y, inside ? (bang ? Color.black : new Color(1f, 0.82f, 0.1f)) : new Color(0, 0, 0, 0));
                    }
                tri.Apply();
            }
            if (sBig != null) return;
            Font body = Resources.Load<Font>("Fonts/Poppins-Medium");
            Font bold = Resources.Load<Font>("Fonts/Poppins-Bold");
            sBig = new GUIStyle(GUI.skin.label) { fontSize = 64, alignment = TextAnchor.MiddleCenter, font = bold };
            sMid = new GUIStyle(GUI.skin.label) { fontSize = 26, alignment = TextAnchor.MiddleCenter, wordWrap = true, font = bold };
            sText = new GUIStyle(GUI.skin.label) { fontSize = 19, wordWrap = true, font = body };
            sSmall = new GUIStyle(GUI.skin.label) { fontSize = 15, wordWrap = true, font = body };
            sCenter = new GUIStyle(GUI.skin.label) { fontSize = 20, alignment = TextAnchor.MiddleCenter, wordWrap = true, font = body };
            sBtn = new GUIStyle(GUI.skin.button) { fontSize = 24, font = bold };
            sWarn = new GUIStyle(GUI.skin.label) { fontSize = 18, alignment = TextAnchor.MiddleLeft, font = bold };
        }

        // text settings (pause menu): size of subtitles/messages/objective, and switches to hide them
        public float textScale = 0.8f;
        public bool subsOn = true, objOn = true, hintsOn = true;
        // SESSION QF10: the objective is a 5 s notification now, not a permanent bar. The controls
        // line is an 8 s introduction at the start of the game. Both reset with every chapter.
        const float OBJ_SHOW = 5f;
        float objT, hudPlayT;
        string objLast = "";
        bool objForce = true;
        GUIStyle SubStyle() { return new GUIStyle(sCenter) { fontSize = Mathf.RoundToInt(20 * textScale) }; }
        float SubH() { return Mathf.Max(22f, 30f * textScale); }

        static void Box(Rect r, Color c)
        {
            var old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, white);
            GUI.color = old;
        }

        // QF13: subtitles - wrapped, never cut, soft dark backing (no outline/border); grows upward from the baseline
        void SubLbl(Rect r, string t, Color c)
        {
            var st = new GUIStyle(SubStyle()) { wordWrap = true, alignment = TextAnchor.LowerCenter };
            float hh = Mathf.Max(r.height, st.CalcHeight(new GUIContent(t), r.width - 24f) + 8f);
            var rr = new Rect(r.x, r.yMax - hh, r.width, hh);
            Box(new Rect(rr.x + 4, rr.y, rr.width - 8, rr.height), new Color(0f, 0f, 0f, 0.5f * c.a));
            var old = GUI.color; GUI.color = new Color(Mathf.Lerp(c.r, 1f, 0.55f), Mathf.Lerp(c.g, 1f, 0.55f), Mathf.Lerp(c.b, 1f, 0.55f), c.a);
            GUI.Label(new Rect(rr.x + 12, rr.y, rr.width - 24, rr.height - 3), t, st); GUI.color = old;
        }
        float SubTall(string t) { var st = new GUIStyle(SubStyle()) { wordWrap = true }; return Mathf.Max(SubH(), st.CalcHeight(new GUIContent(t), Screen.width * 0.8f - 24f) + 8f); }

        static void Lbl(Rect r, string t, GUIStyle s, Color c)
        {
            var old = GUI.color;
            GUI.color = new Color(0, 0, 0, c.a * 0.8f);
            GUI.Label(new Rect(r.x + 2, r.y + 2, r.width, r.height), t, s);
            GUI.color = c;
            GUI.Label(r, t, s);
            GUI.color = old;
        }

        // MX Mortem branding colours
        static readonly Color BRAND_RED = new Color(0.9f, 0.13f, 0.18f), BRAND_PURPLE = new Color(0.42f, 0.0f, 0.62f),
                              BRAND_CYAN = new Color(0.35f, 0.95f, 1f), BRAND_GOLD = new Color(1f, 0.8f, 0.3f);

        // the utility pack: the selected module and its own meter only, small, bottom centre
        void DrawStatStrip(float w, float h)
        {
            if (ViewModel.I == null || player == null) return;
            var vm = ViewModel.I;
            var chip = new GUIStyle(sSmall) { fontSize = 11, alignment = TextAnchor.MiddleCenter, wordWrap = false };
            float cw = 92f, gap = 6f;
            float x = w * 0.5f - (cw * 3f + gap * 2f) * 0.5f, y = h - 124f;
            for (int i = 1; i <= 3; i++)
            {
                bool on = (int)vm.tool == i;
                var r = new Rect(x + (i - 1) * (cw + gap), y, cw, 18f);
                Box(r, on ? new Color(0.10f, 0.06f, 0.14f, 0.85f) : new Color(0.04f, 0.03f, 0.06f, 0.4f));
                if (on) Box(new Rect(r.x, r.yMax - 2f, cw, 2f), BRAND_GOLD);
                Lbl(r, i + "  " + (i == 1 ? "MAGNET" : i == 2 ? "GRAPPLE" : "LASER"), chip, on ? new Color(1f, 0.93f, 0.7f) : new Color(1f, 1f, 1f, 0.32f));
            }
            float mw = 190f;
            var mr = new Rect(w * 0.5f - mw * 0.5f, y + 22f, mw, 6f);
            if (vm.tool == ViewModel.Tool.Laser)
            {
                float cwid = mr.width / Player.LASER_MAX;
                for (int i = 0; i < Player.LASER_MAX; i++)
                {
                    bool lit = i < player.laserShots;
                    Box(new Rect(mr.x + i * cwid, mr.y, cwid - 6f, mr.height), lit ? new Color(1f, 0.32f, 0.24f, 0.95f) : new Color(1f, 1f, 1f, 0.12f));
                }
            }
            else
            {
                Box(mr, new Color(0f, 0f, 0f, 0.55f));
                Box(new Rect(mr.x, mr.y, mr.width * Mathf.Clamp01(vm.Meter()), mr.height), vm.MeterColor());
            }
        }

        void Bar(float x, float y, string label, float frac, Color c)
        {
            const float BW = 230f;
            float f = Mathf.Clamp01(frac);
            Box(new Rect(x - 2, y - 1, BW + 4, 16), new Color(c.r, c.g, c.b, 0.3f));
            Box(new Rect(x, y, BW, 14), new Color(0.04f, 0.02f, 0.06f, 0.88f));
            Box(new Rect(x, y, BW * f, 14), c);
            Box(new Rect(x, y, BW * f, 4), new Color(1f, 1f, 1f, 0.22f));
            for (int i = 1; i < 10; i++) Box(new Rect(x + BW * i / 10f, y, 1, 14), new Color(0, 0, 0, 0.4f));
            if (f < 0.2f) Box(new Rect(x - 2, y - 1, BW + 4, 16), new Color(1f, 0.1f, 0.1f, 0.25f * (0.5f + 0.5f * Mathf.Sin(Time.time * 8f))));
            Lbl(new Rect(x + BW + 10, y - 4, 400, 22), label, sSmall, Color.Lerp(c, Color.white, 0.55f));
        }

        // the MX MORTEM wordmark: "MX" in red on a purple tag, "MORTEM" in white
        void Logo(float x, float y, float scale)
        {
            var big = new GUIStyle(sMid) { alignment = TextAnchor.MiddleLeft, fontSize = Mathf.RoundToInt(26 * scale), wordWrap = false };
            Box(new Rect(x, y, 46 * scale, 30 * scale), BRAND_PURPLE);
            Box(new Rect(x, y + 27 * scale, 46 * scale, 3 * scale), BRAND_GOLD);
            Lbl(new Rect(x + 5 * scale, y, 60 * scale, 30 * scale), "MX", big, BRAND_RED);
            Lbl(new Rect(x + 52 * scale, y, 200 * scale, 30 * scale), "MORTEM", big, Color.white);
        }

        // QF4: dead-tape static for the end of the intro - cheap grey bands, no shader, WebGL-safe
        void DrawStatic(float w, float h, float a)
        {
            for (int i = 0; i < 80; i++)
            {
                float y = Mathf.Repeat(i * 41.3f / h + Time.unscaledTime * 3f, 1f) * h;
                float g = 0.12f + 0.42f * Mathf.PerlinNoise(i * 0.73f, Time.unscaledTime * 9f);
                Box(new Rect(0, y, w, 2f + 7f * Mathf.PerlinNoise(i * 1.31f, Time.unscaledTime * 6f)), new Color(g, g, g, a));
            }
        }

        // VHS look for the intro: scanlines, a rolling tracking band, PLAY/SP on-screen text and a tape counter
        static Texture2D vhsLines;
        // QF8: the scanline texture on its own, so the title and the credits can use it without the OSD
        static void MakeVhsLines()
        {
            if (vhsLines != null) return;
            vhsLines = new Texture2D(1, 4, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Point };
            vhsLines.SetPixels(new[] { new Color(0, 0, 0, 0.35f), new Color(0, 0, 0, 0f), new Color(0, 0, 0, 0f), new Color(0, 0, 0, 0.12f) });
            vhsLines.Apply();
        }

        void DrawVhsOverlay(float w, float h, float t)
        {
            MakeVhsLines();
            GUI.DrawTextureWithTexCoords(new Rect(0, 0, w, h), vhsLines, new Rect(0, 0, 1, h / 3f));
            float band = Mathf.Repeat(t * 0.09f, 1.3f) * h - 0.15f * h;            // slow rolling tracking band
            for (int i = 0; i < 6; i++)
                Box(new Rect(0, band + i * 5f, w, 2f + 3f * Mathf.PerlinNoise(i, t * 7f)), new Color(1, 1, 1, 0.035f));
            var osd = new GUIStyle(sSmall) { alignment = TextAnchor.UpperLeft, fontSize = Mathf.RoundToInt(sSmall.fontSize * 1.5f), wordWrap = false };
            Color green = new Color(0.55f, 1f, 0.6f, Mathf.Repeat(t, 1f) < 0.85f ? 0.9f : 0.4f);
            Lbl(new Rect(40, 30, 300, 40), "PLAY \u25B6", osd, green);
            Lbl(new Rect(40, 64, 300, 40), "SP", osd, new Color(0.55f, 1f, 0.6f, 0.75f));
            int sec = Mathf.FloorToInt(t);
            var osdR = new GUIStyle(osd) { alignment = TextAnchor.UpperRight };
            Lbl(new Rect(w - 340, 30, 300, 40), string.Format("0:{0:00}:{1:00}", sec / 60, sec % 60), osdR, new Color(0.55f, 1f, 0.6f, 0.85f));
            Lbl(new Rect(w - 340, h - 90, 300, 40), "LIFE CO.  1991", osdR, new Color(0.55f, 1f, 0.6f, 0.6f));
        }

        // QF8: the ending's tape-tear - torn bands, chromatic jitter and static, no words on screen
        void DrawGlitch(float w, float h)
        {
            Box(new Rect(0, 0, w, h), Color.black);
            float t = Time.unscaledTime;
            DrawStatic(w, h, 0.22f + 0.22f * Mathf.PerlinNoise(t * 21f, 0.4f));
            for (int i = 0; i < 9; i++)
            {
                float y = Mathf.Repeat(t * 0.9f + i * 0.13f, 1f) * h;
                float tear = (Mathf.PerlinNoise(i * 3.1f, t * 12f) - 0.5f) * 110f;
                Box(new Rect(tear, y, w, 6f + 20f * Mathf.PerlinNoise(i * 1.7f, t * 9f)), new Color(0.9f, 0.9f, 0.95f, 0.18f));
                Box(new Rect(-tear, y + 4f, w, 3f), new Color(1f, 0.1f, 0.15f, 0.35f));
                Box(new Rect(tear * 0.5f, y + 7f, w, 3f), new Color(0.15f, 0.7f, 1f, 0.3f));
            }
            Box(new Rect(0, 0, w, h), new Color(0, 0, 0, 0.55f));
            // the last frame tearing: the wordmark ghosting red and cyan with the picture sliding out of it
            float j = (Mathf.PerlinNoise(t * 13f, 0.2f) - 0.5f) * 60f;
            var gb = new GUIStyle(sBig) { alignment = TextAnchor.MiddleCenter, fontSize = 64 };
            Lbl(new Rect(w * 0.5f + j - 5f, h * 0.44f, w, 90), "MX MORTEM", gb, new Color(1f, 0.1f, 0.15f, 0.55f));
            Lbl(new Rect(w * 0.5f - j + 5f, h * 0.44f, w, 90), "MX MORTEM", gb, new Color(0.15f, 0.7f, 1f, 0.45f));
            Lbl(new Rect(w * 0.5f, h * 0.44f + Mathf.Sin(t * 37f) * 5f, w, 90), "MX MORTEM", gb, new Color(0.95f, 0.93f, 0.9f, 0.85f));
        }

        // QF8: the credits - the cast, then THIRD_PARTY_ASSETS.md line for line, scrolling up
        void DrawCredits(float w, float h)
        {
            Box(new Rect(0, 0, w, h), new Color(0.012f, 0.008f, 0.016f));
            if (vhsLines == null) MakeVhsLines();
            if (vhsLines != null) GUI.DrawTextureWithTexCoords(new Rect(0, 0, w, h), vhsLines, new Rect(0, 0, 1, h / 3f));
            var ctr = new GUIStyle(sSmall) { alignment = TextAnchor.MiddleCenter, wordWrap = false };
            var head = new GUIStyle(sMid) { alignment = TextAnchor.MiddleCenter, fontSize = 26, wordWrap = false };
            float y = h - creditsT * CreditSpeed;
            for (int i = 0; i < CreditLines.Length; i++)
            {
                string ln = CreditLines[i];
                if (ln.Length > 0 && y > -40f && y < h + 40f)
                {
                    bool big = ln.StartsWith("#") || ln == "MX MORTEM" || ln == "VOICE CAST" || ln == "THIRD-PARTY ASSETS" ||
                               ln == "Animations: Mixamo (Adobe)" || ln == "Made with Unity" || ln == "a game by Adhi Paramkusham";
                    Lbl(new Rect(w * 0.06f, y, w * 0.88f, 34), ln.TrimStart('#', ' '),
                        big ? head : ctr, big ? new Color(0.95f, 0.2f, 0.24f) : new Color(0.9f, 0.87f, 0.82f));
                }
                y += CreditLineH;
            }
            Lbl(new Rect(0, h - 28, w, 22), "Esc to skip", sSmall, new Color(1f, 1f, 1f, 0.35f));
        }

        void OnGUI()
        {
            Styles();
            uiScale = Mathf.Max(0.5f, Screen.height / 720f);
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(uiScale, uiScale, 1f));
            float w = VW, h = VH;

            // The touch layer only draws what the current screen can use. Menus are pure
            // IMGUI; the generator's cord/crank need look/swipe; the panel needs clicks.
            if (state == "play" && !paused)
            {
                if (ui == "crank" && crankP != null && (GenStage() == 0 || GenStage() == 2))
                    PlatformInput.SetTouchOverlay(PlatformInput.OverlayLook);
                else if (ui == "")
                    PlatformInput.SetTouchOverlay(PlatformInput.OverlayGame);
                else
                    PlatformInput.SetTouchOverlay(PlatformInput.OverlayUi);
            }
            else if (paused) PlatformInput.SetTouchOverlay(PlatformInput.OverlayUi);
            else PlatformInput.SetTouchOverlay(PlatformInput.OverlayHidden);
            switch (state)
            {
                case "boot":
                    Lbl(new Rect(0, h - 40, w, 24), "ENTER to skip", sCenter, new Color(1, 1, 1, 0.3f));
                    return;
                case "title": DrawTitle(w, h); return;
                case "glitch": DrawGlitch(w, h); return;
                case "credits": DrawCredits(w, h); return;
                case "intro":
                    {
                        // SESSION QF4: the visuals follow intro_vo. The last pages tear and stutter from
                        // 41.2 s, the picture dies to static at 50.2 s, and MX MORTEM slams in at 50.66 s.
                        Box(new Rect(0, 0, w, h), Color.black);
                        float t = introT;
                        if (t >= INTRO_STATIC)
                        {
                            DrawStatic(w, h, 1f);
                            if (t >= INTRO_TITLE)
                            {
                                float k = Mathf.Clamp01((t - INTRO_TITLE) / 0.12f);          // the slam: 1.75x down to 1x
                                float sc = Mathf.Lerp(1.75f, 1f, k * k);
                                var big = new GUIStyle(sBig) { alignment = TextAnchor.MiddleCenter, fontSize = Mathf.RoundToInt(sBig.fontSize * sc) };
                                Lbl(new Rect(0, h * 0.4f, w, 100), "MX MORTEM", big, Color.white);
                                // QF5: the line sits UNDER the wordmark. At +64 it crossed the bottoms of
                                // the glyphs like a strike-through; the caps end ~+82, so it goes below them.
                                Box(new Rect(w * 0.5f - 150f * sc, h * 0.4f + 86f * sc, 300f * sc, 5), BRAND_RED);
                            }
                            return;
                        }
                        var pages = J.L(MXData.Story["INTRO"]);
                        string txt = introPage < pages.Count ? J.S(pages[introPage]) : "";
                        if (t >= INTRO_GLITCH)
                        {
                            // screen tear: chromatic ghosts, a stuttering line, torn bands sliding down
                            float j = 1f - Mathf.Clamp01((t - INTRO_GLITCH) / (INTRO_STATIC - INTRO_GLITCH));
                            int n = Mathf.Abs(Mathf.FloorToInt(t * 9f)) % 6;
                            string cut = txt;
                            if (n == 2 && cut.Length > 8) cut = cut.Substring(0, cut.Length / 2) + cut.Substring(cut.Length / 2);
                            if (n == 4) cut = cut.Replace("o", "0");
                            Lbl(new Rect(w * 0.15f + 3, h * 0.2f, w * 0.7f, h * 0.5f), cut, sMid, new Color(0.9f, 0.1f, 0.15f, 0.55f * j));
                            Lbl(new Rect(w * 0.15f - 3, h * 0.2f, w * 0.7f, h * 0.5f), cut, sMid, new Color(0.2f, 0.7f, 1f, 0.45f * j));
                            Lbl(new Rect(w * 0.15f, h * 0.2f + Mathf.Sin(t * 41f) * 6f, w * 0.7f, h * 0.5f), cut, sMid, new Color(0.9f, 0.88f, 0.8f));
                            for (int i = 0; i < 5; i++)
                            {
                                float y = Mathf.Repeat(t * 0.37f + i * 0.19f, 1f) * h;
                                Box(new Rect(0, y, w, 2 + i), new Color(1f, 1f, 1f, 0.1f * j));
                            }
                        }
                        else if (introPage < pages.Count)
                        {
                            float jx = (Mathf.PerlinNoise(t * 3f, 0.3f) - 0.5f) * 4f;   // tape wobble
                            Lbl(new Rect(w * 0.15f + jx + 1.5f, h * 0.2f, w * 0.7f, h * 0.5f), txt, sMid, new Color(0.9f, 0.15f, 0.2f, 0.25f));
                            Lbl(new Rect(w * 0.15f + jx, h * 0.2f, w * 0.7f, h * 0.5f), txt, sMid, new Color(0.9f, 0.88f, 0.8f));
                        }
                        DrawVhsOverlay(w, h, t);
                        Lbl(new Rect(0, h - 40, w, 24), "ENTER to skip to the title", sCenter, new Color(1, 1, 1, 0.35f));
                        return;
                    }
                case "card": DrawCard(w, h); return;
                case "cinema": DrawCinema(w, h); return;
                case "finale": DrawFinale(w, h); return;
                case "cutscene":
                    {
                        Box(new Rect(0, 0, w, h), new Color(0, 0, 0, 0.92f));
                        string who = CutSpeaker();
                        Color cc = who != "" ? MXData.KindColor(who) : new Color(0.95f, 0.88f, 0.8f);
                        Lbl(new Rect(w * 0.12f, h * 0.35f, w * 0.76f, h * 0.3f), CutText(), sMid, cc);
                    }
                    Lbl(new Rect(0, h - 60, w, 30), "ENTER to skip", sSmall, new Color(1, 1, 1, 0.4f));
                    return;

                case "end":
                    {
                        Box(new Rect(0, 0, w, h), Color.black);
                        Lbl(new Rect(0, h * 0.2f, w, 70), "THE END", sBig, new Color(0.85f, 0.1f, 0.12f));
                        Lbl(new Rect(0, h * 0.36f, w, 40), "MX MORTEM", sMid, new Color(1f, 0.6f, 0.8f));
                        Lbl(new Rect(w * 0.15f, h * 0.48f, w * 0.7f, 100), "Saldgs fell into the dark beneath Life Co.\nAllas got what she wanted. Somewhere far below, a TV screen flickers back on.", sCenter, new Color(0.9f, 0.88f, 0.8f));
                        Lbl(new Rect(0, h - 70, w, 30), "Thanks for playing MX MORTEM.  ENTER to return to the title.", sCenter, Color.gray);
                        return;
                    }
            }
            if (!paused)
            {
                if (state != "dead") DrawHUD(w, h);   // no HUD while an MX is killing you
                if (ui == "vellum") DrawVellumWheel(w, h);
                DrawMechUI(w, h);
            }
            if (fadeA > 0.001f) Box(new Rect(0, 0, w, h), new Color(0, 0, 0, fadeA));
            if (state == "dead") DrawDeath(w, h);
            if (paused) { if (gfxOpen) { Box(new Rect(0, 0, w, h), new Color(0.03f, 0.0f, 0.05f, 0.9f)); DrawGfx(w, h); } else DrawPause(w, h); }
            DrawFpsCounter(w);
        }

        // the finale: no HUD, just the crosshair, subtitles, the big prompt and the fade
        void DrawFinale(float w, float h)
        {
            Box(new Rect(w * 0.5f - 2f, h * 0.5f - 2f, 4f, 4f), new Color(1f, 1f, 1f, 0.8f));
            if (subsOn && subT > 0f)
            {
                Color sc = MXData.KindColor(subWho);
                SubLbl(new Rect(w * 0.1f, h - 150 + SubH(), w * 0.8f, SubH()), MXData.Name(subWho) + ": " + sub, new Color(sc.r, sc.g, sc.b, Mathf.Clamp01(subT)));
            }
            if (subsOn && msgT > 0f) SubLbl(new Rect(w * 0.1f, h - 110 + SubH(), w * 0.8f, SubH()), msg, new Color(msgCol.r, msgCol.g, msgCol.b, Mathf.Clamp01(msgT)));
            if (finPrompt != "")
            {
                float a = 0.65f + 0.35f * Mathf.Sin(Time.unscaledTime * 8f);
                Box(new Rect(w * 0.18f, h * 0.68f, w * 0.64f, 54), new Color(0.35f, 0f, 0.5f, 0.75f));
                Lbl(new Rect(w * 0.18f, h * 0.68f, w * 0.64f, 54), finPrompt, sMid, new Color(1f, 0.9f, 0.4f, a));
            }
            if (fadeA > 0.001f) Box(new Rect(0, 0, w, h), new Color(0, 0, 0, fadeA));
        }

        // SESSION QF8: the title menu. Resources/UI/title_bg.png already carries the MX MORTEM logo and
        // Omega, so nothing is drawn over the art but the VHS flicker, three buttons bottom-left and the
        // settings page when OPTIONS is open.
        static Texture2D titleTex;
        static GUIStyle menuStyle;

        void DrawTitle(float w, float h)
        {
            Box(new Rect(0, 0, w, h), Color.black);
            if (titleTex == null) titleTex = Resources.Load<Texture2D>("UI/title_bg");
            if (titleTex != null)
            {
                // aspect-fill: the art covers the screen and is cropped, never stretched
                float sa = (float)titleTex.width / Mathf.Max(1, titleTex.height), sr = w / h;
                Rect r = sa > sr ? new Rect((w - h * sa) * 0.5f, 0, h * sa, h) : new Rect(0, (h - w / sa) * 0.5f, w, w / sa);
                GUI.DrawTexture(r, titleTex, ScaleMode.StretchToFill, false);
            }
            // the tape is still running over it: scanlines, a slow rolling band and a faint flicker
            if (vhsLines == null) MakeVhsLines();
            if (vhsLines != null) GUI.DrawTextureWithTexCoords(new Rect(0, 0, w, h), vhsLines, new Rect(0, 0, 1, h / 3f));
            float band = Mathf.Repeat(Time.unscaledTime * 0.07f, 1.3f) * h - 0.15f * h;
            for (int i2 = 0; i2 < 5; i2++)
                Box(new Rect(0, band + i2 * 6f, w, 2f + 2f * Mathf.PerlinNoise(i2, Time.unscaledTime * 4f)), new Color(1, 1, 1, 0.03f));
            Box(new Rect(0, 0, w, h), new Color(0, 0, 0, 0.04f + 0.05f * Mathf.PerlinNoise(Time.unscaledTime * 7f, 1.7f)));

            // OPTIONS: the pause menu's settings page, with BACK/RESUME returning to the menu
            if (paused)
            {
                // OPTIONS opens the game's own settings page (its RESUME button is the way back to the menu)
                Box(new Rect(0, 0, w, h), new Color(0.03f, 0f, 0.05f, 0.93f));
                if (gfxOpen) DrawGfx(w, h); else DrawPause(w, h);
                if (PlatformUI.Button(new Rect(w - 210, h - 118, 195, 34), "BACK TO MENU", sBtn)) { paused = false; gfxOpen = false; }
                Lbl(new Rect(0, h - 26, w, 22), "Esc to go back", sSmall, new Color(0.7f, 0.6f, 0.85f));
                return;
            }

            if (menuStyle == null)
                menuStyle = new GUIStyle(sBtn) { alignment = TextAnchor.MiddleLeft, fontSize = 26, wordWrap = false };
            // the project runs on the Input System, so UnityEngine.Input throws; Event.current is the GUI mouse
            Vector2 mp = GUI.matrix.inverse.MultiplyPoint3x4(Event.current.mousePosition);
            float bx = w * 0.06f, by = h * 0.30f, bw = 300f, bh = 44f;
            bool hasSave = Game.HasSave();
            var names = hasSave ? new[] { "CONTINUE", "NEW GAME", "OPTIONS", "CREDITS" } : new[] { "PLAY", "OPTIONS", "CREDITS" };
            var acts = hasSave ? new[] { "continue", "play", "options", "credits" } : new[] { "play", "options", "credits" };
            for (int i2 = 0; i2 < names.Length; i2++)
            {
                string nm = names[i2];
                var rr = new Rect(bx, by + i2 * (bh + 12f), bw, bh);
                bool over = rr.Contains(mp) || PlatformUI.IsFocused(rr);
                Box(rr, new Color(0.05f, 0.01f, 0.07f, over ? 0.85f : 0.55f));
                Box(new Rect(rr.x, rr.y, 4, rr.height), over ? BRAND_GOLD : BRAND_RED);
                Lbl(new Rect(rr.x + 18, rr.y, rr.width - 20, rr.height), nm, menuStyle, over ? Color.white : new Color(0.86f, 0.8f, 0.92f));
                if (PlatformUI.Button(rr, GUIContent.none, GUIStyle.none)) menuAction = acts[i2];
            }
            Lbl(new Rect(bx, by + (hasSave ? 4 : 3) * (bh + 12f) + 16f, 480, 24), "ENTER / click     LIFE CO.  1991", sSmall, new Color(0.75f, 0.65f, 0.88f, 0.85f));
        }

        void DrawMechUI(float w, float h)
        {
            if (state != "play") return;
            if (ui == "crank" && crankP != null && GenStage() == 0)
            {
                // the pull cord: a handle you yank down
                float cx = w * 0.5f, top = h * 0.28f, len = h * 0.34f;
                Box(new Rect(0, 0, w, h), new Color(0, 0, 0, 0.35f));
                Box(new Rect(cx - 90, top - 70, 180, 60), new Color(0.55f, 0.18f, 0.12f, 0.95f));
                Lbl(new Rect(cx - 90, top - 70, 180, 60), "ENGINE", sMid, new Color(1f, 0.85f, 0.5f));
                float hy = top + len * cordShow;
                Box(new Rect(cx - 2, top - 10, 4, hy - top + 10), new Color(0.85f, 0.85f, 0.8f, 0.95f));
                Box(new Rect(cx - 50, hy, 100, 22), new Color(0.12f, 0.12f, 0.14f, 1f));
                Box(new Rect(cx - 46, hy + 4, 92, 14), new Color(1f, 0.8f, 0.2f, 1f));
                for (int i = 0; i < 3; i++) Box(new Rect(cx - 50 + i * 40, top + len + 70, 20, 20), i < cordGood ? new Color(0.3f, 1f, 0.45f) : new Color(0.25f, 0.25f, 0.28f));
                Lbl(new Rect(0, top - 140, w, 34), "STEP 1/3: YANK THE CORD - drag the mouse DOWN hard and fast", sMid, new Color(1f, 0.85f, 0.3f));
                Lbl(new Rect(0, top + len + 100, w, 26), "3 good pulls to start it. It's loud.   (E to let go)", sSmall, new Color(1f, 0.5f, 0.45f, 0.6f + 0.4f * Mathf.Sin(Time.time * 6f)));
                return;
            }
            if (ui == "crank" && crankP != null && GenStage() == 1)
            {
                // the control panel: click the red (off) buttons until all are green
                float pw = 520, ph = 400, px = w * 0.5f - pw * 0.5f, py = h * 0.5f - ph * 0.5f;
                Box(new Rect(0, 0, w, h), new Color(0, 0, 0, 0.45f));
                Box(new Rect(px, py, pw, ph), new Color(0.16f, 0.17f, 0.2f, 0.97f));
                Box(new Rect(px, py, pw, 6), new Color(1f, 0.8f, 0.2f));
                Lbl(new Rect(px, py + 12, pw, 34), "STEP 2/3: SWITCH ON EVERY BUTTON", sMid, new Color(1f, 0.85f, 0.3f));
                for (int i = 0; i < genBtns.Length; i++)
                {
                    var r = new Rect(px + 40 + (i % 4) * 112, py + 70 + (i / 4) * 100, 88, 76);
                    Box(new Rect(r.x - 4, r.y - 4, r.width + 8, r.height + 8), new Color(0.06f, 0.06f, 0.07f));
                    Box(r, genBtns[i] ? new Color(0.25f, 0.95f, 0.4f) : new Color(0.9f, 0.15f, 0.12f, 0.75f + 0.25f * Mathf.Sin(Time.time * 7f + i)));
                    Lbl(r, genBtns[i] ? "ON" : "OFF", sMid, new Color(0.05f, 0.05f, 0.05f));
                    if (PlatformUI.Button(r, "", GUIStyle.none)) PressGenButton(i);
                }
                Lbl(new Rect(px, py + ph - 44, pw, 30), "Click the red ones. Clicking a green one turns it back OFF.   (E to let go)", sSmall, new Color(0.8f, 0.85f, 0.9f));
                return;
            }
            if (ui == "crank" && crankP != null)
            {
                float cx = w * 0.5f, cy = h * 0.5f, R = Mathf.Min(w, h) * 0.18f;
                Box(new Rect(0, 0, w, h), new Color(0, 0, 0, 0.35f));
                for (int i = 0; i < 48; i++)
                {
                    float a = i / 48f * Mathf.PI * 2f;
                    Box(new Rect(cx + Mathf.Cos(a) * R - 3, cy - Mathf.Sin(a) * R - 3, 6, 6), new Color(0.8f, 0.8f, 0.85f, 0.55f));
                }
                float hx = cx + Mathf.Cos(crankA) * R, hy = cy - Mathf.Sin(crankA) * R;
                for (int i = 0; i < 12; i++) { float k = i / 12f; Box(new Rect(cx + (hx - cx) * k - 4, cy + (hy - cy) * k - 4, 8, 8), new Color(0.3f, 0.3f, 0.33f, 0.9f)); }
                Box(new Rect(hx - 16, hy - 16, 32, 32), new Color(1f, 0.8f, 0.2f, 0.95f));
                Box(new Rect(cx - 10, cy - 10, 20, 20), new Color(0.4f, 0.4f, 0.45f, 1f));
                float prog = crankProg.ContainsKey(crankP.id) ? crankProg[crankP.id] : 0f;
                Box(new Rect(cx - 220, cy + R + 40, 440, 22), new Color(0.1f, 0.1f, 0.12f, 0.9f));
                Box(new Rect(cx - 218, cy + R + 42, 436 * prog, 18), Color.Lerp(new Color(1f, 0.3f, 0.2f), new Color(0.3f, 1f, 0.45f), prog));
                Lbl(new Rect(0, cy - R - 90, w, 34), "STEP 3/3: SPIN THE MOUSE IN CIRCLES TO CRANK!", sMid, new Color(1f, 0.85f, 0.3f));
                Lbl(new Rect(0, cy + R + 70, w, 26), "It's loud. MXs will hear you.   (E to let go)", sSmall, new Color(1f, 0.5f, 0.45f, 0.6f + 0.4f * Mathf.Sin(Time.time * 6f)));
                return;
            }
            if (tutText != "" && hudPlayT <= 8f)
            {
                float a = 0.75f + 0.25f * Mathf.Sin(Time.time * 4f);
                var ts = new GUIStyle(sMid) { fontSize = 22, wordWrap = false };
                float tw = Mathf.Min(w - 40, ts.CalcSize(new GUIContent(tutText)).x + 50);
                if (tw >= w - 40) ts.wordWrap = true;
                float th2 = ts.wordWrap ? 70f : 46f;
                Box(new Rect(w * 0.5f - tw / 2, h * 0.18f, tw, th2), new Color(0.12f, 0.02f, 0.18f, 0.85f));
                Box(new Rect(w * 0.5f - tw / 2, h * 0.18f, 4, th2), new Color(1f, 0.8f, 0.2f, 1f));
                Lbl(new Rect(w * 0.5f - tw / 2 + 10, h * 0.18f, tw - 20, th2), tutText, ts, new Color(1f, 0.92f, 0.6f, a));
            }
            if (aimHook != null)
            {
                float a = 0.6f + 0.4f * Mathf.Sin(Time.time * 10f);
                foreach (var o in new[] { new Vector2(-14, 0), new Vector2(10, 0), new Vector2(0, -14), new Vector2(0, 10) })
                    Box(new Rect(w * 0.5f + o.x - 2, h * 0.5f + o.y - 2, o.x == 0 ? 4 : 6, o.y == 0 ? 4 : 6), new Color(0.4f, 1f, 0.5f, a));
            }
        }

        // the part title fading in over the game (replaces the old "press ENTER" card)
        void DrawBanner(float w, float h)
        {
            float a = Mathf.Clamp01(bannerT / 1.5f) * Mathf.Clamp01((7f - bannerT) / 1f);
            Box(new Rect(0, h * 0.26f, w, 150), new Color(0.05f, 0f, 0.08f, 0.55f * a));
            Box(new Rect(0, h * 0.26f, w, 3), new Color(BRAND_GOLD.r, BRAND_GOLD.g, BRAND_GOLD.b, a));
            Box(new Rect(0, h * 0.26f + 147, w, 3), new Color(BRAND_GOLD.r, BRAND_GOLD.g, BRAND_GOLD.b, a));
            Lbl(new Rect(0, h * 0.26f + 8, w, 34), J.GS(ch, "name"), sMid, new Color(0.8f, 0.8f, 0.8f, a));
            Lbl(new Rect(0, h * 0.26f + 40, w, 70), J.GS(ch, "title"), sBig, new Color(0.95f, 0.18f, 0.22f, a));
            Lbl(new Rect(w * 0.15f, h * 0.26f + 108, w * 0.7f, 34), J.GS(ch, "tip"), sSmall, new Color(0.6f, 0.85f, 1f, a));
        }

        void DrawCard(float w, float h)
        {
            Box(new Rect(0, 0, w, h), new Color(0, 0, 0, 0.92f));
            Lbl(new Rect(0, h * 0.16f, w, 40), J.GS(ch, "name"), sMid, new Color(0.75f, 0.75f, 0.75f));
            Lbl(new Rect(0, h * 0.16f + 40, w, 80), J.GS(ch, "title"), sBig, new Color(0.9f, 0.15f, 0.2f));
            Lbl(new Rect(w * 0.18f, h * 0.38f, w * 0.64f, 160), J.GS(ch, "card"), sCenter, new Color(0.9f, 0.88f, 0.8f));
            Lbl(new Rect(w * 0.18f, h * 0.62f, w * 0.64f, 60), J.GS(ch, "tip"), sCenter, new Color(0.6f, 0.85f, 1f));
            Lbl(new Rect(0, h - 90, w, 30), "Press ENTER to begin", sCenter, new Color(1, 1, 1, 0.5f + 0.5f * Mathf.Sin(Time.time * 3f)));
        }

        void DrawHUD(float w, float h)
        {
            if (needClickLock && state == "play" && !paused) Lbl(new Rect(0, h * 0.5f + 40f, w, 30), "CLICK to lock the mouse back onto the crosshair", sMid, new Color(1f, 1f, 1f, 0.8f));
            if (player.hidden)
            {
                // looking out through the locker slits
                for (int i = 0; i < 9; i++) Box(new Rect(0, i * h / 9f, w, h / 9f - 26), new Color(0.02f, 0.03f, 0.04f, 0.97f));
                Lbl(new Rect(0, h * 0.85f, w, 30), "Hiding. Hold your breath... E to leave.", sCenter, new Color(0.6f, 0.8f, 1f));
            }
            if (ui == "cams") { DrawCams(w, h); DrawWarnings(w); return; }   // the camera screen takes over: no game HUD on top

            // branded HUD panel (top left)
            Box(new Rect(6, 6, 480, 76), new Color(0.06f, 0.02f, 0.09f, 0.55f));
            Box(new Rect(6, 6, 4, 76), BRAND_RED);
            Box(new Rect(6, 81, 480, 1), new Color(BRAND_GOLD.r, BRAND_GOLD.g, BRAND_GOLD.b, 0.5f));
            Logo(16, 10, 0.9f);
            Lbl(new Rect(170, 10, 320, 28), J.GS(ch, "name") + "  |  " + J.GS(ch, "title"), new GUIStyle(sSmall) { alignment = TextAnchor.MiddleLeft, wordWrap = false }, new Color(0.9f, 0.85f, 1f));
            DrawWarnings(w);
            float y = 50;
            DrawStatStrip(w, h);
            // inventory
            float ix = 16;
            Lbl(new Rect(ix, y, 100, 22), "Inventory:", sSmall, Color.white);
            ix += 80;
            foreach (var c in cards) { Box(new Rect(ix, y + 4, 22, 14), CardCol(c)); ix += 26; }
            string bits = "";
            foreach (var pn in parts) bits += "[" + PartName(pn) + "] ";
            if (toys > 0) bits += "[Toys x" + toys + "] ";
            if (bone) bits += "[Squeaky Bone] ";
            if (Flag("got_mask")) bits += "[Mask: " + (player.maskOn ? "ON" : "off") + "] ";
            if (fuses > 0 && !Flag("power_on")) bits += "[Fuses x" + fuses + "] ";
            if (Flag("got_exitkey")) bits += "[Master key] ";
            bits += "[Tapes " + tapes + "/" + J.L(J.Get(ch, "tapes")).Count + "]";
            Lbl(new Rect(ix + 4, y, 900, 22), bits, sSmall, Color.white);
            y += 28;
            if (player.handsCharge > 0f) { Bar(16, y, "HANDS CHARGED - " + Mathf.CeilToInt(player.handsCharge) + "s", player.handsCharge / player.handsMax, new Color(1f, 0.9f, 0.2f, 0.7f + 0.3f * Mathf.Sin(Time.time * 10f))); y += 20; }
            if (Flag("got_mask") && (player.maskOn || player.maskTime < Player.MASK_MAX)) { Bar(16, y, player.maskOn ? "MASK ON - " + Mathf.CeilToInt(player.maskTime) + "s  (pups can't see you)" : (player.maskTime < Player.MASK_MAX * 0.2f ? "MASK - FILTER CLOGGED" : "MASK - CLEARING"), player.maskTime / Player.MASK_MAX, player.maskOn ? new Color(0.75f, 0.45f, 1f) : new Color(0.45f, 0.3f, 0.6f)); y += 18; }
            if (player.sneaking) { Lbl(new Rect(16, y, 400, 22), "Sneaking", sSmall, new Color(0.6f, 0.85f, 1f)); y += 20; }
            if (player.fear > 50f) { Bar(16, y, "FEAR", player.fear / 100f, new Color(0.8f, 0.1f, 0.15f)); y += 20; }
            if (InOffice() && !OfficeLockedByStory())
            {
                Bar(16, y, "OFFICE DOOR " + (officeShut ? "SHUT" : "OPEN") + " - POWER", officePower / 100f, officeShut ? new Color(0.4f, 1f, 0.5f) : new Color(0.5f, 0.6f, 0.7f)); y += 18;
                Lbl(new Rect(16, y, 500, 22), "Cameras are free in here (hold C). Your flashlight recharges.", sSmall, new Color(0.7f, 0.85f, 0.9f)); y += 20;
                if (officeWarn != "") Lbl(new Rect(16, y, 600, 26), officeWarn, sText, new Color(1f, 0.35f, 0.3f, 0.6f + 0.4f * Mathf.Sin(Time.time * 9f)));
            }
            if (chaseMode) Lbl(new Rect(0, 12, w - 16, 30), "CHASE!", new GUIStyle(sMid) { alignment = TextAnchor.MiddleRight }, new Color(1f, 0.2f, 0.2f, 0.6f + 0.4f * Mathf.Sin(Time.time * 8f)));

            // crosshair, prompt, lever progress
            if (ui == "" && !player.hidden)
            {
                var cc = new Color(1f, 1f, 1f, 0.55f);
                Box(new Rect(w / 2 - 1.5f, h / 2 - 1.5f, 3, 3), cc);
                Box(new Rect(w / 2 - 10, h / 2 - 0.5f, 5, 1), cc); Box(new Rect(w / 2 + 5, h / 2 - 0.5f, 5, 1), cc);
                Box(new Rect(w / 2 - 0.5f, h / 2 - 10, 1, 5), cc); Box(new Rect(w / 2 - 0.5f, h / 2 + 5, 1, 5), cc);
            }
            bool canUse = ui == "" && !player.hidden && (PromptText() != "" || LookDoor() != null);
            if (canUse)
            {
                // a small pulsing ring and dot: "you can use this"
                float pz = 1f + Mathf.Sin(Time.time * 5f) * 0.12f;
                float r = 15f * pz;
                var ic = new Color(1f, 0.85f, 0.35f, 0.9f);
                for (int i = 0; i < 24; i++)
                {
                    float a = i / 24f * Mathf.PI * 2f;
                    Box(new Rect(w / 2 + Mathf.Cos(a) * r - 1.5f, h / 2 + Mathf.Sin(a) * r - 1.5f, 3, 3), ic);
                }
                Box(new Rect(w / 2 - 3f, h / 2 - 3f, 6, 6), ic);
            }
            foreach (var lv in levers)
                if (!lv.done && lv.prog > 0f) { Box(new Rect(w / 2 - 100, h * 0.66f, 200, 10), new Color(0, 0, 0, 0.6f)); Box(new Rect(w / 2 - 100, h * 0.66f, 200 * lv.prog / lv.hold, 10), Color.yellow); }

            // SESSION QF10: the objective bar used to sit at the bottom of the screen for the whole
            // game. It now fades in for ~5 s when the objective changes (or a chapter starts) and then
            // fades out; the controls line shows for ~8 s at the start of the game only. When neither
            // is showing, subtitles drop into the space they leave, so nothing covers stamina, the
            // tool strip or the laser ammo.
            hudPlayT += Time.deltaTime;
            string obj = Objective();
            if (!objOn) { objT = 0f; objLast = obj; objForce = false; }
            else if (objForce || obj != objLast) { objLast = obj; objT = OBJ_SHOW; objForce = false; }
            float objA = objT > 0f ? Mathf.Clamp01((OBJ_SHOW - objT) / 0.35f) * Mathf.Clamp01(objT / 0.6f) : 0f;
            if (objT > 0f) objT -= Time.deltaTime;
            bool ctrlOn = hintsOn && chapter == 0 && hudPlayT < 8.5f;
            float ctrlA = ctrlOn ? Mathf.Clamp01(hudPlayT / 0.4f) * Mathf.Clamp01((8.5f - hudPlayT) / 0.8f) : 0f;

            // subtitles and messages
            if (PlatformInput.TouchUi)
            {
                // The touch controls own the bottom of the screen. Put narrative
                // text below the inventory/objective strip instead of under the
                // D-pad, tool strip and action buttons.
                float ty = 110f;
                bool hasSub = subsOn && subT > 0f && sub != "";
                // a dialogue line and a system message can fire together; show the dialogue, not both on top of each other
                if (hasSub)
                {
                    string full = MXData.Name(subWho) + ": " + sub;
                    float sh = SubTall(full);
                    Color sc = MXData.KindColor(subWho);
                    SubLbl(new Rect(w * 0.1f, ty, w * 0.8f, sh), full, new Color(sc.r, sc.g, sc.b, Mathf.Clamp01(subT)));
                    ty += sh + 4f;
                }
                if (subsOn && msgT > 0f && msg != "" && !hasSub)
                    SubLbl(new Rect(w * 0.1f, ty, w * 0.8f, SubTall(msg)), msg, new Color(msgCol.r, msgCol.g, msgCol.b, Mathf.Clamp01(msgT)));
            }
            else
            {
                float baseY = objA > 0.01f ? h - 96 : (ctrlA > 0.01f ? h - 40 : h - 14);
                // a dialogue line and a system message can fire together; show the dialogue, not both on top of each other
                if (subsOn && msgT > 0f && msg != "" && !(subsOn && subT > 0f && sub != "")) { baseY -= SubTall(msg); SubLbl(new Rect(w * 0.1f, baseY, w * 0.8f, SubTall(msg)), msg, new Color(msgCol.r, msgCol.g, msgCol.b, Mathf.Clamp01(msgT))); }
                if (subsOn && subT > 0f && sub != "")
                {
                    string full = MXData.Name(subWho) + ": " + sub;
                    float sh = SubTall(full);
                    baseY -= sh + 4f;
                    Color sc = MXData.KindColor(subWho);
                    SubLbl(new Rect(w * 0.1f, baseY, w * 0.8f, sh), full, new Color(sc.r, sc.g, sc.b, Mathf.Clamp01(subT)));
                }
            }
            if (objA > 0.01f)
            {
                var objStyle = new GUIStyle(sText) { alignment = TextAnchor.MiddleLeft, wordWrap = false, fontSize = Mathf.RoundToInt(19 * Mathf.Min(1f, textScale + 0.1f)) };
                float ow = Mathf.Min(w - 150, objStyle.CalcSize(new GUIContent(obj)).x + 150);
                // The touch action cluster owns the bottom-right corner. On touch,
                // put the objective under the inventory strip instead of letting the
                // LIGHT/GRAB buttons sit underneath it.
                float objY = PlatformInput.TouchUi ? 72f : h - 70f;
                Box(new Rect(10, objY, ow, 32), new Color(0.06f, 0.02f, 0.09f, 0.65f * objA));
                Box(new Rect(10, objY, 112, 32), new Color(BRAND_PURPLE.r, BRAND_PURPLE.g, BRAND_PURPLE.b, objA));
                Box(new Rect(10, objY + 30, ow, 2), new Color(BRAND_GOLD.r, BRAND_GOLD.g, BRAND_GOLD.b, 0.6f * objA));
                Lbl(new Rect(18, objY, 110, 32), "OBJECTIVE", new GUIStyle(sSmall) { alignment = TextAnchor.MiddleLeft, wordWrap = false, font = sMid.font }, new Color(BRAND_GOLD.r, BRAND_GOLD.g, BRAND_GOLD.b, objA));
                Lbl(new Rect(132, objY, ow - 130, 32), obj, objStyle, new Color(1f, 0.93f, 0.7f, objA));
            }
            Lbl(new Rect(w * 0.5f - 260, 8, 520, 22), "LIFE CO.  -  TOYS THAT LOVE YOU BACK", new GUIStyle(sSmall) { alignment = TextAnchor.MiddleCenter, wordWrap = false }, new Color(0.8f, 0.6f, 1f, 0.35f));
            if (ctrlA > 0.01f)
            {
                string hint = PlatformInput.TouchUi
                    ? "STICK move | DRAG look | TAP buttons"
                    : "WASD move | Shift sprint | Space jump | Ctrl sneak | E use | F light | 1/2/3 switch tool | Right-click use tool | Q throw | M mask | Hold C cams | Tab/P pause";
                Lbl(new Rect(16, h - 34, w - 32, 22), hint, sSmall, new Color(0.7f, 0.7f, 0.7f, 0.8f * ctrlA));
            }

            switch (ui)
            {
                case "note": DrawNote(w, h, noteTitle, noteText); break;
                case "book": DrawBook(w, h); break;
                case "tape":
                    {
                        var tp = J.D(MXData.Story["TAPES"]);
                        var t = J.L(J.Get(tp, tapeId.ToString()));
                        DrawNote(w, h, t.Count > 0 ? J.S(t[0]) : "VHS tape", t.Count > 1 ? J.S(t[1]) : "");
                    }
                    break;
                case "keypad": DrawKeypad(w, h); break;
                case "simon": DrawSimon(w, h); break;
                case "wires": DrawWires(w, h); break;
            }
        }

        void DrawNote(float w, float h, string title, string text)
        {
            var r = new Rect(w / 2 - 330, h / 2 - 220, 660, 440);
            Box(new Rect(0, 0, w, h), new Color(0, 0, 0, 0.6f));
            Box(r, new Color(0.93f, 0.9f, 0.8f));
            Lbl(new Rect(r.x + 30, r.y + 20, r.width - 60, 40), title, new GUIStyle(sMid) { alignment = TextAnchor.MiddleLeft }, new Color(0.2f, 0.15f, 0.1f));
            var old = GUI.color;
            GUI.color = new Color(0.15f, 0.12f, 0.1f);
            GUI.Label(new Rect(r.x + 30, r.y + 75, r.width - 60, r.height - 120), text, sText);
            GUI.color = old;
            GUI.Label(new Rect(r.x + 30, r.yMax - 40, r.width - 60, 30), "E / ENTER to close", sSmall);
        }

        void DrawKeypad(float w, float h)
        {
            var r = new Rect(w / 2 - 160, h / 2 - 250, 320, 480);
            Box(r, new Color(0.12f, 0.13f, 0.15f, 0.97f));
            Box(new Rect(r.x + 20, r.y + 20, 280, 70), keyErr > 0f ? new Color(0.5f, 0.05f, 0.05f) : new Color(0.05f, 0.2f, 0.08f));
            Lbl(new Rect(r.x + 20, r.y + 20, 280, 70), keyEntry.PadRight(4, '_'), sBig, new Color(0.4f, 1f, 0.5f));
            string[] keys = { "1", "2", "3", "4", "5", "6", "7", "8", "9", "C", "0", "OK" };
            for (int i = 0; i < 12; i++)
            {
                var b = new Rect(r.x + 20 + (i % 3) * 95, r.y + 110 + (i / 3) * 80, 85, 70);
                if (PlatformUI.Button(b, keys[i], sBtn)) KeypadPress(keys[i]);
            }
            Lbl(new Rect(r.x, r.yMax - 40, r.width, 30), "Number keys work too. Esc to leave.", sSmall, Color.gray);
        }

        void DrawSimon(float w, float h)
        {
            var r = new Rect(w / 2 - 220, h / 2 - 260, 440, 500);
            Box(r, new Color(0.1f, 0.1f, 0.12f, 0.97f));
            Color[] c = { new Color(0.9f, 0.2f, 0.2f), new Color(0.2f, 0.8f, 0.3f), new Color(0.2f, 0.4f, 0.95f), new Color(1f, 0.85f, 0.2f) };
            for (int i = 0; i < 4; i++)
            {
                var b = new Rect(r.x + 30 + (i % 2) * 195, r.y + 30 + (i / 2) * 195, 185, 185);
                Box(b, simonLit == i ? Color.Lerp(c[i], Color.white, 0.5f) : c[i] * 0.55f);
                Lbl(b, (i + 1).ToString(), sBig, new Color(1, 1, 1, 0.4f));
                if (PlatformUI.Button(b, "", GUIStyle.none)) SimonPress(i);
            }
            Lbl(new Rect(r.x + 20, r.yMax - 80, r.width - 40, 60), simonMsg, sCenter, Color.white);
        }

        void DrawWires(float w, float h)
        {
            float cs = 90f;
            float gw = wn * cs;
            var r = new Rect(w / 2 - gw / 2 - 40, h / 2 - gw / 2 - 70, gw + 80, gw + 150);
            Box(r, new Color(0.1f, 0.1f, 0.12f, 0.97f));
            float ox = r.x + 40, oy = r.y + 60;
            Lbl(new Rect(r.x, r.y + 12, r.width, 36), vwE != null ? "VELLUM HAS YOU - fix the wiring! " + Mathf.Max(0f, vwT).ToString("0") + "s" : "Rotate the wires to connect power (click tiles)", sCenter, Color.white);
            Box(new Rect(ox - 30, oy + wsr * cs + cs / 2 - 8, 30, 16), new Color(1f, 0.85f, 0.2f));
            Box(new Rect(ox + gw, oy + wer * cs + cs / 2 - 8, 30, 16), wwon >= 0f ? new Color(0.3f, 1f, 0.4f) : new Color(0.5f, 0.5f, 0.5f));
            for (int y = 0; y < wn; y++)
                for (int x = 0; x < wn; x++)
                {
                    var b = new Rect(ox + x * cs, oy + y * cs, cs - 4, cs - 4);
                    Box(b, new Color(0.2f, 0.21f, 0.24f));
                    bool lit = wlit.Contains(new Vector2Int(x, y));
                    Color lc = lit ? (wwon >= 0f ? new Color(0.3f, 1f, 0.4f) : new Color(1f, 0.85f, 0.2f)) : new Color(0.5f, 0.5f, 0.55f);
                    var cn = WireConns(wtiles[y * wn + x, 0], wtiles[y * wn + x, 1]);
                    Vector2 c = b.center;
                    foreach (int s in cn)
                    {
                        Vector2 d = SIDE[s];
                        float half = cs / 2f;
                        if (d.x != 0) Box(new Rect(d.x > 0 ? c.x : c.x - half, c.y - 6, half, 12), lc);
                        else Box(new Rect(c.x - 6, d.y > 0 ? c.y : c.y - half, 12, half), lc);
                    }
                    Box(new Rect(c.x - 8, c.y - 8, 16, 16), lc);
                    if (PlatformUI.Button(b, "", GUIStyle.none)) WiresRotate(x, y);
                }
            Lbl(new Rect(r.x, r.yMax - 44, r.width, 30), vwE != null ? "Click tiles to connect the power." : "Esc to leave", sSmall, Color.gray);
        }

        void DrawCamsMap(float w, float h)
        {
            // a Life Co. security monitor: bezel, header, map with area names, MX blips, REC, clock and CRT lines
            Box(new Rect(0, 0, w, h), new Color(0.02f, 0.01f, 0.03f, 0.97f));
            var bez = new Rect(24, 18, w - 48, h - 36);
            Box(bez, new Color(0.12f, 0.1f, 0.14f));
            Box(new Rect(bez.x + 4, bez.y + 4, bez.width - 8, bez.height - 8), new Color(0.01f, 0.05f, 0.03f));
            Box(new Rect(bez.x + 4, bez.y + 4, bez.width - 8, 40), new Color(0.2f, 0.0f, 0.3f, 0.9f));
            Box(new Rect(bez.x + 4, bez.y + 43, bez.width - 8, 2), BRAND_GOLD);
            Logo(bez.x + 14, bez.y + 9, 0.85f);
            Lbl(new Rect(bez.x + 175, bez.y + 4, 500, 40), "LIFE CO. SECURITY  -  CAM SYSTEM", new GUIStyle(sMid) { alignment = TextAnchor.MiddleLeft, fontSize = 20, wordWrap = false }, new Color(0.85f, 0.95f, 0.9f));
            bool rec = Mathf.Repeat(Time.unscaledTime, 1f) < 0.6f;
            if (rec) Box(new Rect(bez.xMax - 205, bez.y + 18, 12, 12), new Color(1f, 0.15f, 0.15f));
            Lbl(new Rect(bez.xMax - 188, bez.y + 4, 80, 40), "REC", new GUIStyle(sMid) { alignment = TextAnchor.MiddleLeft, fontSize = 18 }, new Color(1f, 0.3f, 0.3f));
            var now = System.DateTime.Now;
            Lbl(new Rect(bez.xMax - 120, bez.y + 4, 110, 40), now.ToString("hh:mm:ss"), new GUIStyle(sMid) { alignment = TextAnchor.MiddleRight, fontSize = 18 }, new Color(0.5f, 1f, 0.6f));

            var tex = level.mapTex;
            float top = bez.y + 56, bottom = bez.yMax - 44;
            float sc = Mathf.Min((bez.width - 60) / tex.width, (bottom - top) / tex.height);
            var r = new Rect(w / 2 - tex.width * sc / 2, top, tex.width * sc, tex.height * sc);
            var old = GUI.color;
            GUI.color = new Color(0.75f, 1f, 0.82f, 0.95f);
            GUI.DrawTexture(r, tex);
            GUI.color = old;
            var ast = new GUIStyle(sSmall) { alignment = TextAnchor.MiddleCenter, wordWrap = false, fontSize = 12 };
            foreach (var kv in J.D(MXData.Map["areas"]))
            {
                if (!AreaDressing.NAMES.ContainsKey(kv.Key)) continue;
                var ar = MX.Area(kv.Key);
                float cx = r.x + (ar.x + ar.width * 0.5f) * sc, cy = r.y + (ar.y + ar.height * 0.5f) * sc;
                Lbl(new Rect(cx - 80, cy - 9, 160, 18), AreaDressing.NAMES[kv.Key], ast, new Color(0.6f, 1f, 0.7f, 0.7f));
            }
            foreach (var kv in camSnap)
            {
                var t = MX.Tile(kv.Value);
                Color c = MXData.KindColor(kv.Key);
                float px = r.x + (t.x + 0.5f) * sc, py = r.y + (t.y + 0.5f) * sc;
                float pulse = 0.6f + 0.4f * Mathf.Sin(Time.unscaledTime * 6f);
                Box(new Rect(px - 9, py - 9, 18, 18), new Color(c.r, c.g, c.b, 0.25f * pulse));
                Box(new Rect(px - 5, py - 5, 10, 10), c);
                Lbl(new Rect(px + 9, py - 10, 160, 20), MXData.Name(kv.Key), new GUIStyle(sSmall) { fontSize = 12, wordWrap = false }, c);
            }
            var pt = MX.Tile(player.transform.position);
            float ppx = r.x + (pt.x + 0.5f) * sc, ppy = r.y + (pt.y + 0.5f) * sc;
            Box(new Rect(ppx - 4, ppy - 4, 8, 8), new Color(0.3f, 0.6f, 1f, 0.5f + 0.5f * Mathf.Sin(Time.time * 8f)));
            Lbl(new Rect(ppx + 8, ppy - 10, 60, 20), "YOU", new GUIStyle(sSmall) { fontSize = 12, wordWrap = false }, new Color(0.5f, 0.75f, 1f));
            Box(new Rect(bez.x + 4, bez.yMax - 40, bez.width - 8, 36), new Color(0.06f, 0.02f, 0.09f, 0.9f));
            Lbl(new Rect(bez.x + 16, bez.yMax - 40, bez.width - 32, 36), (InOffice() ? "OFFICE POWER  -  free to watch" : "PORTABLE LINK  -  drains your battery") + "      Omega 090 and Sudden do not show up on camera.",
                new GUIStyle(sSmall) { alignment = TextAnchor.MiddleLeft, wordWrap = false }, new Color(0.75f, 0.9f, 0.8f));
            for (float y = bez.y + 4; y < bez.yMax - 4; y += 4) Box(new Rect(bez.x + 4, y, bez.width - 8, 1), new Color(0, 0, 0, 0.18f));
            Box(new Rect(bez.x + 4, bez.y + Mathf.Repeat(Time.unscaledTime * 90f, bez.height - 8), bez.width - 8, 6), new Color(0.6f, 1f, 0.7f, 0.05f));
            if (Random.value < 0.02f) Box(new Rect(bez.x + 4, bez.y + 4, bez.width - 8, bez.height - 8), new Color(0.7f, 1f, 0.8f, 0.05f));
        }

        // temporary: render the HUD at a forced virtual size, so the settings page can be checked at 16:9 and 16:10

        void DrawDeath(float w, float h)
        {
            if (fnaf != null && deadT < SCARE_LEN)
            {
                if (fnaf.Flash > 0f) Box(new Rect(0, 0, w, h), new Color(0.72f, 0f, 0f, Mathf.Clamp01(fnaf.Flash * 0.45f)));
                if (fnaf.Black > 0f) Box(new Rect(0, 0, w, h), new Color(0, 0, 0, Mathf.Clamp01(fnaf.Black)));
                return;
            }
            if (js != null && deadT < SCARE_LEN)
            {
                if (js.Flash > 0f) Box(new Rect(0, 0, w, h), new Color(0.72f, 0f, 0f, Mathf.Clamp01(js.Flash * 0.6f)));
                if (js.Black > 0f) Box(new Rect(0, 0, w, h), new Color(0, 0, 0, Mathf.Clamp01(js.Black)));
                return;
            }
            if (deadT < SCARE_LEN)
            {
                // Exceller's darkness, your wounds (blood, claw marks, the red closing in), a flash on every hit, then the fade at the kill
                if (sDark > 0f) Box(new Rect(0, 0, w, h), new Color(0, 0, 0, sDark));
                if (sIntro && sAreaTint.a > 0f) Box(new Rect(0, 0, w, h), sAreaTint);
                DrawHurt(w, h);
                float fade = Mathf.Clamp01((deadT - (SCARE_LEN - 0.3f)) / 0.3f);
                Box(new Rect(0, 0, w, h), new Color(0.55f, 0, 0, Mathf.Max(sFlash * 0.55f, fade * 0.97f)));
                if (killWhite > 0f) Box(new Rect(0, 0, w, h), new Color(1f, 1f, 1f, Mathf.Clamp01(killWhite * 0.9f)));
                return;
            }
            Box(new Rect(0, 0, w, h), new Color(0.05f, 0, 0, 0.95f));
            Lbl(new Rect(0, h * 0.12f, w, 80), "CAUGHT", sBig, new Color(0.9f, 0.15f, 0.2f));
            Lbl(new Rect(0, h * 0.12f + 80, w, 40), deathWhy, sMid, Color.white);
            if (sBeat != null && !string.IsNullOrEmpty(sBeat.move))
                Lbl(new Rect(0, h * 0.12f + 118, w, 30), sBeat.move, new GUIStyle(sSmall) { alignment = TextAnchor.MiddleCenter, wordWrap = true }, new Color(0.9f, 0.55f, 0.55f, 0.85f));
            var story = MXData.Story;
            var dd = story != null && story.ContainsKey("DEATH") ? J.D(story["DEATH"]) : null;
            if (dd != null && J.Has(dd, deathKind))
            {
                var info = J.D(dd[deathKind]);
                Lbl(new Rect(0, h * 0.36f, w, 40), "\"" + J.GS(info, "quote") + "\"", sMid, MXData.KindColor(deathKind));
                float y = h * 0.46f;
                foreach (var t in J.L(J.Get(info, "tips")))
                {
                    Lbl(new Rect(w * 0.2f, y, w * 0.6f, 50), "- " + J.S(t), sText, new Color(0.85f, 0.85f, 0.85f));
                    y += 48;
                }
            }
            Lbl(new Rect(0, h - 80, w, 30), "Press R to retry from the last checkpoint", sCenter, new Color(1, 1, 1, 0.5f + 0.5f * Mathf.Sin(Time.time * 3f)));
        }

        // ================================================================ settings (Esc)
        // every control applies the moment it moves and is written to PlayerPrefs right away
        public int quality = 1;

        void ApplyQuality(int q, bool save)
        {
            quality = Mathf.Clamp(q, 0, 2);
            if (quality == 0)       // Low: no shadows, no AA, one light - the WebGL-safe preset
            { QualitySettings.shadows = ShadowQuality.Disable; QualitySettings.antiAliasing = 0; QualitySettings.pixelLightCount = 1; QualitySettings.shadowDistance = 14f; }
            else if (quality == 1)  // Medium
            { QualitySettings.shadows = ShadowQuality.HardOnly; QualitySettings.antiAliasing = 0; QualitySettings.pixelLightCount = 2; QualitySettings.shadowDistance = 30f; }
            else                    // High
            { QualitySettings.shadows = ShadowQuality.All; QualitySettings.antiAliasing = 2; QualitySettings.pixelLightCount = 4; QualitySettings.shadowDistance = 55f; }
            if (save) PlayerPrefs.SetInt("mx_qual", quality);
        }

        void ResetSettings()
        {
            player.sensitivity = Player.SENS_DEFAULT; player.invertY = false; player.fov = 72f;
            brightness = 1f; textScale = 0.8f;
            Sfx.master = 1f; Sfx.music = 1f; Sfx.sfx = 1f; Sfx.ApplyVolumes();
            subsOn = true; objOn = true; hintsOn = true;
            ApplyQuality(1, false);
            PlayerPrefs.SetFloat("mx_sens2", Player.SENS_DEFAULT); PlayerPrefs.SetFloat("mx_fov", 72f);
            PlayerPrefs.SetFloat("mx_bright", 1f); PlayerPrefs.SetFloat("mx_text", 0.8f);
            PlayerPrefs.SetFloat("mx_vol", 1f); PlayerPrefs.SetFloat("mx_volm", 1f); PlayerPrefs.SetFloat("mx_vols", 1f);
            PlayerPrefs.SetInt("mx_invy", 0); PlayerPrefs.SetInt("mx_qual", 1);
            PlayerPrefs.SetInt("mx_subs", 1); PlayerPrefs.SetInt("mx_obj", 1); PlayerPrefs.SetInt("mx_hints", 1);
            PlayerPrefs.Save();
        }

        bool invOpen, keysOpen; int waitIdx = -1; bool waitKey { get { return waitIdx >= 0; } set { if (!value) waitIdx = -1; } }
        void DrawKeys(float w, float h)
        {
            Box(new Rect(0, 0, w, h), new Color(0.03f, 0.0f, 0.05f, 0.97f));
            Logo(w / 2 - 100, h * 0.045f, 1.4f);
            Lbl(new Rect(0, h * 0.045f + 50, w, 28), "CONTROLS  -  click a key, then press the new one", sMid, new Color(0.85f, 0.8f, 0.95f));
            var tb = new GUIStyle(sBtn) { fontSize = 15 };
            int n = Inp.Rebindable.Length, half = (n + 1) / 2;
            float colW = 340f, rowH = 40f, y0 = h * 0.045f + 100f;
            for (int i = 0; i < n; i++)
            {
                float x = w * 0.5f - colW - 20f + (i / half) * (colW + 40f), y = y0 + (i % half) * rowH;
                Lbl(new Rect(x, y, 190, 32), Inp.RebindNames[i], new GUIStyle(sText) { alignment = TextAnchor.MiddleLeft }, Color.white);
                string lab = waitIdx == i ? "press a key..." : Inp.KeyLabel(Inp.Bound(Inp.Rebindable[i]));
                if (PlatformUI.Button(new Rect(x + 200, y, 130, 32), lab, tb)) waitIdx = i;
            }
            if (waitIdx >= 0) { var nk = Inp.NextPressed(); if (nk.HasValue) { Inp.Rebind(Inp.Rebindable[waitIdx], nk.Value); PlayerPrefs.Save(); waitIdx = -1; } }
            float by = y0 + half * rowH + 14f;
            Lbl(new Rect(0, by, w, 24), "Mouse:  right button = Magnet / Laser / Grapple (whichever tool is selected)", sSmall, new Color(0.8f, 0.85f, 0.95f));
            if (PlatformUI.Button(new Rect(w * 0.5f - 250, by + 36, 220, 38), "Reset keys", sBtn)) { Inp.ResetKeys(); waitIdx = -1; }
            if (PlatformUI.Button(new Rect(w * 0.5f + 30, by + 36, 220, 38), "BACK", sBtn)) { keysOpen = false; waitIdx = -1; }
        }
        void DrawInventory(float w, float h)
        {
            Box(new Rect(0, 0, w, h), new Color(0.03f, 0.0f, 0.05f, 0.97f));
            Logo(w / 2 - 100, h * 0.045f, 1.4f);
            Lbl(new Rect(0, h * 0.045f + 50, w, 28), "INVENTORY", sMid, new Color(0.85f, 0.8f, 0.95f));
            float y = h * 0.2f, x = w * 0.5f - 220f;
            var ls = new GUIStyle(sText) { alignment = TextAnchor.MiddleLeft, wordWrap = false };
            Lbl(new Rect(x, y, 440, 26), "Keycards", ls, BRAND_GOLD); y += 28;
            float cx = x;
            if (cards.Count == 0) Lbl(new Rect(x + 12, y, 400, 24), "none", ls, Color.white);
            foreach (var c in cards) { Box(new Rect(cx + 12, y + 2, 40, 24), CardCol(c)); Lbl(new Rect(cx + 56, y, 80, 24), c.ToUpper(), ls, Color.white); cx += 130; }
            y += 40;
            Lbl(new Rect(x, y, 440, 26), "Parts and items", ls, BRAND_GOLD); y += 28;
            var rows = new List<string>();
            foreach (var pn in parts) rows.Add(PartName(pn));
            if (toys > 0) rows.Add("Squeaky toys x" + toys);
            if (bone) rows.Add("Squeaky Bone");
            if (Flag("got_mask")) rows.Add("MX Mask (" + (player.maskOn ? "on" : "off") + ")  -  M");
            if (fuses > 0 && !Flag("power_on")) rows.Add("Fuses x" + fuses);
            if (cells > 0) rows.Add("Power cells x" + cells);
            if (Flag("got_exitkey")) rows.Add("Master key");
            if (rows.Count == 0) rows.Add("nothing yet");
            foreach (var r in rows) { Lbl(new Rect(x + 12, y, 420, 24), r, ls, Color.white); y += 24; }
            y += 14;
            Lbl(new Rect(x, y, 440, 26), "VHS tapes", ls, BRAND_GOLD); y += 28;
            Lbl(new Rect(x + 12, y, 420, 24), "Found " + tapes + " of " + J.L(J.Get(ch, "tapes")).Count + (carriedTapes.Count > 0 ? "   (carrying " + carriedTapes.Count + ")" : ""), ls, Color.white); y += 40;
            Lbl(new Rect(x, y, 440, 26), "Tools  (right mouse button)", ls, BRAND_GOLD); y += 28;
            Lbl(new Rect(x + 12, y, 420, 24), "1 Magnet   2 Grapple   3 Laser", ls, Color.white);
            if (PlatformUI.Button(new Rect(w * 0.5f - 130, h - 90, 260, 40), "BACK", sBtn)) invOpen = false;
        }

        void DrawPause(float w, float h)
        {
            if (keysOpen) { DrawKeys(w, h); return; }
            if (invOpen) { DrawInventory(w, h); return; }
            Box(new Rect(0, 0, w, h), new Color(0.03f, 0.0f, 0.05f, 0.97f));
            Logo(w / 2 - 100, h * 0.045f, 1.4f);
            Lbl(new Rect(0, h * 0.045f + 50, w, 28), "PAUSED  -  SETTINGS & OBJECTIVES", sMid, new Color(0.85f, 0.8f, 0.95f));
            Box(new Rect(w * 0.5f - 70, h * 0.045f + 82, 140, 3), BRAND_GOLD);

            float colW = 300f, lx = w * 0.5f - colW - 34f, rx = w * 0.5f + 34f;
            float y0 = h * 0.045f + 102f, rowH = 54f;
            var tb = new GUIStyle(sBtn) { fontSize = 15 };

            // left: the mouse and the picture
            {
                // Minecraft-style: 0-200 %, 100 % is the default (about 22 cm per 360); Roblox-style sub-1 % and 2x ends
                float pct = Mathf.Clamp(player.sensitivity / Player.SENS_DEFAULT * 100f, 5f, 500f);
                string word = pct >= 499f ? "HYPERSPEED!!!" : (Mathf.Abs(pct - 100f) < 1.5f ? "Default" : "");
                SetRow(lx, y0, colW, "Sensitivity " + word, pct, 5f, 500f, "0'%'", v =>
                { v = Mathf.Round(v); player.sensitivity = Mathf.Max(0.1f, v / 100f * Player.SENS_DEFAULT); PlayerPrefs.SetFloat("mx_sens2", player.sensitivity); });
            }
            SetRow(lx, y0 + rowH, colW, "Field of view", player.fov, 60f, 100f, "0", v =>
            { player.fov = v; PlayerPrefs.SetFloat("mx_fov", v); });
            SetRow(lx, y0 + rowH * 2f, colW, "Brightness", brightness, 0.5f, 2f, "0.00", v =>
            { brightness = v; PlayerPrefs.SetFloat("mx_bright", v); });
            SetRow(lx, y0 + rowH * 3f, colW, "Text size", textScale, 0.6f, 1.4f, "0.00", v =>
            { textScale = v; PlayerPrefs.SetFloat("mx_text", v); });
            // right: the mix and the toggles
            SetRow(rx, y0, colW, "Master volume", Sfx.master, 0f, 1f, "0.00", v =>
            { Sfx.master = v; Sfx.ApplyVolumes(); PlayerPrefs.SetFloat("mx_vol", v); });
            SetRow(rx, y0 + rowH, colW, "Music volume", Sfx.music, 0f, 1f, "0.00", v =>
            { Sfx.music = v; Sfx.ApplyVolumes(); PlayerPrefs.SetFloat("mx_volm", v); });
            SetRow(rx, y0 + rowH * 2f, colW, "SFX volume", Sfx.sfx, 0f, 1f, "0.00", v =>
            { Sfx.sfx = v; PlayerPrefs.SetFloat("mx_vols", v); });
            float ry = y0 + rowH * 3f + 2f;
            if (PlatformUI.Button(new Rect(rx, ry, 145, 32), "Invert Y: " + (player.invertY ? "ON" : "OFF"), tb))
            { player.invertY = !player.invertY; PlayerPrefs.SetInt("mx_invy", player.invertY ? 1 : 0); }
            if (PlatformUI.Button(new Rect(rx + 155, ry, 145, 32), "Fullscreen: " + (Screen.fullScreen ? "ON" : "OFF"), tb))
            { Screen.fullScreen = !Screen.fullScreen; PlayerPrefs.SetInt("mx_full", Screen.fullScreen ? 1 : 0); }
            string[] qn = { "LOW", "MED", "HIGH" };
            float qw = colW / 3f;
            for (int i = 0; i < 3; i++)
            {
                var old = GUI.backgroundColor;
                if (i == quality) GUI.backgroundColor = BRAND_GOLD;
                if (PlatformUI.Button(new Rect(rx + i * qw, ry + 40, qw - 6f, 32), qn[i], tb) && quality != i) ApplyQuality(i, true);
                GUI.backgroundColor = old;
            }
            Lbl(new Rect(rx, ry + 76, colW, 20), "LOW is WebGL-safe (no shadows, no AA)", new GUIStyle(sSmall) { alignment = TextAnchor.MiddleLeft, wordWrap = false }, new Color(0.75f, 0.68f, 0.9f, 0.85f));

            // the bottom block: three toggles, three actions, then resume on its own row
            float bw = 200f, gap = 12f, bx = w * 0.5f - (bw * 1.5f + gap);
            float by = ry + 112f;
            if (PlatformUI.Button(new Rect(bx, by, bw, 34), "Subtitles: " + (subsOn ? "ON" : "OFF"), tb))
            { subsOn = !subsOn; PlayerPrefs.SetInt("mx_subs", subsOn ? 1 : 0); }
            if (PlatformUI.Button(new Rect(bx + bw + gap, by, bw, 34), "Objective: " + (objOn ? "ON" : "OFF"), tb))
            { objOn = !objOn; PlayerPrefs.SetInt("mx_obj", objOn ? 1 : 0); }
            if (PlatformUI.Button(new Rect(bx + (bw + gap) * 2f, by, bw, 34), "Controls: " + (hintsOn ? "ON" : "OFF"), tb))
            { hintsOn = !hintsOn; PlayerPrefs.SetInt("mx_hints", hintsOn ? 1 : 0); }
            if (PlatformUI.Button(new Rect(bx, by + 42, bw, 34), "Reset to defaults", tb)) ResetSettings();
            if (PlatformUI.Button(new Rect(bx + bw + gap, by + 42, bw, 34), "Graphics", tb)) gfxOpen = true;
            if (PlatformUI.Button(new Rect(bx + (bw + gap) * 2f, by + 42, bw, 34), "Controls / Keys", tb)) keysOpen = true;
            // Desktop keeps the original shared slot and label exactly as it was. With a
            // pad, the button moves to a free slot so it can be focused independently of
            // Controls / Keys (the two used to occupy the same rect).
            if (PlatformInput.GamepadActive)
            {
                if (PlatformUI.Button(new Rect(w * 0.5f - 330, by + 86, 190, 40), "RESTART PART", sBtn))
                { paused = false; PlayerPrefs.Save(); Time.timeScale = 1f; StartChapter(chapter, true); }
            }
            else if (GUI.Button(new Rect(bx + (bw + gap) * 2f, by + 42, bw, 34), "Restart part", tb))
            { paused = false; PlayerPrefs.Save(); Time.timeScale = 1f; StartChapter(chapter, true); }
            if (PlatformUI.Button(new Rect(w * 0.5f + 140, by + 86, 190, 40), "INVENTORY", sBtn)) invOpen = true;
            if (PlatformUI.Button(new Rect(w * 0.5f - 130, by + 86, 260, 40), "RESUME", sBtn)) { paused = false; gfxOpen = false; PlayerPrefs.Save(); }
            DrawObjectives(w, h);
            Lbl(new Rect(0, h - 28, w, 22), "Esc to resume   -   LIFE CO. reminds you: never wake a sleeping MX.", sSmall, new Color(0.7f, 0.6f, 0.85f));
        }

        // SESSION QF10: the pause menu's OBJECTIVES section. Everything it shows comes from the chapter
        // JSON already loaded into MXData, so it works in the WebGL build where there is no file access.
        // trim a single line to the column it is drawn in; the completed-step texts are full
        // sentences and used to run off the right edge of the pause panel
        static string FitLine(GUIStyle st, string s, float maxW)
        {
            if (st == null || maxW <= 8f || string.IsNullOrEmpty(s)) return s;
            if (st.CalcSize(new GUIContent(s)).x <= maxW) return s;
            while (s.Length > 4 && st.CalcSize(new GUIContent(s + "...")).x > maxW) s = s.Substring(0, s.Length - 1);
            return s + "...";
        }

        void DrawObjectives(float w, float h)
        {
            // sits just under the RESUME button and just above the footer. RESUME's bottom is
            // 0.045h + 504, so the panel (top h - 182) starts to overlap below h = 718.3: hide it there.
            float x = w * 0.04f, bw = w * 0.92f, y = h - 182f, bh = 148f;
            if (h < 719f) return;
            Box(new Rect(x, y, bw, bh), new Color(0.055f, 0.015f, 0.08f, 0.92f));
            Box(new Rect(x, y, 4, bh), BRAND_GOLD);
            Box(new Rect(x, y + bh - 2, bw, 2), new Color(BRAND_GOLD.r, BRAND_GOLD.g, BRAND_GOLD.b, 0.4f));
            Lbl(new Rect(x + 14, y + 6, 320, 22), "OBJECTIVES", new GUIStyle(sSmall) { font = sMid.font, fontSize = 17, wordWrap = false }, BRAND_GOLD);
            // the right column used to stop 4% short of the panel edge, so completed-step sentences
            // were truncated unusually early; give it that 5% and a slightly smaller line font.
            float lw = bw * 0.72f, rx = x + bw * 0.76f, rw = bw * 0.24f;
            var cap = new GUIStyle(sSmall) { fontSize = 11, wordWrap = false };
            var body = new GUIStyle(sSmall) { fontSize = 12, wordWrap = true };
            Lbl(new Rect(x + 14, y + 22, lw, 18), "CURRENT", cap, new Color(0.75f, 0.68f, 0.9f));
            Lbl(new Rect(x + 14, y + 38, lw - 8, 34), Objective(), body, new Color(1f, 0.93f, 0.7f));
            Lbl(new Rect(x + 14, y + 72, lw, 18), "HINT", cap, new Color(0.75f, 0.68f, 0.9f));
            Lbl(new Rect(x + 14, y + 86, lw - 8, 28), J.GS(ch, "tip"), new GUIStyle(sSmall) { fontSize = 12, wordWrap = true }, new Color(0.62f, 0.85f, 1f));
            Box(new Rect(rx - 13, y + 22, 1, bh - 36), new Color(1f, 1f, 1f, 0.10f));
            Lbl(new Rect(rx, y + 22, rw, 18), "DONE THIS CHAPTER", cap, new Color(0.75f, 0.68f, 0.9f));
            int total = 0, shown = 0; float ry = y + 40f;
            var line = new GUIStyle(sSmall) { fontSize = 11, wordWrap = false };
            foreach (var o in J.L(J.Get(ch, "steps")))
                if (Flag(J.GS(J.D(o), "flag"))) total++;
            foreach (var o in J.L(J.Get(ch, "steps")))
            {
                var st = J.D(o);
                if (!Flag(J.GS(st, "flag"))) continue;
                string txt = FitLine(line, "[x] " + J.GS(st, "text"), rw - 12f);
                Lbl(new Rect(rx, ry, rw, 16), txt, line, new Color(0.72f, 0.95f, 0.78f, 0.92f));
                ry += 14f; shown++;
                if (shown >= 3) break;
            }
            if (total == 0) Lbl(new Rect(rx, ry, rw, 16), "Nothing yet - this chapter has just started.", line, new Color(0.8f, 0.78f, 0.9f, 0.8f));
            else if (total > 3) Lbl(new Rect(rx, ry, rw, 16), "+" + (total - 3) + " more completed", cap, new Color(0.72f, 0.95f, 0.78f, 0.8f));
            // QF10: the optional cache puzzles, solved or still waiting
            string optLine = "";
            foreach (var o in J.L(J.Get(ch, "steps")))
            {
                var st = J.D(o);
                if (J.GI(st, "optional") == 0) continue;
                string nm = J.GS(st, "name");
                if (nm == "") { nm = J.GS(st, "text"); if (nm.Length > 26) nm = nm.Substring(0, 25) + ".."; }
                optLine += (optLine == "" ? "" : "    ") + (Flag(J.GS(st, "flag")) ? "[x] " : "[ ] ") + nm;
            }
            if (optLine != "")
            {
                var opt = new GUIStyle(sSmall) { fontSize = 11, wordWrap = false };
                Lbl(new Rect(x + 14, y + 120, bw - 28, 16), FitLine(opt, "OPTIONAL CACHES   " + optLine, bw - 32f), opt, new Color(0.78f, 0.8f, 0.95f, 0.9f));
            }
        }
        // one labelled slider: the name on the left, its value on the right, the bar underneath
        float SetRow(float x, float y, float wdt, string label, float val, float lo, float hi, string fmt, System.Action<float> apply)
        {
            Lbl(new Rect(x, y, wdt * 0.62f, 22), label, new GUIStyle(sText) { alignment = TextAnchor.MiddleLeft, wordWrap = false, fontSize = 16 }, new Color(0.95f, 0.92f, 1f));
            Lbl(new Rect(x + wdt * 0.62f, y, wdt * 0.38f, 22), val.ToString(fmt), new GUIStyle(sText) { alignment = TextAnchor.MiddleRight, wordWrap = false, fontSize = 16 }, BRAND_GOLD);
            float nv = PlatformUI.Slider(new Rect(x, y + 25, wdt, 16), val, lo, hi);
            if (Mathf.Abs(nv - val) > 0.0005f) apply(nv);
            return nv;
        }

        // "X IS APPROACHING" / "HAS WOKEN UP" alerts: cards stacked in the top-right corner.
        // New ones slide in from the edge with a flash of that MX's colour.
        readonly Dictionary<string, float> warnSeen = new Dictionary<string, float>();
        void DrawWarnings(float w)
        {
            float now = Time.unscaledTime;
            var showing = new HashSet<string>();
            foreach (var kv in warnings) showing.Add(kv.Key);
            var gone = new List<string>();
            foreach (var k in warnSeen.Keys) if (!showing.Contains(k)) gone.Add(k);
            foreach (var k in gone) warnSeen.Remove(k);

            float y = chaseMode ? 48f : 14f;
            float pulse = 0.7f + 0.3f * Mathf.Sin(Time.time * 7f);
            var st = new GUIStyle(sWarn) { alignment = TextAnchor.MiddleLeft, fontSize = Mathf.Max(11, sWarn.fontSize - 3) };
            foreach (var kv in warnings)
            {
                float seen;
                if (!warnSeen.TryGetValue(kv.Key, out seen)) { seen = now; warnSeen[kv.Key] = now; }
                float t = Mathf.Clamp01((now - seen) / 0.28f);
                float ease = 1f - (1f - t) * (1f - t) * (1f - t);
                float tw = st.CalcSize(new GUIContent(kv.Key)).x;
                float bw = tw + 52f;
                float x = w - 14f - bw + (1f - ease) * (bw + 24f);
                var r = new Rect(x, y, bw, 30);
                Color c = kv.Value;
                Box(r, new Color(0.03f, 0.02f, 0.04f, 0.78f));
                Box(new Rect(r.x, r.y, 4, r.height), new Color(c.r, c.g, c.b, 1f));
                Box(new Rect(r.x, r.yMax - 2, r.width, 2), new Color(c.r, c.g, c.b, 0.35f + 0.5f * pulse));
                if (t < 1f) Box(r, new Color(c.r, c.g, c.b, (1f - t) * 0.55f));
                var old = GUI.color;
                GUI.color = new Color(c.r, c.g, c.b, pulse);
                GUI.DrawTexture(new Rect(r.x + 11, r.y + 5, 22, 20), tri);
                GUI.color = old;
                Lbl(new Rect(r.x + 40, r.y, tw + 10, 30), kv.Key, st, Color.Lerp(c, Color.white, 0.35f));
                y += 35f;
            }
        }
    }
}
