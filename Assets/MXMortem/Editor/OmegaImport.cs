// MX Mortem - import settings for Omega 090's model and his Mixamo animations (Humanoid, so any Mixamo animation fits his skeleton)
using UnityEditor;
using UnityEngine;

namespace MXMortem
{
    public class OmegaImport : AssetPostprocessor
    {
        bool Mine { get { return assetPath.Replace('\\', '/').Contains("/Resources/Omega/"); } }
        bool IsAnim { get { return assetPath.Replace('\\', '/').Contains("/Resources/Omega/Anims/"); } }

        public override uint GetVersion() { return 2; }   // bump to force a reimport of every Omega model/clip

        void OnPreprocessModel()
        {
            if (!Mine) return;
            var mi = (ModelImporter)assetImporter;
            bool still = assetPath.Contains("/Pup_") || assetPath.Contains("/Secbot_");   // static sheet models: no skeleton
            mi.animationType = still ? ModelImporterAnimationType.None : ModelImporterAnimationType.Human;
            if (!still) mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            // our own Blender-keyed clips can overwrite old Mixamo files: if the saved bone map still says
            // "mixamorig:" but this file has no Mixamo bones, wipe the map so Unity maps the skeleton afresh
            if (!still && IsAnim)
            {
                var hd = mi.humanDescription;
                bool oldMixamo = hd.human != null && hd.human.Length > 0 && hd.human[0].boneName.StartsWith("mixamorig");
                if (oldMixamo)
                {
                    var bytes = System.IO.File.ReadAllBytes(assetPath);
                    if (System.Text.Encoding.ASCII.GetString(bytes).IndexOf("mixamorig", System.StringComparison.Ordinal) < 0)
                        mi.humanDescription = new HumanDescription();
                }
            }
            mi.materialImportMode = ModelImporterMaterialImportMode.None; // materials are made in code
            mi.importAnimation = IsAnim;
            mi.importCameras = false;
            mi.importLights = false;
        }

        void OnPreprocessAnimation()
        {
            if (!Mine || !IsAnim) return;
            var mi = (ModelImporter)assetImporter;
            string p = assetPath;
            bool ual = p.Contains("/UAL");   // Quaternius library: many takes in one file, loops are named *_Loop
            bool loop = (p.Contains("Run") || p.Contains("Sneak") || p.Contains("Climb") || p.Contains("MX_")) && !p.Contains("Roar") && !p.Contains("Attack");
            var clips = mi.defaultClipAnimations;
            foreach (var c in clips)
            {
                bool lp = ual ? (c.name.EndsWith("_Loop") || c.takeName.EndsWith("_Loop") || c.takeName.Contains("Scratch")) : loop;
                c.loopTime = lp;
                c.loopPose = lp;
                c.lockRootRotation = true;       // keep turns in the pose
                c.lockRootHeightY = true;        // keep jumps in the pose
                c.lockRootPositionXZ = false;    // travel is dropped: the game moves him
                c.keepOriginalOrientation = !ual && !p.Contains("/MX_");   // the UAL clips are authored facing backwards: line them up with the body so MXs face where they run
                c.keepOriginalPositionY = true;
                c.keepOriginalPositionXZ = true;
            }
            mi.clipAnimations = clips;
        }

        void OnPreprocessTexture()
        {
            if (!Mine) return;
            var ti = (TextureImporter)assetImporter;
            ti.maxTextureSize = assetPath.Contains("face_atlas") ? 4096 : 2048;
            if (assetPath.Contains("face_atlas")) { ti.npotScale = TextureImporterNPOTScale.None; ti.mipmapEnabled = false; ti.textureCompression = TextureImporterCompression.CompressedHQ; }
            if (!assetPath.Contains("face_atlas")) { ti.mipmapEnabled = true; ti.textureCompression = TextureImporterCompression.CompressedHQ; ti.anisoLevel = 8; }   // crisp skins, not grainy
        }
    }
}
