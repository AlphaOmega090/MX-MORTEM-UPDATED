// SESSION P11 - the jumpscare impact frame. On the hit beat the picture stamp-cuts to a high-contrast
// black-and-white print of the face, inverted on the next frame, with black speed lines bursting out of
// it, then snaps back to colour. Three frames, ~0.09 s, so the character is never hidden for longer.
// WebGL safe: one extra camera render once, then a full-screen quad and a 30-line shader.
using System.Collections;
using UnityEngine;

namespace MXMortem
{
    public static class ImpactFrame
    {
        static ImpactHost host;
        public static int fires;   // test hook

        // worldFace: the point the lines burst from (the MX's face)
        public static void Fire(Vector3 worldFace, Camera cam, float seconds = 0.09f)
        {
            if (cam == null) return;
            if (host == null)
            {
                var go = new GameObject("MX_ImpactFrame");
                Object.DontDestroyOnLoad(go);
                host = go.AddComponent<ImpactHost>();
            }
            host.Play(worldFace, cam, seconds);
            fires++;
        }
    }

    public class ImpactHost : MonoBehaviour
    {
        Coroutine job;

        public void Play(Vector3 worldFace, Camera cam, float seconds)
        {
            if (job != null) StopCoroutine(job);
            job = StartCoroutine(Run(worldFace, cam, seconds));
        }

        IEnumerator Run(Vector3 worldFace, Camera cam, float seconds)
        {
            var sh = Resources.Load<Shader>("MXImpact");
            if (sh == null) sh = Shader.Find("MX/Impact");
            if (sh == null) { Debug.LogWarning("P11: MXImpact shader missing"); yield break; }

            // one snapshot of the scene at this instant, from the same pose as the live camera
            int w = 512, h = 288;
            var rt = new RenderTexture(w, h, 0, RenderTextureFormat.ARGB32);
            rt.Create();
            var snapGo = new GameObject("impact_snap");
            var snap = snapGo.AddComponent<Camera>();
            snap.CopyFrom(cam);
            snap.transform.SetPositionAndRotation(cam.transform.position, cam.transform.rotation);
            snap.targetTexture = rt;
            snap.enabled = false;
            snap.cameraType = CameraType.Game;
            snap.depth = -50f;
            snap.Render();
            Object.Destroy(snapGo);

            // the print's exposure comes from the frame itself: a closeup lit by the jumpscare key light
            // and a dark corridor both have to cut to a readable black-and-white stamp
            float mid = 0.4f;
            var small = RenderTexture.GetTemporary(64, 36, 0, RenderTextureFormat.ARGB32);
            Graphics.Blit(rt, small);
            var probe = new Texture2D(64, 36, TextureFormat.RGB24, false);
            var prevRT = RenderTexture.active;
            RenderTexture.active = small;
            probe.ReadPixels(new Rect(0, 0, 64, 36), 0, 0); probe.Apply();
            RenderTexture.active = prevRT;
            var cols = probe.GetPixels();
            float sum = 0f;
            for (int i = 0; i < cols.Length; i++) sum += cols[i].r * 0.299f + cols[i].g * 0.587f + cols[i].b * 0.114f;
            mid = Mathf.Clamp(sum / Mathf.Max(1, cols.Length), 0.10f, 0.80f);
            Object.Destroy(probe);
            RenderTexture.ReleaseTemporary(small);

            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = "impact_quad";
            Object.Destroy(quad.GetComponent<Collider>());
            var mat = new Material(sh);
            mat.SetTexture("_MainTex", rt);
            Vector3 vp = cam.WorldToViewportPoint(worldFace);
            mat.SetVector("_Center", new Vector4(Mathf.Clamp01(vp.x), Mathf.Clamp01(vp.y), 0f, 0f));
            mat.SetFloat("_Mid", mid);
            var mr = quad.GetComponent<Renderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            quad.transform.SetParent(cam.transform, false);
            float d = Mathf.Max(0.06f, cam.nearClipPlane * 1.6f);
            float hh = Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) * d * 2.02f;
            float ww = hh * Mathf.Max(1f, cam.aspect) * 1.02f;
            quad.transform.localPosition = new Vector3(0f, 0f, d);
            quad.transform.localRotation = Quaternion.identity;
            quad.transform.localScale = new Vector3(ww, hh, 1f);

            float t = 0f; int frame = 0;
            while (t < seconds)
            {
                mat.SetFloat("_Invert", (frame % 2 == 1) ? 1f : 0f);
                frame++;
                t += Time.unscaledDeltaTime;
                yield return null;
            }
            Object.Destroy(quad);
            Object.Destroy(mat);
            rt.Release();
            Object.Destroy(rt);
            job = null;
        }
    }
}
