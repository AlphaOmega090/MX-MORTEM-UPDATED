// MX Mortem - graphics settings for slower PCs (pause menu > GRAPHICS):
//   quality preset (Low / Medium / High / Ultra), frame-rate cap, VSync, render scale, fullscreen, FPS counter.
// Saved in PlayerPrefs and re-applied at every part start (each part rebuilds its lights).
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace MXMortem
{
    public partial class Game
    {
        public int gfxQuality = 2;            // 0 Low, 1 Medium, 2 High, 3 Ultra
        public int gfxFps = 2;                // index into FPS_CAPS
        public bool gfxVsync, gfxShowFps;
        public float gfxScale = 1f;           // render scale (0.5 - 1)
        public bool gfxOpen;                  // the graphics panel is open in the pause menu
        static readonly int[] FPS_CAPS = { 30, 60, 120, 144, -1 };
        static readonly string[] QNAMES = { "LOW", "MEDIUM", "HIGH", "ULTRA" };
        float fpsT, fpsShown; int fpsFrames;

        void LoadGfx()
        {
            // WebGL uses the Mobile URP asset and has no extra threads: start at Medium with a small
            // render-scale reduction so the jam build opens smoothly. Players can still raise it.
#if UNITY_WEBGL && !UNITY_EDITOR
            const int defaultQuality = 1;
            const float defaultScale = 0.85f;
#else
            const int defaultQuality = 2;
            const float defaultScale = 1f;
#endif
            gfxQuality = PlayerPrefs.GetInt("mx_gq", defaultQuality);
            gfxFps = PlayerPrefs.GetInt("mx_gfps", 1);
            gfxVsync = PlayerPrefs.GetInt("mx_gvs", 0) == 1;
            gfxShowFps = PlayerPrefs.GetInt("mx_gshow", 0) == 1;
            gfxScale = PlayerPrefs.GetFloat("mx_gscale", gfxQuality == 0 ? 0.7f : defaultScale);
            ApplyGfx();
        }

        void SaveGfx()
        {
            PlayerPrefs.SetInt("mx_gq", gfxQuality); PlayerPrefs.SetInt("mx_gfps", gfxFps);
            PlayerPrefs.SetInt("mx_gvs", gfxVsync ? 1 : 0); PlayerPrefs.SetInt("mx_gshow", gfxShowFps ? 1 : 0);
            PlayerPrefs.SetFloat("mx_gscale", gfxScale); PlayerPrefs.Save();
        }

        public void ApplyGfx()
        {
            QualitySettings.vSyncCount = gfxVsync ? 1 : 0;
            Application.targetFrameRate = gfxVsync ? -1 : FPS_CAPS[Mathf.Clamp(gfxFps, 0, FPS_CAPS.Length - 1)];
            var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (urp != null)
            {
                urp.renderScale = Mathf.Clamp(gfxScale, 0.5f, 1f);
                urp.shadowDistance = gfxQuality == 0 ? 0f : gfxQuality == 1 ? 18f : gfxQuality == 2 ? 35f : 60f;
                urp.shadowCascadeCount = gfxQuality >= 3 ? 4 : gfxQuality == 2 ? 2 : 1;
                urp.msaaSampleCount = gfxQuality >= 3 ? 4 : gfxQuality == 2 ? 2 : 1;
                urp.maxAdditionalLightsCount = gfxQuality == 0 ? 2 : gfxQuality == 1 ? 4 : 8;
            }
            QualitySettings.globalTextureMipmapLimit = gfxQuality == 0 ? 1 : 0;   // half-size textures on Low
            QualitySettings.lodBias = gfxQuality == 0 ? 0.6f : gfxQuality == 1 ? 1f : 1.5f;
            // point/spot light shadows are the most expensive thing in the factory: off on Low, only the closest on Medium
            foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None))
            {
                if (l.type == LightType.Directional) continue;
                if (gfxQuality == 0) l.shadows = LightShadows.None;
                else if (gfxQuality == 1 && l.shadows == LightShadows.Soft) l.shadows = LightShadows.Hard;
            }
            // post effects (film grain, bloom, etc.)
            foreach (var cam in FindObjectsByType<Camera>(FindObjectsSortMode.None))
            {
                var cd = cam.GetUniversalAdditionalCameraData();
                if (cd != null) cd.renderPostProcessing = gfxQuality >= 1;
            }
        }

        void TickFps()
        {
            fpsT += Time.unscaledDeltaTime; fpsFrames++;
            if (fpsT >= 0.5f) { fpsShown = fpsFrames / fpsT; fpsT = 0f; fpsFrames = 0; }
        }

        // drawn inside the pause menu when GRAPHICS is open
        void DrawGfx(float w, float h)
        {
            var lab = new GUIStyle(sCenter) { wordWrap = false };
            var tb = new GUIStyle(sBtn) { fontSize = 16 };
            float y = h * 0.24f, cx = w / 2;
            Lbl(new Rect(0, y - 44, w, 34), "GRAPHICS", sMid, new Color(1f, 0.85f, 0.3f));
            Lbl(new Rect(0, y, w, 26), "Quality preset", lab, Color.white);
            for (int i = 0; i < 4; i++)
            {
                var r = new Rect(cx - 250 + i * 126, y + 30, 120, 38);
                if (i == gfxQuality) Box(new Rect(r.x - 3, r.y - 3, r.width + 6, r.height + 6), new Color(1f, 0.8f, 0.2f));
                if (GUI.Button(r, QNAMES[i], tb)) { gfxQuality = i; if (i == 0 && gfxScale > 0.75f) gfxScale = 0.7f; if (i >= 2 && gfxScale < 1f) gfxScale = 1f; ApplyGfx(); SaveGfx(); }
            }
            y += 90;
            Lbl(new Rect(0, y, w, 26), "Frame rate cap" + (gfxVsync ? "  (VSync is on)" : ""), lab, Color.white);
            for (int i = 0; i < FPS_CAPS.Length; i++)
            {
                var r = new Rect(cx - 250 + i * 101, y + 30, 95, 38);
                if (i == gfxFps && !gfxVsync) Box(new Rect(r.x - 3, r.y - 3, r.width + 6, r.height + 6), new Color(1f, 0.8f, 0.2f));
                if (GUI.Button(r, FPS_CAPS[i] < 0 ? "MAX" : FPS_CAPS[i].ToString(), tb)) { gfxFps = i; gfxVsync = false; ApplyGfx(); SaveGfx(); }
            }
            y += 90;
            Lbl(new Rect(0, y, w, 26), "Render scale: " + Mathf.RoundToInt(gfxScale * 100f) + "%   (lower = faster, blurrier)", lab, Color.white);
            float ns = GUI.HorizontalSlider(new Rect(cx - 170, y + 32, 340, 20), gfxScale, 0.5f, 1f);
            if (Mathf.Abs(ns - gfxScale) > 0.01f) { gfxScale = Mathf.Round(ns * 20f) / 20f; ApplyGfx(); SaveGfx(); }
            y += 66;
            if (GUI.Button(new Rect(cx - 255, y, 165, 38), "VSync: " + (gfxVsync ? "ON" : "OFF"), tb)) { gfxVsync = !gfxVsync; ApplyGfx(); SaveGfx(); }
            if (GUI.Button(new Rect(cx - 82, y, 165, 38), "Fullscreen: " + (Screen.fullScreen ? "ON" : "OFF"), tb)) Screen.fullScreen = !Screen.fullScreen;
            if (GUI.Button(new Rect(cx + 91, y, 165, 38), "Show FPS: " + (gfxShowFps ? "ON" : "OFF"), tb)) { gfxShowFps = !gfxShowFps; SaveGfx(); }
            y += 56;
            Lbl(new Rect(w * 0.15f, y, w * 0.7f, 40), "Low turns off light shadows and post effects and halves textures. Struggling PC? Try LOW + 30 or 60 FPS + 70% scale.", sSmall, new Color(0.75f, 0.8f, 0.9f));
            if (GUI.Button(new Rect(cx - 120, y + 50, 240, 46), "Back", sBtn)) gfxOpen = false;
        }

        void DrawFpsCounter(float w)
        {
            if (!gfxShowFps) return;
            Color c = fpsShown >= 55f ? new Color(0.4f, 1f, 0.5f) : fpsShown >= 30f ? new Color(1f, 0.85f, 0.3f) : new Color(1f, 0.35f, 0.3f);
            Box(new Rect(w - 96, 4, 90, 24), new Color(0, 0, 0, 0.55f));
            Lbl(new Rect(w - 96, 4, 90, 24), Mathf.RoundToInt(fpsShown) + " FPS", sSmall, c);
        }
    }
}
