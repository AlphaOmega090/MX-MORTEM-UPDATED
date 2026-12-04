#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace MXMortem.EditorTools
{
    // Phase 0 only: log the live quality level to reconcile the stale plist value.
    [InitializeOnLoad]
    public static class Phase0Quality
    {
        static Phase0Quality() { EditorApplication.delayCall += Log; }

        static void Log()
        {
            Debug.Log("PHASE0QUALITY active=" + QualitySettings.GetQualityLevel() +
                      " names=" + string.Join(",", QualitySettings.names) +
                      " unityPref=" + PlayerPrefs.GetInt("UnityGraphicsQuality", -1) +
                      " mx_gq=" + PlayerPrefs.GetInt("mx_gq", -1));
        }
    }
}
#endif
