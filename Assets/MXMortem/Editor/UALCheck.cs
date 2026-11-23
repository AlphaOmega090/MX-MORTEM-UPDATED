using UnityEditor; using UnityEngine;
namespace MXMortem {
static class UALCheck {
  [MenuItem("Tools/MX Reimport UAL")] static void Re() {
    AssetDatabase.ImportAsset("Assets/MXMortem/Resources/Omega/Anims/UAL1.fbx", ImportAssetOptions.ForceUpdate);
    AssetDatabase.ImportAsset("Assets/MXMortem/Resources/Omega/Anims/UAL2.fbx", ImportAssetOptions.ForceUpdate);
    Run();
  }
  [MenuItem("Tools/MX UAL Check")] static void Run() { {
    foreach (var f in new[]{"Omega/Anims/UAL1","Omega/Anims/UAL2","Omega/Anims/Omega_Run"}) {
      var cs = Resources.LoadAll<AnimationClip>(f); string s = "UALCHECK " + f + " n=" + cs.Length + ": ";
      foreach (var c in cs) if (c.name.Contains("Walk") || c.name.Contains("Idle_Loop") || c.name.Contains("Run")) s += "[" + c.name + " human=" + c.humanMotion + " len=" + c.length.ToString("0.00") + " loop=" + c.isLooping + " avgSpd=" + c.averageSpeed + "] ";
      Debug.Log(s);
    }
    foreach (var go in Resources.LoadAll<GameObject>("Omega")) { var a = go.GetComponentInChildren<Animator>(); if (a!=null) Debug.Log("UALCHECK prefab " + go.name + " avatar=" + (a.avatar? a.avatar.name + " valid=" + a.avatar.isValid + " human=" + a.avatar.isHuman : "none")); }
  } } } }
namespace MXMortem {
static class TourMenu {
  [UnityEditor.MenuItem("Tools/MX Tour")] static void Go() { UnityEngine.PlayerPrefs.SetInt("mx_tour", 1); UnityEngine.PlayerPrefs.SetString("mx_tour_only", System.IO.File.Exists("Omega3D/tour_only.txt") ? System.IO.File.ReadAllText("Omega3D/tour_only.txt").Trim() : ""); UnityEngine.PlayerPrefs.Save(); UnityEditor.EditorApplication.isPlaying = true; }
} }
