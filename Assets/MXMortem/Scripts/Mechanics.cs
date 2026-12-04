// MX Mortem - the big-puzzle mechanics:
//   * grappling hook: RIGHT CLICK a yellow hook point to zip up to it (map "hooks")
//   * raised platforms (map "platforms") and mxm sludge pools you must not fall in (map "sludge")
//   * crank generators (SOTM style): E, then spin the mouse in circles to crank; it's LOUD - MXs hear it
//   * heavy objects: HOLD E and look at them to magnet-drag them along their rails onto plates / into place
//   * power cells: pick them up, carry them to a cell bank, E to slot them in
//   * VHS tapes: pick up a cassette, find its numbered VHS station, E to play it
//   * the opening tutorial (first seconds of Part 1: look, move, sprint, sneak, jump, laser, grapple)
//   * part banners: the part title fades in over the game instead of a "press ENTER" screen
using System.Collections.Generic;
using UnityEngine;

namespace MXMortem
{
    public class HookPt
    {
        public Vector3 anchor, land;
        public Renderer glow;
        public string flag;          // optional: only usable once this flag is set
    }

    public partial class Game
    {
        public readonly List<HookPt> hookPts = new List<HookPt>();
        [System.NonSerialized] public HookPt aimHook;
        readonly List<RectInt> sludge = new List<RectInt>();
        readonly List<KeyValuePair<GameObject, string>> flagPlatforms = new List<KeyValuePair<GameObject, string>>();
        readonly List<Transform> sludgeSurf = new List<Transform>();
        public int cells;
        readonly HashSet<int> carriedTapes = new HashSet<int>();
        readonly Dictionary<string, float> crankProg = new Dictionary<string, float>();
        readonly Dictionary<string, float> heavyS = new Dictionary<string, float>();
        readonly Dictionary<string, int> bankFill = new Dictionary<string, int>();
        readonly Dictionary<string, Transform> mechMove = new Dictionary<string, Transform>();
        readonly Dictionary<string, List<Renderer>> bankCells = new Dictionary<string, List<Renderer>>();
        Puzzle crankP;
        // generator start-up: 0 pull the cord, 1 switch on the panel, 2 crank it
        readonly Dictionary<string, int> genStage = new Dictionary<string, int>();
        public readonly bool[] genBtns = new bool[12];
        public float cordPull, cordShow, cordIdle; public int cordGood; bool cordActive;
        public int GenStage() { return crankP != null && genStage.ContainsKey(crankP.id) ? genStage[crankP.id] : 0; }
        public bool CrankNeedsCursor() { return ui == "crank" && crankP != null && GenStage() == 1; }
        void NewButtons()
        {
            for (int i = 0; i < genBtns.Length; i++) genBtns[i] = true;
            int off = Random.Range(5, 9);
            while (off > 0) { int i = Random.Range(0, genBtns.Length); if (genBtns[i]) { genBtns[i] = false; off--; } }
        }
        public void PressGenButton(int i)
        {
            genBtns[i] = !genBtns[i];       // careful: clicking one that's already ON turns it back off
            Sfx.Play(genBtns[i] ? "tone2" : "buzz", 0.5f, genBtns[i] ? 1.2f : 1f);
        }
        public float crankA, crankSpinV;
        float heavySfxT;

        // tutorial
        public int tutStep = -1;
        float tutT, tutLook, tutSprint;
        Vector3 tutFrom;
        public string tutText = "";

        // ================================================================ chapter start
        void ResetMech(bool tutorial)
        {
            hookPts.Clear(); sludge.Clear(); flagPlatforms.Clear(); sludgeSurf.Clear();
            // cells, carried cassettes and acquired tools are run-wide inventory: StartChapter()
            // owns their fresh-run defaults, so do not wipe them here.
            crankProg.Clear(); genStage.Clear(); heavyS.Clear(); bankFill.Clear(); mechMove.Clear(); bankCells.Clear();
            crankP = null; aimHook = null;
            player.grappling = false;
            tutStep = tutorial ? 0 : -1; tutT = 0f; tutLook = 0f; tutSprint = 0f; tutText = "";
            tutFrom = player.transform.position;
            BuildMapMech();
        }

        // permanent structures from the map: platforms, sludge pools, hook points
        void BuildMapMech()
        {
            var steel = MX.Mat(new Color(0.3f, 0.31f, 0.34f), 0.5f, 0f, 0.8f);
            var side = MX.Mat(new Color(0.22f, 0.22f, 0.25f), 0.4f, 0f, 0.6f);
            var yel = MX.Mat(new Color(0.95f, 0.75f, 0.1f), 0.45f);
            var blk = MX.Mat(new Color(0.06f, 0.06f, 0.07f), 0.4f);
            if (J.Has(MXData.Map, "platforms"))
                foreach (var o in J.L(MXData.Map["platforms"]))
                {
                    var l = J.L(o);
                    int x0 = J.I(l[0]), y0 = J.I(l[1]), x1 = J.I(l[2]), y1 = J.I(l[3]);
                    float h = J.F(l[4]);
                    string flag = l.Count > 5 ? J.S(l[5]) : "";
                    var root = new GameObject("platform").transform;
                    root.SetParent(chRoot, false);
                    Vector3 a = MX.W(new Vector2Int(x0, y0)), b = MX.W(new Vector2Int(x1, y1));
                    Vector3 c = (a + b) * 0.5f;
                    float sx = Mathf.Abs(b.x - a.x) + MX.S, sz = Mathf.Abs(b.z - a.z) + MX.S;
                    root.position = new Vector3(c.x, 0, c.z);
                    bool thin = h < 0.8f;   // bridges/catwalks are thin decks on legs
                    string style = l.Count > 6 ? J.S(l[6]) : "";
                    if (style == "stage" || style == "step")
                    {
                        // the Theater stage (dressed by Grand) and its carpeted steps
                        var deck = MX.Prim(PrimitiveType.Cube, root, new Vector3(0, h * 0.5f, 0), new Vector3(sx, h, sz), MX.Mat(style == "stage" ? new Color(0.22f, 0.12f, 0.07f) : new Color(0.5f, 0.05f, 0.08f), 0.3f), true);
                        if (style == "step") MX.Prim(PrimitiveType.Cube, root, new Vector3(-sx * 0.5f + 0.03f, h - 0.02f, 0), new Vector3(0.06f, 0.04f, sz), MX.Mat(new Color(0.95f, 0.72f, 0.25f), 0.7f, 0f, 0.8f));
                        if (style == "stage") for (int x = Mathf.Min(x0, x1); x <= Mathf.Max(x0, x1); x++) for (int y = Mathf.Min(y0, y1); y <= Mathf.Max(y0, y1); y++) if (level.InB(new Vector2Int(x, y))) level.dynBlock[x, y] = true;
                        continue;
                    }
                    if (thin)
                    {
                        MX.Prim(PrimitiveType.Cube, root, new Vector3(0, h - 0.1f, 0), new Vector3(sx, 0.2f, sz), steel, true);
                    }
                    else
                    {
                        MX.Prim(PrimitiveType.Cube, root, new Vector3(0, h * 0.5f, 0), new Vector3(sx, h, sz), side, true);
                        MX.Prim(PrimitiveType.Cube, root, new Vector3(0, h + 0.03f, 0), new Vector3(sx, 0.06f, sz), steel);
                    }
                    // hazard edge stripes
                    int n = Mathf.Max(2, Mathf.RoundToInt(sx / 0.6f));
                    for (int i = 0; i < n; i++)
                        foreach (float ez in new[] { -sz * 0.5f + 0.1f, sz * 0.5f - 0.1f })
                            MX.Prim(PrimitiveType.Cube, root, new Vector3(-sx * 0.5f + (i + 0.5f) * sx / n, h + 0.07f, ez), new Vector3(sx / n * 0.5f, 0.02f, 0.18f), i % 2 == 0 ? yel : blk);
                    for (int x = Mathf.Min(x0, x1); x <= Mathf.Max(x0, x1); x++)
                        for (int y = Mathf.Min(y0, y1); y <= Mathf.Max(y0, y1); y++)
                            if (level.InB(new Vector2Int(x, y)) && !thin) level.dynBlock[x, y] = true;
                    if (flag != "") { flagPlatforms.Add(new KeyValuePair<GameObject, string>(root.gameObject, flag)); root.gameObject.SetActive(Flag(flag)); }
                }
            if (J.Has(MXData.Map, "sludge"))
            {
                var goo = MX.Mat(new Color(0.45f, 0.08f, 0.32f), 0.95f, 0.12f);
                foreach (var o in J.L(MXData.Map["sludge"]))
                {
                    var l = J.L(o);
                    int x0 = J.I(l[0]), y0 = J.I(l[1]), x1 = J.I(l[2]), y1 = J.I(l[3]);
                    sludge.Add(new RectInt(x0, y0, x1 - x0 + 1, y1 - y0 + 1));
                    Vector3 a = MX.W(new Vector2Int(x0, y0)), b = MX.W(new Vector2Int(x1, y1));
                    Vector3 c = (a + b) * 0.5f;
                    var s = MX.Prim(PrimitiveType.Cube, chRoot, new Vector3(c.x, 0.2f, c.z), new Vector3(Mathf.Abs(b.x - a.x) + MX.S, 0.05f, Mathf.Abs(b.z - a.z) + MX.S), goo);
                    s.name = "mxm_sludge";
                    sludgeSurf.Add(s.transform);
                    for (int i = 0; i < 14; i++)
                        MX.Prim(PrimitiveType.Sphere, s.transform.parent, new Vector3(Random.Range(Mathf.Min(a.x, b.x), Mathf.Max(a.x, b.x)), 0.25f, Random.Range(Mathf.Min(a.z, b.z), Mathf.Max(a.z, b.z))), new Vector3(0.5f, 0.12f, 0.5f), goo);
                    for (int x = x0; x <= x1; x++) for (int y = y0; y <= y1; y++) if (level.InB(new Vector2Int(x, y))) level.dynBlock[x, y] = true;
                    var gl = new GameObject("sludge_glow").AddComponent<Light>();
                    gl.transform.SetParent(chRoot, false); gl.transform.position = new Vector3(c.x, 1.5f, c.z);
                    gl.type = LightType.Point; gl.range = Mathf.Max(Mathf.Abs(b.x - a.x), Mathf.Abs(b.z - a.z)) * 0.7f + 6f; gl.intensity = 0.8f; gl.color = new Color(1f, 0.3f, 0.7f); gl.shadows = LightShadows.None;
                }
            }
            if (J.Has(MXData.Map, "hooks"))
                foreach (var o in J.L(MXData.Map["hooks"]))
                {
                    var l = J.L(o);
                    var t = new Vector2Int(J.I(l[0]), J.I(l[1]));
                    float h = J.F(l[2]);
                    var lt = new Vector2Int(J.I(l[3]), J.I(l[4]));
                    float lh = J.F(l[5]);
                    var hp = new HookPt { anchor = MX.W(t, h), land = MX.W(lt, lh + 0.05f), flag = l.Count > 6 ? J.S(l[6]) : "" };
                    var root = new GameObject("hook").transform;
                    root.SetParent(chRoot, false);
                    root.position = hp.anchor;
                    float ceil = level.Ceil(t);
                    MX.Prim(PrimitiveType.Cylinder, root, new Vector3(0, (ceil - h) * 0.5f, 0), new Vector3(0.06f, (ceil - h) * 0.5f, 0.06f), blk);
                    for (int i = 0; i < 10; i++)
                    {
                        float a = i / 10f * Mathf.PI * 2f;
                        MX.Prim(PrimitiveType.Sphere, root, new Vector3(Mathf.Cos(a) * 0.32f, Mathf.Sin(a) * 0.32f, 0), Vector3.one * 0.14f, yel);
                    }
                    hp.glow = MX.Prim(PrimitiveType.Sphere, root, Vector3.zero, Vector3.one * 0.3f, MX.Mat(new Color(1f, 0.8f, 0.2f), 0.5f, 2f)).GetComponent<Renderer>();
                    root.rotation = Quaternion.LookRotation(new Vector3(hp.land.x - hp.anchor.x, 0, hp.land.z - hp.anchor.z).sqrMagnitude > 0.01f ? new Vector3(hp.land.x - hp.anchor.x, 0, hp.land.z - hp.anchor.z) : Vector3.forward) * Quaternion.Euler(0, 90, 0);
                    MX.SetLayer(root.gameObject, 2);
                    hookPts.Add(hp);
                }
        }

        // ================================================================ puzzle pieces (built by MakePuzzle)
        void BuildMech(Puzzle p, Transform t)
        {
            var metal = MX.Mat(new Color(0.3f, 0.31f, 0.35f), 0.5f, 0f, 0.8f);
            var dark = MX.Mat(new Color(0.08f, 0.08f, 0.09f), 0.4f);
            var yel = MX.Mat(new Color(0.95f, 0.75f, 0.1f), 0.45f);
            switch (p.type)
            {
                case "generator":
                    {
                        // a squat generator with a big hand crank and a flywheel (the downloaded model when it's there)
                        if (Grand.Has("generator"))
                        {
                            Grand.FitBox("generator", t, new Vector3(0, 0, 0.55f), Quaternion.Euler(0, Grand.GEN_TURN, 0), new Vector3(1.6f, 1.3f, 1.8f), true);
                            var hit = MX.Prim(PrimitiveType.Cube, t, new Vector3(0, 0.6f, 0.55f), new Vector3(1.1f, 1.2f, 1.7f), dark, true);
                            hit.GetComponent<Renderer>().enabled = false;   // keeps the collider
                        }
                        else
                        {
                        MX.Prim(PrimitiveType.Cube, t, new Vector3(0, 0.55f, 0.2f), new Vector3(1.6f, 1.1f, 1.0f), MX.Mat(new Color(0.55f, 0.18f, 0.12f), 0.45f), true);
                        MX.Prim(PrimitiveType.Cube, t, new Vector3(0, 1.15f, 0.2f), new Vector3(1.3f, 0.1f, 0.8f), metal);
                        MX.Prim(PrimitiveType.Cylinder, t, new Vector3(0.55f, 1.45f, 0.45f), new Vector3(0.14f, 0.35f, 0.14f), dark);   // exhaust
                        for (int i = 0; i < 5; i++) MX.Prim(PrimitiveType.Cube, t, new Vector3(-0.8f + i * 0.4f, 0.2f, -0.31f), new Vector3(0.2f, 0.1f, 0.01f), i % 2 == 0 ? yel : dark);
                        }
                        var fly = new GameObject("flywheel").transform; fly.SetParent(t, false); fly.localPosition = new Vector3(0, 0.75f, -0.35f);
                        if (Grand.Has("generator")) { fly.localPosition = new Vector3(0.62f, 0.75f, -0.38f); fly.localScale = Vector3.one * 0.55f; }   // a hand crank on the side of the real model
                        MX.Prim(PrimitiveType.Cylinder, fly, Vector3.zero, new Vector3(0.75f, 0.05f, 0.75f), metal).transform.localRotation = Quaternion.Euler(90, 0, 0);
                        var arm = MX.Prim(PrimitiveType.Cube, fly, new Vector3(0.22f, 0, -0.06f), new Vector3(0.45f, 0.07f, 0.05f), dark);
                        MX.Prim(PrimitiveType.Cylinder, fly, new Vector3(0.42f, 0, -0.18f), new Vector3(0.07f, 0.12f, 0.07f), yel).transform.localRotation = Quaternion.Euler(90, 0, 0);
                        mechMove[p.id] = fly;
                        p.lamp = MX.Prim(PrimitiveType.Sphere, t, new Vector3(-0.55f, 1.3f, -0.1f), Vector3.one * 0.18f, MX.Mat(Color.red, 0.5f, 2f)).GetComponent<Renderer>();
                        crankProg[p.id] = Flag(J.GS(p.d, "flag")) ? 1f : 0f;
                    }
                    break;
                case "cellbank":
                    {
                        int n = J.GI(p.d, "slots", 3);
                        MX.Prim(PrimitiveType.Cube, t, new Vector3(0, 1.1f, 0), new Vector3(0.6f + n * 0.4f, 1.4f, 0.5f), metal, true);
                        MX.Prim(PrimitiveType.Cube, t, new Vector3(0, 1.85f, -0.05f), new Vector3(0.6f + n * 0.4f, 0.12f, 0.6f), yel);
                        var list = new List<Renderer>();
                        for (int i = 0; i < n; i++)
                        {
                            float x = -(n - 1) * 0.2f + i * 0.4f;
                            MX.Prim(PrimitiveType.Cube, t, new Vector3(x, 1.1f, -0.26f), new Vector3(0.26f, 0.7f, 0.04f), dark);
                            var cell = MX.Prim(PrimitiveType.Cylinder, t, new Vector3(x, 1.1f, -0.3f), new Vector3(0.18f, 0.3f, 0.18f), MX.Mat(new Color(0.3f, 0.9f, 1f), 0.5f, 2.2f)).GetComponent<Renderer>();
                            cell.gameObject.SetActive(false);
                            list.Add(cell);
                        }
                        bankCells[p.id] = list;
                        int filled = Flag(J.GS(p.d, "flag")) ? n
                                   : runBankFill.TryGetValue(p.id, out int saved) ? Mathf.Clamp(saved, 0, n) : 0;
                        bankFill[p.id] = filled;
                        runBankFill[p.id] = filled;
                        for (int i = 0; i < list.Count; i++) list[i].gameObject.SetActive(i < bankFill[p.id]);
                        MX.Text(t, new Vector3(0, 1.6f, -0.27f), "POWER CELLS", new Color(0.6f, 0.9f, 1f), 0.016f);
                        p.lamp = MX.Prim(PrimitiveType.Sphere, t, new Vector3(0, 2.05f, -0.1f), Vector3.one * 0.18f, MX.Mat(Color.red, 0.5f, 2f)).GetComponent<Renderer>();
                    }
                    break;
                case "lever":
                    {
                        MX.Prim(PrimitiveType.Cube, t, new Vector3(0, 0.6f, 0), new Vector3(0.7f, 1.2f, 0.5f), metal, true);
                        for (int i = 0; i < 4; i++) MX.Prim(PrimitiveType.Cube, t, new Vector3(-0.26f + i * 0.17f, 0.15f, -0.26f), new Vector3(0.1f, 0.12f, 0.01f), i % 2 == 0 ? yel : dark);
                        var arm = new GameObject("lever_arm").transform; arm.SetParent(t, false); arm.localPosition = new Vector3(0, 1.2f, -0.1f);
                        MX.Prim(PrimitiveType.Cylinder, arm, new Vector3(0, 0.35f, 0), new Vector3(0.07f, 0.35f, 0.07f), dark);
                        MX.Prim(PrimitiveType.Sphere, arm, new Vector3(0, 0.72f, 0), Vector3.one * 0.18f, MX.Mat(new Color(0.9f, 0.15f, 0.12f), 0.5f, 1f));
                        bool on = Flag(J.GS(p.d, "flag"));
                        arm.localRotation = Quaternion.Euler(on ? 40f : -40f, 0, 0);
                        mechMove[p.id] = arm;
                        p.lamp = MX.Prim(PrimitiveType.Sphere, t, new Vector3(0.25f, 1.05f, -0.26f), Vector3.one * 0.12f, MX.Mat(Color.red, 0.5f, 2f)).GetComponent<Renderer>();
                    }
                    break;
                case "heavy":
                    {
                        // a heavy steel crate (or cart) on floor rails with a blue magnet plate on it
                        Vector3 from = MX.W(p.tile), to = MX.W(J.T(p.d["to"]));
                        float h = J.GF(p.d, "h", 1.8f);
                        var obj = new GameObject("heavy_" + p.id).transform;
                        obj.SetParent(chRoot, false);
                        MX.Prim(PrimitiveType.Cube, obj, new Vector3(0, h * 0.5f, 0), new Vector3(1.8f, h, 1.8f), MX.Mat(new Color(0.36f, 0.34f, 0.3f), 0.35f, 0f, 0.5f), true);
                        for (int i = 0; i < 4; i++) MX.Prim(PrimitiveType.Cube, obj, new Vector3(0, h * (0.2f + i * 0.2f), 0), new Vector3(1.84f, 0.06f, 1.84f), dark);
                        foreach (var fz in new[] { -0.92f, 0.92f })
                            MX.Prim(PrimitiveType.Cylinder, obj, new Vector3(0, h * 0.55f, fz), new Vector3(0.7f, 0.03f, 0.7f), MX.Mat(new Color(0.25f, 0.6f, 1f), 0.6f, 2.2f)).transform.localRotation = Quaternion.Euler(90, 0, 0);
                        foreach (var fx in new[] { -0.92f, 0.92f })
                            MX.Prim(PrimitiveType.Cylinder, obj, new Vector3(fx, h * 0.55f, 0), new Vector3(0.7f, 0.03f, 0.7f), MX.Mat(new Color(0.25f, 0.6f, 1f), 0.6f, 2.2f)).transform.localRotation = Quaternion.Euler(0, 0, 90);
                        mechMove[p.id] = obj;
                        heavyS[p.id] = Flag(J.GS(p.d, "flag")) ? 1f : 0f;
                        obj.position = Vector3.Lerp(from, to, heavyS[p.id]);
                        // the rails and the target plate
                        Vector3 d = to - from; float len = d.magnitude; Vector3 n2 = d.normalized; Vector3 side = new Vector3(n2.z, 0, -n2.x);
                        foreach (float s in new[] { -0.6f, 0.6f })
                        {
                            var r = MX.Prim(PrimitiveType.Cube, chRoot, (from + to) * 0.5f + side * s + Vector3.up * 0.03f, new Vector3(0.1f, 0.06f, len + 1.8f), metal);
                            r.transform.rotation = Quaternion.LookRotation(n2);
                        }
                        var plate = MX.Prim(PrimitiveType.Cube, chRoot, to + Vector3.up * 0.02f, new Vector3(2.2f, 0.04f, 2.2f), MX.Mat(new Color(1f, 0.75f, 0.1f), 0.4f, 0.8f));
                        plate.transform.rotation = Quaternion.LookRotation(n2);
                        MX.SetLayer(obj.gameObject, 0);
                    }
                    break;
            }
        }

        bool IsMech(string type) { return type == "generator" || type == "cellbank" || type == "heavy" || type == "lever"; }

        string MechPrompt(Puzzle p)
        {
            switch (p.type)
            {
                case "generator":
                    {
                        if (Flag(J.GS(p.d, "flag"))) return "";
                        int st = genStage.ContainsKey(p.id) ? genStage[p.id] : 0;
                        return st == 0 ? "E: start the generator (pull cord)" : st == 1 ? "E: switch on the generator panel" : "E: crank the generator";
                    }
                case "cellbank":
                    {
                        if (Flag(J.GS(p.d, "flag"))) return "";
                        int n = J.GI(p.d, "slots", 3), f = bankFill.ContainsKey(p.id) ? bankFill[p.id] : 0;
                        return cells > 0 ? "E: slot in a power cell (" + f + "/" + n + ")" : "Power cells: " + f + "/" + n + " - find more cells";
                    }
                case "lever": return Flag(J.GS(p.d, "flag")) ? "" : "E: pull the " + J.GS(p.d, "label", "lever").ToLower();
                case "heavy": return Flag(J.GS(p.d, "flag")) ? "" : ViewModel.Need(ViewModel.Tool.Magnet, "HOLD E + look at it: magnet-drag the " + J.GS(p.d, "label", "crate").ToLower());
            }
            return "";
        }

        void UseMech(Puzzle p)
        {
            var d = p.d;
            switch (p.type)
            {
                case "generator":
                    if (Flag(J.GS(d, "flag"))) { Say("The generator is running.", 1.5f); break; }
                    crankP = p; crankSpinV = 0f;
                    cordPull = 0f; cordGood = 0; cordActive = false; cordShow = 0f; cordIdle = 0f;
                    if (!genStage.ContainsKey(p.id)) genStage[p.id] = 0;
                    if (genStage[p.id] == 1) NewButtons();
                    OpenUI("crank");
                    Sfx.Play("creak", 0.8f, 0.7f);
                    break;
                case "cellbank":
                    {
                        if (Flag(J.GS(d, "flag"))) { Say("The cell bank is full.", 1.5f); break; }
                        int n = J.GI(d, "slots", 3);
                        if (cells <= 0) { Say("You need power cells. Look around for glowing blue cells.", 2.5f); Sfx.Play("buzz", 0.3f); break; }
                        cells--; bankFill[p.id] = (bankFill.ContainsKey(p.id) ? bankFill[p.id] : 0) + 1;
                        runBankFill[p.id] = bankFill[p.id];
                        var list = bankCells[p.id];
                        for (int i = 0; i < list.Count; i++) list[i].gameObject.SetActive(i < bankFill[p.id]);
                        Sfx.Play("zap", 0.7f, 1.3f);
                        if (bankFill[p.id] >= n) { SetFlag(J.GS(d, "flag")); Sfx.Play("chime", 1f); Shake(0.3f); Say(J.GS(d, "done", "Cell bank full. Power's on!"), 3f); }
                        else Say("Cell in (" + bankFill[p.id] + "/" + n + ")", 1.8f);
                    }
                    break;
                case "lever":
                    if (Flag(J.GS(d, "flag"))) break;
                    SetFlag(J.GS(d, "flag"));
                    if (mechMove.ContainsKey(p.id)) mechMove[p.id].localRotation = Quaternion.Euler(40f, 0, 0);
                    Sfx.Play("slam", 0.8f, 1.2f); Sfx.Play("chime", 0.7f);
                    Say(J.GS(d, "done", "Something clanks into place."), 3f);
                    break;
                case "heavy":
                    Say("Way too heavy to push. HOLD E while looking at it to drag it with the magnet hands.", 3f);
                    break;
            }
        }

        // the landings under the yellow hooks are perches over the sludge: the hooks carry you from one to the next
        bool HookPerch(Vector2Int t)
        {
            foreach (var hp in hookPts)
                if (MX.Tile(hp.land) == t) return true;
            return false;
        }

        // ================================================================ every frame while playing
        void MechTick(float dt)
        {
            if (state == "play" && fadeA > 0f) fadeA = Mathf.Max(0f, fadeA - dt * 0.6f);
            var cam = player.cam.transform;
            // platforms that appear with a flag (bridges)
            foreach (var kv in flagPlatforms) if (kv.Key != null && kv.Key.activeSelf != Flag(kv.Value)) { kv.Key.SetActive(Flag(kv.Value)); if (Flag(kv.Value)) { Sfx.Play("slam", 0.8f, 0.7f); Shake(0.3f); } }
            foreach (var s in sludgeSurf) if (s != null) s.localPosition = new Vector3(s.localPosition.x, 0.2f + Mathf.Sin(Time.time * 1.3f) * 0.03f, s.localPosition.z);
            // falling into the sludge
            if (!player.grappling && player.transform.position.y < 0.6f)
            {
                var pt = MX.Tile(player.transform.position);
                foreach (var r in sludge)
                    if (r.Contains(pt) && !HookPerch(pt)) { Sfx.Play("whoosh", 1f, 0.5f); Die("allas", "You fell into the mxm sludge."); return; }
            }
            // which hook the crosshair is on
            aimHook = null;
            if (ui == "" && player.hasGrapple && ViewModel.Sel(ViewModel.Tool.Grapple) && !player.grappling && !player.hidden && player.grappleCd <= 0f)
            {
                float best = 11f;
                foreach (var hp in hookPts)
                {
                    if (hp.flag != "" && !Flag(hp.flag)) continue;
                    Vector3 to = hp.anchor - cam.position;
                    if (to.magnitude > Player.GRAPPLE_RANGE || to.magnitude < 1.5f) continue;
                    float ang = Vector3.Angle(cam.forward, to);
                    if (ang > best) continue;
                    if (Physics.Raycast(cam.position, to.normalized, to.magnitude - 0.5f, ~(1 << 2), QueryTriggerInteraction.Ignore)) continue;
                    best = ang; aimHook = hp;
                }
            }
            foreach (var hp in hookPts)
                if (hp.glow != null)
                {
                    bool usable = hp.flag == "" || Flag(hp.flag);
                    float pulse = hp == aimHook ? 3.5f + Mathf.Sin(Time.time * 12f) : (usable ? 1.4f : 0.2f);
                    hp.glow.sharedMaterial = MX.Mat(hp == aimHook ? new Color(0.4f, 1f, 0.5f) : new Color(1f, 0.8f, 0.2f), 0.5f, pulse);
                }
            if (aimHook != null && ui == "" && Inp.MouseDown(1) && ViewModel.Sel(ViewModel.Tool.Grapple))
            {
                player.StartGrapple(aimHook.anchor, aimHook.land);
            }

            // generators: flywheels spin while running or cranking
            foreach (var p in puzzles)
            {
                if (p.type == "generator" && mechMove.ContainsKey(p.id))
                {
                    bool on = Flag(J.GS(p.d, "flag"));
                    float sp = on ? 600f : (p == crankP && ui == "crank" ? crankSpinV * Mathf.Rad2Deg : 0f);
                    mechMove[p.id].Rotate(0, 0, sp * dt, Space.Self);
                    if (on && Mathf.Repeat(Time.time + p.tile.x, 0.25f) < dt && MX.Flat(p.go.transform.position, player.transform.position) < 18f) Sfx.At("buzz", p.go.transform.position, 0.12f);
                }
                if (p.type == "heavy" && mechMove.ContainsKey(p.id) && !Flag(J.GS(p.d, "flag")))
                {
                    bool gated = J.Has(p.d, "need") && !Flag(J.GS(p.d, "need"));
                    var obj = mechMove[p.id];
                    Vector3 from = MX.W(p.tile), to = MX.W(J.T(p.d["to"]));
                    Vector3 c = obj.position + Vector3.up * 0.9f;
                    Vector3 rel = c - cam.position;
                    if (player.magnet && ui == "" && rel.magnitude < 9f && Vector3.Angle(cam.forward, rel) < 20f)
                    {
                        if (gated) { if (Mathf.Repeat(Time.time, 2f) < dt) Say("It's locked to the rails. " + J.GS(p.d, "locked", "Something else has to happen first."), 2f); }
                        else
                        {
                            float len = Mathf.Max(0.1f, Vector3.Distance(from, to));
                            heavyS[p.id] = Mathf.Min(1f, heavyS[p.id] + 1.5f / len * dt);
                            obj.position = Vector3.Lerp(from, to, heavyS[p.id]) + new Vector3(Random.Range(-0.01f, 0.01f), 0, 0);
                            noiseRadius = Mathf.Max(noiseRadius, 9f);
                            heavySfxT -= dt;
                            if (heavySfxT <= 0f) { heavySfxT = 0.45f; Sfx.At("creak", obj.position, 0.6f); Shake(0.05f); }
                            if (heavyS[p.id] >= 1f)
                            {
                                SetFlag(J.GS(p.d, "flag"));
                                Sfx.Play("slam", 1f, 0.6f); Sfx.Play("chime", 0.8f); Shake(0.4f);
                                Say(J.GS(p.d, "done", "Locked into place!"), 2.5f);
                            }
                        }
                    }
                }
            }

            // cranking (ui == "crank"): spin the mouse in circles around the crank handle
            if (ui == "crank" && crankP != null && GenStage() == 0)
            {
                // STEP 1: yank the pull cord like a lawnmower - drag the mouse DOWN hard and fast, 3 good pulls
                Vector2 md = Inp.MouseDelta();
                if (md.y < -0.05f) { cordPull += -md.y; cordActive = true; cordIdle = 0f; }
                else if (cordActive)
                {
                    cordIdle += dt;
                    if (cordIdle > 0.07f)
                    {
                        if (cordPull > 18f)
                        {
                            cordGood++;
                            Sfx.Play("stomp", 0.8f, 1.5f); Sfx.Play("creak", 0.5f, 0.5f); Shake(0.15f);
                            noiseRadius = Mathf.Max(noiseRadius, 14f);
                            if (cordGood >= 3)
                            {
                                genStage[crankP.id] = 1; NewButtons();
                                Sfx.Play("zap", 0.8f, 0.8f);
                                Say("It sputters to life! Now switch on every button on the panel.", 2.5f);
                            }
                            else Say(cordGood == 1 ? "*cough*... it almost caught." : "*sputter*... one more!", 1.4f);
                        }
                        else if (cordPull > 3f) { Say("Pull harder! Yank the mouse DOWN, fast.", 1.5f); Sfx.Play("creak", 0.3f, 1.4f); }
                        cordPull = 0f; cordActive = false; cordIdle = 0f;
                    }
                }
                cordShow = Mathf.Lerp(cordShow, cordActive ? Mathf.Min(1f, cordPull / 18f) : 0f, dt * 14f);
                if (Inp.Down(K.E)) { CloseUI(); crankP = null; }
            }
            else if (ui == "crank" && crankP != null && GenStage() == 1)
            {
                // STEP 2: the control panel - click every button that's OFF (red) until they're all ON (green)
                bool all = true;
                foreach (var b in genBtns) if (!b) all = false;
                if (all)
                {
                    genStage[crankP.id] = 2;
                    Sfx.Play("chime", 0.8f);
                    Say("Panel's live. Now CRANK it: spin the mouse in circles!", 2.5f);
                }
                if (Inp.Down(K.E)) { CloseUI(); crankP = null; }
            }
            else if (ui == "crank" && crankP != null)
            {
                // STEP 3: crank it
                Vector2 md = Inp.MouseDelta();
                Vector2 tan = new Vector2(-Mathf.Sin(crankA), Mathf.Cos(crankA));
                float dA = Vector2.Dot(md, tan) / 4f;
                crankSpinV = Mathf.Lerp(crankSpinV, Mathf.Abs(dA) / Mathf.Max(dt, 0.001f), dt * 8f);
                crankA += dA;
                float prog = crankProg[crankP.id];
                prog += Mathf.Abs(dA) / (Mathf.PI * 2f) * 0.085f;           // ~12 full turns to start it
                if (Mathf.Abs(dA) < 0.002f) prog -= dt * 0.03f;               // stop and it winds back down
                crankProg[crankP.id] = Mathf.Clamp01(prog);
                noiseRadius = Mathf.Max(noiseRadius, 18f);                     // LOUD: Aagar and friends hear it
                if (Mathf.Abs(dA) > 0.02f && Mathf.Repeat(Time.time, 0.3f) < dt) Sfx.Play("creak", 0.35f, 0.8f + crankProg[crankP.id]);
                if (crankProg[crankP.id] >= 1f)
                {
                    var p = crankP;
                    SetFlag(J.GS(p.d, "flag"));
                    CloseUI(); crankP = null;
                    Sfx.Play("zap", 1f, 0.6f); Sfx.Play("chime", 0.8f); Shake(0.5f);
                    Say(J.GS(p.d, "done", "The generator roars to life!"), 2.5f);
                    if (J.Has(p.d, "group"))
                    {
                        bool all = true;
                        foreach (var q in puzzles) if (q.type == "generator" && J.GS(q.d, "group") == J.GS(p.d, "group") && !Flag(J.GS(q.d, "flag"))) all = false;
                        if (all) SetFlag(J.GS(p.d, "group"));
                    }
                }
                if (Inp.Down(K.E)) { CloseUI(); crankP = null; }
            }
            else if (crankP != null && ui != "crank") crankP = null;

            TutTick(dt);
        }

        // ================================================================ VHS tape stations (cassette -> its station)
        bool TapeStationNear(out TapeTV tv)
        {
            tv = null;
            foreach (var t in tapeTVs)
            {
                if (t.root == null || !t.needCassette || t.playing || t.done) continue;
                if (!carriedTapes.Contains(t.it.id)) continue;
                Vector3 d = t.root.position - player.transform.position; d.y = 0;
                if (d.magnitude < 2.8f) { tv = t; return true; }
            }
            return false;
        }

        // ================================================================ the opening tutorial
        static readonly string[] TUT = {
            "MOVE THE MOUSE to look around",
            "W A S D to walk",
            "Hold SHIFT to sprint",
            "CTRL to sneak",
            "SPACE to jump",
            "Grab your gear from the bench: press 1 magnet, 2 hook, 3 laser to fit one",
            "Press 3 for the laser, then LEFT CLICK: it stuns MXs for a few seconds",
            "Press 2 for the hook, then swing up to the balcony (H = handbook)",
        };
        // The browser touch path cannot press a mouse or a keyboard; keep the same beat
        // count and progression, but show instructions the overlay can actually perform.
        static readonly string[] TUT_TOUCH = {
            "DRAG THE RIGHT SIDE to look around",
            "USE THE STICK on the left to walk",
            "HOLD SPRINT to run",
            "TAP CROUCH to sneak",
            "TAP JUMP to jump",
            "Grab your gear from the bench: tap 1 magnet, 2 hook, 3 laser to fit one",
            "Tap 3 for the laser, then tap E: it stuns MXs for a few seconds",
            "Tap 2 for the hook, then swing up to the balcony",
        };

        void TutNext() { tutStep++; tutT = 0f; tutFrom = player.transform.position; if (tutStep < TUT.Length) Sfx.Play("chime", 0.4f, 1.6f); }

        void TutTick(float dt)
        {
            if (tutStep < 0) { tutText = ""; return; }
            if (tutStep >= TUT.Length) { tutText = ""; tutStep = -1; Say("You're ready. Find out what happened to this place.", 3f); return; }
            tutT += dt;
            // QF11: the controls hint must be gone after 8 s even if the player never moves; the old
            // step timer advanced to another hint and left "W A S D to walk" on screen at 15 s.
            if (tutT > 8f) { tutText = ""; tutStep = -1; return; }
            var hints = PlatformInput.TouchUi ? TUT_TOUCH : TUT;
            tutText = hints[tutStep];
            switch (tutStep)
            {
                case 0: tutLook += Inp.MouseDelta().magnitude; if (tutLook > 60f) TutNext(); break;
                case 1: if (MX.Flat(player.transform.position, tutFrom) > 3f) TutNext(); break;
                case 2: if (player.sprinting) tutSprint += dt; if (tutSprint > 0.6f) TutNext(); break;
                case 3: if (player.sneaking) TutNext(); break;
                case 4: if (player.airborne) TutNext(); break;
                case 5: if (player.hasLaserTool && player.hasGrapple && player.hasMagnet) TutNext(); break;
                case 6: if (player.laserCd > 0f) TutNext(); break;
                case 7: if (!player.grappling && player.transform.position.y > 1.9f) TutNext(); break;   // swung up onto the balcony
            }
            if (tutT > 6f) TutNext();   // a hint hides after ~6 s whether or not the action was done
        }
    }
}
