// SESSION QF2/QF3 - the MX face rigs. Each MX ships a FaceKit FBX: the mixamorig skeleton plus eye parts
// (EyeGlow_<MX>_L/_R with Blink / Wide / Slit shapes) or, for Omega 030, two goggle lens screens fed by
// Resources/Faces/Omega030/030_<Expression>_L/_R.png. Kabob and Aagar also carry MouthOpen.
//
// The kit's meshes are re-skinned onto the LIVE body: every bone is remapped by name, rootBone is the live
// hips, the kit's own skeleton is thrown away. A part whose bones cannot be matched is rigidly hung off the
// live head using its transform relative to the kit's head bone. Everything is guarded - if a kit is missing
// the MX keeps the body it already had.
//
// QF3 adds the state machine. MXM2Body calls Drive() from its LateUpdate (after the animator), so the face
// reads the SAME AI state, stun and growl the rest of the character does, and the tour drives it with
// MXM2Body.forceState. States: idle/patrol (soft white, blink 3-6 s), notice (Wide, yellow, 0.3 s),
// chase (Slit, red, flicker), jumpscare (Wide, full red), stunned (flicker then dim), power out (dim).
using System.Collections.Generic;
using UnityEngine;

namespace MXMortem
{
    public class MXFace : MonoBehaviour
    {
        public string mx;
        public Transform head;
        public int eyeParts;          // how many eye renderers were re-skinned
        public string lastExpr = "";  // the 030 expression on screen right now
        public string lastState = ""; // the eye state the driver last asked for (a test hook)
        public int screenCell = -1;   // 090's current atlas cell (a test hook)

        readonly List<SkinnedMeshRenderer> eyes = new List<SkinnedMeshRenderer>();
        readonly List<Material> lensMats = new List<Material>();
        readonly List<Renderer> screens = new List<Renderer>();   // 090's TV screen(s)
        readonly List<Renderer> lensRends = new List<Renderer>();  // 030's goggle lenses (screens, not eyes)
        SkinnedMeshRenderer jawMesh;
        int blinkI = -1, wideI = -1, slitI = -1, jawI = -1;
        Enemy enemy;
        float[] ampBuf;               // growl amplitude for the jaw

        float blinkT = 2f, blinkK;    // time to the next blink, 0..1 blink progress
        float wideK, slitK;           // eased eye weights
        float dimK;                   // 0 lit .. 1 out (stunned / power out)
        float flickT;
        float scareT;                 // forced jumpscare face
        float noticeT;                // forced notice (Wide, yellow)
        float jawWanted;              // 0..1, forced (roar / scream)
        float jawPulse;               // the idle twitch / chase rhythm
        string eyeState = "idle";

        // 030's lens sequence
        float loopT = 5f, loopGap = 6f; int loopI = -1; float loopStep;
        float lensHold;               // seconds the current expression has been on screen
        bool wasAware;
        static Texture2D staticTex;   // generated once: the TV's static

        public static bool on = true;
        public static int attached;

        // ---------------------------------------------------------------- attach
        public static MXFace Attach(GameObject bodyRoot, string mx, Transform head)
        {
            if (!on || bodyRoot == null || string.IsNullOrEmpty(mx)) return null;
            var kit = Resources.Load<GameObject>("Faces/" + mx + "/" + mx + "_FaceKit");
            if (kit == null)
            {
                // SESSION QF3: Omega 090 has no face kit - his TV screen is the face, so he still needs the
                // driver for the expression cells.
                if (mx != "Omega090") return null;
                var f0 = bodyRoot.AddComponent<MXFace>();
                f0.mx = mx; f0.head = head;
                f0.IndexScreen(bodyRoot); f0.BuildStatic();
                attached++;
                Debug.Log("MXFACE Omega090 no kit, screens=" + f0.screens.Count);
                return f0;
            }
            MXFace f = null;
            try
            {
                var inst = Object.Instantiate(kit, bodyRoot.transform, false);
                inst.name = "facekit_" + mx;
                var live = new Dictionary<string, Transform>();
                foreach (var t in bodyRoot.GetComponentsInChildren<Transform>(true))
                    if (!live.ContainsKey(t.name)) live[t.name] = t;
                Transform hips = Pick(live, "mixamorig:Hips", "Hips");
                head = head != null ? head : Pick(live, "mixamorig:Head", "Head");
                Transform kitHead = Pick2(inst.transform, "mixamorig:Head", "Head");

                f = bodyRoot.AddComponent<MXFace>();
                f.mx = mx; f.head = head;
                var rends = inst.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                var loose = new List<SkinnedMeshRenderer>();
                foreach (var smr in rends)
                {
                    if (smr == null || smr.sharedMesh == null) continue;
                    string n = smr.name.ToLowerInvariant();
                    bool isEye = n.Contains("eyeglow") || n.Contains("eyescreen") || n.Contains("lens") || n.Contains("eye");
                    bool hasMouth = false;
                    for (int bi = 0; bi < smr.sharedMesh.blendShapeCount && !hasMouth; bi++)
                        hasMouth = smr.sharedMesh.GetBlendShapeName(bi).IndexOf("mouthopen", System.StringComparison.OrdinalIgnoreCase) >= 0;
                    // SESSION QF2: the kit also carries a copy of the whole MX body; drawing it over the live
                    // body (with the kit's missing materials) read as white torn patches. Only the eyes and a
                    // jaw-shaped body mesh come out of the kit.
                    if (!isEye && !hasMouth) continue;

                    var bones = new Transform[smr.bones.Length];
                    bool ok = true;
                    for (int i = 0; i < smr.bones.Length; i++)
                    {
                        var b = smr.bones[i];
                        Transform m = null;
                        if (b != null) live.TryGetValue(b.name, out m);
                        if (m == null) { ok = false; break; }
                        bones[i] = m;
                    }
                    if (!ok)
                    {
                        // SESSION QF3: the bone remap could not place this part. Hang it rigidly off the live
                        // head, keeping its transform relative to the kit's own head bone.
                        if (kitHead != null && head != null) { smr.transform.SetParent(kitHead, false); loose.Add(smr); }
                        continue;
                    }
                    smr.transform.SetParent(bodyRoot.transform, true);
                    smr.bones = bones;
                    smr.rootBone = hips != null ? hips : bones.Length > 0 ? bones[0] : null;
                    smr.updateWhenOffscreen = true;
                    smr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    if (isEye)
                    {
                        f.eyeParts++;
                        if (n.Contains("eyescreen"))
                        {
                            // SESSION QF3: 030's lenses are SCREENS, not glowing eyes - their texture is the
                            // expression. They must not get the plain eye material or a colour tint, or every
                            // expression (Idle, Angry, Enraged) would read as the same flat disc.
                            f.lensRends.Add(smr);
                            foreach (var m in smr.materials) if (m != null) f.lensMats.Add(m);
                        }
                        else f.eyes.Add(smr);
                        f.Index(smr);
                    }
                    else
                    {
                        f.jawMesh = smr; f.Index(smr);
                        Material[] live2 = null;
                        foreach (var lr in bodyRoot.GetComponentsInChildren<Renderer>(true))
                        {
                            if (lr == null || lr.transform.IsChildOf(smr.transform)) continue;
                            if (lr.sharedMaterials.Length > 0 && lr.sharedMaterials[0] != null) { live2 = lr.sharedMaterials; break; }
                        }
                        if (live2 != null && live2.Length > 0)
                        {
                            int nn = smr.sharedMesh != null ? Mathf.Max(1, smr.sharedMesh.subMeshCount) : 1;
                            var arr = new Material[nn];
                            for (int ai = 0; ai < nn; ai++) arr[ai] = live2[Mathf.Min(ai, live2.Length - 1)];
                            smr.sharedMaterials = arr;
                        }
                    }
                }
                // the loose ones: rigid, under the live head
                foreach (var smr in loose)
                {
                    Vector3 lp = smr.transform.localPosition, ls = smr.transform.localScale;
                    Quaternion lr2 = smr.transform.localRotation;
                    smr.transform.SetParent(head, false);
                    smr.transform.localPosition = lp; smr.transform.localRotation = lr2;
                    Vector3 hp = head.lossyScale;
                    smr.transform.localScale = new Vector3(ls.x / Mathf.Max(1e-5f, Mathf.Abs(hp.x)),
                                                           ls.y / Mathf.Max(1e-5f, Mathf.Abs(hp.y)),
                                                           ls.z / Mathf.Max(1e-5f, Mathf.Abs(hp.z)));
                    f.eyes.Add(smr); f.eyeParts++;
                    Debug.Log("MXFACE " + mx + " rigid part " + smr.name + " under head");
                }
                Object.Destroy(inst);
                f.PrepareEyeMaterials();
                f.AlignEyePair();           // QF4: a disc that sits high in its socket gets nudged down
                f.IndexScreen(bodyRoot); f.BuildStatic();
                attached++;
                Debug.Log("MXFACE " + mx + " eyes=" + f.eyes.Count + " lenses=" + f.lensMats.Count +
                          " jaw=" + (f.jawMesh != null ? f.jawMesh.name : "-") +
                          " blink=" + f.blinkI + " wide=" + f.wideI + " slit=" + f.slitI + " jawShape=" + f.jawI +
                          " head=" + (head != null ? head.name : "none"));
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("MXFACE " + mx + " failed: " + e.Message);
            }
            return f;
        }

        // SESSION QF3: the kit's eye discs come in with a material that has no colour property at all, so
        // every state tinter (white idle, yellow notice, red chase) silently did nothing and the eyes read
        // white in all three frames. Give each eye part our own emissive URP Lit material that KEEPS the
        // kit's texture, so the states actually change and Bloom can pick the glow up later.
        void PrepareEyeMaterials()
        {
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            if (lit == null) return;
            for (int i = 0; i < eyes.Count; i++)
            {
                var smr = eyes[i];
                if (smr == null) continue;
                if (lensRends.Contains(smr)) continue;
                var src = smr.sharedMaterial;
                var tex = src != null ? src.mainTexture : null;
                var mats = new Material[Mathf.Max(1, smr.sharedMesh != null ? smr.sharedMesh.subMeshCount : 1)];
                for (int mi = 0; mi < mats.Length; mi++)
                {
                    var m = new Material(lit);
                    m.name = "mx_eye_" + mx + "_" + mi;
                    if (tex != null)
                    {
                        m.mainTexture = tex;
                        if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
                    }
                    // QF3: a glossy eye disc caught the key light as a white specular blob, which turned
                    // the red chase state salmon. Matte, no specular: the colour is the state.
                    if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0f);
                    if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", 0f);
                    if (m.HasProperty("_SpecularHighlights")) m.SetFloat("_SpecularHighlights", 0f);
                    if (m.HasProperty("_EnvironmentReflections")) m.SetFloat("_EnvironmentReflections", 0f);
                    if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0f);
                    m.EnableKeyword("_EMISSION");
                    if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", Color.white);
                    mats[mi] = m;
                }
                smr.materials = mats;
            }
            if (eyes.Count > 0) Debug.Log("MXFACE " + mx + " eye material rebuilt on " + eyes.Count + " parts");
        }

        // SESSION QF4: Hush's left eye disc sat slightly high. A skinned part ignores its transform, so the
        // disc's own vertices have to move: measure both discs' centroids in mesh space and slide the left
        // one down by the difference, which is exactly how far it is out of line with the right one.
        void AlignEyePair()
        {
            // SESSION QF4: Hush's left eye disc sat slightly high. The kit meshes are not read/write, so their
            // vertices cannot be moved, and the two discs' centroids already match. What CAN move is the
            // disc's bone: this part hangs off nothing but the head, so swap that bone for a child of the
            // head placed a few millimetres lower and the disc slides down in the head's own space.
            if (mx != "Hush" || head == null) return;
            SkinnedMeshRenderer l = null;
            for (int i = 0; i < eyes.Count; i++)
            {
                var e = eyes[i];
                if (e == null) continue;
                string n = e.name.ToLowerInvariant();
                if (n.EndsWith("_l") || n.Contains("left")) { l = e; break; }
            }
            if (l == null) return;
            var bb = l.bones;
            if (bb == null || bb.Length == 0) return;
            // the bone array is per-renderer, so giving THIS disc its own offset copies of its bones moves the
            // disc and nothing else (the body keeps the originals). Both bones get the same world delta, so the
            // disc slides rigidly down the face whatever the weights are.
            const float D = 0.006f;
            Vector3 worldDelta = head.up * -D;
            var nb = l.bones;
            for (int i = 0; i < nb.Length; i++)
            {
                var b = nb[i];
                if (b == null) continue;
                var fix = new GameObject("eye_fix_hush_l_" + i);
                fix.transform.SetParent(b, false);
                fix.transform.localPosition = b.InverseTransformVector(worldDelta);
                fix.transform.localRotation = Quaternion.identity;
                fix.transform.localScale = Vector3.one;
                nb[i] = fix.transform;
            }
            l.bones = nb;
            Debug.Log("MXFACE Hush left eye nudged down " + D.ToString("0.000") + " m over " + nb.Length + " bones");
        }

        // where the eyes (or 090's TV) actually are, for the tour's framing
        public Bounds EyeBounds()
        {
            Bounds b = default(Bounds); bool any = false;
            var list = eyes.Count > 0 ? eyes.Count : 0;
            for (int i = 0; i < list; i++)
            {
                var r = eyes[i];
                if (r == null) continue;
                if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
            }
            for (int i = 0; i < screens.Count; i++)
            {
                var r = screens[i];
                if (r == null) continue;
                if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
            }
            if (!any) return new Bounds(head != null ? head.position : transform.position, Vector3.one * 0.2f);
            return b;
        }

        static Transform Pick(Dictionary<string, Transform> map, params string[] names)
        {
            for (int i = 0; i < names.Length; i++)
            {
                Transform t;
                if (map.TryGetValue(names[i], out t)) return t;
                foreach (var kv in map)
                    if (kv.Key.EndsWith(names[i], System.StringComparison.OrdinalIgnoreCase)) return kv.Value;
            }
            return null;
        }
        static Transform Pick2(Transform root, params string[] names)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                for (int i = 0; i < names.Length; i++)
                    if (t.name == names[i] || t.name.EndsWith(names[i], System.StringComparison.OrdinalIgnoreCase)) return t;
            return null;
        }

        void Index(SkinnedMeshRenderer smr)
        {
            var mesh = smr.sharedMesh;
            if (mesh == null) return;
            for (int i = 0; i < mesh.blendShapeCount; i++)
            {
                string n = mesh.GetBlendShapeName(i).ToLowerInvariant();
                if (n.Contains("blink") && blinkI < 0) blinkI = i;
                else if (n.Contains("wide") && wideI < 0) wideI = i;
                else if (n.Contains("slit") && slitI < 0) slitI = i;
                else if ((n.Contains("mouthopen") || n.Contains("mouth")) && jawI < 0) jawI = i;
            }
        }

        void IndexScreen(GameObject bodyRoot)
        {
            if (mx != "Omega090") return;
            foreach (var r in bodyRoot.GetComponentsInChildren<Renderer>(true))
            {
                if (r == null || r.sharedMaterial == null) continue;
                var t = r.sharedMaterial.mainTexture;
                bool byName = r.name.IndexOf("screen", System.StringComparison.OrdinalIgnoreCase) >= 0;
                bool byTex = t != null && (t.name.IndexOf("atlas", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                                           t.name.IndexOf("expression", System.StringComparison.OrdinalIgnoreCase) >= 0);
                if (byName || byTex) screens.Add(r);
            }
            if (screens.Count > 0) Screen("calm");
            Debug.Log("MXFACE Omega090 screens=" + screens.Count);
        }

        void BuildStatic()
        {
            if (staticTex != null) return;
            staticTex = new Texture2D(48, 48, TextureFormat.RGB24, false);
            staticTex.name = "mx_tv_static";
            staticTex.filterMode = FilterMode.Point;
            var px = new Color32[48 * 48];
            var r = new System.Random(7);
            for (int i = 0; i < px.Length; i++)
            {
                int v = r.Next(0, 3) == 0 ? 210 : r.Next(20, 120);
                px[i] = new Color32((byte)(v / 4), (byte)v, (byte)Mathf.Min(255, v + 20), 255);
            }
            staticTex.SetPixels32(px); staticTex.Apply();
        }

        // ---------------------------------------------------------------- instance API (the tour calls these
        // directly on the body it is photographing; the static lookups below are for gameplay code that only
        // knows the MX's kind, and a stale body could otherwise answer for the wrong one)
        public void EyesNow(string state)
        {
            eyeState = state;
            if (state == "notice") noticeT = 0.3f;
            if (state == "scare") scareT = 3f;
        }
        public void JawNow(float v) { jawWanted = Mathf.Clamp01(v); }
        public void SetNow(string expr)
        {
            if (string.IsNullOrEmpty(expr)) return;
            lastExpr = expr;
            if (mx == "Omega030") SetLens(expr);
            else if (mx == "Omega090") ScreenFromExpr(expr);
        }

        // ---------------------------------------------------------------- the API
        static MXFace BodyOf(string kind)
        {
            string mx = MXM2View.NameFor(kind);
            MXFace best = null;
            foreach (var f in Object.FindObjectsByType<MXFace>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (f == null) continue;
                if (f.mx == mx) return f;
                if (best == null) best = f;
            }
            return best;
        }

        // an expression by name: 030's lenses swap their texture, 090 picks a TV cell, everyone else an eye state
        public static void Set(string kind, string expr)
        {
            var f = BodyOf(kind);
            if (f == null || string.IsNullOrEmpty(expr)) return;
            f.lastExpr = expr;
            if (f.mx == "Omega030") f.SetLens(expr);
            else if (f.mx == "Omega090") f.ScreenFromExpr(expr);
            else
            {
                string e = expr.ToLowerInvariant();
                if (e.Contains("enrag") || e.Contains("threat") || e.Contains("angry") || e.Contains("alarm") || e.Contains("surpris")) Eyes(kind, "chase");
                else if (e.Contains("scare") || e.Contains("dead") || e.Contains("stun") || e.Contains("dizzy")) Eyes(kind, "scare");
                else if (e.Contains("off") || e.Contains("static") || e.Contains("glitch")) Eyes(kind, "off");
            }
        }

        // "idle" | "notice" | "chase" | "scare" | "off" | "stunned"
        public static void Eyes(string kind, string state)
        {
            var f = BodyOf(kind);
            if (f == null) return;
            f.eyeState = state;
            if (state == "notice") f.noticeT = 0.3f;
            if (state == "scare") f.scareT = 3f;   // sticky: a long frame must not drop the scare face
        }

        public static void Jaw(string kind, float v)
        {
            var f = BodyOf(kind);
            if (f != null) f.jawWanted = Mathf.Clamp01(v);
        }

        // ---------------------------------------------------------------- 030 lenses
        void SetLens(string expr)
        {
            if (lensMats.Count == 0) return;
            var l = Resources.Load<Texture2D>("Faces/Omega030/030_" + expr + "_L");
            var r = Resources.Load<Texture2D>("Faces/Omega030/030_" + expr + "_R");
            if (l == null || r == null) return;            // an unknown name keeps the last face
            for (int i = 0; i < lensMats.Count; i++)
            {
                var m = lensMats[i];
                if (m == null) continue;
                var tex = (lensMats.Count > 1 && i % 2 == 1) ? r : l;
                m.mainTexture = tex;
                if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
                if (m.HasProperty("_EmissionMap")) { m.SetTexture("_EmissionMap", tex); m.EnableKeyword("_EMISSION"); }
            }
            lastExpr = expr; lensHold = 0f;
        }

        // ---------------------------------------------------------------- 090 TV cells (the 4x4 expression grid)
        // QF9: the screen mesh is not necessarily UV 0..1 - the real 090 tube has its own UV island. The
        // cell is mapped through the mesh's own UV rectangle so one atlas cell covers exactly that glass.
        static bool loggedUv;
        static readonly System.Collections.Generic.Dictionary<Mesh, Vector4> uvRects = new System.Collections.Generic.Dictionary<Mesh, Vector4>();
        static Vector4 UvRect(Renderer r)
        {
            Mesh m = null;
            var smr = r as SkinnedMeshRenderer;
            if (smr != null) m = smr.sharedMesh;
            else { var mf = r.GetComponent<MeshFilter>(); if (mf != null) m = mf.sharedMesh; }
            if (m == null) return new Vector4(0f, 0f, 1f, 1f);
            Vector4 q;
            if (uvRects.TryGetValue(m, out q)) return q;
            var uv = m.uv;
            if (uv == null || uv.Length == 0) return new Vector4(0f, 0f, 1f, 1f);
            float x0 = 9f, y0 = 9f, x1 = -9f, y1 = -9f;
            foreach (var v in uv)
            {
                if (v.x < x0) x0 = v.x; if (v.x > x1) x1 = v.x;
                if (v.y < y0) y0 = v.y; if (v.y > y1) y1 = v.y;
            }
            q = new Vector4(x0, y0, x1, y1);
            uvRects[m] = q;
            Debug.Log("QF9 UV " + r.name + " uv=" + x0.ToString("0.000") + "," + y0.ToString("0.000") + " .. " +
                      x1.ToString("0.000") + "," + y1.ToString("0.000") + " mesh=" + m.name);
            return q;
        }

        void Screen(string face)
        {
            if (screens.Count == 0) return;
            int col = 0, row = 0; Texture tex = null; bool useStatic = false; float tint = 1f;
            var grid = Resources.Load<Texture2D>("Omega/omega_face_expression_grid");
            switch (face)
            {
                case "calm": col = 0; row = 0; tex = grid; break;          // the classic grin
                case "happy": col = 0; row = 1; tex = grid; break;         // closed happy eyes
                case "surprised": col = 0; row = 3; tex = grid; break;     // the O mouth
                case "angry": col = 2; row = 2; tex = grid; break;         // brows down, flat mouth
                case "furious": col = 3; row = 2; tex = grid; break;
                case "demon": col = 2; row = 3; tex = grid; break;         // red eyes, fangs
                case "static": useStatic = true; break;
                case "off": tint = 0f; tex = grid; break;
                default: col = 0; row = 0; tex = grid; break;
            }
            screenCell = useStatic ? 16 : row * 4 + col;
            BuildStatic();
            foreach (var r in screens)
            {
                if (r == null) continue;
                var mats = r.materials;
                foreach (var m in mats)
                {
                    if (m == null) continue;
                    var t = useStatic ? staticTex : tex;
                    if (t == null) continue;
                    m.mainTexture = t;
                    if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", t);
                    if (m.HasProperty("_EmissionMap")) { m.SetTexture("_EmissionMap", t); m.EnableKeyword("_EMISSION"); }
                    // one cell only, never the whole sheet, fitted to the mesh's own UV rectangle
                    float cols = useStatic ? 1f : 4f, rows = useStatic ? 1f : 4f;
                    var q = UvRect(r);
                    float uw = Mathf.Max(1e-4f, q.z - q.x), uh = Mathf.Max(1e-4f, q.w - q.y);
                    float cw = 1f / cols, chh = 1f / rows;
                    float cx = useStatic ? 0f : col * cw, cy = useStatic ? 0f : 1f - (row + 1f) * chh;
                    // QF9: the cells are square (1024x1024 sheet / 4x4) and the glass is not, so the cell
                    // is COVERED over the glass: it fills it edge to edge with no gap and no stretch, and
                    // the little that does not fit is cropped evenly off the long axis. Logged so the
                    // aspect of the tube is on record.
                    var gb = r.bounds.size;
                    float glassAspect = gb.y > 0.001f ? Mathf.Max(0.2f, gb.x / gb.y) : 1f;
                    float cellAspect = (useStatic || tex == null) ? glassAspect : (tex.width / (float)cols) / (tex.height / (float)rows);
                    float uSpan = 1f, vSpan = 1f;
                    if (glassAspect > cellAspect) uSpan = cellAspect / glassAspect;      // crop the cell's sides
                    else vSpan = glassAspect / Mathf.Max(0.001f, cellAspect);             // crop top/bottom
                    float cu = cx + (cw - cw * uSpan) * 0.5f, cv = cy + (chh - chh * vSpan) * 0.5f;
                    var scl = new Vector2(cw * uSpan / uw, chh * vSpan / uh);
                    var off = new Vector2(cu - q.x * scl.x, cv - q.y * scl.y);
                    if (!loggedUv) { loggedUv = true; Debug.Log("QF9 FACE glass=" + gb.x.ToString("0.00") + "x" + gb.y.ToString("0.00") +
                        " aspect=" + glassAspect.ToString("0.00") + " cell=" + cellAspect.ToString("0.00") +
                        " cellUv=" + uSpan.ToString("0.00") + "x" + vSpan.ToString("0.00")); }
                    m.mainTextureScale = scl;
                    m.mainTextureOffset = off;
                    // URP reads _BaseMap's own ST, not _MainTex_ST, so both have to be set
                    if (m.HasProperty("_BaseMap")) { m.SetTextureScale("_BaseMap", scl); m.SetTextureOffset("_BaseMap", off); }
                    if (m.HasProperty("_MainTex")) { m.SetTextureScale("_MainTex", scl); m.SetTextureOffset("_MainTex", off); }
                    if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", new Color(1f, 1f, 1f) * (0.85f * tint));
                    if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", new Color(tint, tint, tint));
                }
                r.materials = mats;
            }
            lastExpr = face;
        }

        // QF9: set the TV cell immediately (the tour photographs it; a frozen MX would ignore the queue)
        public void Show(string expr) { ScreenFromExpr(expr); }

        void ScreenFromExpr(string expr)
        {
            string e = expr.ToLowerInvariant();
            if (e.Contains("demon") || e.Contains("enrag") || e.Contains("scare")) Screen("demon");
            else if (e.Contains("furious")) Screen("furious");
            else if (e.Contains("angry") || e.Contains("threat")) Screen("angry");
            else if (e.Contains("surpris") || e.Contains("alarm")) Screen("surprised");
            else if (e.Contains("static") || e.Contains("glitch")) Screen("static");
            else if (e.Contains("off")) Screen("off");
            else if (e.Contains("happy") || e.Contains("cheer")) Screen("happy");
            else Screen("calm");
        }

        // ---------------------------------------------------------------- every frame, from MXM2Body
        public void Drive(Enemy e, float dt)
        {
            if (dt <= 0f) dt = 0.016f;
            enemy = e;
            if (e != null && e.frozen) return;   // QF9: no blink, no jaw, no cell change on a frozen MX
            /* ---- the AI state, and what the eyes should do about it ---- */
            // QF3: clamped, because a long frame (the tour encoding a 900 px PNG) handed dt of over a second
            // and ate the whole scare timer, so the scare frame came out as a chase face.
            float tstep = Mathf.Min(dt, 0.1f);
            if (scareT > 0f) scareT -= tstep;
            if (noticeT > 0f) noticeT -= tstep;
            string ai = e != null && !string.IsNullOrEmpty(e.state) ? e.state : (MXM2Body.forceState.Length > 0 ? MXM2Body.forceState : "linger");
            bool stunned = e != null && e.stun > 0.25f;
            float aware = ai == "chase" ? 1f : ai == "search" ? 0.7f : ai == "sniff" ? 0.55f : ai == "patrol" ? 0.4f : 0.12f;
            float dist = 999f;
            var pl = Game.I != null ? Game.I.player : null;
            if (pl != null) dist = Vector3.Distance(pl.transform.position, head != null ? head.position : transform.position);
            bool seen = aware > 0.9f && dist < 40f;

            // a fresh sighting: Wide + yellow for 0.3 s before the chase face takes over
            if (seen && !wasAware) noticeT = 0.3f;
            wasAware = seen;

            string want;
            if (scareT > 0f) want = "scare";
            else if (stunned) want = "stunned";
            else if (noticeT > 0f) want = "notice";
            else if (ai == "chase") want = "chase";
            else if (ai == "search") want = "search";
            else if (Level.I != null && Level.I.blackout) want = "off";
            else want = "idle";
            if ((mx == "Hush" || mx == "Vellum") && want == "idle") want = "dark";   // sculpted-shut eyes stay dark
            eyeState = want; lastState = want;

            /* ---- eye weights and colour ---- */
            float wantWide = want == "notice" || want == "scare" ? 100f : 0f;
            float wantSlit = want == "chase" ? 70f : (want == "search" || want == "stunned" ? 45f : 0f);
            wideK = Mathf.MoveTowards(wideK, wantWide, dt * 420f);
            slitK = Mathf.MoveTowards(slitK, wantSlit, dt * 320f);
            dimK = Mathf.MoveTowards(dimK, want == "off" ? 1f : 0f, dt * (want == "off" ? 2.5f : 6f));

            if (blinkI >= 0 && want == "idle")
            {
                blinkT -= dt;
                if (blinkT <= 0f) { blinkT = Random.Range(3f, 6f); blinkK = 1f; }
            }
            if (blinkK > 0f) blinkK = Mathf.Max(0f, blinkK - dt / 0.15f);
            float blink = blinkK > 0f ? Mathf.Sin(blinkK * Mathf.PI) * 100f : 0f;

            for (int i = 0; i < eyes.Count; i++)
            {
                var smr = eyes[i];
                if (smr == null) continue;
                if (blinkI >= 0) smr.SetBlendShapeWeight(blinkI, blink);
                if (wideI >= 0) smr.SetBlendShapeWeight(wideI, wideK);
                if (slitI >= 0) smr.SetBlendShapeWeight(slitI, slitK);
                float flick = 1f;
                if (want == "scare" || want == "stunned" || want == "chase")
                {
                    flickT += dt * (want == "stunned" ? 30f : 9f);
                    float n = Mathf.PerlinNoise(flickT, 0.37f);
                    flick = want == "stunned" ? (Mathf.Repeat(flickT, 0.16f) < 0.08f ? 1f : 0.08f) : 0.78f + n * 0.22f;
                }
                Color c;
                switch (want)
                {
                    case "notice": c = new Color(1f, 0.92f, 0.35f); break;
                    case "chase": c = new Color(1f, 0.05f, 0.03f); break;
                    case "search": c = new Color(1f, 0.45f, 0.1f); break;
                    case "scare": c = new Color(1f, 0.02f, 0.015f); break;
                    case "stunned": c = new Color(1f, 0.2f, 0.12f); break;
                    case "off": c = new Color(0.05f, 0.05f, 0.06f); break;
                    case "dark": c = new Color(0.03f, 0.03f, 0.04f); break;
                    default: c = new Color(0.95f, 0.95f, 1f) * 0.9f; break;
                }
                c *= flick * (1f - dimK * 0.95f);
                var mats = smr.materials;
                for (int mi = 0; mi < mats.Length; mi++)
                {
                    var m = mats[mi];
                    if (m == null) continue;
                    if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
                    if (m.HasProperty("_Color")) m.SetColor("_Color", c);
                    if (m.HasProperty("_EmissionColor")) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", c * (want == "scare" || want == "chase" ? 1.25f : 2.2f)); }   // ACES washes a 2.2x red out to peach
                }
                smr.materials = mats;
            }

            /* ---- the jaw: twitch at idle, pulses while chasing, wide on a roar or a scream ---- */
            if (jawMesh != null && jawI >= 0)
            {
                float want2 = 0f;
                if (want == "scare" || jawWanted > 0.9f) want2 = 1f;
                else if (jawWanted > 0.01f) want2 = jawWanted;
                else if (want == "chase")
                {
                    // synced to the growl coming out of the MX's own AudioSource, not to a clock
                    float amp = GrowlAmp();
                    jawPulse += dt * (2f + amp * 9f);
                    want2 = Mathf.Lerp(0.30f, 0.70f, amp) * (0.65f + 0.35f * Mathf.Abs(Mathf.Sin(jawPulse)));
                }
                else if (want == "idle" || want == "search")
                {
                    jawPulse -= dt;
                    if (jawPulse <= 0f) { jawPulse = Random.Range(1.5f, 4.5f); jawWanted = Random.Range(0f, 0.15f); }
                    want2 = jawWanted;
                }
                float cur = jawMesh.GetBlendShapeWeight(jawI);
                float target = Mathf.Lerp(0f, 100f, Mathf.Clamp01(want2));
                float rate = target > cur ? 900f : 240f;       // opens fast, closes slow
                jawMesh.SetBlendShapeWeight(jawI, Mathf.MoveTowards(cur, target, dt * rate));
            }

            /* ---- Omega 030's goggles follow her AI ---- */
            if (mx == "Omega030" && lensMats.Count > 0) LensAi(ai, want, dt);
            /* ---- Omega 090's TV: one cell at a time ---- */
            if (mx == "Omega090" && screens.Count > 0) TvAi(want, dt);
        }

        float GrowlAmp()
        {
            if (enemy == null || enemy.cue == null || !enemy.cue.isPlaying) return 0.25f;
            if (ampBuf == null) ampBuf = new float[256];
            enemy.cue.GetOutputData(ampBuf, 0);
            float s = 0f;
            for (int i = 0; i < ampBuf.Length; i++) s += Mathf.Abs(ampBuf[i]);
            return Mathf.Clamp01(s / ampBuf.Length * 12f);
        }

        void LensAi(string ai, string want, float dt)
        {
            lensHold += dt;
            // the long idle: IdleLoop0..5 at 180 ms a frame every 4-8 s, then a Tired blink
            if (want == "idle")
            {
                loopT -= dt;
                if (loopT <= 0f && loopI < 0) { loopI = 0; loopStep = 0f; loopGap = Random.Range(4f, 8f); }
                if (loopI >= 0)
                {
                    loopStep += dt;
                    if (loopStep >= 0.18f)
                    {
                        loopStep = 0f; loopI++;
                        if (loopI <= 5) { SetLens("IdleLoop" + loopI); return; }
                        SetLens(Random.value < 0.5f ? "Tired" : "Idle"); loopI = -1; loopT = loopGap;
                        return;
                    }
                    return;
                }
                if (lensHold > 12f) SetLens("Sleepy");
                else if (lensHold > 0.4f && lastExpr != "Idle") SetLens("Idle");
                return;
            }
            switch (want)
            {
                case "notice": SetLens("Alarmed"); break;
                case "chase":
                    // Angry / Threatening alternating, a beat each - and Angry straight away
                    if (lastExpr != "Angry" && lastExpr != "Threatening") SetLens("Angry");
                    else if (lensHold > 1.4f) SetLens(lastExpr == "Angry" ? "Threatening" : "Angry");
                    break;
                case "search": SetLens("Suspicious"); break;
                case "scare": SetLens("Enraged"); break;
                case "stunned": SetLens("Dizzy"); break;
                case "off":
                    if (lensHold > 2.4f) SetLens("Static");
                    else if (lensHold > 1.2f) SetLens("Glitch");
                    else SetLens("Off");
                    break;
                default:
                    // patrol: her head turns decide how she is looking
                    if (ai == "patrol")
                    {
                        float yaw = head != null ? Mathf.DeltaAngle(transform.eulerAngles.y, head.eulerAngles.y) : 0f;
                        if (yaw > 18f) SetLens("LookingLeft");
                        else if (yaw < -18f) SetLens("LookingRight");
                        else if (lensHold > 2f && lastExpr != "Idle") SetLens("Idle");
                    }
                    else if (lensHold > 1.2f && lastExpr != "Idle") SetLens("Idle");
                    break;
            }
        }

        void TvAi(string want, float dt)
        {
            string face;
            if (scareT > 0f) face = "demon";            // the jumpscare face outranks the AI for its beat
            else switch (want)
            {
                case "scare": face = "demon"; break;
                case "chase": face = "angry"; break;
                case "search": face = "angry"; break;
                case "stunned":
                    flickT += dt;
                    face = Mathf.Repeat(flickT, 0.3f) < 0.15f ? "static" : "surprised";
                    break;
                case "off": face = "off"; break;
                case "notice": face = "surprised"; break;
                default: face = "calm"; break;
            }
            if (face != lastExpr) Screen(face);
        }
    }
}
