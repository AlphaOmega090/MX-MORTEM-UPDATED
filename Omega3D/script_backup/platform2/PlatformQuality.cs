// MX Mortem - mobile/console quality gate (new file).
// Uses only the existing Mobile quality level and runtime overrides. Desktop is untouched.
using UnityEngine;

namespace MXMortem
{
    public static class PlatformQuality
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Apply()
        {
            bool handheld = Application.isMobilePlatform || SystemInfo.deviceType == DeviceType.Handheld;
            bool console = SystemInfo.deviceType == DeviceType.Console;
            if (!handheld && !console) return;

            int mobile = -1;
            for (int i = 0; i < QualitySettings.names.Length; i++)
                if (QualitySettings.names[i].IndexOf("mobile", System.StringComparison.OrdinalIgnoreCase) >= 0) { mobile = i; break; }
            if (mobile >= 0) QualitySettings.SetQualityLevel(mobile, true);

            QualitySettings.shadowDistance = handheld ? 26f : 34f;
            QualitySettings.pixelLightCount = handheld ? 1 : 2;
            QualitySettings.antiAliasing = 0;
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = 60;

            // keep the near look; cap the far view for handheld fill-rate
            foreach (var cam in Camera.allCameras)
            {
                if (cam == null) continue;
                cam.farClipPlane = Mathf.Min(cam.farClipPlane, handheld ? 110f : 150f);
                cam.allowHDR = false;
                cam.allowMSAA = false;
            }
            Debug.Log("PLATFORMQUALITY handheld=" + handheld + " console=" + console + " level=" + QualitySettings.names[QualitySettings.GetQualityLevel()]);
        }
    }
}
