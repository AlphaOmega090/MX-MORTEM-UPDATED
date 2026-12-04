#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace MXMortem.EditorTools
{
    // Diagnostic only: log the screen meshes/UVs of Omega's authored models. Removed after use.
    [InitializeOnLoad]
    public static class OmegaScreenInspect
    {
        static OmegaScreenInspect() { EditorApplication.delayCall += Run; }

        static void Run()
        {
            string[] paths =
            {
                "Assets/MXMortem/Resources/Omega/FinalModels/Omega090_Gameplay_Rigged.fbx",
                "Assets/MXMortem/Resources/Omega/Omega090_New_Rigged.fbx",
                "Assets/MXMortem/Resources/Omega/Omega090_Rigged.fbx"
            };
            foreach (var path in paths)
            {
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (go == null) { Debug.Log("OMEGASCREEN missing " + path); continue; }
                Debug.Log("OMEGASCREEN model " + go.name + " path=" + path);
                foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                {
                    if (r == null) continue;
                    var smr = r as SkinnedMeshRenderer;
                    var mf = r.GetComponent<MeshFilter>();
                    var mesh = smr != null ? smr.sharedMesh : mf != null ? mf.sharedMesh : null;
                    if (mesh == null) continue;
                    bool named = r.name.ToLowerInvariant().Contains("screen") || mesh.name.ToLowerInvariant().Contains("screen");
                    if (!named) continue;
                    var uv = mesh.uv;
                    Vector2 uvMin = new Vector2(9, 9), uvMax = new Vector2(-9, -9);
                    if (uv != null) foreach (var q in uv) { uvMin = Vector2.Min(uvMin, q); uvMax = Vector2.Max(uvMax, q); }
                    var v = mesh.vertices;
                    Vector3 vMin = new Vector3(9, 9, 9), vMax = new Vector3(-9, -9, -9);
                    if (v != null) foreach (var q in v) { vMin = Vector3.Min(vMin, q); vMax = Vector3.Max(vMax, q); }
                    var mats = r.sharedMaterials;
                    string tex = "-";
                    if (mats != null && mats.Length > 0 && mats[0] != null && mats[0].mainTexture != null) tex = mats[0].mainTexture.name;
                    Debug.Log("OMEGASCREEN r=" + r.name + " mesh=" + mesh.name + " type=" + r.GetType().Name +
                              " subs=" + mesh.subMeshCount + " verts=" + (v != null ? v.Length : 0) +
                              " uv=" + uvMin.ToString("0.000") + ".." + uvMax.ToString("0.000") +
                              " vtx=" + vMin.ToString("0.000") + ".." + vMax.ToString("0.000") +
                              " meshBounds=" + mesh.bounds.center.ToString("0.000") + "/" + mesh.bounds.size.ToString("0.000") +
                              " rBounds=" + r.bounds.center.ToString("0.000") + "/" + r.bounds.size.ToString("0.000") +
                              " mats=" + (mats != null ? mats.Length : 0) + " tex=" + tex +
                              " parent=" + (r.transform.parent != null ? r.transform.parent.name : "-") +
                              " localPos=" + r.transform.localPosition.ToString("0.000"));
                }
            }
        }
    }
}
#endif
