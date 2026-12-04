// MX Mortem - mobile/console quality gate (new file).
// The project now has four quality levels: Mobile Low, Mobile Medium, Mobile High
// and PC. Desktops stay on PC; handhelds choose a tier from the live hardware and
// can still change the in-game graphics preset from the pause menu. No gameplay
// object, scene or save is changed by this file.
using UnityEngine;

namespace MXMortem
{
    public static class PlatformQuality
    {
        public enum Tier { Low, Medium, High }

        static bool levelApplied;
        static bool gameApplied;

        public static bool Portable
        {
            get
            {
                return Application.isMobilePlatform || SystemInfo.deviceType == DeviceType.Handheld ||
                       SystemInfo.deviceType == DeviceType.Console || PlatformInput.BrowserHandheld;
            }
        }

        public static Tier RecommendedTier()
        {
            if (SystemInfo.deviceType == DeviceType.Console) return Tier.High;
            if (SystemInfo.processorCount >= 8 && SystemInfo.graphicsMemorySize >= 4096) return Tier.High;
            if (SystemInfo.processorCount <= 4) return Tier.Low;
            if (SystemInfo.graphicsMemorySize > 0 && SystemInfo.graphicsMemorySize <= 2048) return Tier.Low;
            if (SystemInfo.systemMemorySize > 0 && SystemInfo.systemMemorySize <= 4096) return Tier.Medium;
            return Tier.Medium;
        }

        static string LevelName(Tier tier)
        {
            return tier == Tier.Low ? "Mobile Low" : tier == Tier.Medium ? "Mobile Medium" : "Mobile High";
        }

        static int FindLevel(string name)
        {
            for (int i = 0; i < QualitySettings.names.Length; i++)
                if (string.Equals(QualitySettings.names[i], name, System.StringComparison.OrdinalIgnoreCase)) return i;
            return -1;
        }

        // Runs before the game object exists (the render pipeline is switched as early
        // as possible, so the first frames do not allocate a desktop shadow setup).
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void EarlyApply()
        {
            if (!Portable || levelApplied) return;
            ApplyLevel();
        }

        static void ApplyLevel()
        {
            Tier tier = RecommendedTier();
            int index = FindLevel(LevelName(tier));
            if (index < 0)
            {
                // Older projects only have a "Mobile" level. Keep the gate useful there.
                index = FindLevel("Mobile");
            }
            if (index >= 0) QualitySettings.SetQualityLevel(index, true);
            levelApplied = true;
            Debug.Log("PLATFORMQUALITY tier=" + tier + " level=" + (index >= 0 ? QualitySettings.names[index] : "missing") +
                      " cpu=" + SystemInfo.processorCount + " gfxMB=" + SystemInfo.graphicsMemorySize +
                      " ramMB=" + SystemInfo.systemMemorySize);
        }

        // Called from the persistent platform runner once Game.I is alive. Returns true
        // when the portable path has been handled (or when this is a desktop, where it
        // must do nothing at all).
        public static bool ApplyToGame(Game game)
        {
            if (!Portable) return true;
            if (!levelApplied) ApplyLevel();
            if (game == null) return false;
            if (gameApplied) return true;
            gameApplied = true;

            Tier tier = RecommendedTier();
            // A player's saved in-game preset wins after the first launch. The first
            // launch starts at the tier the hardware can actually sustain.
            if (!PlayerPrefs.HasKey("mx_gq"))
            {
                game.gfxQuality = tier == Tier.Low ? 0 : tier == Tier.Medium ? 1 : 2;
                game.gfxScale = tier == Tier.Low ? 0.7f : tier == Tier.Medium ? 0.85f : 1f;
            }
            game.ApplyGfx();

            // Apply the level-specific caps after ApplyGfx, which owns the URP asset.
            QualitySettings.shadows = tier == Tier.Low ? ShadowQuality.HardOnly : ShadowQuality.All;
            QualitySettings.shadowDistance = tier == Tier.Low ? 20f : tier == Tier.Medium ? 30f : 40f;
            QualitySettings.pixelLightCount = tier == Tier.Low ? 1 : 2;
            QualitySettings.antiAliasing = 0;
            QualitySettings.vSyncCount = 0;
            QualitySettings.globalTextureMipmapLimit = tier == Tier.Low ? 1 : 0;
            QualitySettings.lodBias = tier == Tier.Low ? 0.6f : tier == Tier.Medium ? 1f : 1.4f;
            Application.targetFrameRate = 60;

            float far = tier == Tier.Low ? 85f : tier == Tier.Medium ? 110f : 150f;
            foreach (var cam in Camera.allCameras)
            {
                if (cam == null) continue;
                cam.farClipPlane = Mathf.Min(cam.farClipPlane, far);
                cam.allowHDR = false;
                cam.allowMSAA = false;
            }
            Debug.Log("PLATFORMQUALITY game tier=" + tier + " gfx=" + game.gfxQuality +
                      " scale=" + game.gfxScale.ToString("0.00") + " far=" + far);
            return true;
        }
    }
}
