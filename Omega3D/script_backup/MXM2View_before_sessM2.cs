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

        public static string BodySlot(string mx) { return (mx == "Exceller" || mx == "Snickee") ? "Skin" : "Idle"; }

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

        // Instantiates the Mixamo body under parent, dressed in the current model's materials and
        // scaled so it stands targetHeight tall with its feet on the parent's floor. Returns the body.
        public static GameObject Build(Transform parent, string mx, float targetHeight)
        {
            var prefab = Resources.Load<GameObject>(PrefabPath(mx));
            if (prefab == null) { Debug.LogWarning("M2: no Mixamo body for " + mx); return null; }
            var go = Object.Instantiate(prefab, parent, false);
            go.name = "mixamo_" + mx;

            Material[] mats = null;
            var orig = Resources.Load<GameObject>("Omega/FinalModels/" + mx + "_Gameplay_Rigged");
            if (orig != null)
            {
                var os = orig.GetComponentInChildren<SkinnedMeshRenderer>(true);
                if (os != null) mats = os.sharedMaterials;
            }
            foreach (var r in go.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (mats != null && mats.Length > 0)
                {
                    int n = r.sharedMesh != null ? Mathf.Max(1, r.sharedMesh.subMeshCount) : 1;
                    var arr = new Material[n];
                    for (int i = 0; i < n; i++) arr[i] = mats[Mathf.Min(i, mats.Length - 1)];
                    r.sharedMaterials = arr;
                }
                r.updateWhenOffscreen = true;
            }

            var an = go.GetComponentInChildren<Animator>();
            if (an == null) an = go.AddComponent<Animator>();
            var ctrl = Resources.Load<RuntimeAnimatorController>("MixamoMX/" + mx + "/" + mx);
            if (ctrl != null) an.runtimeAnimatorController = ctrl;
            an.applyRootMotion = false;
            if (ctrl != null) { an.Play("Idle", 0, 0.4f); an.Update(0.05f); }

            float h = Height(go);
            if (h > 0.05f) go.transform.localScale *= targetHeight / h;
            if (ctrl != null) an.Update(0.02f);
            float low = MinY(go);
            go.transform.position -= Vector3.up * low;
            return go;
        }

        // Eleven of the Mixamo files ship degenerate skinned bounds (0.011 m tall), so height has to
        // come from the skeleton: the span of the bones, with the head bone lifted to the top of the
        // skull. This is stable whether or not the animator has evaluated yet.
        static bool Skeleton(GameObject go, out float low, out float high)
        {
            low = float.MaxValue; high = float.MinValue;
            Transform head = null;
            foreach (var t in go.GetComponentsInChildren<Transform>(true))
            {
                float y = t.position.y;
                if (y < low) low = y;
                if (y > high) high = y;
                if (t.name == "mixamorig:Head" || t.name == "Head") head = t;
            }
            if (high <= low) return false;
            if (head != null)
            {
                // the head joint sits at the base of the skull: carry it up to the crown
                float headLift = (head.position.y - low) * 0.12f;
                high = Mathf.Max(high, head.position.y + headLift);
            }
            return true;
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
