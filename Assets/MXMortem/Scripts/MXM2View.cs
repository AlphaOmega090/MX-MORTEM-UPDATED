// SESSION M2 - the Mixamo bodies that replace the K1b procedural clips.
// The mesh, materials and scale come from the files in Resources/MixamoMX; the in-game model whose
// UVs they share supplies the materials, so each Mixamo body reads exactly like its old twin.
using UnityEngine;

namespace MXMortem
{
    public static class MXM2View
    {
        public static readonly string[] Names =
        {
            "Aagar", "Allas", "Echo", "Exceller", "Hush", "Kabob", "Omega030",
            "Omega090", "Snickee", "Sudden", "Tick", "Vellum", "X"
        };

        public static string BodySlot(string mx) { return (mx == "Exceller" || mx == "Snickee" || mx == "Vellum") ? "Skin" : "Idle"; }

        public static string PrefabPath(string mx) { return "MixamoMX/" + mx + "/" + mx + "@" + mx + "_" + BodySlot(mx); }

        public static string NameFor(string kind)
        {
            if (kind == "omega") return "Omega090";
            if (kind == "teacher") return "Omega030";
            if (kind == "snicker") return "Snickee";
            if (kind == "aagar") return "Aagar";
            if (kind == "kabob") return "Kabob";
            string s = OmegaRig.SheetName(kind);
            for (int i = 0; i < Names.Length; i++)
                if (string.Equals(Names[i], s, System.StringComparison.OrdinalIgnoreCase)) return Names[i];
            return null;
        }

        // Instantiates the Mixamo body under parent, scaled so it stands targetHeight tall with its feet
        // on the parent's floor. Returns the body (or null when the file is missing).
        public static GameObject Build(Transform parent, string mx, float targetHeight)
        {
            Transform ignored;
            return Build(parent, mx, targetHeight, out ignored);
        }

        public static GameObject Build(Transform parent, string mx, float targetHeight, out Transform head)
        {
            head = null;
            var prefab = Resources.Load<GameObject>(PrefabPath(mx));
            if (prefab == null) { Debug.LogWarning("M2: no Mixamo body for " + mx); return null; }
            var go = Object.Instantiate(prefab, parent, false);
            go.name = "mixamo_" + mx;

            // SESSION P2: the height a player sees is the MESH, not the bones. OmegaRig sizes the old
            // body by its renderer bounds (OmegaRig.cs: height / b.size.y), and the design sheets give
            // the figure's total height - hat, ears and all. HeadTop_End sits at the skull, so scaling
            // the skeleton span to the sheet height drew every MX about a tenth too tall. Scale the
            // bind-pose bounds instead, and stand the soles on the floor. The skeleton is the fallback:
            // eleven of the exported skins report a 1 cm bounds, which the guard below rejects.
            float low0, top0;
            if (!Skeleton(go, out low0, out top0)) { Debug.LogWarning("M2 " + mx + ": no mixamorig skeleton"); }
            float span = Mathf.Max(0.01f, top0 - low0);
            float lowM, highM;
            bool mesh = Bounds(go, out lowM, out highM);
            float drawn = highM - lowM;
            if (!mesh || drawn < span * 0.45f || drawn > span * 2.2f) { mesh = false; lowM = low0; highM = top0; drawn = span; }
            float k = Mathf.Clamp(targetHeight / Mathf.Max(0.01f, drawn), 0.0005f, 400f);
            float y0 = go.transform.position.y;
            float parentY = parent != null ? parent.position.y : 0f;
            go.transform.localScale *= k;
            float lowNew = y0 + (lowM - y0) * k;
            go.transform.position += Vector3.up * (parentY - lowNew);

            head = Find(go, "mixamorig:Head") ?? Find(go, "Head");
            var an = go.GetComponentInChildren<Animator>();
            if (an == null) an = go.AddComponent<Animator>();
            var ctrl = Resources.Load<RuntimeAnimatorController>("MixamoMX/" + mx + "/" + mx);
            if (ctrl != null) an.runtimeAnimatorController = ctrl;
            an.applyRootMotion = false;
            an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            foreach (var r in go.GetComponentsInChildren<SkinnedMeshRenderer>(true)) r.updateWhenOffscreen = true;
            return go;
        }

        // The old body already wears the right texture for these UVs (OmegaRig built that material from
        // the FINAL model's base colour), so the Mixamo body is dressed from it. The TV glass is not a
        // body material and is skipped: MXM2Body hangs the screen on the new head instead.
        static Material omega090Mat;
        static Material Omega090Mat(Material template)
        {
            if (omega090Mat != null) return omega090Mat;
            var bc = Resources.Load<Texture2D>("Omega/Omega090_FinalGLB_BaseColor");
            var nm = Resources.Load<Texture2D>("Omega/Omega090_FinalGLB_Normal");
            if (bc == null) return template;
            var m = new Material(template) { name = "Omega090_FinalGLB" };
            m.mainTextureScale = Vector2.one; m.mainTextureOffset = Vector2.zero;
            if (m.HasProperty("_BaseMap")) { m.SetTexture("_BaseMap", bc); m.SetTextureScale("_BaseMap", Vector2.one); m.SetTextureOffset("_BaseMap", Vector2.zero); }
            if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", bc);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", Color.white);
            if (nm != null && m.HasProperty("_BumpMap")) { m.SetTexture("_BumpMap", nm); m.EnableKeyword("_NORMALMAP"); }
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.35f);
            omega090Mat = m;
            return m;
        }

        public static void CopyMaterials(GameObject body, OmegaRig rig, string mx)
        {
            Material[] mats = null;
            if (rig != null)
            {
                foreach (var r in rig.GetComponentsInChildren<Renderer>(true))
                {
                    if (r == null || r.name.StartsWith("Screen")) continue;
                    if (r.sharedMaterials.Length > 0 && r.sharedMaterials[0] != null) { mats = r.sharedMaterials; break; }
                }
            }
            if (mats == null)
            {
                var orig = Resources.Load<GameObject>("Omega/FinalModels/" + mx + "_Gameplay_Rigged");
                if (orig != null)
                {
                    var os = orig.GetComponentInChildren<SkinnedMeshRenderer>(true);
                    if (os != null) mats = os.sharedMaterials;
                }
            }
            if (mats == null || mats.Length == 0) return;
            // Omega 090's Mixamo body is the FINAL_090 model, whose UVs do NOT match the old rig's texture:
            // dressing it from the old material scrambled him into red/blue blotches. Use the FINAL model's
            // own base colour + normal map (extracted from FINAL_090_MODEL.glb) instead.
            if (mx == "Omega090") mats = new[] { Omega090Mat(mats[0]) };
            foreach (var r in body.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (mx == "Omega090" && r.name.StartsWith("Screen")) continue;
                int n = r.sharedMesh != null ? Mathf.Max(1, r.sharedMesh.subMeshCount) : 1;
                var arr = new Material[n];
                for (int i = 0; i < n; i++) arr[i] = mats[Mathf.Min(i, mats.Length - 1)];
                r.sharedMaterials = arr;
                r.updateWhenOffscreen = true;
            }
        }

        // SESSION QF: a Mixamo body for a jumpscare / kill-cutscene copy. The old rig is still built (the
        // choreography poses it and the framing reads its head) but what the player sees is the real
        // Mixamo mesh, wearing the same materials and playing the MX's own Attack and Scream clips.
        public static GameObject Scare(string kind, Transform parent, OmegaRig rig, float scale)
        {
            string mx = NameFor(kind);
            if (mx == null || parent == null) return null;
            float h = MXM2Body.AuthoredHeight(kind) * Mathf.Max(0.01f, scale);
            if (h < 0.6f) h = 2.6f;
            Transform head;
            var body = Build(parent, mx, h, out head);
            if (body == null) return null;
            CopyMaterials(body, rig, mx);
            Fit(body, h, parent.position.y);
            DressScreen(rig, body, head, h);
            if (rig != null)
                foreach (var r in rig.GetComponentsInChildren<Renderer>(true)) if (r != null) r.enabled = false;
            return body;
        }

        // Omega 090's TV face: the panel the original hangs in front of its own TV is re-hung on
        // mixamorig:Head, in front of the new head, at the same world size, wearing the very material
        // OmegaRig animates. The expression atlas, the glitch and the red eye keep working untouched.
        public static void DressScreen(OmegaRig rig, GameObject body, Transform head, float height)
        {
            if (rig == null || head == null) return;
            // SESSION QF2: re-hang the rig's OWN expression panel on the new skull instead of building a
            // guessed quad. The panel is the curved mesh the rig animates (its material carries the
            // atlas tiling the face driver writes every frame), so re-parenting keeps both the art and
            // the animation exactly right; only its pose is carried over, in skull space.
            // SESSION QF2: a TV-headed MX whose screen still shows the WHOLE expression atlas reads as a
            // collage of 339 faces. If the screen material has no cell window yet, give it the first cell
            // (the rig's own face driver overwrites this the moment it runs).
            foreach (var r in body.GetComponentsInChildren<Renderer>(true))
            {
                if (r == null || r.sharedMaterial == null) continue;
                if (r.name.IndexOf("screen", System.StringComparison.OrdinalIgnoreCase) < 0) continue;
                var sm = r.sharedMaterial;
                var tex = sm.mainTexture;
                if (tex == null || sm.mainTextureScale.x < 0.9f || sm.mainTextureScale.y < 0.9f) continue;
                float cols = 17f, rows = 20f;   // omega090_face_atlas_anim, the 17 x 20 sheet
                if (tex.name.IndexOf("anim", System.StringComparison.OrdinalIgnoreCase) < 0) { cols = 4f; rows = 4f; }
                const float ins = 0.0015f;
                sm.mainTextureScale = new Vector2(1f / cols - ins * 2f, 1f / rows - ins * 2f);
                sm.mainTextureOffset = new Vector2(ins, 1f - 1f / rows + ins);
                Debug.Log("M2SCREEN " + body.name + " tex=" + tex.name + " cell 1 of " + cols + "x" + rows);
            }
            Transform panel = null;
            foreach (var t in rig.GetComponentsInChildren<Transform>(true))
                if (t != null && t.name.StartsWith("Screen_Expression_Panel")) { panel = t; break; }
            if (panel == null || rig.head == null) return;
            // The live Mixamo body has its own TV glass; use its real opening instead of the
            // old body's head-relative offset. The expression panel then covers the whole tube.
            Renderer glass = null;
            foreach (var r in body.GetComponentsInChildren<Renderer>(true))
            {
                if (r == null) continue;
                if (!r.name.StartsWith("Screen_TV")) continue;
                glass = r; break;
            }
            if (glass != null)
            {
                Bounds gb = glass.bounds;
                Vector3 panelWorld = panel.lossyScale;
                Quaternion panelRot = Quaternion.Inverse(rig.head.rotation) * panel.rotation;
                panel.SetParent(head, false);
                panel.rotation = head.rotation * panelRot;
                panel.position = gb.center + head.forward * 0.008f;
                Vector3 hs = head.lossyScale;
                // leave a thin dark lip of the TV bezel all the way around, so the face reads
                // as a screen set into the head instead of a white panel sitting on top of it
                const float inset = 0.80f;
                panel.localScale = new Vector3(gb.size.x * inset / Mathf.Max(1e-5f, Mathf.Abs(hs.x)),
                                               gb.size.y * inset / Mathf.Max(1e-5f, Mathf.Abs(hs.y)),
                                               panelWorld.z / Mathf.Max(1e-5f, Mathf.Abs(hs.z)));
                var pr = panel.GetComponent<Renderer>();
                var pm = pr != null ? pr.sharedMaterial : null;
                if (pm != null)
                {
                    if (pm.HasProperty("_EmissionColor")) pm.SetColor("_EmissionColor", Color.white * 0.45f);
                    if (pm.HasProperty("_BaseColor")) pm.SetColor("_BaseColor", new Color(0.48f, 0.48f, 0.48f, 1f));
                }
                Debug.Log("M2SCREEN " + rig.name + " panel fitted to glass " + gb.size.ToString("F2") +
                          " at " + panel.position.ToString("F2"));
                return;
            }
            float oldH = 0f;
            {
                Bounds b = default(Bounds); bool any = false;
                foreach (var r in rig.GetComponentsInChildren<Renderer>(true))
                {
                    if (r == null || r.name.StartsWith("Screen")) continue;
                    if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
                }
                if (any) oldH = b.size.y;
            }
            if (oldH < 0.5f) oldH = height;
            Vector3 oldPos = rig.head.InverseTransformPoint(panel.position);
            Quaternion oldRot = Quaternion.Inverse(rig.head.rotation) * panel.rotation;
            Vector3 oldWorld = panel.lossyScale;
            float k = Mathf.Clamp(height / Mathf.Max(0.2f, oldH), 0.4f, 3f);
            panel.SetParent(head, false);
            panel.localPosition = oldPos * k;
            panel.localRotation = oldRot;
            Vector3 parentLossy = head.lossyScale;
            panel.localScale = new Vector3(oldWorld.x / Mathf.Max(1e-5f, Mathf.Abs(parentLossy.x)) * k,
                                           oldWorld.y / Mathf.Max(1e-5f, Mathf.Abs(parentLossy.y)) * k,
                                           oldWorld.z / Mathf.Max(1e-5f, Mathf.Abs(parentLossy.z)) * k);
            Debug.Log("M2SCREEN " + rig.name + " panel re-hung oldH=" + oldH.ToString("0.00") +
                      " new=" + height.ToString("0.00") + " k=" + k.ToString("0.00") +
                      " world=" + panel.lossyScale.ToString("0.00"));
            return;

        }

        // SESSION P2: a named bone on the drawn body (the movement test samples the feet on it).
        public static Transform FindBone(GameObject go, params string[] names)
        {
            for (int i = 0; i < names.Length; i++)
            {
                var t = Find(go, names[i]);
                if (t != null) return t;
            }
            return null;
        }

        static Transform Find(GameObject go, string name)
        {
            foreach (var t in go.GetComponentsInChildren<Transform>(true)) if (t.name == name) return t;
            foreach (var t in go.GetComponentsInChildren<Transform>(true))
                if (t.name.EndsWith(name, System.StringComparison.OrdinalIgnoreCase)) return t;
            return null;
        }

        // Skeleton height: hips to HeadTop_End, plus the hips' own height above the soles. Never the
        // skinned bounds - the exported files report a 1 cm mesh while the bones are full size.
        public static bool Skeleton(GameObject go, out float low, out float high)
        {
            low = float.MaxValue; high = float.MinValue;
            var hips = Find(go, "mixamorig:Hips") ?? Find(go, "Hips");
            var top = Find(go, "mixamorig:HeadTop_End") ?? Find(go, "HeadTop_End");
            float foot = float.MaxValue;
            foreach (var n in new[] { "mixamorig:LeftToe_End", "mixamorig:RightToe_End", "mixamorig:LeftToeBase", "mixamorig:RightToeBase", "mixamorig:LeftFoot", "mixamorig:RightFoot", "LeftToe_End", "RightToe_End", "LeftFoot", "RightFoot" })
            {
                var t = Find(go, n);
                if (t != null) foot = Mathf.Min(foot, t.position.y);
            }
            if (foot == float.MaxValue)
                foreach (var t in go.GetComponentsInChildren<Transform>(true)) foot = Mathf.Min(foot, t.position.y);
            if (hips == null || top == null) return false;
            low = foot;
            high = top.position.y;
            if (high <= low) { low = Mathf.Min(hips.position.y, foot); high = Mathf.Max(high, low + 0.01f); return false; }
            return true;
        }

        // SESSION P2: square the body that is actually being drawn to the authored height, and stand its
        // soles back on the floor. The prefab's bind pose is not the pose the player sees (several of the
        // exported files rest crouched), so Build() can only get close; this is the exact pass, run on
        // the first frames while the Idle clip is already playing. Uniform, about the body's own origin.
        public static float Fit(GameObject go, float target, float floorY)
        {
            // NB: the box, not the vertices. A vertex fit at the very first frames caught a limb still
            // swinging out of the idle blend and pushed the whole body 12-20 cm into the floor (the
            // ankle correction below then had nothing to stand on). The box is a couple of centimetres
            // conservative, which is the safe way to be wrong.
            float low, high;
            if (go == null || !Bounds(go, out low, out high)) return 1f;
            float drawn = high - low;
            if (drawn < 0.2f || target < 0.2f) return 1f;
            float k = Mathf.Clamp(target / drawn, 0.2f, 5f);
            if (Mathf.Abs(k - 1f) < 0.01f) { go.transform.position += Vector3.up * (floorY - low); return 1f; }
            float originY = go.transform.position.y;
            float newLow = originY + (low - originY) * k;
            go.transform.localScale *= k;
            go.transform.position += Vector3.up * (floorY - newLow);
            // the TV panel hangs off the head, so it was sized against the authored height: keep it in
            // proportion when the body underneath changes size
            foreach (var t in go.GetComponentsInChildren<Transform>(true))
                if (t.name == "Screen_Expression_Panel") t.localScale *= k;
            return k;
        }

        // World bounds of what the body draws, in its bind pose (the TV panel is added later, so it
        // cannot inflate this). Skins that report a degenerate box are skipped, not averaged in.
        public static bool Bounds(GameObject go, out float low, out float high)
        {
            low = float.MaxValue; high = float.MinValue;
            foreach (var r in go.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (r == null || r.sharedMesh == null || !r.enabled) continue;
                if (r.name.StartsWith("Screen")) continue;
                var b = r.bounds;
                if (b.size.y < 0.05f) continue;
                low = Mathf.Min(low, b.min.y); high = Mathf.Max(high, b.max.y);
            }
            return high > low;
        }

        // SESSION QF: the TRUTH about how low the body really is. Renderer.bounds on a skinned mesh is a
        // cached box that lags the pose and can hang below the drawn geometry, so the movement test could
        // report a sink the player never sees (and a feedback loop on it floated the MX into the air).
        // Baking the pose and reading the vertices is slow - development tours only.
        public static bool VertexBounds(GameObject go, Mesh scratch, out float low, out float high)
        {
            low = float.MaxValue; high = float.MinValue;
            if (go == null || scratch == null) return false;
            foreach (var r in go.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (r == null || r.sharedMesh == null || !r.enabled) continue;
                if (r.name.StartsWith("Screen")) continue;
                r.BakeMesh(scratch, true);
                var vs = scratch.vertices;
                if (vs.Length == 0) continue;
                var m = r.transform.localToWorldMatrix;
                for (int i = 0; i < vs.Length; i += 3)
                {
                    float y = m.MultiplyPoint3x4(vs[i]).y;
                    if (y < low) low = y;
                    if (y > high) high = y;
                }
            }
            return high > low;
        }

        public static float Height(GameObject go)
        {
            float low, high;
            return Skeleton(go, out low, out high) ? high - low : 0f;
        }

        public static float MinY(GameObject go)
        {
            float low, high;
            return Skeleton(go, out low, out high) ? low : 0f;
        }
    }
}
